# Modelo de Dados: Cadastro de Clientes

**Feature**: `001-cadastro-clientes` | **Data**: 2026-12-20 | **Constituição**: v2.0.0

As entidades abaixo residem no projeto Domain. Persistência (EF Core, índices,
constraints) é implementada em Infrastructure, mapeando estas mesmas entidades.

## Vocabulário: negócio (pt-BR) → código (inglês)

O Princípio I da Constituição exige documentos em pt-BR e identificadores de código em
inglês. Este documento usa os nomes de negócio nos títulos e informa, em cada tabela, o
identificador correspondente no código.

| Conceito (spec) | Classe (Domain) | Tabela (PostgreSQL) |
|---|---|---|
| Cliente | `Customer` | `customers` |
| Endereço | `Address` | `addresses` |
| Telefone | `Phone` | `phones` |
| Aplicativo de mensagem (do telefone) | `PhoneMessagingApp` | `phone_messaging_apps` |
| Tipo de pessoa (física/jurídica) | `PersonType` (enum: `NaturalPerson`, `LegalPerson`) | coluna `person_type` em `customers` |
| Documento (CPF ou CNPJ) — value object | `Document` | coluna `document` em `customers` |
| E-mail (value object) | `Email` | coluna `email` em `customers` |

Os literais `F` e `J` gravados em `person_type` são **valores de dado** fixados pela spec,
não identificadores de código: o enum, a propriedade e a coluna permanecem em inglês, e a
conversão enum ↔ `'F'`/`'J'` é feita por um `ValueConverter` do EF Core
(ver [research.md](./research.md) seção 5). `NaturalPerson` ↔ `'F'` (pessoa física),
`LegalPerson` ↔ `'J'` (pessoa jurídica).

Não existem value objects nem colunas `Cpf`/`cpf` e `Cnpj`/`cnpj`: CPF e CNPJ ocupam a
**mesma** coluna `document`, e é `person_type` que determina qual regra de validação se
aplica.

## Agregado e auditoria

`Customer` é a **raiz do agregado**; `Address`, `Phone` e `PhoneMessagingApp` são entidades
filhas, sem ciclo de vida independente. Conforme o Princípio VII (v2.0.0) e FR-010a:

- Somente `Customer` possui `CreatedAt` e `UpdatedAt`.
- `Address`, `Phone` e `PhoneMessagingApp` **NÃO** possuem campos de auditoria — nem no
  domínio, nem no banco.
- Inclusão, alteração ou remoção de uma entidade filha é uma alteração **do cliente** e
  atualiza o `UpdatedAt` da raiz.
- Ambos os campos são preenchidos pelo sistema via `TimeProvider` injetado, sempre em UTC,
  e nunca a partir de entrada do cliente (ver [research.md](./research.md) seção 9).

## Cliente (`Customer`)

Representa uma pessoa física ou jurídica cadastrada. Nos fluxos desta feature não é
alterado nem removido após a criação (Premissas da spec), e o tipo de pessoa, uma vez
definido no cadastro, não muda.

| Campo | Tipo | Obrigatório | Regras |
|---|---|---|---|
| `Id` | Guid | sim (gerado pelo sistema) | único, imutável (FR-009) |
| `PersonType` | enum `PersonType` (`NaturalPerson`, `LegalPerson`) | sim | persistido como `char(1)` `'F'`/`'J'`; `NaturalPerson` é o padrão da tela, então nunca chega vazio (FR-001a); determina a regra de validação de `Document` (FR-003) |
| `Name` | string(200) | sim | nome completo (pessoa física) ou razão social (pessoa jurídica) — campo único, apenas rotulado conforme o tipo (FR-001b); não pode ser vazio/apenas espaços (FR-007); digitação limitada a 200 caracteres pela UI (FR-008) |
| `Document` | string(14), normalizado | sim | CPF (11 caracteres, só dígitos) ou CNPJ (14 caracteres, alfanumérico) conforme `PersonType`; estruturalmente válido, com dígitos verificadores conferidos (FR-003, FR-003a, FR-003b); único na base, nos dois tipos (FR-004) |
| `Email` | string(254) | sim | formato de e-mail válido (FR-005) |
| `BirthOrFoundationDate` | date | não | data de nascimento (física) ou de fundação (jurídica) — campo único, apenas rotulado conforme o tipo (FR-001b); quando informada, não pode ser posterior à data atual (FR-006) |
| `CreatedAt` | datetime (UTC) | sim (gerado pelo sistema) | data/hora do cadastro; nunca mais alterada (FR-010, Princípio VII) |
| `UpdatedAt` | datetime (UTC), anulável | não | nulo na criação; atualizado a cada alteração do agregado, inclusive alterações em endereços/telefones (FR-010, FR-010a, Princípio VII) |

Relacionamentos: 1 Cliente → 0..N `Address`; 1 Cliente → 0..N `Phone`.

Invariantes de domínio:
- Se `Addresses.Count > 0`, exatamente um `Address` tem `IsPrimary = true` (FR-029/030/031).
- Se `Phones.Count > 0`, exatamente um `Phone` tem `IsPrimary = true` (FR-020/021/022).
- `Document` é armazenado em forma normalizada — sem pontuação e com letras em maiúsculas
  —, para permitir unicidade e busca independentes de formatação e de caixa (FR-004a,
  casos de borda de formatações e caixas diferentes).
- `Document` é consistente com `PersonType`: 11 caracteres, só dígitos, para
  `NaturalPerson`; 14 caracteres, 12 primeiros alfanuméricos e 2 últimos numéricos, para
  `LegalPerson`.
- `UpdatedAt` é nulo ou posterior/igual a `CreatedAt` — nunca anterior.

### Value object `Document`

Criado por `Document.Create(string raw, PersonType personType)`, que normaliza a entrada e
aplica a regra correspondente ao tipo de pessoa. Os pesos, o tratamento alfanumérico (valor
do caractere = código ASCII − 48) e a recusa de caracteres repetidos estão detalhados em
[research.md](./research.md) seção 5.1. O value object é a única fonte da regra: nem a Api
nem a Web decidem qual documento corresponde a qual tipo.

### Enum `PersonType`

| Membro | Valor persistido | Conceito da spec |
|---|---|---|
| `NaturalPerson` | `'F'` | pessoa física |
| `LegalPerson` | `'J'` | pessoa jurídica |

## Endereço (`Address`)

Associado a um `Customer`. Confirmado contra o serviço oficial de consulta de CEP (ViaCEP),
**única fonte** de logradouro, bairro, município, UF e código IBGE do município (FR-032a),
antes de ser aceito — nunca persistido sem essa confirmação (FR-032, FR-038, Premissas).

| Campo | Tipo | Obrigatório | Regras |
|---|---|---|---|
| `Id` | Guid | sim (gerado pelo sistema) | único |
| `CustomerId` | Guid | sim | FK para `Customer` |
| `ZipCode` | string (8 dígitos, normalizado) | sim | formato validado localmente antes de consultar o ViaCEP (FR-039); deve existir na fonte oficial (FR-034) |
| `Street` | string(100) | sim | preenchido a partir do retorno do ViaCEP para conferência (FR-037); quando a fonte oficial o devolver **vazio** (CEP geral de localidade), é apresentado em branco e **editável** para preenchimento manual, permanecendo obrigatório (FR-037b) |
| `Number` | string(10) | condicional | obrigatório exceto quando `HasNoNumber = true` (FR-033) |
| `HasNoNumber` | bool | sim (padrão `false`) | indica que o imóvel não possui número |
| `Complement` | string(100) | não | único campo opcional do endereço (FR-032) |
| `District` | string(100) | sim | preenchido a partir do ViaCEP para conferência (FR-037); mesma regra de `Street` quando devolvido vazio: em branco, editável e ainda obrigatório (FR-037b) |
| `City` | string(100) | sim | preenchido exclusivamente a partir do CEP confirmado (campo `localidade` do ViaCEP) e exibido somente para leitura — não editável pelo usuário (FR-037a); deve coincidir com o retorno do serviço de CEP para o CEP na revalidação do salvamento (FR-036) |
| `State` | string(2) | sim | mesma origem (campo `uf`) e mesmas regras de validação/divergência acima |
| `CityIbgeCode` | string(7) | sim | **dado interno**: obtido do campo `ibge` da **mesma resposta** do serviço oficial de consulta de CEP que confirma o CEP e devolve município e UF (FR-032a) — não há consulta à API do IBGE; nunca informado pelo usuário, nunca devolvido pela Api e nunca exibido na interface (FR-032); se a resposta vier sem esse código, o endereço é recusado como indisponibilidade da fonte oficial (FR-038); na revalidação do salvamento, divergência entre o código recebido e o devolvido para o CEP é dado inválido (FR-036) |
| `IsPrimary` | bool | sim (padrão `false`) | exatamente um `true` por cliente, quando há endereços (FR-029) |

Os limites de `Street`, `Complement` e `District` (100) e de `Number` (10) são aplicados em
três pontos independentes: limitação de digitação na UI (FR-008a), validação na borda da
Api com chave de erro `422` indexada (`addresses[i].street`, `addresses[i].complement`,
`addresses[i].district`, `addresses[i].number` — ver
[contracts/clientes-api.md](./contracts/clientes-api.md)) e o comprimento da coluna. A
validação na borda é a que vale para requisições que não venham da tela (Princípio VI).

**Origem de `Street` e `District` × `City`, `State` e `CityIbgeCode`**: os cinco vêm da
**mesma resposta** do serviço oficial de consulta de CEP (FR-032a), mas com regras de edição
diferentes. `City` e `State` são sempre somente leitura e nunca editáveis (FR-037a), e
`CityIbgeCode` nunca chega à tela (FR-032). `Street` e `District` são somente para conferência quando a fonte
oficial os devolve preenchidos e **editáveis** quando os devolve vazios (FR-037b) — por isso
não são tratados como estritamente derivados do CEP, e por isso as chaves `422`
`addresses[i].street` / `addresses[i].district` cobrem também o valor ausente/vazio. Ver
[research.md](./research.md) seção 2.1.

Sem campos de auditoria próprios (Princípio VII, FR-010a).

## Telefone (`Phone`)

Associado a um `Customer`.

| Campo | Tipo | Obrigatório | Regras |
|---|---|---|---|
| `Id` | Guid | sim (gerado pelo sistema) | único |
| `CustomerId` | Guid | sim | FK para `Customer` |
| `Number` | string(11), normalizado (apenas dígitos, com DDD) | sim | 10 dígitos (fixo) ou 11 dígitos (móvel) após remover a formatação, sendo os 2 primeiros o DDD, entre 11 e 99 (FR-023, FR-023a); a coluna é dimensionada pelo maior dos dois comprimentos aceitos — 11 — já que só a forma normalizada é persistida; não pode se repetir para o mesmo cliente (FR-024) |
| `IsPrimary` | bool | sim (padrão `false`) | exatamente um `true` por cliente, quando há telefones (FR-020) |

Relacionamento: 1 Telefone → 0..N `PhoneMessagingApp`.

Sem campos de auditoria próprios (Princípio VII, FR-010a).

## Aplicativo de mensagem do telefone (`PhoneMessagingApp`)

Indica em quais aplicativos de mensagem um `Phone` é usado (FR-025).

| Campo | Tipo | Obrigatório | Regras |
|---|---|---|---|
| `Id` | Guid | sim (gerado pelo sistema) | único |
| `PhoneId` | Guid | sim | FK para `Phone` |
| `App` | enum `MessagingApp` (`WhatsApp`, `Telegram`, `Other`) | sim | um registro por aplicativo indicado; um telefone pode ter nenhum, um ou vários registros |
| `OtherAppName` | string(100) | condicional | obrigatório quando `App = Other` (FR-026); não se aplica aos demais valores |

Sem campos de auditoria próprios (Princípio VII, FR-010a).

## Índices e constraints (Infrastructure)

- `customers.document`: `varchar(14) NOT NULL` com índice **único** — dimensionado pelo
  maior dos dois documentos (CNPJ, 14 caracteres) e alfanumérico por causa do CNPJ
  alfanumérico (FR-003a). O índice único é a única garantia atômica de unicidade sob
  concorrência, válida para os dois tipos de pessoa no mesmo espaço de unicidade (SC-006,
  ver [research.md](./research.md) seções 5 e 6).
- `customers.person_type`: `char(1) NOT NULL` com `CHECK (person_type IN ('F','J'))` —
  impede que um terceiro valor surja por falha de mapeamento.
- `customers`: índice GIN de trigrama sobre `lower(unaccent(name))` e índice GIN de
  trigrama sobre `document`, para a busca por **correspondência parcial** em nome e em
  documento (FR-042, FR-042a, FR-043) — ver [research.md](./research.md) seções 1.1 e 1.2.
  A migration habilita as extensões `unaccent` e `pg_trgm`.
- `addresses.customer_id`, `phones.customer_id`, `phone_messaging_apps.phone_id`: índices
  de chave estrangeira padrão.
- `phones.number`: `varchar(11) NOT NULL` — comprimento canônico da coluna, dimensionado
  pelo maior formato aceito (11 dígitos, móvel) sobre a forma normalizada, já que a
  formatação digitada nunca é persistida (FR-023, FR-023a).
- `phones`: índice único composto em (`customer_id`, `number`) para impedir duplicidade de
  número no mesmo cliente (FR-024).
- `customers.created_at` e `customers.updated_at`: `timestamp with time zone`, sempre
  gravados em UTC; `updated_at` anulável (Princípio VII).
- `addresses.city_ibge_code`: `varchar(7) NOT NULL` — a própria constraint impede gravar
  endereço sem código IBGE (FR-032), inclusive quando a resposta do serviço de CEP vier sem
  o campo `ibge` (caso em que o endereço é recusado antes de chegar ao banco — FR-038, ver
  [research.md](./research.md) seção 3.1).
- Exatamente um `IsPrimary = true` por cliente em `Address` e em `Phone` é uma regra de
  negócio validada no agregado, na camada Domain/Application, ao persistir o cliente
  completo, não uma constraint de banco — o agregado `Customer` é sempre salvo por inteiro
  (Premissas: endereços/telefones só mudam durante o preenchimento, antes de salvar).

## Diagrama de relacionamento

```text
Customer (1) ──< (0..N) Address
Customer (1) ──< (0..N) Phone
Phone    (1) ──< (0..N) PhoneMessagingApp

Auditoria (CreatedAt / UpdatedAt): somente em Customer, raiz do agregado.
```
