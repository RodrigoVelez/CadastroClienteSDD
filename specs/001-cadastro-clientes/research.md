# Pesquisa Técnica: Cadastro de Clientes

**Feature**: `001-cadastro-clientes` | **Data**: 2026-12-17

## 1. Banco de dados e acesso a dados

**Decisão**: PostgreSQL 18, já provisionado pelo `docker-compose.yml` da raiz do
repositório (serviço `postgres`, porta `5433` no host, credenciais em `.env` a partir de
`.env.example`). Acesso via Entity Framework Core 10 com o provider
`Npgsql.EntityFrameworkCore.PostgreSQL`. Migrations do EF Core residem no projeto
Infrastructure.

**Racional**: o `docker-compose.yml` existente já expõe o banco de dados necessário; a
Constituição (Princípio IV) exige banco real em container para testes de integração — o
mesmo Postgres 18 é reaproveitado via Testcontainers nos testes, mantendo paridade com o
ambiente local.

**Alternativas consideradas**:
- Criar um `docker-compose` adicional para a feature → rejeitado explicitamente pelo
  usuário; o compose da raiz já atende.
- SQL Server ou SQLite → rejeitado; o ambiente já definido usa PostgreSQL 18.

### 1.1 Extensão `unaccent` para busca insensível a acentuação

**Decisão**: habilitar a extensão `unaccent` do PostgreSQL via migration
(`CREATE EXTENSION IF NOT EXISTS unaccent;`) e criar um índice funcional sobre
`lower(unaccent(nome_completo))` para suportar a busca por trecho do nome
ignorando maiúsculas/minúsculas e acentuação (FR-042) com desempenho adequado a
SC-004 (95% das buscas < 1s com 10.000 clientes).

**Racional**: `unaccent` é parte do pacote `contrib` padrão do PostgreSQL, não exige
infraestrutura adicional, e permite fazer a comparação diretamente no banco, evitando
trazer todos os registros para a aplicação para normalizar em memória.

**Alternativas consideradas**: normalizar em memória na aplicação → rejeitado, não
escala para 10.000+ registros dentro do orçamento de 1s; usar `citext` ou `ILIKE` puro →
resolve case-insensitive mas não acentuação, insuficiente sozinho.

## 2. Validação de CEP (ViaCEP)

**Decisão**: consultar `GET https://viacep.com.br/ws/{cep}/json/` para obter
logradouro, bairro, localidade (município) e UF a partir do CEP. Resposta
`{"erro": true}` (HTTP 200) indica CEP inexistente na base dos Correios usada pelo
ViaCEP → tratado como CEP não encontrado (FR-034). Formato do CEP (8 dígitos) é validado
localmente antes de qualquer chamada externa (FR-039).

**Racional**: a descrição da feature e a spec citam "CEP dos Correios" como fonte
oficial; o ViaCEP é o serviço público mais usado no ecossistema brasileiro para consultar
a base de CEPs dos Correios via HTTP/JSON, sem necessidade de credenciais ou contrato,
adequado ao escopo de uma aplicação de estudo.

**Alternativas consideradas**: integração direta com os Correios (SIGEP Web) →
rejeitada, exige contrato comercial e credenciais, fora de escopo; BrasilAPI (agrega
múltiplas fontes de CEP) → viável tecnicamente, mas o ViaCEP é citado de forma mais
direta como espelho da base dos Correios e é suficiente para o objetivo da spec.

## 3. Validação de município/UF (IBGE)

**Decisão**: validar a combinação de município e UF retornada/informada usando a API de
localidades do IBGE, endpoint
`GET https://servicodados.ibge.gov.br/api/v1/localidades/estados/{UF}/municipios`,
verificando se existe um município cujo nome corresponde (normalizado, sem acento e sem
diferenciar caixa) ao nome informado para aquela UF (FR-035). A divergência entre o
município/UF informado e o retornado para o CEP pelo ViaCEP (FR-036) é verificada
comparando os valores normalizados de município e UF de ambas as fontes.

**Racional**: a spec exige "fonte oficial de municípios do IBGE"; o endpoint por UF
evita ter que buscar entre ~5.570 municípios do Brasil inteiro e permite validar
diretamente a combinação município+UF em uma única chamada.

**Alternativas consideradas**: endpoint geral `/localidades/municipios` (lista todos os
~5.570 municípios do país) → funcionalmente equivalente, mas menos eficiente para validar
uma combinação já segmentada por UF.

## 4. Indisponibilidade e timeout das fontes externas

**Decisão**: configurar `HttpClient` dedicado para ViaCEP e para a API do IBGE com
`Timeout = TimeSpan.FromSeconds(5)` (FR-038). Quando o timeout for atingido ou a chamada
falhar (erro de rede, HTTP 5xx), a operação de salvar o cliente é recusada e o sistema
informa que não foi possível confirmar o endereço, sem registrar nenhum dado do cliente
(cadastro é tudo-ou-nada, conforme Premissas da spec). Não há retentativa automática
dentro da mesma requisição — a spec define que o usuário deve tentar novamente.

**Racional**: a spec (FR-038 e Premissas) já determina o comportamento em caso de
indisponibilidade: nenhum endereço não confirmado é gravado. O timeout de 5s foi
definido na sessão de esclarecimentos da spec.

**Alternativas consideradas**: retry automático com backoff → rejeitado nesta fase por
simplicidade (Princípio V, YAGNI) e porque a spec não pede retentativa automática, apenas
que o usuário tente novamente.

## 5. Validação estrutural de CPF

**Decisão**: implementar a validação de CPF (quantidade de dígitos e dígitos
verificadores, algoritmo módulo 11 padrão da Receita Federal) como um value object no
projeto Domain (`Cpf`), sem chamada a serviço externo (a spec explicitamente não exige
consulta à Receita Federal).

**Racional**: validação puramente estrutural, determinística e testável sem
dependências externas — alinhado ao Princípio IV (toda regra de negócio tem teste
unitário) e à Premissa da spec sobre CPF.

**Alternativas consideradas**: biblioteca de terceiros para validação de CPF →
rejeitada; o algoritmo é simples o suficiente para implementar e testar diretamente no
Domain, evitando dependência externa desnecessária (Princípio V).

## 6. Concorrência e unicidade de CPF

**Decisão**: unicidade de CPF garantida por índice único no banco de dados sobre a
coluna normalizada de CPF (apenas dígitos). Conflito de unicidade detectado pelo banco
(exceção de violação de constraint) é traduzido, na camada Application, para um
resultado de negócio "CPF já cadastrado", sem vazar detalhes de infraestrutura
(Princípio VI), retornado pela Api como ProblemDetails 409/422.

**Racional**: SC-006 exige que, em 1.000 cadastros concorrentes do mesmo CPF, exista
exatamente um cliente ao final — apenas verificação em memória/aplicação antes do
`INSERT` não garante isso sob concorrência real; a constraint do banco é a única garantia
atômica.

**Alternativas consideradas**: lock otimista/pessimista na aplicação → desnecessário e
mais complexo que uma constraint única, que o PostgreSQL já resolve nativamente.

## 7. Testes de integração

**Decisão**: usar Testcontainers (`Testcontainers.PostgreSql`) com a imagem
`postgres:18` para os testes de integração de Infrastructure e Api, aplicando as
migrations do EF Core no container antes de cada suíte. Testes de contrato/integração da
Api usam `WebApplicationFactory<Program>` apontando para o banco do Testcontainers.
Chamadas a ViaCEP/IBGE nos testes de integração da Api são isoladas via um
`HttpMessageHandler` de teste (fake), não via chamada real às APIs públicas, para manter
os testes determinísticos e independentes de rede.

**Racional**: Princípio IV proíbe EF Core InMemory e exige banco real em container;
depender da disponibilidade real do ViaCEP/IBGE em testes automatizados tornaria a suíte
instável (flaky) e dependente de rede — o contrato HTTP dessas integrações é testado via
fake determinístico, enquanto o comportamento de negócio (timeout, indisponibilidade) é
testado simulando as respostas/latência esperadas.

**Alternativas consideradas**: mockar todo o acesso a dados → proibido pelo Princípio IV;
chamar as APIs públicas reais nos testes → rejeitado por instabilidade e lentidão da
suíte.

## 8. Estrutura de solução .NET

**Decisão**: solução `CadastroClienteSDD.sln` na raiz, com projetos em `src/` seguindo as
camadas da Constituição (Domain, Application, Infrastructure, Api, Web) e testes em
`tests/`, um projeto de teste por camada relevante. Detalhes em "Project Structure" no
`plan.md`.

**Racional**: segue diretamente o Princípio II da Constituição (arquitetura em camadas
com dependências apontando para dentro).
