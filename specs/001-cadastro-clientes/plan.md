# Implementation Plan: Cadastro de Clientes

**Branch**: `001-cadastro-clientes` | **Date**: 2026-12-20 | **Spec**: [spec.md](./spec.md)

**Constituição aplicável**: v2.0.0 (`.specify/memory/constitution.md`)

## Summary

Cadastro web de clientes **pessoa física ou jurídica**, com tipo de pessoa escolhido na
tela, nome (nome completo ou razão social), documento (CPF ou CNPJ — único, validado
estruturalmente), e-mail e data de nascimento/fundação opcional, permitindo múltiplos
endereços (validados contra o serviço oficial de consulta de CEP) e múltiplos telefones
(com indicação de aplicativos de mensagem), cada lista com exatamente um item marcado como
principal quando não vazia. Inclui consulta paginada com busca única por trecho do nome ou
do documento e modal de auditoria do cliente.

Abordagem técnica: solução .NET 10 em camadas (Domain, Application, Infrastructure, Api,
Web) conforme a Constituição, com a Web como **Blazor Web App em modo Interactive Server**
([research.md](./research.md) seção 8.1), persistindo em PostgreSQL 18 (via
`docker-compose.yml` já existente na raiz) através de EF Core 10.

CPF e CNPJ ocupam uma **única coluna** `document` (`varchar(14)`, dimensionada pelo maior
dos dois documentos e alfanumérica para suportar o CNPJ alfanumérico da Receita Federal),
acompanhada da coluna `person_type` (`char(1)`, `'F'`/`'J'`, com `CHECK`) que diz qual
regra de validação se aplica. No domínio, o par é representado pelo enum `PersonType`
(`NaturalPerson`/`LegalPerson`) e pelo value object `Document`, com identificadores em
inglês conforme o Princípio I — `F`/`J` são valores de dado, não identificadores. A
unicidade do documento é global aos dois tipos, garantida por índice único sobre a coluna
normalizada (ver [research.md](./research.md) seções 5 e 6). A busca única aplica o texto
digitado ao nome e ao documento ao mesmo tempo, por correspondência parcial, apoiada em
índices GIN de trigrama (`pg_trgm`, seção 1.2).

O endereço é confirmado pelo CEP no ViaCEP, **única fonte externa** da feature, em uma
**única chamada** que devolve logradouro, bairro, município, UF e o código IBGE do município
(campo `ibge`) — não há consulta à API de localidades do IBGE (FR-032a). A integração tem
timeout de 5s e, se qualquer parte da confirmação falhar — inclusive a resposta vir sem o
código IBGE —, o endereço é recusado sem gravar nada. Quando a fonte oficial
devolve logradouro e/ou bairro vazios (CEP geral de localidade), o endereço **não** é
recusado: esses campos passam a ser editáveis na tela e preenchidos pelo usuário, seguindo
obrigatórios, enquanto município e UF continuam somente leitura (FR-037b).

A validação do endereço acontece em dois momentos (FR-040a/b/c): na tela, cada endereço é
validado **no momento da inclusão na lista**, pelo endpoint de lookup de CEP — endereço
reprovado não entra na lista e o motivo é exibido junto ao campo, sem afetar os demais
endereços nem o restante do preenchimento; ao salvar, a Web envia apenas os endereços já
validados e a Api **revalida todos** contra o serviço oficial de CEP, sendo essa revalidação a
fonte da verdade: se algum falhar, o salvamento é recusado por inteiro, indicando qual
endereço falhou e por quê. A auditoria
(`CreatedAt`/`UpdatedAt`, UTC, `UpdatedAt` anulável) existe apenas na raiz do agregado
`Customer`. A Web API é a única fonte da verdade das regras de negócio, e a Web apenas
espelha a sinalização visual e formata as datas para exibição.

## Technical Context

**Language/Version**: C# 14 sobre .NET 10 (conforme Constituição — Stack Tecnológica).

**Primary Dependencies**: ASP.NET Core Web API (Api); **Blazor Web App sobre .NET 10 com
modo de renderização Interactive Server** (`InteractiveServer` como modo global, sem projeto
`.Client` e sem payload WebAssembly) na Web — decisão registrada em
[research.md](./research.md) seção 8.1; Entity Framework Core 10 com
`Npgsql.EntityFrameworkCore.PostgreSQL` (Infrastructure), `HttpClient` tipado
(`IHttpClientFactory`) para o consumo da Api pela Web e para o ViaCEP — única integração
externa — na Infrastructure, `TimeProvider` (abstração de tempo nativa do .NET) para os
campos de auditoria.

**Storage**: PostgreSQL 18, já configurado em `docker-compose.yml` na raiz do
repositório (porta `5433` no host, credenciais em `.env`/`.env.example`). Nenhum
`docker-compose` adicional é criado — ver [research.md](./research.md) seção 1. Extensões
`unaccent` e `pg_trgm` habilitadas por migration (seções 1.1 e 1.2).

**Testing**: xUnit (asserções nativas, sem FluentAssertions — Princípio IV);
Testcontainers (`Testcontainers.PostgreSql`, imagem `postgres:18`) para testes de
integração de Infrastructure e Api; `WebApplicationFactory` para testes de contrato da
Api; `HttpMessageHandler` fake para isolar o ViaCEP nos testes (ver
[research.md](./research.md) seção 7); `FakeTimeProvider`
(`Microsoft.Extensions.TimeProvider.Testing`) para verificar as datas de auditoria de
forma determinística (seção 9).

**Target Platform**: Api como serviço ASP.NET Core (Linux/Docker ou execução local);
Web como aplicação Blazor Web App em Interactive Server, também hospedada como serviço
ASP.NET Core, consumindo a Api via HTTP a partir do servidor da Web — o navegador nunca
chama a Api diretamente, de modo que CORS não é necessário.

**Project Type**: Web application — dois projetos executáveis (.NET): `Api` (backend) e
`Web` (Blazor Web App, renderização Interactive Server), ambos sobre as camadas internas
(Domain, Application, Infrastructure) definidas pela Constituição. A Web não tem projeto
`.Client`: toda a interatividade é servida pelo circuito SignalR do Interactive Server
(ver [research.md](./research.md) seção 8.1), o que mantém a conversão de fuso de FR-048a no
servidor .NET (sem dependência de ICU/tzdata no navegador) e o interop de
`<dialog>`/`showModal()` de FR-048b sobre um canal já estabelecido.

**Performance Goals**: 95% das listagens/buscas em menos de 1s com 10.000 clientes
cadastrados (SC-004); confirmação do endereço a partir do CEP em menos de 2s em 95% das
vezes (SC-005); suportar 100 usuários simultâneos sem degradação perceptível (SC-010).

**Constraints**: documento (CPF/CNPJ) gravado em coluna única `varchar(14)` normalizada
(sem pontuação, maiúsculas), com índice único global aos dois tipos de pessoa (FR-004,
FR-004a); CNPJ aceito nos formatos numérico e alfanumérico, com dígitos verificadores
sempre numéricos (FR-003a); CPF recusado se contiver letras (FR-003b); `person_type`
restrito a `'F'`/`'J'` por `CHECK`, com pessoa física pré-selecionada na tela (FR-001a);
busca única por correspondência parcial em nome **ou** documento, sem detecção de tipo
(FR-042, FR-042a, FR-043); timeout de 5s para considerar o ViaCEP indisponível (FR-038,
esclarecido na spec); cada endereço é validado na inclusão pela tela, via lookup de CEP, e
não entra na lista se reprovado (FR-040a); a Web envia apenas endereços já validados
(FR-040b); a Api revalida todos os endereços no `POST` como fonte da verdade e recusa o
salvamento indicando qual endereço falhou (FR-040c); nenhum endereço não confirmado é
persistido, e nenhum endereço é
gravado sem o código IBGE do município (FR-032) — código que vem do campo `ibge` da mesma
resposta do ViaCEP, sem nenhuma consulta adicional (FR-032a); o código IBGE nunca trafega em
respostas da Api nem aparece na interface (FR-032); datas de auditoria armazenadas e
trafegadas em UTC, exibidas em `America/Sao_Paulo` no formato `dd/MM/yyyy HH:mm:ss`
(FR-048a); paginação padrão de 20 itens por página (FR-041); limites de tamanho de campo
(nome 200, e-mail 254, documento 14, logradouro/complemento/bairro 100, número do endereço
10, telefone 11 na forma normalizada — FR-008, FR-008a, FR-023), todos validados na borda da
Api com chave de erro `422` própria, inclusive os de logradouro, bairro e complemento
(Princípio VI — ver [contracts/clientes-api.md](./contracts/clientes-api.md)); município e
UF preenchidos exclusivamente pelo CEP confirmado e exibidos em modo somente leitura, sem
edição pelo usuário (FR-037a) — por isso o lookup de CEP não recebe município/UF por query
param e a divergência de FR-036 só é verificável na revalidação do `POST`; logradouro e
bairro devolvidos **vazios** pela fonte oficial (CEP geral de localidade) não invalidam o
endereço: o lookup responde `200` com os campos vazios e a tela os apresenta **editáveis e
em branco** para preenchimento manual, mantida a obrigatoriedade na inclusão e no `POST`
(FR-037b — ver [research.md](./research.md) seção 2.1); listagem ordenada por
`lower(unaccent(name))`, com desempate por `id`, de modo que a ordem não dependa da
collation do banco (FR-041a, seção 1.1).

**Scale/Scope**: 4 histórias de usuário, 64 requisitos funcionais vigentes (FR-001 a
FR-048b, contando os identificadores sufixados e descontando o FR-035, removido na sessão de
esclarecimentos de 2026-12-20 — o identificador é mantido sem renumeração para preservar a
rastreabilidade), 11 critérios de sucesso,
4 entidades (`Customer`, `Address`, `Phone`, `PhoneMessagingApp`), 2 value objects
(`Document`, `Email`) e 2 enums (`PersonType`, `MessagingApp`) — ver
[data-model.md](./data-model.md); **1 integração externa** (serviço oficial de consulta de
CEP/ViaCEP), sem autenticação (fora de escopo desta feature).

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

### Avaliação inicial (antes da Fase 0)

| Princípio | Avaliação |
|---|---|
| I. Idioma e Convenções | Specs, plano e pesquisa em pt-BR. No código, identificadores em inglês: classes (`Customer`, `Address`, `Phone`, `PhoneMessagingApp`), value objects (`Document`, `Email`), enums e seus membros (`PersonType.NaturalPerson`, `PersonType.LegalPerson`), propriedades (`Name`, `Document`, `PersonType`, `BirthOrFoundationDate`, `ZipCode`), segmentos de namespace (`Customers`, `Addresses`, `Phones`, `Persistence`), colunas (`name`, `document`, `person_type`) e rotas/campos JSON da Api. Os literais `'F'`/`'J'` gravados em `person_type` são valores de dado fixados pela spec, não identificadores — a propriedade, o enum e a coluna permanecem em inglês. O prefixo `CadastroCliente` dos projetos é mantido como nome próprio do produto. Comentários `///` em pt-BR. Sem violação. |
| II. Arquitetura em Camadas | Plano usa exatamente Domain, Application, Infrastructure, Api, Web, com Web consumindo somente a Api via HTTP e sem regra de negócio na Web nem nos controllers da Api (orquestração HTTP apenas). A escolha de Interactive Server (seção 8.1) não altera a direção de dependência: a Web continua falando apenas HTTP com a Api, agora a partir do seu próprio servidor. A troca de rótulos por tipo de pessoa na Web é apresentação; a regra "qual documento o tipo exige" fica no value object `Document`, no Domain ([research.md](./research.md) seção 11). As verificações que a tela faz **antes** de chamar a Api — limites de digitação (FR-008a), exigência de número quando "não possui número" não está marcado (FR-033) e bloqueio do botão salvar durante o envio (FR-011) — são espelho antecipado de regras já impostas pela Api, não regras próprias: ver a "Nota de espelho antecipado" abaixo. Sem violação. |
| III. Qualidade de Código (SOLID/Clean Code) | Será verificado na implementação/tasks; nenhuma decisão de plano colide com o princípio. |
| IV. Testes Automatizados | xUnit, Testcontainers com Postgres real, proibição de EF InMemory e de FluentAssertions respeitadas no plano de testes (ver Technical Context e [research.md](./research.md) seção 7). Sem violação. |
| V. Simplicidade e Escopo da Spec | Nenhum elemento do plano excede o que a spec descreve (sem autenticação, sem edição/exclusão, sem retry automático de CEP, sem cache nem tabela local de municípios). A eliminação da segunda fonte oficial (API do IBGE) reduz o plano a **uma** integração externa, reforçando o princípio ([research.md](./research.md) seção 3). Sem violação. |
| VI. Validação e Tratamento de Erros | Todas as respostas de erro do contrato ([contracts/clientes-api.md](./contracts/clientes-api.md)) usam ProblemDetails; validação ocorre na borda (Api) antes de alcançar Application/Domain. Sem violação. |
| VII. Auditoria de Agregados Persistidos | `CreatedAt`/`UpdatedAt` apenas em `Customer` (raiz), em UTC, com `UpdatedAt` anulável; `Address`, `Phone` e `PhoneMessagingApp` sem campos de auditoria; preenchimento via `TimeProvider` injetado; DTOs de entrada não declaram esses campos. Sem violação. |

**Resultado inicial**: nenhuma violação identificada.

### Reavaliação (após a Fase 1 de design)

Os artefatos gerados foram conferidos contra os sete princípios:

- **I**: [data-model.md](./data-model.md) traz a tabela de mapeamento pt-BR → identificadores
  em inglês, inclusive para tipo de pessoa (`PersonType.NaturalPerson`/`LegalPerson`) e
  documento (`Document`); o contrato expõe rotas e campos JSON em inglês (`personType`,
  `name`, `document`, `birthOrFoundationDate`) espelhando os DTOs. Os únicos valores em
  português remanescentes são os dados `'F'`/`'J'` da coluna `person_type`, exigidos pela
  spec. ✅
- **II**: o contrato não expõe nenhuma operação que exija decisão de negócio no cliente; as
  únicas lógicas atribuídas à Web são a conversão de fuso/formatação de data para exibição
  ([research.md](./research.md) seção 10) e a troca dos rótulos de nome, documento e data
  conforme o tipo de pessoa (seção 11) — ambas apresentação, não regra. A validação do
  documento por tipo permanece no servidor, e a Web apenas reflete o `422` com a chave
  `document`. A decisão de editabilidade de logradouro/bairro no CEP geral (seção 2.1)
  também não é regra na Web: ela deriva do valor vazio devolvido pelo servidor, e a
  obrigatoriedade continua sendo imposta pela Api. As verificações que a tela faz antes de
  chamar a Api estão cobertas pela nota abaixo. ✅
- **III**: nada no design força classes grandes ou duplicação. A decisão "qual regra de
  documento se aplica" está encapsulada em um único value object `Document`, e não
  espalhada em condicionais por Application, Api e Web; a conta de dígitos verificadores do
  CNPJ é uma só, servindo aos formatos numérico e alfanumérico (seção 5.1). A resolução
  CEP → logradouro/bairro/município/UF/código IBGE é uma **única chamada** ao serviço
  oficial de CEP, encapsulada em um único caso de uso de Application reutilizado
  nos dois momentos de validação: o lookup de CEP, que autoriza a inclusão do endereço na
  tela (FR-040a), e a revalidação de todos os endereços no `POST` (FR-040c). Nenhuma regra
  de validação de endereço nem de documento é reimplementada na Web. ✅
- **IV**: [quickstart.md](./quickstart.md) documenta a execução dos testes com
  Testcontainers e `FakeTimeProvider`; nenhuma regra de negócio do design depende de
  infraestrutura não testável. A validação de documento é determinística e sem dependência
  externa, atendida por um conjunto de teste com CPF e CNPJ — numéricos e alfanuméricos,
  válidos e inválidos — conforme SC-006a. ✅
- **V**: o design não acrescentou nada além da spec; os índices de trigrama são um meio de
  atender SC-004 com a busca parcial exigida por FR-042/FR-043, não uma funcionalidade
  nova. A única capacidade implementada sem
  fluxo de UI correspondente é o método de domínio que atualiza `UpdatedAt`, exigido pelo
  Princípio VII e por FR-010a, ainda que nos fluxos desta feature ele nunca seja acionado
  (ver "Nota de escopo" abaixo). ✅
- **VI**: todos os caminhos de erro do contrato mapeiam para ProblemDetails, com a distinção
  explícita entre dado inválido (422), documento já cadastrado (409) e fonte oficial
  indisponível (503). A violação do índice único de `document` é traduzida em Application
  para um resultado de negócio, sem vazar a exceção do provider. Os erros de
  endereço são indexados (`addresses[i]`) tanto na inclusão quanto na revalidação do
  salvamento, para que o usuário saiba qual endereço falhou (FR-040a, FR-040c). Todo campo
  de entrada com limite de tamanho tem chave de erro `422` no contrato — incluindo
  logradouro, bairro e complemento —, de modo que nenhum limite fica a cargo apenas da UI e
  da constraint de banco. ✅
- **VII**: conferido no data-model (campos apenas na raiz, `UpdatedAt` anulável, UTC) e no
  contrato (campos ausentes das requisições); o [quickstart.md](./quickstart.md) inclui
  consultas SQL de verificação de conformidade. ✅

**Resultado pós-design**: nenhuma violação identificada. Seção "Complexity Tracking" não é
necessária.

**Nota de espelho antecipado (Princípio II)**: três verificações acontecem na tela **sem
que nenhuma resposta da Api as autorize naquele instante**, e ficam aqui registradas como
feedback de experiência explicitamente permitido pelo Princípio II ("feedback visual na Web
DEVE apenas espelhar, de forma declarativa, as regras e mensagens já impostas pela Web API
[...] tratado como validação de experiência do usuário (feedback antecipado)"):

| Verificação na tela | Regra autoritativa espelhada | Requisito |
|---|---|---|
| Exigência do número do endereço na **inclusão** na lista, exceto quando "não possui número" está marcado | regra equivalente no `POST /api/customers`, que recusa com `422 addresses[i].number` | FR-033 (US4, cenário 8) |
| Limitação de digitação (`maxlength`) nos campos de texto | validação de limite na borda da Api, com chave `422` por campo | FR-008, FR-008a |
| Bloqueio do botão salvar desde o início do envio até a resposta da Api, impedindo um segundo disparo | índice único de `document` no banco e `409` do `POST /api/customers`, que garantem atomicidade mesmo sob duplo acionamento | FR-011 (caso de borda "salvar duas vezes seguidas rapidamente") |

O caso do **número do endereço** é o mais explícito dos três porque o endpoint de lookup de
CEP (`GET /api/addresses/zip-code/{zipCode}`) não recebe `number` nem `hasNoNumber` — a
rota tem o CEP como única entrada (ver [contracts/clientes-api.md](./contracts/clientes-api.md)).
Nenhuma resposta da Api, portanto, autoriza ou recusa a inclusão do endereço por falta de
número: essa decisão é tomada localmente pela Web. Isso é admissível porque a regra **não é
nova nem diferente** — é a mesma regra que a Api aplica no `POST`, apenas antecipada ao
momento da inclusão para que o usuário corrija o erro na hora, em vez de descobri-lo ao
salvar. A tela não flexibiliza nem redefine nada: um endereço sem número e sem a marcação
"não possui número" seria recusado pela Api de qualquer forma, e a Api continua recusando-o
caso chegue por outro caminho (requisição direta, fora da tela). Acrescentar `number` e
`hasNoNumber` ao lookup de CEP foi considerado e rejeitado: transformaria um endpoint de
consulta de CEP em um validador de endereço completo, sem ganho de garantia — a garantia
já está no `POST`, que é a fonte da verdade (FR-040c).

**Nota de escopo (Princípio V × Princípio VII)**: a spec declara que, nos fluxos desta
feature, `UpdatedAt` permanece sempre nulo, pois editar/excluir está fora de escopo. O
campo e o método de domínio que o atualiza existem mesmo assim, por exigência direta do
Princípio VII e de FR-010a — não como antecipação de funcionalidade futura. Nenhuma tela,
endpoint ou caso de uso de alteração é criado nesta feature.

## Project Structure

### Documentation (this feature)

```text
specs/001-cadastro-clientes/
├── plan.md              # This file (/speckit-plan command output)
├── research.md          # Phase 0 output (/speckit-plan command)
├── data-model.md        # Phase 1 output (/speckit-plan command)
├── quickstart.md        # Phase 1 output (/speckit-plan command)
├── contracts/
│   └── clientes-api.md  # Phase 1 output (/speckit-plan command)
└── tasks.md             # Phase 2 output (/speckit-tasks command - NOT created by /speckit-plan)
```

### Source Code (repository root)

```text
CadastroClienteSDD.sln

src/
├── CadastroCliente.Domain/
│   ├── Customers/           # Customer (raiz do agregado, auditoria), enum PersonType,
│   │                        # value objects Document (CPF/CNPJ, valida por tipo) e Email
│   ├── Addresses/           # Address (sem auditoria própria)
│   └── Phones/              # Phone, PhoneMessagingApp (sem auditoria própria)
├── CadastroCliente.Application/
│   ├── Customers/           # casos de uso: CreateCustomer, ListCustomers, GetCustomer
│   └── Addresses/           # ResolveAddress (ViaCEP: endereço + código IBGE em uma
│                            # única chamada): usado pelo lookup de CEP (valida a
│                            # inclusão, FR-040a) e pela revalidação de todos os
│                            # endereços no POST (FR-040c)
├── CadastroCliente.Infrastructure/
│   ├── Persistence/         # DbContext, configurações EF Core, migrations
│   └── ExternalServices/    # cliente HTTP do ViaCEP (única integração externa)
├── CadastroCliente.Api/
│   └── Controllers/         # CustomersController, AddressesController (orquestração HTTP)
└── CadastroCliente.Web/     # Blazor Web App, modo global InteractiveServer (sem .Client)
    ├── Components/
    │   ├── Pages/           # cadastro, consulta e detalhe do cliente
    │   └── Shared/          # modal de auditoria (<dialog> + interop JS mínimo),
    │                        # campos com sinalização de erro
    ├── wwwroot/             # módulo JS do <dialog> (showModal/close)
    └── Services/            # cliente HTTP tipado da Web API

tests/
├── CadastroCliente.Domain.Tests/          # regras de negócio (Document: CPF e CNPJ numérico/
│                                          # alfanumérico; agregado Customer; auditoria)
├── CadastroCliente.Application.Tests/     # casos de uso (fakes de repositório/HTTP, FakeTimeProvider)
├── CadastroCliente.Infrastructure.Tests/  # EF Core + Testcontainers (Postgres real)
└── CadastroCliente.Api.Tests/             # contrato/integração via WebApplicationFactory
```

**Structure Decision**: aplicação web com dois executáveis .NET (Api e Web/Blazor Web App em
Interactive Server) sobre três camadas internas compartilhadas (Domain, Application,
Infrastructure), em `src/`, conforme Princípio II da Constituição. São **dois** executáveis,
e não três: o modo Interactive Server dispensa o projeto `.Client` que o modo WebAssembly ou
Auto exigiria (ver [research.md](./research.md) seção 8.1). Testes espelham a mesma divisão em
`tests/`, um projeto por camada relevante, conforme Princípio IV. Segmentos de namespace em
inglês, conforme Princípio I.

## Complexity Tracking

*Nenhuma violação da Constitution Check — seção não aplicável.*
