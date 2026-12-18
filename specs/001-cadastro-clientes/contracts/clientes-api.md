# Contrato: Web API de Clientes

**Feature**: `001-cadastro-clientes` | **Data**: 2026-12-17 | **Constituição**: v2.0.0

Base path: `/api`. Todas as respostas de erro seguem RFC 7807 (`ProblemDetails`),
conforme Princípio VI da Constituição. O projeto Web (Blazor) consome exclusivamente
estes endpoints.

**Idioma do contrato**: rotas e nomes de campos JSON são em inglês (camelCase), espelhando
diretamente as propriedades dos DTOs em C#, conforme o Princípio I. O vocabulário de
negócio em pt-BR das specs está mapeado para esses identificadores em
[data-model.md](./../data-model.md).

**Datas**: `createdAt` e `updatedAt` trafegam em UTC, ISO 8601 com sufixo `Z`. A conversão
para o horário de Brasília e a formatação `dd/MM/yyyy HH:mm:ss` da modal de auditoria são
responsabilidade da Web (FR-048a — ver [research.md](./../research.md) seção 10).

**Campos de auditoria em requisições**: os DTOs de entrada não declaram `createdAt` nem
`updatedAt`; valores enviados pelo cliente para esses nomes são ignorados pela
desserialização (Princípio VII).

**Código IBGE do município**: não aparece em nenhum corpo de requisição nem de resposta
deste contrato. É resolvido no servidor junto à fonte oficial do IBGE, gravado no endereço
e nunca exposto (FR-032, FR-032a — ver [research.md](./../research.md) seção 3.1).

## `POST /api/customers`

Cadastra um novo cliente com seus endereços e telefones (operação tudo-ou-nada).

**Request body**:
```json
{
  "fullName": "string (obrigatório, máx 200)",
  "cpf": "string (obrigatório, com ou sem máscara)",
  "email": "string (obrigatório, máx 254)",
  "birthDate": "date | null",
  "addresses": [
    {
      "zipCode": "string (obrigatório, 8 dígitos)",
      "street": "string (máx 100)",
      "number": "string | null (máx 10)",
      "hasNoNumber": "bool",
      "complement": "string | null (máx 100)",
      "district": "string (máx 100)",
      "city": "string (máx 100)",
      "state": "string (2 letras)",
      "isPrimary": "bool"
    }
  ],
  "phones": [
    {
      "number": "string (obrigatório)",
      "isPrimary": "bool",
      "messagingApps": [
        { "app": "WhatsApp | Telegram | Other", "otherAppName": "string | null" }
      ]
    }
  ]
}
```

**201 Created**: retorna o cliente criado (mesmo formato de `GET /api/customers/{id}`),
com `Location: /api/customers/{id}`.

**422 Unprocessable Entity** (`ProblemDetails`, `errors` por campo, formato
`extensions` compatível com validação ASP.NET Core): um ou mais campos inválidos.
Campos possíveis em `errors`: `fullName`, `cpf`, `email`, `birthDate`,
`addresses[i].zipCode`, `addresses[i].number`, `addresses[i].city`, `addresses[i].state`,
`addresses` (sem principal definido), `phones[i].number`,
`phones[i].messagingApps[j].otherAppName`, `phones` (sem principal definido, ou
duplicidade de número).
Cobre: FR-002, FR-003, FR-005, FR-006, FR-007, FR-013 a FR-015, FR-020, FR-023, FR-024,
FR-026, FR-029, FR-033.

**422 Unprocessable Entity** (adicional, mesmo formato): CEP não encontrado na fonte
oficial (FR-034); combinação de município/UF inexistente no IBGE (FR-035); município/UF
divergente do retorno do ViaCEP para o CEP informado (FR-036).

**409 Conflict** (`ProblemDetails`): CPF já cadastrado para outro cliente. Cobre:
FR-004, cenário de concorrência (SC-006).

**503 Service Unavailable** (`ProblemDetails`): não foi possível confirmar algum endereço
informado. Duas causas, com a mesma resposta (FR-038):
1. ViaCEP e/ou a API do IBGE não responderam dentro de 5s, ou falharam (rede, HTTP 5xx).
2. O CEP existe na fonte oficial, mas o código IBGE do município não pôde ser obtido
   (esclarecimento da spec, sessão 2026-12-17).

Nenhum cliente é registrado em nenhum dos dois casos. A distinção entre "município/UF não
existe no IBGE" (422, FR-035) e "não foi possível consultar o IBGE" (503) está detalhada
em [research.md](./../research.md) seção 4.

## `GET /api/customers`

Lista/busca clientes de forma paginada.

**Query params**:
- `search` (opcional): texto livre; se corresponder a um CPF (com ou sem pontuação),
  busca por CPF exato (FR-043); caso contrário, busca por trecho do nome completo,
  ignorando caixa e acentuação (FR-042).
- `page` (opcional, padrão `1`).
- `pageSize` (opcional, padrão `20` — FR-041).

**200 OK**:
```json
{
  "total": 0,
  "page": 1,
  "pageSize": 20,
  "items": [
    { "id": "guid", "fullName": "string", "cpf": "string" }
  ]
}
```
Lista vazia (`items: []`) quando nenhum cliente corresponder, com `total: 0` — sem erro
(FR-047, cenários 5 e 6 da História 2). Resultados ordenados alfabeticamente por
`fullName` (FR-041). Página além da última devolve `items: []` com o `total` real (caso de
borda da spec).

## `GET /api/customers/{id}`

Retorna os dados completos de um cliente, incluindo todos os endereços e telefones, com
indicação de qual é o principal em cada lista (FR-045, FR-046), e os dados de auditoria do
agregado consumidos pela modal (FR-048).

**200 OK**:
```json
{
  "id": "guid",
  "fullName": "string",
  "cpf": "string",
  "email": "string",
  "birthDate": "date | null",
  "createdAt": "2026-12-17T14:32:05Z",
  "updatedAt": null,
  "addresses": [
    {
      "id": "guid", "zipCode": "string", "street": "string", "number": "string | null",
      "hasNoNumber": "bool", "complement": "string | null", "district": "string",
      "city": "string", "state": "string", "isPrimary": "bool"
    }
  ],
  "phones": [
    {
      "id": "guid", "number": "string", "isPrimary": "bool",
      "messagingApps": [ { "app": "WhatsApp | Telegram | Other", "otherAppName": "string | null" } ]
    }
  ]
}
```

`updatedAt` é `null` enquanto o cliente não sofrer nenhuma alteração — a Web exibe `—` em
seu lugar na modal de auditoria (FR-048). Nos fluxos desta feature o valor é sempre `null`
(Premissas da spec). Os objetos de `addresses` e `phones` não possuem campos de auditoria
(Princípio VII) nem o código IBGE do município (FR-032).

**404 Not Found** (`ProblemDetails`): cliente inexistente para o `id` informado.

## `GET /api/addresses/zip-code/{zipCode}`

Usado pela tela de cadastro para apresentar, a partir do CEP digitado, o logradouro,
bairro, município e UF para conferência do usuário, antes de salvar (FR-037). Não
persiste nada — é apenas uma consulta de apoio ao preenchimento.

**200 OK**:
```json
{ "zipCode": "string", "street": "string", "district": "string", "city": "string", "state": "string" }
```

O código IBGE é resolvido também nesta consulta (para falhar cedo, antes de o usuário
terminar o preenchimento), mas **não** compõe a resposta. A resolução autoritativa é
refeita no `POST /api/customers`, que é o único ponto que grava o endereço.

**422 Unprocessable Entity** (`ProblemDetails`): formato de CEP inválido — não chega a
consultar a fonte externa (FR-039).

**404 Not Found** (`ProblemDetails`): CEP com formato válido, mas não encontrado na
fonte oficial (FR-034).

**503 Service Unavailable** (`ProblemDetails`): ViaCEP ou a API do IBGE não responderam
dentro de 5s, ou o código IBGE do município não pôde ser obtido (FR-038).
