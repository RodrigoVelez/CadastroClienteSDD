# Modelo de Dados: Cadastro de Clientes

**Feature**: `001-cadastro-clientes` | **Data**: 2026-12-17 | **Constituição**: v2.0.0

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
| CPF (value object) | `Cpf` | coluna `cpf` em `customers` |
| E-mail (value object) | `Email` | coluna `email` em `customers` |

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

Representa uma pessoa física cadastrada. Nos fluxos desta feature não é alterado nem
removido após a criação (Premissas da spec).

| Campo | Tipo | Obrigatório | Regras |
|---|---|---|---|
| `Id` | Guid | sim (gerado pelo sistema) | único, imutável (FR-009) |
| `FullName` | string(200) | sim | não pode ser vazio/apenas espaços (FR-007); digitação limitada a 200 caracteres pela UI (FR-008) |
| `Cpf` | string (11 dígitos, normalizado) | sim | estruturalmente válido — dígitos verificadores (FR-003); único na base, comparado pelos dígitos (FR-004) |
| `Email` | string(254) | sim | formato de e-mail válido (FR-005) |
| `BirthDate` | date | não | quando informada, não pode ser posterior à data atual (FR-006) |
| `CreatedAt` | datetime (UTC) | sim (gerado pelo sistema) | data/hora do cadastro; nunca mais alterada (FR-010, Princípio VII) |
| `UpdatedAt` | datetime (UTC), anulável | não | nulo na criação; atualizado a cada alteração do agregado, inclusive alterações em endereços/telefones (FR-010, FR-010a, Princípio VII) |

Relacionamentos: 1 Cliente → 0..N `Address`; 1 Cliente → 0..N `Phone`.

Invariantes de domínio:
- Se `Addresses.Count > 0`, exatamente um `Address` tem `IsPrimary = true` (FR-029/030/031).
- Se `Phones.Count > 0`, exatamente um `Phone` tem `IsPrimary = true` (FR-020/021/022).
- `Cpf` é armazenado apenas com dígitos (sem máscara), para permitir unicidade
  independente de formatação (FR-004, caso de borda de formatações diferentes).
- `UpdatedAt` é nulo ou posterior/igual a `CreatedAt` — nunca anterior.

## Endereço (`Address`)

Associado a um `Customer`. Confirmado contra ViaCEP (CEP) e IBGE (município/UF e código
IBGE) antes de ser aceito — nunca persistido sem essa confirmação (FR-032, FR-038,
Premissas).

| Campo | Tipo | Obrigatório | Regras |
|---|---|---|---|
| `Id` | Guid | sim (gerado pelo sistema) | único |
| `CustomerId` | Guid | sim | FK para `Customer` |
| `ZipCode` | string (8 dígitos, normalizado) | sim | formato validado localmente antes de consultar o ViaCEP (FR-039); deve existir na fonte oficial (FR-034) |
| `Street` | string(100) | sim | preenchido a partir do retorno do ViaCEP para conferência (FR-037) |
| `Number` | string(10) | condicional | obrigatório exceto quando `HasNoNumber = true` (FR-033) |
| `HasNoNumber` | bool | sim (padrão `false`) | indica que o imóvel não possui número |
| `Complement` | string(100) | não | único campo opcional do endereço (FR-032) |
| `District` | string(100) | sim | preenchido a partir do ViaCEP para conferência |
| `City` | string(100) | sim | deve existir na fonte do IBGE para a UF informada (FR-035); deve coincidir com o retorno do ViaCEP para o CEP (FR-036) |
| `State` | string(2) | sim | mesma regra de validação/divergência acima |
| `CityIbgeCode` | string(7) | sim | **dado interno**: obtido sempre da API de localidades do IBGE a partir do município/UF confirmados (FR-032a); o campo `ibge` do ViaCEP é ignorado; nunca informado pelo usuário, nunca devolvido pela Api e nunca exibido na interface (FR-032); se não puder ser obtido, o cadastro é recusado como indisponibilidade da fonte oficial (FR-038) |
| `IsPrimary` | bool | sim (padrão `false`) | exatamente um `true` por cliente, quando há endereços (FR-029) |

Sem campos de auditoria próprios (Princípio VII, FR-010a).

## Telefone (`Phone`)

Associado a um `Customer`.

| Campo | Tipo | Obrigatório | Regras |
|---|---|---|---|
| `Id` | Guid | sim (gerado pelo sistema) | único |
| `CustomerId` | Guid | sim | FK para `Customer` |
| `Number` | string (normalizado, apenas dígitos, com DDD) | sim | formato válido de telefone brasileiro (fixo ou móvel, com DDD) (FR-023); não pode se repetir para o mesmo cliente (FR-024) |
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

- `customers.cpf`: índice único — única garantia atômica de unicidade sob concorrência
  (SC-006, ver [research.md](./research.md) seção 6).
- `customers`: índice funcional sobre `lower(unaccent(full_name))` para busca por trecho
  ignorando acentuação/caixa (FR-042) — ver [research.md](./research.md) seção 1.1.
- `addresses.customer_id`, `phones.customer_id`, `phone_messaging_apps.phone_id`: índices
  de chave estrangeira padrão.
- `phones`: índice único composto em (`customer_id`, `number`) para impedir duplicidade de
  número no mesmo cliente (FR-024).
- `customers.created_at` e `customers.updated_at`: `timestamp with time zone`, sempre
  gravados em UTC; `updated_at` anulável (Princípio VII).
- `addresses.city_ibge_code`: `NOT NULL` — a própria constraint impede gravar endereço sem
  código IBGE (FR-032).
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
