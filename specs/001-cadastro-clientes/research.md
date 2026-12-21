# Pesquisa Técnica: Cadastro de Clientes

**Feature**: `001-cadastro-clientes` | **Data**: 2026-12-20 | **Constituição**: v2.0.0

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
(`CREATE EXTENSION IF NOT EXISTS unaccent;`) e comparar o trecho buscado contra
`lower(unaccent(name))`, ignorando maiúsculas/minúsculas e acentuação
(FR-042a).

**Racional**: `unaccent` é parte do pacote `contrib` padrão do PostgreSQL, não exige
infraestrutura adicional, e permite fazer a comparação diretamente no banco, evitando
trazer todos os registros para a aplicação para normalizar em memória.

A mesma expressão `lower(unaccent(name))` é usada como **chave de ordenação** da listagem
(FR-041a): `ORDER BY lower(unaccent(name))`, tanto na listagem completa quanto na listagem
de resultados de busca. Isso torna a ordem independente da collation configurada no banco —
"Ávila", "avila" e "AVILA" comparam como o mesmo valor e ocupam posições adjacentes. Para
que a ordem seja determinística entre execuções quando a chave empata, o `Id` do cliente é
usado como critério de desempate (`ORDER BY lower(unaccent(name)), id`), necessário também
para que a paginação não repita nem pule registros entre páginas.

**Alternativas consideradas**: normalizar em memória na aplicação → rejeitado, não
escala para 10.000+ registros dentro do orçamento de 1s; usar `citext` ou `ILIKE` puro →
resolve case-insensitive mas não acentuação, insuficiente sozinho. Para a ordenação:
depender da collation do banco (`ORDER BY name`) → rejeitado por FR-041a, que exige
resultado independente de configuração do banco; `COLLATE "pt-BR-x-icu"` → rejeitado, seria
outra dependência de configuração do servidor, e não a normalização explícita que a spec
pede.

### 1.2 Extensão `pg_trgm` para correspondência parcial de nome e documento

**Decisão**: habilitar também a extensão `pg_trgm` via migration
(`CREATE EXTENSION IF NOT EXISTS pg_trgm;`) e criar dois índices GIN de trigrama:
`lower(unaccent(name)) gin_trgm_ops` e `document gin_trgm_ops`. A busca única
(FR-042) é traduzida para um `WHERE lower(unaccent(name)) LIKE '%trecho%' OR document
LIKE '%TRECHO%'`, onde o trecho do documento é normalizado (sem pontuação, maiúsculas)
antes de compor o predicado (FR-043).

**Racional**: tanto a busca por nome quanto a busca por documento passaram a ser
**correspondência parcial** (FR-042a, FR-043), e um predicado com curinga à esquerda
(`LIKE '%x%'`) não usa índice B-tree — o índice funcional que atendia a versão anterior
da spec (busca exata por CPF + prefixo de nome) deixou de servir. O índice GIN de
trigrama é o mecanismo nativo do PostgreSQL para esse padrão e mantém SC-004 (95% das
buscas < 1s com 10.000 clientes) sem varredura sequencial. `pg_trgm` é `contrib` padrão,
como `unaccent`, sem infraestrutura adicional.

**Alternativas consideradas**:
- Manter apenas o índice B-tree funcional → rejeitado; não é usado por `LIKE '%x%'`,
  resultando em seq scan a cada busca.
- Busca full-text (`tsvector`) → rejeitado; é orientada a palavras inteiras e radicais, e
  não encontraria "AB" dentro de `AB1234560001` nem um trecho no meio de um nome.
- Nenhum índice, confiando em seq scan sobre 10.000 linhas → rejeitado como decisão de
  projeto: funcionaria no volume atual, mas SC-004 é um critério explícito e o custo do
  índice é uma linha de migration.

## 2. Validação de CEP (ViaCEP)

**Decisão**: consultar `GET https://viacep.com.br/ws/{cep}/json/` para obter **todos** os
dados de endereço a partir do CEP — `logradouro`, `bairro`, `localidade` (município), `uf`
e `ibge` (código IBGE do município). O ViaCEP é a **única fonte externa** desta feature
(FR-032a). Resposta `{"erro": true}` (HTTP 200) indica CEP inexistente na base dos Correios
usada pelo ViaCEP → tratado como CEP não encontrado (FR-034). Formato do CEP (8 dígitos) é
validado localmente antes de qualquer chamada externa (FR-039).

**Racional**: a descrição da feature e a spec citam "CEP dos Correios" como fonte
oficial; o ViaCEP é o serviço público mais usado no ecossistema brasileiro para consultar
a base de CEPs dos Correios via HTTP/JSON, sem necessidade de credenciais ou contrato,
adequado ao escopo de uma aplicação de estudo. A resposta do ViaCEP já traz o código IBGE
do município no campo `ibge`, de modo que uma única chamada resolve o endereço inteiro.

**Alternativas consideradas**: integração direta com os Correios (SIGEP Web) →
rejeitada, exige contrato comercial e credenciais, fora de escopo; BrasilAPI (agrega
múltiplas fontes de CEP) → viável tecnicamente, mas o ViaCEP é citado de forma mais
direta como espelho da base dos Correios e é suficiente para o objetivo da spec.

### 2.1 CEP geral de localidade: logradouro e bairro vazios (FR-037b)

**Decisão**: o lookup de CEP (`GET /api/addresses/zip-code/{zipCode}`) devolve `street` e
`district` **exatamente como o ViaCEP os retornou**, inclusive como string vazia — o caso do
CEP geral de localidade, em que o CEP cobre o município inteiro e não um logradouro
específico. Um campo vazio **não** torna o endereço inválido nesse endpoint: a resposta
continua sendo `200`, pois o CEP existe e a resposta trouxe município, UF e código IBGE. A
Web distingue os dois casos pelo valor recebido:

| Valor devolvido pelo lookup | Tratamento na tela |
|---|---|
| `street`/`district` preenchidos | campo exibido **somente para conferência** (FR-037) |
| `street`/`district` vazios | campo exibido **em branco e editável**, para preenchimento manual (FR-037b) |

`city` e `state` **nunca** entram nessa regra: são sempre somente leitura (FR-037a),
independentemente de logradouro e bairro virem vazios.

**Decisão de desenho derivada da redação da spec**: quando a fonte oficial devolve
logradouro/bairro **preenchidos**, a spec diz que eles "permanecem apenas para conferência,
conforme FR-037" (FR-037b). Este plano lê "apenas para conferência" como **somente leitura**
nesse caso, de modo que o campo é editável exclusivamente quando vem vazio. A alternativa —
mantê-los sempre editáveis, com o caso vazio apenas começando em branco — seria compatível
com a letra de FR-037a (que restringe a não-editabilidade a município e UF), mas tornaria
"conferência" indistinguível de "preenchimento livre" e abriria a possibilidade de o
logradouro gravado divergir do CEP sem que nenhuma revalidação o apure (FR-036 compara
apenas município, UF e código IBGE). Se o comportamento desejado for o oposto, basta inverter esta linha —
nada mais no desenho depende dela.

A obrigatoriedade de `Street` e `District` permanece intacta (FR-032): a inclusão do
endereço na lista é recusada enquanto o campo estiver vazio, com o campo sinalizado em
vermelho — e, no `POST`, a chave `422` correspondente (`addresses[i].street` /
`addresses[i].district`) cobre o valor ausente/vazio, como já previsto no contrato. Ou seja,
o CEP geral muda **de onde vem** o valor, não se ele é exigido.

**Racional**: recusar o CEP geral de localidade excluiria do cadastro endereços
legitimamente existentes em municípios pequenos, que possuem um único CEP. Deixar a decisão
"editável ou somente leitura" a cargo do valor devolvido pelo servidor evita que a Web
precise conhecer a regra de negócio: ela apenas reflete o dado recebido (Princípio II). A
obrigatoriedade continua sendo imposta pela Api no `POST`, que é a fonte da verdade.

**Alternativas consideradas**:
- Recusar o endereço quando o ViaCEP devolver logradouro/bairro vazios → rejeitado pelo
  esclarecimento da spec (sessão 2026-12-20, FR-037b).
- Tornar `Street`/`District` opcionais quando o CEP for geral → rejeitado; exigiria a Api
  manter o conceito de "CEP geral" como regra condicional de obrigatoriedade e a Web
  reproduzi-la, quando o requisito é simplesmente que o usuário preencha.
- Um sinalizador `isGeneralZipCode` na resposta do lookup → rejeitado por YAGNI; a string
  vazia já carrega a informação sem acrescentar campo ao contrato.

## 3. Fonte única do endereço: o serviço de CEP (FR-032a)

**Decisão**: o serviço oficial de consulta de CEP (ViaCEP, seção 2) é a **única fonte
externa** dos dados de endereço — logradouro, bairro, município, UF e código IBGE do
município vêm todos da **mesma resposta**. **Não há consulta à API de localidades do
IBGE** nem a qualquer outra fonte para obter ou conferir esses dados.

Em consequência, não existe verificação de "o par município/UF existe na fonte do IBGE":
o par não é confrontado contra uma segunda fonte, porque é a própria fonte oficial do CEP
que o produz. O FR-035, que exigia essa verificação, foi **removido** da spec na sessão de
esclarecimentos de 2026-12-20.

O que permanece é a verificação de **divergência** (FR-036), aplicável apenas à
revalidação do `POST`: município, UF **e código IBGE** recebidos no corpo são comparados
(valores normalizados) com os devolvidos pelo serviço de CEP para aquele CEP; divergência é
tratada como **dado inválido** (`422`), não como indisponibilidade de fonte. No **lookup de
CEP** essa verificação não existe, pois a tela não envia esses campos — eles não são
editáveis pelo usuário (FR-037a) e o código IBGE nunca é informado por ele (FR-032).

**Racional**: manter duas fontes oficiais para o mesmo dado exigia conciliar divergências
entre elas (município presente no ViaCEP e ausente no IBGE, ou grafado de forma diferente),
produzindo uma recusa de endereço legítimo sem que o usuário pudesse corrigir nada — ele
não edita município nem UF. O próprio ViaCEP já devolve o código IBGE do município no
campo `ibge`, então a segunda chamada não acrescentava dado: acrescentava um modo de falha,
mais latência dentro do orçamento de 2s (SC-005) e uma normalização de nome de município
cujo acerto não era verificável. Uma fonte só também simplifica o tratamento de
indisponibilidade (seção 4) e os testes (seção 7).

**Alternativas consideradas**:
- Manter o IBGE como segunda fonte (desenho anterior deste plano) → **superado** pela
  decisão do usuário de 2026-12-20 e pela remoção do FR-035.
- Manter a chamada ao IBGE apenas como conferência, sem recusar o endereço em caso de
  divergência → rejeitado; uma chamada externa cujo resultado não muda nenhuma decisão é
  custo puro (Princípio V, YAGNI).
- Tabela local de municípios/códigos IBGE → rejeitado; introduz dado replicado que
  precisa ser mantido em sincronia, além do escopo da spec (Princípio V).

### 3.1 Obtenção do código IBGE do município (FR-032, FR-032a)

**Decisão**: o código IBGE gravado no endereço vem do campo **`ibge` da resposta do
ViaCEP**, lido na mesma chamada que confirma o CEP e devolve logradouro, bairro, município
e UF. Quando o CEP é encontrado mas a resposta vem **sem** esse campo (ausente, nulo ou
vazio), o endereço é recusado com o tratamento de indisponibilidade da fonte oficial
(FR-038, FR-032) — na inclusão o endereço não entra na lista; na revalidação do `POST` o
salvamento é recusado. O endereço **nunca** é gravado sem o código.

O código continua sendo dado interno do registro: não é informado pelo usuário, não é
aceito em nenhum corpo de requisição e não é devolvido em nenhuma resposta da Api — assim a
camada Web fica impossibilitada de exibi-lo, satisfazendo FR-032 por construção, e não
apenas por convenção de interface.

**Racional**: o esclarecimento de 2026-12-20 define o serviço oficial de CEP como fonte
autoritativa única do endereço, inclusive do código IBGE (FR-032a). Como o campo já vem na
resposta que confirma o CEP, o código é obtido sem **nenhuma** chamada HTTP adicional.
Tratar a ausência do campo como indisponibilidade — e não como dado inválido — preserva a
decisão original da sessão 2026-12-17: o usuário não informou nem pode corrigir esse dado,
então a orientação correta é tentar novamente, não apontar um campo errado na tela. Omitir
o campo do contrato HTTP continua sendo a forma mais barata de garantir que ele nunca
chegue à tela.

**Alternativas consideradas**:
- Resolver o código na API de localidades do IBGE a partir do município/UF (desenho
  anterior) → **superado** pelo esclarecimento de 2026-12-20 (ver seção 3).
- Aceitar o endereço sem o código quando o campo `ibge` vier vazio → rejeitado; FR-032
  exige o código como obrigatório, e a coluna é `NOT NULL`
  (ver [data-model.md](./data-model.md)).
- Tratar o campo `ibge` ausente como `422` em um campo da tela → rejeitado; não há campo a
  sinalizar, já que o usuário não informa o código (FR-032).
- Devolver o código na Api e confiar que a Web não o renderize → rejeitado; depende de
  disciplina da camada de apresentação para cumprir um requisito do servidor.

**Fluxo de resolução** (aplicado no lookup de CEP e na revalidação de cada endereço no
`POST`):

```text
CEP (formato validado localmente — FR-039)
  └─> ViaCEP: logradouro, bairro, localidade, uf, ibge        [chamada única]
        ├─> erro/timeout 5s          -> indisponibilidade (FR-038) -> recusa
        ├─> {"erro": true}           -> CEP não encontrado (FR-034) -> recusa
        ├─> ibge ausente/vazio       -> indisponibilidade (FR-038, FR-032) -> recusa
        └─> ibge presente            -> codigoIbgeMunicipio = ibge   (endereço confirmado)
              └─> só no POST: municipio/uf/ibge do corpo divergem do retornado?
                    -> dado inválido (FR-036, 422) -> recusa o salvamento
```

## 4. Indisponibilidade e timeout da fonte externa

**Decisão**: configurar um `HttpClient` tipado dedicado ao ViaCEP — a **única** fonte
externa (seção 3) — com `Timeout = TimeSpan.FromSeconds(5)` (FR-038). Quando o timeout for
atingido ou a chamada falhar (erro de rede, HTTP 5xx), a operação de salvar o cliente é
recusada e o sistema informa que não foi possível confirmar o endereço, sem registrar
nenhum dado do cliente (cadastro é tudo-ou-nada, conforme Premissas da spec). Não há
retentativa automática dentro da mesma requisição — a spec define que o usuário deve tentar
novamente.

**Racional**: a spec (FR-038 e Premissas) já determina o comportamento em caso de
indisponibilidade: nenhum endereço não confirmado é gravado. O timeout de 5s foi
definido na sessão de esclarecimentos da spec.

**Classificação das respostas do serviço de CEP** — para não confundir dado inválido com
fonte indisponível:

| Situação | Tratamento | Requisito |
|---|---|---|
| Timeout de 5s, erro de rede ou HTTP 5xx | indisponibilidade da fonte oficial → `503`, recusa pedindo nova tentativa | FR-038 |
| CEP não encontrado (`{"erro": true}`) | CEP inexistente → `404` no lookup; `422` com `addresses[i].zipCode` na revalidação do `POST` | FR-034 |
| CEP encontrado, mas a resposta vem **sem** o código IBGE do município (campo `ibge` ausente, nulo ou vazio) | indisponibilidade da fonte oficial → `503`, sem chave de campo em `errors`, já que o usuário não informa nem pode corrigir esse dado | FR-032, FR-038 |
| Município, UF ou código IBGE recebidos no corpo do `POST` divergem dos devolvidos para o CEP | dado inválido → `422` com `addresses[i].city` / `addresses[i].state`; só se aplica à revalidação do `POST` | FR-036 |

Em todos os casos nenhum dado do cliente é gravado. A terceira linha é o caso esclarecido
na sessão 2026-12-17 e mantido em 2026-12-20 com a fonte atualizada: o CEP existe na fonte
oficial, mas o código IBGE não veio na resposta — o endereço **nunca** é gravado sem o
código. Não há mais a situação "município/UF não consta no IBGE": com uma fonte única, o
par não é confrontado contra nada (FR-035 removido — ver seção 3).

**Alternativas consideradas**: retry automático com backoff → rejeitado nesta fase por
simplicidade (Princípio V, YAGNI) e porque a spec não pede retentativa automática, apenas
que o usuário tente novamente.

## 5. Tipo de pessoa e documento (CPF/CNPJ) em coluna única

**Decisão**: o cliente tem **duas** colunas para identificação fiscal, e não uma por tipo
de documento:

| Propriedade (Domain) | Coluna (PostgreSQL) | Tipo | Observação |
|---|---|---|---|
| `PersonType` | `person_type` | `char(1)` + `CHECK (person_type IN ('F','J'))` | `'F'` = pessoa física, `'J'` = pessoa jurídica |
| `Document` | `document` | `varchar(14)` `NOT NULL` | forma normalizada: sem pontuação, maiúsculas; 11 caracteres para CPF, 14 para CNPJ |

`varchar(14)` é dimensionado pelo **maior** dos dois documentos (CNPJ = 14 caracteres) e
é `varchar`, não `numeric`, porque o CNPJ alfanumérico admite letras nas 12 primeiras
posições (FR-003a). Nenhuma coluna separada `cpf`/`cnpj` existe: o tipo de pessoa é quem
diz como interpretar e validar o conteúdo de `document` (FR-003).

No domínio, `PersonType` é um `enum` com identificadores em inglês (Princípio I) —
`NaturalPerson` e `LegalPerson` — persistido como `'F'`/`'J'` por um
`ValueConverter` do EF Core. Os literais `F`/`J` são o **valor de dado** definido pela
spec, não identificadores de código: o enum, a propriedade e a coluna permanecem em
inglês, e `NaturalPerson`/`LegalPerson` é a terminologia jurídica em inglês que
corresponde exatamente a pessoa física/jurídica, preservando a mnemônica das letras
gravadas.

**Racional**: unicidade do documento vale para os dois tipos em um mesmo espaço (Premissa
"Unicidade" da spec), e uma coluna única com um índice único é a forma direta de
expressá-la — com colunas separadas seria preciso um índice por coluna e nenhum deles
garantiria a unicidade global. A busca parcial por documento (FR-043) também se resolve
com um único predicado sobre uma única coluna. O `CHECK` em `person_type` impede, no
nível do banco, um terceiro valor surgir por bug de mapeamento.

**Alternativas consideradas**:
- Colunas `cpf` e `cnpj` separadas, uma nula conforme o tipo → rejeitado; duas colunas
  mutuamente exclusivas exigem `CHECK` de exclusividade, dois índices e um predicado
  `OR` em toda busca, e não garantem unicidade entre tipos.
- Coluna `document` sem `person_type`, deduzindo o tipo pelo tamanho (11 vs 14) →
  rejeitado; o tipo é um dado escolhido pelo usuário na tela (FR-001a), exibido na
  consulta (FR-045) e usado para rotular nome e data (FR-001b) — inferi-lo seria perder
  informação declarada e reintroduzir a heurística que a spec rejeitou na busca.
- `person_type` como `smallint` ou `varchar` com a palavra inteira → rejeitado; a spec
  fixa `F`/`J` como representação, e `char(1)` com `CHECK` é a tradução literal.
- Normalizar apenas na aplicação, gravando o documento como digitado → rejeitado; a
  unicidade precisa ser garantida pelo banco (seção 6) e isso exige que a coluna já
  contenha a forma normalizada.

### 5.1 Validação estrutural do documento

**Decisão**: implementar a validação como um value object `Document` no projeto Domain,
criado por `Document.Create(string raw, PersonType personType)`, que normaliza (remove
`.`, `-`, `/`, espaços; converte letras para maiúsculas) e delega a conferência a uma de
duas regras selecionadas pelo tipo de pessoa:

- **CPF** (pessoa física): 11 caracteres, **somente dígitos** — a presença de qualquer
  letra é inválida (FR-003b) —, dois dígitos verificadores conferidos pelo módulo 11
  padrão da Receita Federal.
- **CNPJ** (pessoa jurídica): 14 caracteres, as 12 primeiras alfanuméricas (`0-9`,
  `A-Z`), os 2 últimos **obrigatoriamente numéricos** (FR-003a; o caso de borda da spec
  sobre dígitos verificadores em letra cai aqui). Os dígitos verificadores são conferidos
  pelo mesmo módulo 11, com os pesos usuais (`5,4,3,2,9,8,7,6,5,4,3,2` para o primeiro e
  `6,5,4,3,2,9,8,7,6,5,4,3,2` para o segundo), substituindo cada caractere pelo seu
  **código ASCII menos 48** — `'0'..'9'` → `0..9`, `'A'..'Z'` → `17..42`. Para um CNPJ
  totalmente numérico essa conta é idêntica à tradicional, o que faz uma única
  implementação atender aos dois formatos (SC-006a).

Sequências de um mesmo caractere repetido (`00000000000`, `AAAAAAAAAAAA00`) são
recusadas: elas satisfazem o módulo 11 por construção e não são documentos válidos.
Nenhuma chamada a serviço externo é feita — a spec explicitamente não exige consulta à
Receita Federal (Premissa "Validação do documento").

**Racional**: validação puramente estrutural, determinística e testável sem dependências
externas — alinhado ao Princípio IV (toda regra de negócio tem teste unitário). Concentrar
a decisão "qual regra se aplica" dentro do value object evita que a escolha por tipo de
pessoa se espalhe por Application, Api e Web em condicionais duplicadas (Princípio III).

**Alternativas consideradas**:
- Value objects separados `Cpf` e `Cnpj` sem um `Document` comum → rejeitado; a entidade
  precisa de **uma** propriedade persistida em **uma** coluna, e um par de tipos
  alternativos obrigaria a entidade a conhecer os dois.
- Biblioteca de terceiros para validação de CPF/CNPJ → rejeitada; o algoritmo é simples o
  suficiente para implementar e testar diretamente no Domain, e o formato alfanumérico
  ainda tem suporte irregular nas bibliotecas disponíveis (Princípio V).
- Duas tabelas de pesos declaradas separadamente para CNPJ numérico e alfanumérico →
  rejeitado; é a mesma conta, e duplicá-la contraria o Princípio III.

## 6. Concorrência e unicidade do documento

**Decisão**: unicidade garantida por índice único no banco de dados sobre a coluna
`document` (forma normalizada, maiúsculas, sem pontuação) — um único espaço de unicidade
para pessoas físicas e jurídicas, **sem** incluir `person_type` na chave. Conflito de
unicidade detectado pelo banco (exceção de violação de constraint) é traduzido, na camada
Application, para um resultado de negócio "documento já cadastrado", sem vazar detalhes de
infraestrutura (Princípio VI), retornado pela Api como ProblemDetails 409.

**Racional**: SC-006 exige que, em 1.000 cadastros concorrentes do mesmo documento, exista
exatamente um cliente ao final — apenas verificação em memória/aplicação antes do
`INSERT` não garante isso sob concorrência real; a constraint do banco é a única garantia
atômica. Como a coluna guarda a forma normalizada, o índice único já resolve os casos de
borda de formatação diferente e de caixa diferente (`ab1234560001` vs `AB1234560001`) sem
índice funcional.

**Alternativas consideradas**:
- Índice único composto (`person_type`, `document`) → rejeitado; permitiria o mesmo
  documento em tipos diferentes, contrariando a Premissa "Unicidade" da spec.
- Índice único funcional sobre `upper(document)` → desnecessário; a normalização para
  maiúsculas acontece no value object antes de persistir (FR-004a), então a coluna nunca
  contém minúsculas.
- Lock otimista/pessimista na aplicação → desnecessário e mais complexo que uma constraint
  única, que o PostgreSQL já resolve nativamente.

## 7. Testes de integração

**Decisão**: usar Testcontainers (`Testcontainers.PostgreSql`) com a imagem
`postgres:18` para os testes de integração de Infrastructure e Api, aplicando as
migrations do EF Core no container antes de cada suíte. Testes de contrato/integração da
Api usam `WebApplicationFactory<Program>` apontando para o banco do Testcontainers.
Chamadas ao ViaCEP nos testes de integração da Api são isoladas via um
`HttpMessageHandler` de teste (fake), não via chamada real à API pública, para manter
os testes determinísticos e independentes de rede. Como o ViaCEP é a única fonte externa
(seção 3), há **um** fake a configurar por cenário, e as variações relevantes são respostas
da mesma chamada: CEP encontrado, `{"erro": true}`, resposta sem o campo `ibge`,
logradouro/bairro vazios, atraso maior que 5s e HTTP 5xx.

**Racional**: Princípio IV proíbe EF Core InMemory e exige banco real em container;
depender da disponibilidade real do ViaCEP em testes automatizados tornaria a suíte
instável (flaky) e dependente de rede — o contrato HTTP dessa integração é testado via
fake determinístico, enquanto o comportamento de negócio (timeout, indisponibilidade,
ausência do código IBGE) é testado simulando as respostas/latência esperadas.

**Alternativas consideradas**: mockar todo o acesso a dados → proibido pelo Princípio IV;
chamar a API pública real nos testes → rejeitado por instabilidade e lentidão da
suíte.

## 8. Estrutura de solução .NET

**Decisão**: solução `CadastroClienteSDD.sln` na raiz, com projetos em `src/` seguindo as
camadas da Constituição (Domain, Application, Infrastructure, Api, Web) e testes em
`tests/`, um projeto de teste por camada relevante. Detalhes em "Project Structure" no
`plan.md`.

**Racional**: segue diretamente o Princípio II da Constituição (arquitetura em camadas
com dependências apontando para dentro).

**Idioma dos identificadores** (Princípio I): os segmentos internos de namespace, nomes de
classes, propriedades e colunas do banco são em inglês (`Customers`, `Customer`, `Name`,
`name`, `PersonType`, `person_type`, `Document`, `document`). O prefixo `CadastroCliente`
é mantido como nome próprio do produto/solução, não como identificador traduzível. Os
únicos valores em português que permanecem são **dados**, não identificadores: as letras
`F`/`J` gravadas em `person_type`, fixadas pela spec (ver seção 5). O mapeamento entre o
vocabulário de negócio em pt-BR das specs e os identificadores em inglês está em
[data-model.md](./data-model.md).

### 8.1 Modelo de hospedagem e renderização da Web (Blazor)

**Decisão**: o projeto `CadastroCliente.Web` é um **Blazor Web App** (template
`blazor` do .NET 10) com **modo de renderização Interactive Server** (`InteractiveServer`)
como modo global da aplicação. Não há projeto `.Client`, não há payload WebAssembly e não
se usa o modo `InteractiveAuto`. O `Program.cs` registra
`AddRazorComponents().AddInteractiveServerComponents()` e
`MapRazorComponents<App>().AddInteractiveServerRenderMode()`; o consumo da Web API continua
sendo feito por `HttpClient` tipado registrado via `IHttpClientFactory` no servidor da Web
(Princípio II: a Web fala exclusivamente HTTP com a Api).

**Racional**:

1. **Fuso horário (FR-048a)**: a conversão para `America/Sao_Paulo` (seção 10) depende de
   dados de fuso horário IANA. Em Interactive Server, o código roda no servidor .NET, onde
   `TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo")` resolve contra a base de fusos
   do sistema operacional sem configuração adicional. Em WebAssembly seria preciso garantir
   ICU/tzdata no navegador (ou desabilitar o enxugamento de globalização), acrescentando uma
   preocupação de build para atender um requisito de uma única modal.
2. **Modal de auditoria (FR-048b)**: a abertura do `<dialog>` por `showModal()` exige um
   pequeno interop JS em qualquer modelo. Em Interactive Server esse interop trafega pelo
   circuito SignalR já existente, sem nada a configurar; a latência é irrelevante para a
   abertura de uma modal acionada por clique.
3. **Simplicidade (Princípio V)**: um único projeto executável para a Web, sem build de
   WebAssembly, sem duplicação de DTOs em projeto compartilhado e sem a necessidade de
   expor CORS na Api — o navegador nunca chama a Api diretamente.
4. A aplicação é um cadastro interno com uso por poucos usuários simultâneos; o consumo de
   memória por circuito e a dependência de conexão persistente, que são os custos do
   Interactive Server, não são restrições relevantes nesta feature (SC-010 está fora da
   verificação automatizada — ver spec).

**Alternativas consideradas**:
- **Interactive WebAssembly** → rejeitado: exigiria tratar globalização/tzdata no navegador
  para FR-048a, CORS na Api, e um projeto `.Client` adicional com DTOs compartilhados —
  custo desproporcional ao ganho para esta feature.
- **InteractiveAuto** → rejeitado: combina os dois modelos e, portanto, os dois conjuntos de
  restrições (inclusive a de globalização no navegador), sem benefício aqui.
- **Blazor Server clássico (`.AddServerSideBlazor()`, modelo pré-.NET 8)** → rejeitado; o
  Blazor Web App com `InteractiveServer` é a forma corrente do mesmo modelo no .NET 10.
- **Renderização estática (SSR) sem interatividade** → rejeitado: o formulário de cadastro
  depende de interatividade (inclusão/remoção de endereços e telefones na lista, troca de
  rótulos por tipo de pessoa, bloqueio do botão salvar durante o envio).

## 9. Auditoria do agregado (Princípio VII, v2.0.0)

**Decisão**: apenas `Customer` (raiz do agregado) possui `CreatedAt` (não nulo, imutável)
e `UpdatedAt` (`DateTime?`, nulo na criação). `Address`, `Phone` e
`PhoneMessagingApp` **não** possuem campos de auditoria. Ambos os valores são
armazenados em UTC (`timestamp with time zone` no PostgreSQL) e preenchidos pelo próprio
domínio a partir de uma abstração de tempo injetável — o `TimeProvider` do .NET
(`TimeProvider.System` em produção; `FakeTimeProvider` de
`Microsoft.Extensions.TimeProvider.Testing` nos testes). Valores de `createdAt`/`updatedAt`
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

**Decisão**: a Api devolve `createdAt` e `updatedAt` em UTC, no formato ISO 8601 com
sufixo `Z` (`updatedAt: null` enquanto não houver alteração). A conversão para o horário
de Brasília e a formatação `dd/MM/yyyy HH:mm:ss` acontecem **na camada Web**, no momento de
renderizar a modal, usando `TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo")` —
identificador IANA, resolvido no Windows pelo suporte a IDs IANA do .NET. Quando
`updatedAt` for nulo, a Web exibe `—`.

Como a Web roda em **Interactive Server** (seção 8.1), essa conversão é executada no
**servidor da Web**, sobre a base de fusos do sistema operacional: não há dependência de
ICU/tzdata no navegador nem necessidade de configurar globalização no build. O componente
pode, portanto, chamar `TimeZoneInfo` diretamente no `.razor`, sem interop e sem fallback
de offset fixo — que seria necessário caso o modelo fosse WebAssembly.

A modal é fechada por botão de fechar e pela tecla `Esc`; clique no backdrop não a fecha; o
foco retorna ao elemento que a abriu. Implementada com o elemento nativo `<dialog>` aberto
via `showModal()`, que já entrega fechamento por `Esc`, retorno de foco e bloqueio de
interação com o fundo sem JavaScript próprio; o fechamento por clique fora **não** é
comportamento nativo do `<dialog>`, portanto nada precisa ser desabilitado — basta não
adicionar esse handler.

`showModal()`/`close()` não têm equivalente em C#: são chamados por um interop JS mínimo
(`IJSRuntime.InvokeVoidAsync`) a partir de um módulo JS do próprio componente. Em
Interactive Server esse interop trafega pelo circuito SignalR já estabelecido — nenhuma
configuração adicional é necessária, e a chamada ocorre em `OnAfterRenderAsync` ou no
handler do clique, nunca durante a renderização estática inicial do componente.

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

## 11. Rótulos dependentes do tipo de pessoa na Web (FR-001a/b/c)

**Decisão**: a Web mantém o tipo de pessoa como um seletor com `NaturalPerson`
pré-selecionado (FR-001a) e troca apenas os **rótulos** dos três campos dependentes do
tipo — nome, documento e data — a partir de um mapa estático na camada de apresentação
("Nome completo"/"Razão social", "CPF"/"CNPJ", "Data de nascimento"/"Data de fundação").
Ao trocar o tipo, o valor digitado no documento é **preservado** no estado do formulário
(FR-001c); a Web não revalida nem limpa o campo — quem recusa o valor incompatível é a
Api, no `POST`, devolvendo `422` com a chave `document`, que a Web apenas reflete.

**Racional**: rótulo é apresentação pura e cabe à Web (Princípio II). A regra "qual
documento é exigido por qual tipo" é de negócio e vive no value object `Document`
(seção 5.1) — duplicá-la na Web para limpar/validar o campo na troca de tipo criaria a
divergência cliente/servidor que o Princípio II proíbe. Preservar o valor digitado é
exigência literal de FR-001c.

**Alternativas consideradas**:
- Limpar o campo de documento ao trocar o tipo → rejeitado; contraria FR-001c, que exige
  preservar o valor digitado.
- Validar na Web o documento conforme o tipo, antes de salvar → rejeitado; seria regra de
  negócio na Web (Princípio II). A sinalização visual do campo continua sendo apenas o
  espelho da resposta da Api.
- Dois formulários distintos (um por tipo de pessoa) → rejeitado; a spec é explícita em
  manter um único campo de nome, de documento e de data, apenas rotulados conforme o tipo
  (FR-001b).
