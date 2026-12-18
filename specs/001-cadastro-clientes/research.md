# Pesquisa Técnica: Cadastro de Clientes

**Feature**: `001-cadastro-clientes` | **Data**: 2026-12-17 | **Constituição**: v2.0.0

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
`lower(unaccent(full_name))` para suportar a busca por trecho do nome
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

### 3.1 Obtenção do código IBGE do município (FR-032, FR-032a)

**Decisão**: o código IBGE gravado no endereço vem **sempre** da API de localidades do
IBGE, extraído do campo `id` do município encontrado na mesma chamada que valida a
combinação município/UF (seção 3). O campo `ibge` devolvido pelo ViaCEP é **ignorado**,
inclusive quando presente e aparentemente correto. O código é dado interno do registro:
não é informado pelo usuário, não é aceito em nenhum corpo de requisição e não é
devolvido em nenhuma resposta da Api — assim a camada Web fica impossibilitada de
exibi-lo, satisfazendo FR-032 por construção, e não apenas por convenção de interface.

**Racional**: o esclarecimento da spec (sessão 2026-12-17) define o IBGE como fonte
autoritativa única do código, eliminando a possibilidade de gravar um código divergente
caso o ViaCEP esteja defasado. Como a validação município/UF já consulta o IBGE, o código
é obtido sem nenhuma chamada HTTP adicional. Omitir o campo do contrato HTTP é a forma
mais barata de garantir que ele nunca chegue à tela.

**Alternativas consideradas**:
- Usar o campo `ibge` do ViaCEP (uma chamada a menos) → rejeitado explicitamente pelo
  esclarecimento da spec (FR-032a).
- Devolver o código na Api e confiar que a Web não o renderize → rejeitado; depende de
  disciplina da camada de apresentação para cumprir um requisito do servidor.
- Tabela local de municípios/códigos IBGE → rejeitado; introduz dado replicado que
  precisa ser mantido em sincronia, além do escopo da spec (Princípio V).

**Fluxo de resolução** (aplicado na validação de cada endereço, ao salvar):

```text
CEP (formato validado localmente)
  └─> ViaCEP: logradouro, bairro, municipio, uf          [ibge do ViaCEP descartado]
        └─> IBGE /estados/{uf}/municipios: encontra municipio (nome normalizado)
              ├─> encontrado  -> codigoIbgeMunicipio = municipio.id   (grava endereço)
              └─> não obtido  -> trata como indisponibilidade (FR-038) -> recusa cadastro
```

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

**Classificação das falhas da consulta ao IBGE** — duas situações distintas, com
tratamentos distintos, para não confundir dado inválido com fonte indisponível:

| Situação | Tratamento | Requisito |
|---|---|---|
| A UF existe e o município **não consta** na lista devolvida pelo IBGE | dado inválido → recusa com sinalização de município/UF (422) | FR-035 |
| A consulta ao IBGE falhou (timeout de 5s, erro de rede, HTTP 5xx, UF desconhecida pelo endpoint) ou o município foi encontrado **sem** `id` utilizável | indisponibilidade da fonte oficial → recusa pedindo nova tentativa (503) | FR-032, FR-038 |

Em ambos os casos nenhum dado do cliente é gravado. A segunda linha é o caso esclarecido
na sessão 2026-12-17: CEP existe na fonte oficial, mas o código IBGE não pôde ser obtido —
o endereço **nunca** é gravado sem o código.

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

**Idioma dos identificadores** (Princípio I): os segmentos internos de namespace, nomes de
classes, propriedades e colunas do banco são em inglês (`Customers`, `Customer`,
`FullName`, `full_name`). O prefixo `CadastroCliente` é mantido como nome próprio do
produto/solução, não como identificador traduzível. O mapeamento entre o vocabulário de
negócio em pt-BR das specs e os identificadores em inglês está em
[data-model.md](./data-model.md).

## 9. Auditoria do agregado (Princípio VII, v2.0.0)

**Decisão**: apenas `Customer` (raiz do agregado) possui `CreatedAt` (não nulo, imutável)
e `UpdatedAt` (`DateTime?`, nulo na criação). `Address`, `Phone` e
`PhoneMessagingApp` **não** possuem campos de auditoria. Ambos os valores são
armazenados em UTC (`timestamp with time zone` no PostgreSQL) e preenchidos pelo próprio
domínio a partir de uma abstração de tempo injetável — o `TimeProvider` do .NET
(`TimeProvider.System` em produção; `FakeTimeProvider` de
`Microsoft.Extensions.TimeProvider.Testing` nos testes). Valores de `criadoEm`/`alteradoEm`
eventualmente presentes em um corpo de requisição são ignorados: os DTOs de entrada da Api
sequer declaram essas propriedades.

Qualquer alteração em filha do agregado (inclusão, modificação ou remoção de endereço ou
telefone) atualiza o `UpdatedAt` da raiz. Nos fluxos **desta** feature essa regra não chega
a ser exercida — endereços e telefones só são informados antes do primeiro salvamento, e
editar/excluir está fora de escopo —, portanto `UpdatedAt` permanece sempre nulo aqui
(Premissas da spec, FR-010a). O comportamento é implementado e testado na raiz desde já
(método de domínio que marca a alteração), para que a feature futura de edição herde a
regra pronta, mas nenhum fluxo de UI é criado para exercitá-la (Princípio V).

**Racional**: o Princípio VII na v2.0.0 restringe a auditoria à raiz do agregado; o
`TimeProvider` é a abstração de tempo nativa do .NET, dispensando interface própria
(`IClock`) e atendendo à exigência de verificação determinística do Princípio IV.

**Alternativas consideradas**:
- `CriadoEm`/`AlteradoEm` também em `Address`/`Phone` (como na Constituição v1.3.0) →
  proibido pela v2.0.0.
- Interface `IDateTimeProvider` própria → rejeitada; `TimeProvider` já é a abstração
  padrão do framework, com dublê de teste oficial.
- Preencher as datas por trigger no banco ou por `SaveChanges` interceptor → rejeitado;
  deixaria a regra fora de Domain, onde o Princípio II exige que ela esteja, e fora do
  alcance dos testes unitários exigidos pelo Princípio IV.
- `DateTimeOffset` em vez de `DateTime` em UTC → equivalente para o requisito; `DateTime`
  com `Kind = Utc` mantém o contrato mais simples, já que todo valor é, por regra, UTC.

## 10. Exibição das datas de auditoria e modal (FR-048, FR-048a, FR-048b)

**Decisão**: a Api devolve `criadoEm` e `alteradoEm` em UTC, no formato ISO 8601 com
sufixo `Z` (`alteradoEm: null` enquanto não houver alteração). A conversão para o horário
de Brasília e a formatação `dd/MM/yyyy HH:mm:ss` acontecem **na camada Web**, no momento de
renderizar a modal, usando `TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo")` —
identificador IANA, resolvido no Windows pelo suporte a IDs IANA do .NET. Quando
`alteradoEm` for nulo, a Web exibe `—`.

A modal é fechada por botão de fechar e pela tecla `Esc`; clique no backdrop não a fecha; o
foco retorna ao elemento que a abriu. Implementada com o elemento nativo `<dialog>` aberto
via `showModal()`, que já entrega fechamento por `Esc`, retorno de foco e bloqueio de
interação com o fundo sem JavaScript próprio; o fechamento por clique fora **não** é
comportamento nativo do `<dialog>`, portanto nada precisa ser desabilitado — basta não
adicionar esse handler.

**Racional**: converter fuso e formatar é apresentação pura, não regra de negócio — cabe à
Web (Princípio II), que não está decidindo nada, apenas renderizando o dado autoritativo da
Api. Manter o transporte em UTC/ISO 8601 preserva a Api livre de fuso do cliente. O
`<dialog>` nativo cobre três dos quatro comportamentos exigidos sem código adicional.

**Alternativas consideradas**:
- Api devolver a data já convertida e formatada em pt-BR → rejeitado; acopla a Api a um
  fuso e a um formato de exibição, impedindo outros consumidores.
- `America/Sao_Paulo` fixo via `CultureInfo`/`TimeZoneInfo` configurável por appsettings →
  rejeitado por YAGNI (Princípio V); a spec fixa um único fuso.
- Modal própria em `div` + CSS + handlers de teclado → rejeitado; reimplementa
  acessibilidade (foco, `Esc`, inertização do fundo) que o `<dialog>` já oferece.
