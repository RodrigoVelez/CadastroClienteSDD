# Contrato: Web API de Clientes

**Feature**: `001-cadastro-clientes` | **Data**: 2026-12-20 | **Constituição**: v2.0.0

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

**Tipo de pessoa e documento**: o cliente tem um campo `personType`, com os valores
`"NaturalPerson"` (pessoa física) e `"LegalPerson"` (pessoa jurídica), e um único campo
`document`, que carrega CPF ou CNPJ conforme o tipo — não existem campos `cpf` e `cnpj`
separados. A Api valida `document` segundo `personType` e o armazena normalizado (sem
pontuação, maiúsculas — FR-004a); nas respostas, `document` vem na forma normalizada. A
serialização usa os nomes dos membros do enum; os literais `F`/`J` são detalhe de
persistência e não aparecem no contrato (ver [data-model.md](./../data-model.md)).

**Código IBGE do município**: não aparece em nenhum corpo de requisição nem de resposta
deste contrato. É lido no servidor a partir do campo `ibge` da resposta do serviço oficial
de consulta de CEP — a **única fonte externa** desta feature, que devolve na mesma chamada
logradouro, bairro, município, UF e esse código —, gravado no endereço e nunca exposto
(FR-032, FR-032a — ver [research.md](./../research.md) seções 3 e 3.1).

## Validação de endereço em dois momentos (FR-040a/b/c)

Dois endpoints deste contrato participam da validação de endereço, com papéis distintos e
não intercambiáveis:

| Momento | Endpoint | Papel |
|---|---|---|
| Inclusão do endereço na tela | `GET /api/addresses/zip-code/{zipCode}` | **É a validação que autoriza a inclusão** (FR-040a). Resposta `200` ⇒ o endereço pode entrar na lista; `404`, `422` ou `503` ⇒ o endereço **não** entra na lista e o motivo é exibido junto ao campo correspondente, sem afetar os endereços já incluídos nem o restante do preenchimento. |
| Salvamento do cliente | `POST /api/customers` | **Revalida todos os endereços recebidos** contra o serviço oficial de consulta de CEP (FR-040c). Essa revalidação é a **fonte da verdade** e prevalece sobre o resultado obtido na inclusão, que pode ter envelhecido. |

A Web envia no `POST` apenas os endereços já aprovados na inclusão (FR-040b), mas a Api
não confia nisso: ela revalida cada endereço do corpo, sem exceção. Se **qualquer** um
falhar, o salvamento é recusado por inteiro (nenhum cliente é registrado) e a resposta
identifica **qual** endereço falhou, pelo índice no array `addresses`, e o motivo — para
que a Web sinalize aquele endereço e preserve os dados na tela.

A validação da tela é conveniência de usabilidade (erro corrigido na hora, isolado a um
endereço); o invariante "nenhum endereço não confirmado é gravado" é garantido apenas pela
revalidação do `POST`.

## `POST /api/customers`

Cadastra um novo cliente com seus endereços e telefones (operação tudo-ou-nada).

O corpo deve conter apenas endereços já validados na inclusão (FR-040b), porém **todos os
endereços recebidos são revalidados** contra o serviço oficial de consulta de CEP antes de
qualquer gravação (FR-040c) — inclusive a obtenção do código IBGE do município, que é feita
aqui de forma autoritativa, a partir do campo `ibge` da mesma resposta. Nenhum endereço do
corpo é aceito com base em validação anterior da tela.

**Request body**:
```json
{
  "personType": "NaturalPerson | LegalPerson (obrigatório)",
  "name": "string (obrigatório, máx 200)",
  "document": "string (obrigatório, com ou sem máscara; CPF se NaturalPerson, CNPJ se LegalPerson)",
  "email": "string (obrigatório, máx 254)",
  "birthOrFoundationDate": "date | null",
  "addresses": [
    {
      "zipCode": "string (obrigatório, 8 dígitos)",
      "street": "string (máx 100)",
      "number": "string | null (máx 10)",
      "hasNoNumber": "bool",
      "complement": "string | null (máx 100)",
      "district": "string (máx 100)",
      "city": "string (máx 100, devolvido pelo lookup de CEP — não editável na tela)",
      "state": "string (2 letras, devolvido pelo lookup de CEP — não editável na tela)",
      "isPrimary": "bool"
    }
  ],
  "phones": [
    {
      "number": "string (obrigatório, 10 ou 11 dígitos após remover a formatação; DDD entre 11 e 99)",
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
Campos possíveis em `errors`: `personType`, `name`, `document`, `email`,
`birthOrFoundationDate`, `addresses[i].zipCode`, `addresses[i].street`,
`addresses[i].number`, `addresses[i].complement`, `addresses[i].district`,
`addresses[i].city`, `addresses[i].state`, `addresses` (sem principal definido),
`phones[i].number`, `phones[i].messagingApps[j].otherAppName`, `phones` (sem principal
definido, ou duplicidade de número).
Cobre: FR-002, FR-003, FR-003a, FR-003b, FR-005, FR-006, FR-007, FR-008a, FR-013 a FR-015,
FR-020, FR-023, FR-024, FR-026, FR-029, FR-033.

**Limites de tamanho dos campos de endereço**: as chaves `addresses[i].street`,
`addresses[i].district` e `addresses[i].complement` aparecem quando o valor recebido excede
**100 caracteres**, e `addresses[i].number` quando excede **10** (FR-008a). O limite é
validado na borda da Api, e não apenas pela UI e pela constraint de banco (Princípio VI):
a Api não confia na limitação de digitação da tela. `addresses[i].street` e
`addresses[i].district` cobrem também o valor ausente/vazio, pois são obrigatórios
(ver [data-model.md](./../data-model.md)).

**Limite de tamanho do telefone**: `phones[i].number` aparece quando a forma normalizada
(apenas dígitos) não tem 10 ou 11 dígitos — o mesmo limite de 11 que dimensiona a coluna
`phones.number` — ou quando o DDD está fora da faixa de 11 a 99 (FR-023).

A chave `document` cobre todos os motivos de recusa do documento: ausente, com quantidade
de caracteres incompatível com o tipo, com letras quando `personType` é `NaturalPerson`
(FR-003b), com dígitos verificadores não numéricos no CNPJ, ou com dígitos verificadores
que não conferem em qualquer dos dois formatos de CNPJ (FR-003a). A mensagem nomeia o
documento esperado para o tipo escolhido ("CPF inválido" / "CNPJ inválido"), e é essa
mensagem que a Web exibe ao usuário que trocou o tipo depois de preencher o documento
(FR-001c). A chave `personType` só aparece se o valor recebido não for um dos dois membros
do enum — a tela nunca envia vazio (FR-001a).

**422 Unprocessable Entity** (adicional, mesmo formato): falha na **revalidação** de algum
endereço recebido (FR-040c) — CEP não encontrado na fonte oficial (FR-034); ou município,
UF **ou código IBGE** divergentes dos devolvidos pelo serviço oficial de consulta de CEP
para o CEP informado (FR-036). Como município e UF **não são editáveis na tela** (FR-037a) e
o código IBGE nunca é informado pelo usuário (FR-032), a divergência de FR-036 não pode ser
produzida pelo preenchimento normal: a verificação existe como garantia de borda contra
corpo adulterado ou dados envelhecidos entre a inclusão e o salvamento. A divergência de
código IBGE é reportada nas mesmas chaves de município/UF, já que `cityIbgeCode` não existe
no contrato. A chave em `errors` é sempre indexada
(`addresses[i].zipCode`, `addresses[i].city`, `addresses[i].state`), identificando qual
endereço falhou; nenhum cliente é registrado, mesmo que os demais endereços estejam
válidos. Esta resposta ocorre inclusive para endereços aprovados na inclusão cujo estado
mudou até o salvamento (cenário 12 da História 4).

**409 Conflict** (`ProblemDetails`): documento já cadastrado para outro cliente. A
comparação é feita sobre a forma normalizada, então formatações diferentes
(`123.456.789-09` × `12345678909`) e caixas diferentes (`ab1234560001` ×
`AB1234560001`) colidem como esperado, independentemente do tipo de pessoa (FR-004,
FR-004a). Cobre: FR-004, cenário de concorrência (SC-006).

**503 Service Unavailable** (`ProblemDetails`): não foi possível confirmar algum endereço
informado durante a revalidação. Duas causas, com a mesma resposta (FR-038):
1. O serviço oficial de consulta de CEP não respondeu dentro de 5s, ou falhou (rede, HTTP
   5xx).
2. O CEP existe na fonte oficial, mas a resposta veio **sem o código IBGE do município**
   (campo `ibge` ausente, nulo ou vazio) — esclarecimento da spec, sessão 2026-12-17,
   mantido em 2026-12-20 com a fonte atualizada.

Nenhum cliente é registrado em nenhum dos dois casos. A resposta identifica qual endereço
não pôde ser confirmado, em `extensions.failedAddressIndex` (índice no array `addresses`
da requisição), atendendo à exigência de indicar qual endereço falhou (FR-040c). A
distinção entre divergência de município/UF/código IBGE (422, FR-036) e falha em consultar o
serviço de CEP ou obter o código IBGE (503) está detalhada em
[research.md](./../research.md) seção 4.

## `GET /api/customers`

Lista/busca clientes de forma paginada.

**Query params**:
- `search` (opcional): texto livre aplicado **simultaneamente** ao nome e ao documento,
  devolvendo a união dos resultados — todos os clientes cujo nome contém o texto e todos
  cujo documento contém o texto (FR-042). A Api **não** tenta deduzir se o texto é nome ou
  documento. A comparação com o nome é parcial, ignorando caixa e acentuação (FR-042a); a
  comparação com o documento é parcial sobre a forma normalizada, então a pontuação
  digitada (`456.789`) é descartada e a caixa é irrelevante (FR-043).
- `page` (opcional, padrão `1`).
- `pageSize` (opcional, padrão `20` — FR-041).

**200 OK**:
```json
{
  "total": 0,
  "page": 1,
  "pageSize": 20,
  "items": [
    { "id": "guid", "personType": "NaturalPerson | LegalPerson", "name": "string", "document": "string" }
  ]
}
```
Lista vazia (`items: []`) quando nenhum cliente corresponder, com `total: 0` — sem erro
(FR-047, cenários 6 e 7 da História 2). Resultados ordenados alfabeticamente por
`name` **ignorando acentuação e caixa** — a chave de ordenação é `lower(unaccent(name))`,
com desempate por `id` para tornar a paginação estável (FR-041, FR-041a; ver
[research.md](./../research.md) seção 1.1) —, de modo que a ordem não depende da collation
do banco. Página além da última devolve `items: []` com o `total` real (caso de borda da
spec).

## `GET /api/customers/{id}`

Retorna os dados completos de um cliente, incluindo o tipo de pessoa, o documento e todos
os endereços e telefones, com indicação de qual é o principal em cada lista (FR-045,
FR-046), e os dados de auditoria do agregado consumidos pela modal (FR-048).

**200 OK**:
```json
{
  "id": "guid",
  "personType": "NaturalPerson | LegalPerson",
  "name": "string",
  "document": "string",
  "email": "string",
  "birthOrFoundationDate": "date | null",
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

**Este endpoint é a validação que autoriza a inclusão do endereço na lista** (FR-040a): a
tela só adiciona o endereço quando ele responde `200`, e apresenta o logradouro, bairro,
município e UF retornados para conferência do usuário (FR-037). Qualquer outro status
significa que o endereço **não entra na lista**, com o motivo exibido junto ao campo
correspondente, sem afetar os endereços já incluídos nem o restante do preenchimento.

Não persiste nada: é validação, não gravação.

**200 OK** — endereço confirmado, pode ser incluído na lista:
```json
{ "zipCode": "string", "street": "string", "district": "string", "city": "string", "state": "string" }
```

`street` e `district` são devolvidos **exatamente como a fonte oficial os retornou**,
inclusive como string **vazia** — situação própria do CEP geral de localidade. Campo vazio
**não** altera o status da resposta (continua `200`, pois o CEP existe e a resposta trouxe
município, UF e código IBGE) e **não** recusa o endereço: a tela apresenta o campo em branco
e **editável**, para preenchimento manual, mantida a obrigatoriedade na inclusão e no `POST`
(FR-037b — ver [research.md](./../research.md) seção 2.1). `city` e `state` não são
afetados: permanecem sempre somente leitura (FR-037a).

O código IBGE vem na mesma resposta do serviço de CEP que alimenta esta consulta, e sua
ausência é verificada aqui (de modo que a falha impeça a inclusão, em vez de aparecer só no
salvamento), mas ele **não** compõe a resposta deste endpoint. A leitura autoritativa é
refeita na revalidação do `POST /api/customers`, que é o único ponto que grava o endereço —
o resultado deste lookup não é reaproveitado pelo servidor nem dispensa a revalidação
(FR-040c).

**422 Unprocessable Entity** (`ProblemDetails`): formato de CEP inválido — não chega a
consultar a fonte externa (FR-039). Endereço não incluído.

**404 Not Found** (`ProblemDetails`): CEP com formato válido, mas não encontrado na
fonte oficial (FR-034). Endereço não incluído.

**503 Service Unavailable** (`ProblemDetails`): o serviço oficial de consulta de CEP não
respondeu dentro de 5s ou falhou (rede, HTTP 5xx), **ou** encontrou o CEP mas devolveu a
resposta sem o código IBGE do município (FR-038, FR-032). Endereço não incluído; a tela
orienta nova tentativa.

**Sem query params**: o CEP da rota é a única entrada. Município e UF **não** são enviados
pela tela porque não são editáveis pelo usuário (FR-037a): o lookup os devolve a partir do
CEP e a tela apenas os exibe em modo somente leitura, para conferência (FR-037). Para
alterá-los, informa-se outro CEP.

Por consequência, o `422` deste endpoint fica restrito ao **formato de CEP inválido**
(FR-039): não há chaves `city` / `state` em `errors` aqui, porque não há município nem UF
informados a recusar — ambos são produzidos pela própria resposta do serviço de CEP. A
ausência do código IBGE nessa resposta é tratada como indisponibilidade (`503`, FR-038), e
não como dado inválido, pelo mesmo motivo: não há campo da tela a sinalizar. A divergência
de FR-036 é verificável apenas na revalidação do `POST`, que é a fonte da verdade. Também
não existe mais verificação de "município/UF inexistente no IBGE": o FR-035 foi removido da
spec, pois com fonte única não há segunda base contra a qual confrontar o par (ver
[research.md](./../research.md) seção 3). Nenhuma dessas regras é reimplementada na Web
(Princípio II): ela apenas reflete o resultado.
