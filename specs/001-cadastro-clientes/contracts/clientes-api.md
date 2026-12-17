# Contrato: Web API de Clientes

**Feature**: `001-cadastro-clientes` | **Data**: 2026-12-17

Base path: `/api`. Todas as respostas de erro seguem RFC 7807 (`ProblemDetails`),
conforme Princípio VI da Constituição. O projeto Web (Blazor) consome exclusivamente
estes endpoints.

## `POST /api/clientes`

Cadastra um novo cliente com seus endereços e telefones (operação tudo-ou-nada).

**Request body**:
```json
{
  "nomeCompleto": "string (obrigatório, máx 200)",
  "cpf": "string (obrigatório, com ou sem máscara)",
  "email": "string (obrigatório, máx 254)",
  "dataNascimento": "date | null",
  "enderecos": [
    {
      "cep": "string (obrigatório, 8 dígitos)",
      "logradouro": "string (máx 100)",
      "numero": "string | null (máx 10)",
      "semNumero": "bool",
      "complemento": "string | null (máx 100)",
      "bairro": "string (máx 100)",
      "municipio": "string",
      "uf": "string (2 letras)",
      "principal": "bool"
    }
  ],
  "telefones": [
    {
      "numero": "string (obrigatório)",
      "principal": "bool",
      "aplicativos": [
        { "tipo": "WhatsApp | Telegram | Outro", "nomeOutro": "string | null" }
      ]
    }
  ]
}
```

**201 Created**: retorna o cliente criado (mesmo formato de `GET /api/clientes/{id}`),
com `Location: /api/clientes/{id}`.

**422 Unprocessable Entity** (`ProblemDetails`, `errors` por campo, formato
`extensions` compatível com validação ASP.NET Core): um ou mais campos inválidos.
Campos possíveis em `errors`: `nomeCompleto`, `cpf`, `email`, `dataNascimento`,
`enderecos[i].cep`, `enderecos[i].numero`, `enderecos[i].municipio`, `enderecos[i].uf`,
`enderecos` (sem principal definido), `telefones[i].numero`,
`telefones[i].aplicativos[j].nomeOutro`, `telefones` (sem principal definido, ou
duplicidade de número).
Cobre: FR-002, FR-003, FR-005, FR-006, FR-007, FR-013 a FR-015, FR-020, FR-023, FR-024,
FR-026, FR-029, FR-033.

**409 Conflict** (`ProblemDetails`): CPF já cadastrado para outro cliente. Cobre:
FR-004, cenário de concorrência (SC-006).

**503 Service Unavailable** (`ProblemDetails`): não foi possível confirmar algum
endereço informado porque o ViaCEP e/ou a API do IBGE não responderam dentro de 5s.
Nenhum cliente é registrado. Cobre: FR-038.

**422 Unprocessable Entity** (adicional): CEP não encontrado na fonte oficial (FR-034);
combinação de município/UF inexistente no IBGE (FR-035); município/UF divergente do
retorno do ViaCEP para o CEP informado (FR-036).

## `GET /api/clientes`

Lista/busca clientes de forma paginada.

**Query params**:
- `busca` (opcional): texto livre; se corresponder a um CPF (com ou sem pontuação),
  busca por CPF exato (FR-043); caso contrário, busca por trecho do nome completo,
  ignorando caixa e acentuação (FR-042).
- `pagina` (opcional, padrão `1`).
- `tamanhoPagina` (opcional, padrão `20` — FR-041).

**200 OK**:
```json
{
  "total": 0,
  "pagina": 1,
  "tamanhoPagina": 20,
  "itens": [
    { "id": "guid", "nomeCompleto": "string", "cpf": "string" }
  ]
}
```
Lista vazia (`itens: []`) quando nenhum cliente corresponder, com `total: 0` — sem erro
(FR-047, cenários 5 e 6 da História 2). Resultados ordenados alfabeticamente por
`nomeCompleto` (FR-041).

## `GET /api/clientes/{id}`

Retorna os dados completos de um cliente, incluindo todos os endereços e telefones, com
indicação de qual é o principal em cada lista (FR-045, FR-046).

**200 OK**:
```json
{
  "id": "guid",
  "nomeCompleto": "string",
  "cpf": "string",
  "email": "string",
  "dataNascimento": "date | null",
  "criadoEm": "datetime",
  "enderecos": [
    {
      "id": "guid", "cep": "string", "logradouro": "string", "numero": "string | null",
      "semNumero": "bool", "complemento": "string | null", "bairro": "string",
      "municipio": "string", "uf": "string", "principal": "bool"
    }
  ],
  "telefones": [
    {
      "id": "guid", "numero": "string", "principal": "bool",
      "aplicativos": [ { "tipo": "WhatsApp | Telegram | Outro", "nomeOutro": "string | null" } ]
    }
  ]
}
```

**404 Not Found** (`ProblemDetails`): cliente inexistente para o `id` informado.

## `GET /api/enderecos/consulta-cep/{cep}`

Usado pela tela de cadastro para apresentar, a partir do CEP digitado, o logradouro,
bairro, município e UF para conferência do usuário, antes de salvar (FR-037). Não
persiste nada — é apenas uma consulta de apoio ao preenchimento.

**200 OK**:
```json
{ "cep": "string", "logradouro": "string", "bairro": "string", "municipio": "string", "uf": "string" }
```

**422 Unprocessable Entity** (`ProblemDetails`): formato de CEP inválido — não chega a
consultar a fonte externa (FR-039).

**404 Not Found** (`ProblemDetails`): CEP com formato válido, mas não encontrado na
fonte oficial (FR-034).

**503 Service Unavailable** (`ProblemDetails`): ViaCEP não respondeu dentro de 5s
(FR-038).
