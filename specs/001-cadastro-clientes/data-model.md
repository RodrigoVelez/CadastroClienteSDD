# Modelo de Dados: Cadastro de Clientes

**Feature**: `001-cadastro-clientes` | **Data**: 2026-12-17

As entidades abaixo residem no projeto Domain. Persistência (EF Core, índices,
constraints) é implementada em Infrastructure, mapeando estas mesmas entidades.

## Cliente

Representa uma pessoa física cadastrada. Imutável após criação (sem edição/exclusão
nesta feature — Premissas da spec).

| Campo | Tipo | Obrigatório | Regras |
|---|---|---|---|
| `Id` | Guid | sim (gerado pelo sistema) | único, imutável (FR-009) |
| `NomeCompleto` | string(200) | sim | não pode ser vazio/apenas espaços (FR-007); truncado em 200 caracteres pela UI (FR-008) |
| `Cpf` | string (11 dígitos, normalizado) | sim | estruturalmente válido — dígitos verificadores (FR-003); único na base, comparado pelos dígitos (FR-004) |
| `Email` | string(254) | sim | formato de e-mail válido (FR-005) |
| `DataNascimento` | date | não | quando informada, não pode ser posterior à data atual (FR-006) |
| `CriadoEm` | datetime (UTC) | sim (gerado pelo sistema) | data/hora do cadastro (FR-010) |

Relacionamentos: 1 Cliente → 0..N `Endereco`; 1 Cliente → 0..N `Telefone`.

Invariantes de domínio:
- Se `Enderecos.Count > 0`, exatamente um `Endereco` tem `Principal = true` (FR-029/030/031).
- Se `Telefones.Count > 0`, exatamente um `Telefone` tem `Principal = true` (FR-020/021/022).
- `Cpf` é armazenado apenas com dígitos (sem máscara), para permitir unicidade
  independente de formatação (FR-004, caso de borda de formatações diferentes).

## Endereco

Associado a um `Cliente`. Confirmado contra ViaCEP (CEP) e IBGE (município/UF) antes de
ser aceito — nunca persistido sem essa confirmação (FR-038, Premissas).

| Campo | Tipo | Obrigatório | Regras |
|---|---|---|---|
| `Id` | Guid | sim (gerado pelo sistema) | único |
| `ClienteId` | Guid | sim | FK para `Cliente` |
| `Cep` | string (8 dígitos, normalizado) | sim | formato validado localmente antes de consultar o ViaCEP (FR-039); deve existir na fonte oficial (FR-034) |
| `Logradouro` | string(100) | sim | preenchido a partir do retorno do ViaCEP para conferência (FR-037) |
| `Numero` | string(10) | condicional | obrigatório exceto quando `SemNumero = true` (FR-033) |
| `SemNumero` | bool | sim (padrão `false`) | indica que o imóvel não possui número |
| `Complemento` | string(100) | não | único campo opcional do endereço (FR-032) |
| `Bairro` | string(100) | sim | preenchido a partir do ViaCEP para conferência |
| `Municipio` | string | sim | deve existir na fonte do IBGE para a UF informada (FR-035); deve coincidir com o retorno do ViaCEP para o CEP (FR-036) |
| `Uf` | string(2) | sim | mesma regra de validação/divergência acima |
| `Principal` | bool | sim (padrão `false`) | exatamente um `true` por cliente, quando há endereços (FR-029) |

## Telefone

Associado a um `Cliente`.

| Campo | Tipo | Obrigatório | Regras |
|---|---|---|---|
| `Id` | Guid | sim (gerado pelo sistema) | único |
| `ClienteId` | Guid | sim | FK para `Cliente` |
| `Numero` | string (normalizado, apenas dígitos, com DDD) | sim | formato válido de telefone brasileiro (fixo ou móvel, com DDD) (FR-023); não pode se repetir para o mesmo cliente (FR-024) |
| `Principal` | bool | sim (padrão `false`) | exatamente um `true` por cliente, quando há telefones (FR-020) |

Relacionamento: 1 Telefone → 0..N `TelefoneAplicativoMensagem`.

## TelefoneAplicativoMensagem

Indica em quais aplicativos de mensagem um `Telefone` é usado (FR-025).

| Campo | Tipo | Obrigatório | Regras |
|---|---|---|---|
| `Id` | Guid | sim (gerado pelo sistema) | único |
| `TelefoneId` | Guid | sim | FK para `Telefone` |
| `Tipo` | enum (`WhatsApp`, `Telegram`, `Outro`) | sim | um registro por aplicativo indicado; um telefone pode ter nenhum, um ou vários registros |
| `NomeOutro` | string(100) | condicional | obrigatório quando `Tipo = Outro` (FR-026); não se aplica aos demais tipos |

## Índices e constraints (Infrastructure)

- `Cliente.Cpf`: índice único.
- `Cliente.NomeCompleto`: índice funcional sobre
  `lower(unaccent(nome_completo))` para busca por trecho ignorando acentuação/caixa
  (FR-042) — ver [research.md](./research.md) seção 1.1.
- `Endereco.ClienteId`, `Telefone.ClienteId`, `TelefoneAplicativoMensagem.TelefoneId`:
  índices de chave estrangeira padrão.
- `Telefone`: índice único composto em (`ClienteId`, `Numero`) para impedir duplicidade
  de número no mesmo cliente (FR-024).
- Exatamente um `Principal = true` por cliente em `Endereco` e em `Telefone` é uma regra
  de negócio validada na camada Application ao persistir o cliente completo (agregado),
  não uma constraint de banco — o agregado `Cliente` é sempre salvo por inteiro (Premissas:
  endereços/telefones só mudam durante o preenchimento, antes de salvar).

## Diagrama de relacionamento

```text
Cliente (1) ──< (0..N) Endereco
Cliente (1) ──< (0..N) Telefone
Telefone (1) ──< (0..N) TelefoneAplicativoMensagem
```
