---
description: "Task list for feature implementation"
---

# Tasks: Cadastro de Clientes

**Input**: Design documents from `/specs/001-cadastro-clientes/`

**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/clientes-api.md, quickstart.md, `.specify/memory/constitution.md` (v2.0.0)

**Tests**: INCLUÍDOS por exigência do Princípio IV da Constituição. Toda regra de negócio em Domain/Application tem **teste unitário** em xUnit (asserções nativas, FluentAssertions PROIBIDA) e todo acesso a dados tem **teste de integração** com PostgreSQL 18 real via Testcontainers (EF Core InMemory PROIBIDO). Em cada fase as tarefas de teste aparecem **antes** das tarefas de implementação correspondentes e devem ser escritas e falhar antes de a implementação existir. O ViaCEP — **única fonte externa** da feature (FR-032a) — é isolado por `HttpMessageHandler` fake (research.md seção 7) e as datas de auditoria são verificadas com `FakeTimeProvider` (research.md seção 9).

**Fixtures de Testcontainers**: duas, criadas na Phase 2 — `PostgresFixture` para `tests/CadastroCliente.Infrastructure.Tests` (T010) e `ApiTestFixture` para `tests/CadastroCliente.Api.Tests` (T011, `WebApplicationFactory<Program>` + container `postgres:18` + `HttpMessageHandler` fake do ViaCEP). Todo teste de contrato/integração da Api depende de T011.

**Ordem executável (sem dependência adiantada de tipo)**: nenhuma tarefa referencia um tipo criado em fase posterior — executadas na ordem declarada, T001–T083 compilam a cada passo. Em particular, a Phase 1 registra apenas o `HttpClient` **nomeado** `"viacep"` (`BaseAddress` + timeout de 5s — T005), e o registro **tipado** `AddHttpClient<ViaCepClient>("viacep")` fica em T069, a tarefa que cria a classe `ViaCepClient` (Phase 6). O mesmo vale para a fixture da Api (T011), que substitui o handler primário do cliente nomeado sem conhecer o tipo.

**Rastreabilidade**: cada tarefa cita os identificadores de requisito (FR-xxx), critérios de sucesso (SC-xxx) e/ou princípios da Constituição que atende, conforme exigido pelo "Fluxo de Desenvolvimento" da Constituição. Tarefas de infraestrutura de solução e de verificação final citam princípios e seções de `plan.md`/`research.md` em vez de FR. O **FR-035 foi removido** da spec na sessão de 2026-12-20 (não há consulta à API do IBGE) e, por isso, não é citado por nenhuma tarefa.

**Comportamentos de tela**: a camada Web é apresentação e não contém regra de negócio (Princípio II); o plano não declara framework de teste de componente Blazor, e introduzir um seria violação do Princípio V. Por isso os comportamentos de tela — limites de digitação (FR-008, FR-008a), controle "não possui número" (FR-033) e bloqueio do botão salvar durante o envio (FR-011) — são verificados pelos cenários de validação manual de `quickstart.md` (T081), enquanto as regras equivalentes do servidor têm teste automatizado nas fases correspondentes. Essas três verificações são espelho antecipado de regras da Api, registrado na "Nota de espelho antecipado" de `plan.md`.

**Organization**: tarefas agrupadas por história de usuário (spec.md), em ordem de prioridade (P1 → P4), para permitir implementação e teste independentes de cada uma.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: pode rodar em paralelo (arquivos diferentes, sem dependência de tarefa pendente)
- **[Story]**: história de usuário à qual a tarefa pertence (US1..US4)
- Caminhos de arquivo exatos em cada descrição

## Path Conventions (ver plan.md "Project Structure")

- `src/CadastroCliente.Domain/`, `src/CadastroCliente.Application/`, `src/CadastroCliente.Infrastructure/`, `src/CadastroCliente.Api/`, `src/CadastroCliente.Web/`
- `tests/CadastroCliente.Domain.Tests/`, `tests/CadastroCliente.Application.Tests/`, `tests/CadastroCliente.Infrastructure.Tests/`, `tests/CadastroCliente.Api.Tests/`

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: inicialização da solução .NET conforme Princípio II e "Project Structure" do plan.md

- [X] T001 Criar `CadastroClienteSDD.sln` na raiz com os 5 projetos de `src/` (`CadastroCliente.Domain`, `CadastroCliente.Application`, `CadastroCliente.Infrastructure`, `CadastroCliente.Api`, `CadastroCliente.Web`) e os 4 projetos de `tests/` (`CadastroCliente.Domain.Tests`, `CadastroCliente.Application.Tests`, `CadastroCliente.Infrastructure.Tests`, `CadastroCliente.Api.Tests`), em .NET 10/C# 14, sendo `CadastroCliente.Web` um **Blazor Web App em modo Interactive Server** (sem projeto `.Client`, sem payload WebAssembly — research.md seção 8.1), com referências de projeto respeitando a direção de dependência do Princípio II (Api → Application/Infrastructure; Infrastructure/Application → Domain; Web sem referência a Domain/Application/Infrastructure, consumindo a Api só por HTTP)
- [X] T002 [P] Adicionar pacotes NuGet de produção: `Microsoft.EntityFrameworkCore` e `Npgsql.EntityFrameworkCore.PostgreSQL` em `src/CadastroCliente.Infrastructure/CadastroCliente.Infrastructure.csproj`; ASP.NET Core Web API em `src/CadastroCliente.Api/CadastroCliente.Api.csproj`; e, em `src/CadastroCliente.Web/Program.cs`, registrar `AddRazorComponents().AddInteractiveServerComponents()` e `MapRazorComponents<App>().AddInteractiveServerRenderMode()`, sem CORS na Api — o navegador nunca chama a Api diretamente (research.md seção 8.1)
- [X] T003 [P] Adicionar pacotes NuGet de teste nos 4 projetos de `tests/`: `xunit` e `xunit.runner.visualstudio` (sem FluentAssertions — Princípio IV); `Testcontainers.PostgreSql` em `tests/CadastroCliente.Infrastructure.Tests` e `tests/CadastroCliente.Api.Tests`; `Microsoft.AspNetCore.Mvc.Testing` em `tests/CadastroCliente.Api.Tests`; `Microsoft.Extensions.TimeProvider.Testing` em `tests/CadastroCliente.Domain.Tests` e `tests/CadastroCliente.Application.Tests`
- [X] T004 Configurar a connection string do PostgreSQL a partir de `.env`/variáveis de ambiente em `src/CadastroCliente.Api/appsettings.json` e no registro do `DbContext` em `src/CadastroCliente.Infrastructure/DependencyInjection.cs`, apontando para `localhost:5433` conforme o `docker-compose.yml` da raiz (research.md seção 1, FR-012)
- [X] T005 [P] Registrar `TimeProvider.System` e **um `HttpClient` nomeado `"viacep"`** — `AddHttpClient("viacep")` com `BaseAddress` (`https://viacep.com.br/ws/`) e `Timeout = TimeSpan.FromSeconds(5)` — em `src/CadastroCliente.Api/Program.cs`, e a URL base da Api no `appsettings` da Web em `src/CadastroCliente.Web/appsettings.json`. **Apenas o cliente nomeado é registrado nesta fase**: a ligação desse cliente ao tipo `ViaCepClient` pertence a T069, que é quem cria a classe (Phase 6) — assim nenhuma tarefa de Setup referencia um tipo inexistente. Nenhum cliente HTTP para a API do IBGE é registrado, por ser o ViaCEP a única integração externa (FR-032a, FR-038, Princípio VII; research.md seções 3, 4, 8.1 e 9)

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: agregado `Customer` mínimo, persistência, fixtures de teste e contrato de erro, comuns a todas as histórias

**⚠️ CRITICAL**: nenhuma tarefa de história pode começar até esta fase estar concluída

### Testes unitários (Princípio IV — escritos e falhando antes da implementação)

- [ ] T006 [P] Teste unitário do value object `Document` em `tests/CadastroCliente.Domain.Tests/Customers/DocumentTests.cs`: normalização (remoção de `.`/`-`/`/`/espaços, letras para maiúsculas), CPF válido/inválido, CPF com letras recusado, CNPJ numérico válido/inválido, CNPJ alfanumérico válido/inválido, CNPJ com dígitos verificadores não numéricos recusado, caracteres repetidos recusados — conjunto de casos exigido por SC-006a; cobre o campo `Customer.Document` definido em `data-model.md` (FR-003, FR-003a, FR-003b, FR-004a)
- [ ] T007 [P] Teste unitário do value object `Email` (formato válido/inválido) em `tests/CadastroCliente.Domain.Tests/Customers/EmailTests.cs` — cobre o campo `Customer.Email` definido em `data-model.md` (FR-005)
- [ ] T008 [P] Teste unitário do enum `PersonType` e de sua seleção de regra de documento em `tests/CadastroCliente.Domain.Tests/Customers/PersonTypeTests.cs`: `NaturalPerson` exige CPF e `LegalPerson` exige CNPJ — cobre o campo `Customer.PersonType` definido em `data-model.md` (FR-001a, FR-003)
- [ ] T009 [P] Teste unitário do agregado `Customer` em `tests/CadastroCliente.Domain.Tests/Customers/CustomerTests.cs`: criação preenche `CreatedAt` em UTC a partir do `TimeProvider` injetado (`FakeTimeProvider`) e deixa `UpdatedAt` nulo; o método de marcação de alteração atualiza `UpdatedAt` para instante igual ou posterior a `CreatedAt`; nome só com espaços é tratado como vazio; data futura recusada — cobre os campos `Customer.Id`, `Customer.Name`, `Customer.BirthOrFoundationDate`, `Customer.CreatedAt` e `Customer.UpdatedAt` definidos em `data-model.md` (FR-006, FR-007, FR-009, FR-010, FR-010a, Princípio VII)

### Fixtures e testes de integração (Princípio IV — banco real em container)

- [ ] T010 [P] Fixture compartilhada de Testcontainers (`postgres:18`) que sobe o container e aplica as migrations do EF Core antes da suíte, exposta como `ICollectionFixture`, em `tests/CadastroCliente.Infrastructure.Tests/PostgresFixture.cs` (research.md seção 7, Princípio IV)
- [ ] T011 [P] Fixture de integração da Api em `tests/CadastroCliente.Api.Tests/ApiTestFixture.cs`: `WebApplicationFactory<Program>` com container `postgres:18` via `Testcontainers.PostgreSql`, substituindo a connection string do `DbContext` pela do container, aplicando as migrations na inicialização, registrando `FakeTimeProvider` no lugar de `TimeProvider.System` e substituindo o handler primário do `HttpClient` **nomeado `"viacep"`** registrado em T005 — `AddHttpClient("viacep").ConfigurePrimaryHttpMessageHandler(...)`, **o único a substituir, por ser o ViaCEP a única fonte externa (FR-032a)**, e sem referenciar o tipo `ViaCepClient`, que só existe a partir de T069 — por um `HttpMessageHandler` fake configurável por teste (CEP encontrado; `{"erro": true}`; resposta sem o campo `ibge`; `logradouro`/`bairro` vazios; atraso > 5s; HTTP 5xx), exposta como `ICollectionFixture` reutilizada por **todos** os testes de contrato/integração da Api (T023, T035, T036, T050, T065, T066) — research.md seções 7 e 3.1, FR-032, FR-034, FR-037b, FR-038, Princípio IV
- [ ] T012 Teste de integração do mapeamento EF Core de `Customer` em `tests/CadastroCliente.Infrastructure.Tests/Persistence/CustomerPersistenceTests.cs` (depende de T010): `customers.document` é `varchar(14) NOT NULL` com índice único global aos dois tipos; `customers.person_type` é `char(1)` com `CHECK (person_type IN ('F','J'))` e o `ValueConverter` grava `'F'`/`'J'`; `created_at`/`updated_at` são `timestamp with time zone` com `updated_at` anulável; inexistência de colunas `cpf`/`cnpj`; dados permanecem recuperáveis após recriar o contexto (FR-012) — cobre os campos `Customer.Document`, `Customer.PersonType`, `Customer.CreatedAt` e `Customer.UpdatedAt` definidos em `data-model.md` (FR-004, FR-010, Princípio VII)

### Implementação

- [ ] T013 [P] Implementar enum `PersonType` (`NaturalPerson`, `LegalPerson`) em `src/CadastroCliente.Domain/Customers/PersonType.cs` — campo `Customer.PersonType` em `data-model.md` (FR-001a)
- [ ] T014 [P] Implementar value object `Email` em `src/CadastroCliente.Domain/Customers/Email.cs` — campo `Customer.Email` em `data-model.md` (FR-005)
- [ ] T015 Implementar value object `Document` com `Document.Create(string raw, PersonType personType)` em `src/CadastroCliente.Domain/Customers/Document.cs` (depende de T013), com uma única conta de módulo 11 para os dois formatos de CNPJ (research.md seção 5.1) — campo `Customer.Document` em `data-model.md` (FR-003, FR-003a, FR-003b, FR-004a, SC-006a)
- [ ] T016 Implementar o agregado raiz `Customer` em `src/CadastroCliente.Domain/Customers/Customer.cs` (depende de T014, T015), com auditoria preenchida via `TimeProvider` injetado e método de domínio que marca alteração do agregado — campos `Customer.Id`, `Customer.PersonType`, `Customer.Name`, `Customer.Document`, `Customer.Email`, `Customer.BirthOrFoundationDate`, `Customer.CreatedAt` e `Customer.UpdatedAt` em `data-model.md` (FR-002, FR-006, FR-007, FR-009, FR-010, FR-010a, Princípio VII)
- [ ] T017 Implementar `CadastroClienteDbContext` em `src/CadastroCliente.Infrastructure/Persistence/CadastroClienteDbContext.cs` e `CustomerConfiguration` em `src/CadastroCliente.Infrastructure/Persistence/Configurations/CustomerConfiguration.cs` (depende de T016), com o `ValueConverter` `PersonType` ↔ `'F'`/`'J'` (research.md seção 5) — campos `Customer.PersonType`, `Customer.Name` (200), `Customer.Document` (14), `Customer.Email` (254), `Customer.CreatedAt` e `Customer.UpdatedAt` em `data-model.md` (FR-008, FR-008a, FR-012)
- [ ] T018 Criar a migration inicial do EF Core em `src/CadastroCliente.Infrastructure/Persistence/Migrations/` (depende de T017), com a tabela `customers`, o índice único sobre `document`, o `CHECK` de `person_type` e `created_at`/`updated_at` como `timestamp with time zone` — seção "Índices e constraints" de `data-model.md` (FR-004, FR-012, SC-006)
- [ ] T019 [P] Configurar o handler de exceções e a fábrica de `ProblemDetails` (RFC 7807) em `src/CadastroCliente.Api/Program.cs`, sem vazar detalhes de infraestrutura nas respostas (Princípio VI)
- [ ] T020 [P] Implementar o serviço HTTP tipado base da Web em `src/CadastroCliente.Web/Services/CadastroClienteApiClient.cs`, registrado via `IHttpClientFactory` no servidor da Web, com leitura de `ProblemDetails` para alimentar a sinalização visual dos campos (FR-013, FR-014, Princípios II e VI)

**Checkpoint**: fundação pronta — as histórias de usuário podem começar

---

## Phase 3: User Story 1 - Cadastrar um cliente pela tela web (Priority: P1) 🎯 MVP

**Goal**: o usuário escolhe pessoa física ou jurídica, preenche nome, documento, e-mail e data (opcional) e salva, com sinalização clara de todos os campos faltantes ou inválidos (FR-001 a FR-018)

**Independent Test**: abrir a tela de cadastro, cadastrar um cliente como pessoa física e outro como pessoa jurídica (CNPJ numérico e alfanumérico) e confirmar o registro; separadamente, tentar salvar com campos vazios, documento inválido, e-mail inválido, data futura e documento duplicado (inclusive em caixa diferente) e conferir a sinalização e as mensagens na própria tela

### Testes unitários para a História 1 ⚠️ (antes da implementação)

- [ ] T021 [P] [US1] Teste unitário do caso de uso `CreateCustomer` em `tests/CadastroCliente.Application.Tests/Customers/CreateCustomerTests.cs` com repositório fake e `FakeTimeProvider`: campos obrigatórios ausentes, nome só com espaços, documento inválido para o tipo, e-mail inválido, data futura, documento duplicado traduzido para resultado de negócio (sem vazar exceção do provider), e salvar duas vezes o mesmo preenchimento registra um único cliente — cobre os campos `Customer.Name`, `Customer.Document`, `Customer.Email` e `Customer.BirthOrFoundationDate` definidos em `data-model.md` (FR-002 a FR-007, FR-011)

### Testes de integração para a História 1 ⚠️ (antes da implementação)

- [ ] T022 [P] [US1] Teste de integração de `CustomerRepository` em `tests/CadastroCliente.Infrastructure.Tests/Persistence/CustomerRepositoryTests.cs` via `PostgresFixture` (depende de T010): persistência e recuperação do cliente, e violação do índice único de `document` sob inserções concorrentes do mesmo documento resultando em exatamente um cliente, inclusive para o mesmo CNPJ alfanumérico em caixas diferentes — cobre o campo `Customer.Document` definido em `data-model.md` (FR-004, FR-004a, FR-011, SC-006)
- [ ] T023 [P] [US1] Teste de contrato/integração de `POST /api/customers` em `tests/CadastroCliente.Api.Tests/Customers/CreateCustomerContractTests.cs` via `ApiTestFixture` (depende de T011): `201` com `Location` para pessoa física e para pessoa jurídica (CNPJ numérico e alfanumérico); `422` com `ProblemDetails` e chaves `name`, `document`, `email`, `birthOrFoundationDate`, com todas as chaves inválidas presentes na mesma resposta (FR-015); `name` acima de 200 e `email` acima de 254 recusados na borda da Api, que não confia na limitação de digitação da tela (FR-008, FR-008a, Princípio VI); a chave `personType` presente **somente** quando o valor recebido não é membro do enum, e **ausente** quando o tipo não é informado como obrigatório não preenchido, pois a tela nunca envia vazio (FR-001a, `contracts/clientes-api.md`); `409` para documento já cadastrado (FR-004); e requisição com `createdAt`/`updatedAt` no corpo tem esses valores ignorados (Princípio VII)

### Implementação para a História 1

- [ ] T024 [P] [US1] Implementar `ICustomerRepository` em `src/CadastroCliente.Domain/Customers/ICustomerRepository.cs` (FR-012, Princípio II)
- [ ] T025 [US1] Implementar `CustomerRepository` (EF Core) em `src/CadastroCliente.Infrastructure/Persistence/CustomerRepository.cs` (depende de T017, T024), traduzindo a violação do índice único de `document` em resultado de negócio "documento já cadastrado", sem vazar a exceção do provider (research.md seção 6; FR-004, FR-012, SC-006, Princípio VI)
- [ ] T026 [US1] Implementar o caso de uso `CreateCustomer` em `src/CadastroCliente.Application/Customers/CreateCustomer.cs` (depende de T024), validando os campos `Customer.Name`, `Customer.Document`, `Customer.Email` e `Customer.BirthOrFoundationDate` conforme `data-model.md` (FR-002 a FR-007, FR-011)
- [ ] T027 [US1] Implementar os DTOs de entrada/saída de cliente (sem declarar `createdAt`/`updatedAt` na entrada, Princípio VII) em `src/CadastroCliente.Api/Contracts/CustomerRequests.cs` e `src/CadastroCliente.Api/Contracts/CustomerResponses.cs`, conforme `contracts/clientes-api.md`, com validação de borda dos limites de `Customer.Name` (200) e `Customer.Email` (254) definidos em `data-model.md` (FR-008, FR-008a, Princípio VI)
- [ ] T028 [US1] Implementar `CustomersController` com `POST /api/customers` em `src/CadastroCliente.Api/Controllers/CustomersController.cs` (depende de T019, T026, T027), apenas orquestrando HTTP e traduzindo o resultado do caso de uso em `201`/`422`/`409` com `ProblemDetails` (FR-001, FR-004, Princípios II e VI)
- [ ] T029 [US1] Implementar a chamada de criação de cliente no cliente HTTP tipado em `src/CadastroCliente.Web/Services/CustomersApiClient.cs` (depende de T020, T028), mapeando as chaves de `errors` do `ProblemDetails` para os campos do formulário (FR-013, FR-014, Princípio II)
- [ ] T030 [US1] Implementar a página de cadastro em `src/CadastroCliente.Web/Components/Pages/CustomerForm.razor` (depende de T029): seletor de tipo de pessoa com pessoa física pré-selecionada (FR-001a), mapa estático de rótulos de nome, documento e data por tipo de pessoa — "Nome completo"/"Razão social", "CPF"/"CNPJ", "Data de nascimento"/"Data de fundação" (FR-001b; research.md seção 11) —, preservação do documento digitado ao trocar o tipo (FR-001c), limite de digitação (`maxlength`) dos campos `Customer.Name` (200) e `Customer.Email` (254) conforme `data-model.md` (FR-008, FR-008a), sinalização simultânea de borda vermelha e mensagem por campo removida ao corrigir (FR-013 a FR-017) e confirmação na tela em caso de sucesso (FR-001, FR-018)
- [ ] T031 [US1] Implementar em `src/CadastroCliente.Web/Components/Pages/CustomerForm.razor` (depende de T030) a guarda de duplo acionamento do salvar: o botão salvar fica **desabilitado** desde o início do envio até a resposta da Api (sucesso ou recusa), com indicação visual de envio em andamento, e um novo clique durante esse intervalo não dispara outra requisição — espelhando na tela a garantia atômica já imposta pelo índice único no servidor (T025), que permanece a validação autoritativa (FR-011, caso de borda "salvar duas vezes seguidas rapidamente", Princípio II)

**Checkpoint**: História 1 funcional e testável isoladamente — este é o MVP

---

## Phase 4: User Story 2 - Consultar e localizar clientes (Priority: P2)

**Goal**: listar clientes paginados em ordem alfabética insensível a acento e caixa, buscar por trecho de nome ou de documento em campo único, abrir o detalhe completo e consultar a modal de auditoria (FR-041 a FR-048b)

**Independent Test**: cadastrar clientes com nomes e documentos distintos (físicas e jurídicas) e verificar a listagem paginada com total, a ordenação com "Ávila"/"avila"/"AVILA" adjacentes e antes de "Barros", a busca por trecho de nome (acentuação/caixa diferentes), a busca por trecho de documento (com e sem pontuação), a união de resultados de nome e documento para o mesmo termo, a abertura do detalhe e a modal de auditoria

### Testes unitários para a História 2 ⚠️ (antes da implementação)

- [ ] T032 [P] [US2] Teste unitário do caso de uso `ListCustomers` em `tests/CadastroCliente.Application.Tests/Customers/ListCustomersTests.cs` com repositório fake: paginação com `pageSize` padrão 20 (FR-041), chave de ordenação `lower(unaccent(name))` com desempate por `id`, de modo que a ordem não dependa da collation do banco (FR-041a), normalização do termo de busca para o formato do documento (sem pontuação, maiúsculas) antes de compor o predicado, ausência de qualquer detecção de tipo do termo (FR-042), total correto e página além da última devolvendo lista vazia — cobre os campos `Customer.Name` e `Customer.Document` definidos em `data-model.md` (FR-042a, FR-043, FR-044)
- [ ] T033 [P] [US2] Teste unitário do caso de uso `GetCustomer` em `tests/CadastroCliente.Application.Tests/Customers/GetCustomerTests.cs`: cliente inexistente resulta em "não encontrado"; o resultado traz o tipo de pessoa, o documento e a auditoria da raiz, e **não** traz o campo `Address.CityIbgeCode` definido em `data-model.md` (FR-032, FR-045, FR-048)

### Testes de integração para a História 2 ⚠️ (antes da implementação)

- [ ] T034 [P] [US2] Teste de integração da busca e da ordenação em `tests/CadastroCliente.Infrastructure.Tests/Persistence/CustomerSearchTests.cs` via `PostgresFixture` (depende de T010): extensões `unaccent` e `pg_trgm` habilitadas, índices GIN de trigrama presentes sobre `lower(unaccent(name))` e sobre `document`, correspondência parcial de nome ignorando caixa e acentuação (`jose` encontra "José"), correspondência parcial de documento sobre a forma normalizada (`456.789` encontra o CPF correspondente), união dos resultados para um termo que casa com o nome de um cliente e com o documento de outro, e ordenação com "Ávila"/"avila"/"AVILA" adjacentes e todos antes de "Barros", estável entre execuções pelo desempate por `id` — cobre os campos `Customer.Name` e `Customer.Document` definidos em `data-model.md` (FR-041a, FR-042, FR-042a, FR-043)
- [ ] T035 [P] [US2] Teste de contrato/integração de `GET /api/customers` em `tests/CadastroCliente.Api.Tests/Customers/ListCustomersContractTests.cs` via `ApiTestFixture` (depende de T011): formato de resposta (`total`, `page`, `pageSize`, `items`), `pageSize` padrão 20 (FR-041), ordenação por `lower(unaccent(name))` independente de collation (FR-041a), busca única aplicada a nome e documento simultaneamente (FR-042, FR-042a, FR-043), `items: []` com `total: 0` sem erro (FR-047) e página além da última com o `total` real (FR-044)
- [ ] T036 [P] [US2] Teste de contrato/integração de `GET /api/customers/{id}` em `tests/CadastroCliente.Api.Tests/Customers/GetCustomerContractTests.cs` via `ApiTestFixture` (depende de T011): `200` com os dados completos, `createdAt` em UTC com sufixo `Z` e `updatedAt: null` (FR-045, FR-048, FR-048a); `404` com `ProblemDetails` para id inexistente; a resposta não contém código IBGE nem campos de auditoria em endereços/telefones (FR-032, Princípio VII)

### Implementação para a História 2

- [ ] T037 [US2] Criar a migration que habilita as extensões `unaccent` e `pg_trgm` e cria os índices GIN de trigrama sobre `lower(unaccent(name))` e sobre `document` em `src/CadastroCliente.Infrastructure/Persistence/Migrations/` (depende de T018; research.md seções 1.1 e 1.2) — seção "Índices e constraints" de `data-model.md` (FR-041a, FR-042a, FR-043)
- [ ] T038 [US2] Implementar o caso de uso `ListCustomers` em `src/CadastroCliente.Application/Customers/ListCustomers.cs` (depende de T024), aplicando o termo simultaneamente aos campos `Customer.Name` e `Customer.Document` definidos em `data-model.md`, com `pageSize` padrão 20 e ordenação por `lower(unaccent(name))` com desempate por `id` (FR-041, FR-041a, FR-042, FR-042a, FR-043, FR-044)
- [ ] T039 [US2] Implementar o caso de uso `GetCustomer` em `src/CadastroCliente.Application/Customers/GetCustomer.cs` (depende de T024), projetando o cliente sem o campo `Address.CityIbgeCode` definido em `data-model.md` (FR-032, FR-045, FR-048)
- [ ] T040 [US2] Implementar `GET /api/customers` e `GET /api/customers/{id}` em `src/CadastroCliente.Api/Controllers/CustomersController.cs` (depende de T038, T039), conforme `contracts/clientes-api.md` (FR-041, FR-044, FR-045, Princípio II)
- [ ] T041 [US2] Implementar a chamada de listagem/busca e de detalhe no cliente HTTP tipado em `src/CadastroCliente.Web/Services/CustomersApiClient.cs` (depende de T029, T040) (FR-041, FR-045)
- [ ] T042 [US2] Implementar a página de listagem/busca com campo único, paginação e indicação própria de "nenhum resultado" em `src/CadastroCliente.Web/Components/Pages/CustomerSearch.razor` (depende de T041) (FR-041, FR-042, FR-044, FR-047)
- [ ] T043 [US2] Implementar a página de detalhe do cliente em `src/CadastroCliente.Web/Components/Pages/CustomerDetail.razor` (depende de T041), exibindo o tipo de pessoa e o documento, e a marcação de principal exclusivamente no item marcado de cada lista (FR-045, FR-046)
- [ ] T044 [P] [US2] Implementar a formatação das datas de auditoria (UTC → `America/Sao_Paulo` via `TimeZoneInfo` no servidor da Web, `dd/MM/yyyy HH:mm:ss`, `—` quando nulo) em `src/CadastroCliente.Web/Services/AuditDateFormatter.cs` — sem dependência de ICU/tzdata no navegador, por a Web rodar em Interactive Server (FR-048, FR-048a; research.md seções 8.1 e 10)
- [ ] T045 [US2] Implementar o componente de modal de auditoria com `<dialog>`/`showModal()` e módulo JS mínimo em `src/CadastroCliente.Web/Components/Shared/AuditModal.razor` e `src/CadastroCliente.Web/wwwroot/auditModal.js` (depende de T043, T044), com o interop trafegando pelo circuito SignalR do Interactive Server: fecha por botão e por `Esc`, não fecha por clique fora, devolve o foco ao elemento que a abriu (FR-048b; research.md seções 8.1 e 10)

**Checkpoint**: Histórias 1 e 2 funcionais independentemente

---

## Phase 5: User Story 3 - Registrar vários telefones do cliente (Priority: P3)

**Goal**: vários telefones por cliente, exatamente um principal quando houver itens, com indicação dos aplicativos de mensagem de cada número (FR-019 a FR-027)

**Independent Test**: cadastrar um cliente com dois ou mais telefones, um marcado como principal e com aplicativos distintos, e verificar na consulta que todos aparecem, que só o principal exibe a marcação e que os aplicativos de cada telefone são exibidos

### Testes unitários para a História 3 ⚠️ (antes da implementação)

- [ ] T046 [P] [US3] Teste unitário das entidades `Phone` e `PhoneMessagingApp` em `tests/CadastroCliente.Domain.Tests/Phones/PhoneTests.cs`: normalização para apenas dígitos (número digitado com formatação é aceito), 10 e 11 dígitos aceitos, 9 e 12 dígitos recusados, DDD fora da faixa de 11 a 99 recusado (ex.: `09`) sem conferência contra lista de DDDs em uso, e exigência do nome do aplicativo quando o app é `Other` — cobre os campos `Phone.Number`, `PhoneMessagingApp.App` e `PhoneMessagingApp.OtherAppName` definidos em `data-model.md` (FR-023, FR-023a, FR-025, FR-026)
- [ ] T047 [P] [US3] Teste unitário dos invariantes de telefone no agregado em `tests/CadastroCliente.Domain.Tests/Customers/CustomerPhonesTests.cs`: telefone único vira principal automaticamente, marcar outro como principal remove a marcação anterior, remover o principal volta a exigir a marcação entre os restantes, número repetido para o mesmo cliente recusado sobre a forma normalizada, lista vazia permitida, e alteração da coleção marca o `UpdatedAt` da raiz — cobre os campos `Phone.Number` e `Phone.IsPrimary` definidos em `data-model.md` (FR-010a, FR-019, FR-020, **FR-021**, FR-022, FR-023a, FR-024, FR-027, SC-008)
- [ ] T048 [P] [US3] Teste unitário de `CreateCustomer` com telefones em `tests/CadastroCliente.Application.Tests/Customers/CreateCustomerPhonesTests.cs`: vários telefones sem principal recusado, número em formato inválido recusado, número duplicado recusado, nome do aplicativo ausente para `Other` recusado e cliente sem telefones aceito — cobre os campos `Phone.Number`, `Phone.IsPrimary` e `PhoneMessagingApp.OtherAppName` definidos em `data-model.md` (FR-019, FR-020, FR-023, FR-024, FR-026)

### Testes de integração para a História 3 ⚠️ (antes da implementação)

- [ ] T049 [P] [US3] Teste de integração de persistência de `Phone`/`PhoneMessagingApp` em `tests/CadastroCliente.Infrastructure.Tests/Persistence/PhonePersistenceTests.cs` via `PostgresFixture` (depende de T010): `phones.number` é `varchar(11) NOT NULL` e guarda apenas a forma normalizada, índice único composto (`customer_id`, `number`), ausência de colunas `created_at`/`updated_at` nas tabelas `phones` e `phone_messaging_apps` (Princípio VII) e gravação do cliente com telefones e apps em uma única transação — cobre os campos `Phone.Number` e `PhoneMessagingApp.OtherAppName` definidos em `data-model.md` (FR-010a, FR-023a, FR-024)
- [ ] T050 [P] [US3] Teste de contrato/integração de `POST /api/customers` com telefones em `tests/CadastroCliente.Api.Tests/Customers/CreateCustomerPhonesContractTests.cs` via `ApiTestFixture` (depende de T011): `201` com vários telefones e apps; `422` com as chaves `phones` (sem principal ou número duplicado), `phones[i].number` (forma normalizada sem 10 ou 11 dígitos, ou DDD fora de 11..99) e `phones[i].messagingApps[j].otherAppName`, conforme `contracts/clientes-api.md` (FR-020, FR-023, FR-024, FR-026)

### Implementação para a História 3

- [ ] T051 [P] [US3] Implementar a entidade `Phone` em `src/CadastroCliente.Domain/Phones/Phone.cs`, sem campos de auditoria (Princípio VII) — campos `Phone.Id`, `Phone.CustomerId`, `Phone.Number` e `Phone.IsPrimary` em `data-model.md` (FR-023, FR-023a)
- [ ] T052 [P] [US3] Implementar `PhoneMessagingApp` e o enum `MessagingApp` (`WhatsApp`, `Telegram`, `Other`) em `src/CadastroCliente.Domain/Phones/PhoneMessagingApp.cs`, sem campos de auditoria — campos `PhoneMessagingApp.Id`, `PhoneMessagingApp.PhoneId`, `PhoneMessagingApp.App` e `PhoneMessagingApp.OtherAppName` em `data-model.md` (FR-025, FR-026, Princípio VII)
- [ ] T053 [US3] Estender o agregado `Customer` com a coleção `Phones` e seus invariantes em `src/CadastroCliente.Domain/Customers/Customer.cs` (depende de T051, T052), marcando a alteração do agregado a cada inclusão/remoção de telefone, inclusive a promoção automática do telefone único a principal (FR-010a, FR-019, FR-020, **FR-021**, FR-022, FR-024, FR-027, SC-008)
- [ ] T054 [US3] Adicionar `PhoneConfiguration` e `PhoneMessagingAppConfiguration` em `src/CadastroCliente.Infrastructure/Persistence/Configurations/` e a migration das tabelas `phones` e `phone_messaging_apps` com o índice único composto (`customer_id`, `number`) em `src/CadastroCliente.Infrastructure/Persistence/Migrations/` (depende de T053) — campos `Phone.Number` (11), `Phone.IsPrimary`, `PhoneMessagingApp.App` e `PhoneMessagingApp.OtherAppName` (100) em `data-model.md` (FR-023a, FR-024, FR-026)
- [ ] T055 [US3] Estender `CreateCustomer` para validar e persistir telefones e aplicativos em `src/CadastroCliente.Application/Customers/CreateCustomer.cs` (depende de T053) (FR-019, FR-020, FR-023, FR-024, FR-025, FR-026)
- [ ] T056 [US3] Estender os DTOs de cliente e o `CustomersController` para os erros indexados de telefone (`phones`, `phones[i].number`, `phones[i].messagingApps[j].otherAppName`) em `src/CadastroCliente.Api/Contracts/CustomerRequests.cs` e `src/CadastroCliente.Api/Controllers/CustomersController.cs` (depende de T055) (FR-020, FR-023, FR-024, FR-026, Princípio VI)
- [ ] T057 [US3] Estender `GetCustomer` para incluir telefones e aplicativos com a indicação de principal em `src/CadastroCliente.Application/Customers/GetCustomer.cs` (depende de T053) (FR-045, FR-046)
- [ ] T058 [US3] Implementar a seção de telefones no formulário em `src/CadastroCliente.Web/Components/Pages/CustomerForm.razor` (depende de T030, T056): adicionar/remover telefone, escolher o principal, marcar os aplicativos e informar o nome do aplicativo "outro", refletindo a sinalização devolvida pela Api (FR-019 a FR-027, Princípio II)
- [ ] T059 [US3] Exibir os telefones com a marcação de principal apenas no item principal e os aplicativos de cada número em `src/CadastroCliente.Web/Components/Pages/CustomerDetail.razor` (depende de T043, T057) (FR-025, FR-045, FR-046)

**Checkpoint**: Histórias 1, 2 e 3 funcionais independentemente

---

## Phase 6: User Story 4 - Registrar vários endereços validados do cliente (Priority: P4)

**Goal**: vários endereços por cliente, exatamente um principal, validados contra o **serviço oficial de consulta de CEP (ViaCEP), única fonte externa (FR-032a)**, no momento da inclusão na tela e revalidados pela Api no salvamento como fonte da verdade (FR-028 a FR-040c)

**Independent Test**: cadastrar um cliente com dois endereços, um principal; confirmar que um CEP válido inclui o endereço já validado, que um CEP inexistente é recusado na inclusão sem afetar o restante do preenchimento, e que na consulta os dois endereços aparecem com a marcação de principal só no item marcado

### Testes unitários para a História 4 ⚠️ (antes da implementação)

- [ ] T060 [P] [US4] Teste unitário da entidade `Address` em `tests/CadastroCliente.Domain.Tests/Addresses/AddressTests.cs`: formato de CEP validado localmente, número exigido exceto quando `HasNoNumber` é verdadeiro, logradouro e bairro obrigatórios inclusive quando preenchidos manualmente no caso do CEP geral de localidade (FR-037b), complemento opcional e código IBGE obrigatório — cobre os campos `Address.ZipCode`, `Address.Street`, `Address.District`, `Address.Number`, `Address.HasNoNumber`, `Address.Complement` e `Address.CityIbgeCode` definidos em `data-model.md` (FR-032, FR-033, FR-037b, FR-039)
- [ ] T061 [P] [US4] Teste unitário dos invariantes de endereço no agregado em `tests/CadastroCliente.Domain.Tests/Customers/CustomerAddressesTests.cs`: endereço único vira principal automaticamente, marcar outro como principal remove a marcação anterior, remoção do principal volta a exigir a marcação, lista vazia permitida, e alteração da coleção marca o `UpdatedAt` da raiz — cobre o campo `Address.IsPrimary` definido em `data-model.md` (FR-010a, FR-028, FR-029, **FR-030**, FR-031, FR-040, SC-008)
- [ ] T062 [P] [US4] Teste unitário do caso de uso `ResolveAddress` em `tests/CadastroCliente.Application.Tests/Addresses/ResolveAddressTests.cs` com `HttpMessageHandler` fake do ViaCEP: **uma única chamada externa** resolve logradouro, bairro, município, UF e código IBGE, sem nenhuma consulta à API do IBGE (FR-032a); CEP com formato inválido não chega a consultar a fonte externa (FR-039); CEP não encontrado (`{"erro": true}`) recusado (FR-034); resposta com o campo `ibge` **ausente, nulo ou vazio** classificada como **indisponibilidade da fonte oficial**, nunca como dado inválido, e o endereço nunca resolvido sem o código (FR-032, FR-038; research.md seção 3.1); divergência entre município, UF **ou código IBGE** recebidos do corpo do `POST` e os devolvidos pelo serviço de CEP classificada como **dado inválido** (FR-036); logradouro e/ou bairro devolvidos vazios **não** invalidam a resolução, que continua bem-sucedida (FR-037b; research.md seção 2.1); timeout de 5s, erro de rede e HTTP 5xx classificados como indisponibilidade, enquanto resposta entre 2s e 5s é aceita normalmente (FR-038) — cobre os campos `Address.City`, `Address.State` e `Address.CityIbgeCode` definidos em `data-model.md`
- [ ] T063 [P] [US4] Teste unitário de `CreateCustomer` com endereços em `tests/CadastroCliente.Application.Tests/Customers/CreateCustomerAddressesTests.cs`: todos os endereços recebidos são revalidados mesmo tendo sido aprovados na inclusão (FR-040c); falha de qualquer um recusa o salvamento por inteiro identificando o índice do endereço; dado inválido (divergência de município/UF/código IBGE — FR-036) e indisponibilidade (falha do serviço de CEP ou ausência do código IBGE — FR-032, FR-038) são distinguidos; vários endereços sem principal recusado (FR-029); cliente sem endereços aceito (FR-028) — cobre os campos `Address.ZipCode`, `Address.City`, `Address.State`, `Address.CityIbgeCode` e `Address.IsPrimary` definidos em `data-model.md`

### Testes de integração para a História 4 ⚠️ (antes da implementação)

- [ ] T064 [P] [US4] Teste de integração de persistência de `Address` em `tests/CadastroCliente.Infrastructure.Tests/Persistence/AddressPersistenceTests.cs` via `PostgresFixture` (depende de T010): `addresses.city_ibge_code` é `varchar(7) NOT NULL` e a tentativa de gravar endereço sem o código falha no banco; comprimentos canônicos de `street`/`district`/`complement` (100) e `number` (10); ausência de colunas `created_at`/`updated_at` na tabela `addresses` (Princípio VII) — cobre os campos `Address.CityIbgeCode`, `Address.Street`, `Address.District`, `Address.Complement` e `Address.Number` definidos em `data-model.md` (FR-008a, FR-010a, FR-032, SC-007)
- [ ] T065 [P] [US4] Teste de contrato/integração de `GET /api/addresses/zip-code/{zipCode}` em `tests/CadastroCliente.Api.Tests/Addresses/ZipCodeLookupContractTests.cs` via `ApiTestFixture` com o `HttpMessageHandler` fake do ViaCEP (depende de T011): `200` com `zipCode`/`street`/`district`/`city`/`state` e **sem** código IBGE no corpo (FR-032, FR-037); `200` com `street` e/ou `district` como string **vazia** quando a fonte devolve o CEP geral de localidade, sem alterar o status nem recusar o endereço (FR-037b); `422` restrito ao formato de CEP inválido, sem nenhuma chamada externa (FR-039); `404` para CEP não encontrado (FR-034); `503` tanto para indisponibilidade do serviço de CEP (timeout de 5s, rede, HTTP 5xx) quanto para resposta sem o campo `ibge` (FR-032, FR-038); ausência das chaves `city`/`state` em `errors`, pois o endpoint não recebe município/UF — eles não são editáveis na tela (FR-037a); e **nenhuma** requisição a qualquer host do IBGE em todos os cenários (FR-032a, `contracts/clientes-api.md`)
- [ ] T066 [P] [US4] Teste de contrato/integração de `POST /api/customers` com endereços em `tests/CadastroCliente.Api.Tests/Customers/CreateCustomerAddressesContractTests.cs` via `ApiTestFixture` com o `HttpMessageHandler` fake do ViaCEP (depende de T011): `201` com vários endereços revalidados, com o código IBGE gravado a partir do campo `ibge` da mesma resposta (FR-032a, FR-040c); `422` com chaves indexadas `addresses[i].zipCode` (CEP não encontrado — FR-034), `addresses[i].city`/`addresses[i].state` (divergência de município, UF ou código IBGE, reportada nessas chaves por `cityIbgeCode` não existir no contrato — FR-036) e `addresses` (sem principal — FR-029); `422` com `addresses[i].street`, `addresses[i].district` e `addresses[i].complement` acima de 100 caracteres e `addresses[i].number` acima de 10, validados na borda da Api e não apenas pela UI (FR-008a, Princípio VI); `422` em `addresses[i].street`/`addresses[i].district` quando ausentes ou vazios, inclusive no caso do CEP geral de localidade (FR-032, FR-037b); `422` em `addresses[i].number` quando o número está ausente e `hasNoNumber` é falso, e `201` quando ausente com `hasNoNumber` verdadeiro (FR-033); `503` com `extensions.failedAddressIndex` para falha do serviço de CEP **e** para resposta sem o campo `ibge` (FR-032, FR-038); nenhum cliente registrado em caso de falha de qualquer endereço, inclusive quando o endereço foi aprovado na inclusão e passou a falhar até o salvamento (cenário 12 da História 4); e nenhuma resposta contendo o código IBGE (FR-032, FR-040c)

### Implementação para a História 4

- [ ] T067 [P] [US4] Implementar a entidade `Address` em `src/CadastroCliente.Domain/Addresses/Address.cs`, sem campos de auditoria (Princípio VII) — campos `Address.Id`, `Address.CustomerId`, `Address.ZipCode`, `Address.Street`, `Address.Number`, `Address.HasNoNumber`, `Address.Complement`, `Address.District`, `Address.City`, `Address.State`, `Address.CityIbgeCode` e `Address.IsPrimary` em `data-model.md` (FR-032, FR-033, FR-037b)
- [ ] T068 [US4] Estender o agregado `Customer` com a coleção `Addresses` e seus invariantes em `src/CadastroCliente.Domain/Customers/Customer.cs` (depende de T067), marcando a alteração do agregado a cada inclusão/remoção de endereço, inclusive a promoção automática do endereço único a principal (FR-010a, FR-028, FR-029, **FR-030**, FR-031, FR-040, SC-008)
- [ ] T069 [US4] Implementar `ViaCepClient` em `src/CadastroCliente.Infrastructure/ExternalServices/ViaCepClient.cs` **e ligá-lo ao `HttpClient` nomeado `"viacep"` registrado em T005** — `AddHttpClient<ViaCepClient>("viacep")` em `src/CadastroCliente.Infrastructure/DependencyInjection.cs`, herdando `BaseAddress` e o timeout de 5s já configurados, sem redefini-los aqui (esta é a primeira tarefa em que o tipo existe, logo a primeira que pode fazer o registro tipado): lê `logradouro`, `bairro`, `localidade`, `uf` e `ibge` da **mesma resposta**, trata `{"erro": true}` como CEP não encontrado, devolve logradouro/bairro exatamente como vieram (inclusive vazios) e sinaliza como indisponibilidade a ausência do campo `ibge`, o timeout, a falha de rede e o HTTP 5xx — **única integração externa da feature**, sem nenhum cliente de IBGE (research.md seções 2, 2.1, 3 e 3.1) (FR-032, FR-032a, FR-034, FR-037, FR-037b, FR-038)
- [ ] T070 [US4] Implementar o caso de uso `ResolveAddress` em `src/CadastroCliente.Application/Addresses/ResolveAddress.cs` (depende de T069), único ponto da resolução CEP → logradouro/bairro/município/UF/código IBGE em **uma única chamada**, reutilizado pelo lookup de inclusão (FR-040a) e pela revalidação do `POST` (FR-040c), classificando dado inválido (422, divergência de município/UF/código IBGE recebidos do corpo — FR-036) e indisponibilidade (503, falha do serviço de CEP ou ausência do código IBGE — FR-038) conforme research.md seção 4 — campos `Address.City`, `Address.State` e `Address.CityIbgeCode` em `data-model.md` (FR-032, FR-032a, FR-034, FR-036, FR-038, FR-039)
- [ ] T071 [US4] Adicionar `AddressConfiguration` em `src/CadastroCliente.Infrastructure/Persistence/Configurations/AddressConfiguration.cs` e a migration da tabela `addresses` com `city_ibge_code varchar(7) NOT NULL` em `src/CadastroCliente.Infrastructure/Persistence/Migrations/` (depende de T068) — campos `Address.ZipCode` (8), `Address.Street` (100), `Address.Number` (10), `Address.Complement` (100), `Address.District` (100), `Address.City` (100), `Address.State` (2) e `Address.CityIbgeCode` (7) em `data-model.md` (FR-008a, FR-032, SC-007)
- [ ] T072 [US4] Estender `CreateCustomer` para revalidar **todos** os endereços recebidos via `ResolveAddress` antes de qualquer gravação, de forma tudo-ou-nada e identificando o índice do endereço que falhou, em `src/CadastroCliente.Application/Customers/CreateCustomer.cs` (depende de T068, T070) (FR-032, FR-036, FR-038, FR-040c, SC-007)
- [ ] T073 [US4] Implementar `AddressesController` com `GET /api/addresses/zip-code/{zipCode}` em `src/CadastroCliente.Api/Controllers/AddressesController.cs` (depende de T070), **sem query params** de município/UF — o CEP da rota é a única entrada, pois esses campos não são editáveis na tela (FR-037a) — e sem expor o código IBGE na resposta, devolvendo `street`/`district` exatamente como a fonte oficial os retornou, inclusive vazios (FR-032, FR-034, FR-037, FR-037b, FR-038, FR-039, FR-040a), conforme `contracts/clientes-api.md`
- [ ] T074 [US4] Estender os DTOs de cliente e o `CustomersController` para os erros indexados de endereço (`addresses`, `addresses[i].zipCode`/`city`/`state`/`street`/`district`/`complement`/`number`) e para o `503` com `extensions.failedAddressIndex`, validando na borda os limites e a obrigatoriedade dos campos `Address.Street` (100), `Address.District` (100), `Address.Complement` (100) e `Address.Number` (10) definidos em `data-model.md` e garantindo que o campo `Address.CityIbgeCode` nunca apareça na resposta, em `src/CadastroCliente.Api/Contracts/CustomerRequests.cs` e `src/CadastroCliente.Api/Controllers/CustomersController.cs` (depende de T072) (FR-008a, FR-029, FR-032, FR-033, FR-036, FR-037b, FR-038, FR-040c, Princípio VI)
- [ ] T075 [US4] Estender `GetCustomer` para incluir endereços com a indicação de principal, sem o campo `Address.CityIbgeCode` definido em `data-model.md`, em `src/CadastroCliente.Application/Customers/GetCustomer.cs` (depende de T068) (FR-032, FR-045, FR-046)
- [ ] T076 [US4] Implementar a seção de endereços no formulário em `src/CadastroCliente.Web/Components/Pages/CustomerForm.razor` (depende de T058, T073): a inclusão do endereço chama o lookup de CEP e só adiciona à lista quando a resposta é `200`, exibindo logradouro, bairro, município e UF para conferência, com município e UF em modo **somente leitura** (FR-037, FR-037a); logradouro e bairro devolvidos **vazios** aparecem em branco e **editáveis** para preenchimento manual, e devolvidos preenchidos aparecem somente para conferência (FR-037b; research.md seção 2.1); em `404`/`422`/`503` o endereço não entra na lista e o motivo é exibido junto ao campo, sem afetar os endereços já incluídos nem o restante do preenchimento (FR-038, FR-040a); permite escolher o principal e remover endereços (FR-028 a FR-031, FR-040); ao salvar, envia apenas os endereços aprovados na inclusão (FR-040b) e reflete a recusa indexada da revalidação preservando os dados na tela (FR-017, FR-040c); o código IBGE não aparece em nenhum campo (FR-032)
- [ ] T077 [US4] Aplicar em `src/CadastroCliente.Web/Components/Pages/CustomerForm.razor` (depende de T076) o limite de digitação (`maxlength`) dos campos de endereço, impedindo digitar além do limite em vez de recusar na inclusão: `Address.Street` (100), `Address.Complement` (100), `Address.District` (100) e `Address.Number` (10), conforme definidos em `data-model.md`; os campos de município e UF não recebem limite de digitação por serem somente leitura (FR-008a, FR-037a)
- [ ] T078 [US4] Implementar em `src/CadastroCliente.Web/Components/Pages/CustomerForm.razor` (depende de T076) o controle "não possui número" do endereço, vinculado ao campo `Address.HasNoNumber` definido em `data-model.md`: ao marcá-lo, o campo número deixa de ser exigido na inclusão e para de ser sinalizado como obrigatório (desabilitado/limpo), e o endereço é enviado com `hasNoNumber` verdadeiro; ao desmarcá-lo, o número volta a ser exigido — espelho antecipado da regra do `POST`, registrado na "Nota de espelho antecipado" de `plan.md` (FR-016, FR-033, cenário 8 da História 4, Princípio II)
- [ ] T079 [US4] Exibir os endereços com a marcação de principal apenas no item principal em `src/CadastroCliente.Web/Components/Pages/CustomerDetail.razor` (depende de T059, T075) (FR-045, FR-046)

**Checkpoint**: todas as histórias funcionais independentemente

---

## Phase 7: Polish & Cross-Cutting Concerns

**Purpose**: verificação final de conformidade com a Constituição e com a spec

**Nota sobre desempenho**: SC-004, SC-005 e SC-010 estão **fora da verificação automatizada desta feature** por decisão explícita registrada em `spec.md` ("Nota sobre os critérios de desempenho"). Nenhuma tarefa de teste de carga, benchmark ou concorrência é entregue aqui; os índices GIN de trigrama (T037) e o timeout de 5s (T005) atendem ao desenho, não a uma medição.

- [ ] T080 [P] Executar `dotnet test` na raiz da solução `CadastroClienteSDD.sln` e confirmar que toda regra de negócio de Domain/Application tem teste unitário correspondente, que os testes de integração usam as fixtures de Testcontainers (T010, T011) com `postgres:18` real e que nenhum teste usa EF Core InMemory ou FluentAssertions (Princípio IV)
- [ ] T081 [P] Executar os cenários de validação manual das quatro histórias descritos em `specs/001-cadastro-clientes/quickstart.md`, cobrindo explicitamente os comportamentos de tela não cobertos por teste automatizado: limite de digitação dos campos do cliente e do endereço (T030, T077 — FR-008, FR-008a), controle "não possui número" (T078 — FR-033), bloqueio do botão salvar durante o envio (T031 — FR-011), modal de auditoria (T045 — FR-048b) e o caso do CEP geral de localidade com logradouro/bairro editáveis (T076 — FR-037b); exercita também SC-001, SC-003 e SC-009 — **SC-002 depende de teste de usabilidade com usuários reais e fica fora dos entregáveis desta feature**, pois um roteiro manual executado por quem implementa não produz a medição que o critério define
- [ ] T082 [P] Executar as consultas SQL de conformidade de `specs/001-cadastro-clientes/quickstart.md` (ausência de auditoria em entidades filhas, auditoria completa em `customers`, documento normalizado e coerente com `person_type`, comprimentos canônicos de `addresses.street`/`district`/`complement`/`number` e `phones.number`, nenhum endereço sem `city_ibge_code` com 7 dígitos, exatamente um principal por cliente em `addresses`/`phones`) — FR-003, FR-003b, FR-004a, FR-008a, FR-032, SC-007, SC-008, Princípio VII
- [ ] T083 Revisar `src/CadastroCliente.Domain/` e `src/CadastroCliente.Application/` quanto a SOLID/Clean Code (Princípio III) e confirmar que nenhuma regra de negócio está em `src/CadastroCliente.Api/Controllers/` nem em `src/CadastroCliente.Web/` (Princípio II), que todos os caminhos de erro devolvem `ProblemDetails` (Princípio VI) e que o ViaCEP é a única integração externa do código, sem nenhum cliente HTTP da API do IBGE (FR-032a, Princípio V)

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: sem dependências
- **Foundational (Phase 2)**: depende do Setup — BLOQUEIA todas as histórias
- **User Story 1 (Phase 3)**: depende apenas do Foundational
- **User Story 2 (Phase 4)**: depende do Foundational; reaproveita o `CustomersController` criado na US1, mas a consulta é testável de forma independente
- **User Story 3 (Phase 5)**: depende do Foundational e estende o agregado `Customer` e o fluxo de criação da US1 (telefones vão no mesmo `POST /api/customers`)
- **User Story 4 (Phase 6)**: depende do Foundational e estende o agregado `Customer` e o fluxo de criação da US1; é a mais complexa e a última na ordem de prioridade
- **Polish (Phase 7)**: depende de todas as histórias desejadas estarem completas

### Dependências de fixture

- `PostgresFixture` (T010) → T012, T022, T034, T049, T064
- `ApiTestFixture` (T011) → T023, T035, T036, T050, T065, T066

### Dependências do cliente HTTP do ViaCEP

- T005 (cliente **nomeado** `"viacep"`: `BaseAddress` + timeout de 5s) → T011 (substituição do handler primário nos testes da Api) e T069 (registro **tipado** `AddHttpClient<ViaCepClient>("viacep")`)
- T069 é a primeira tarefa em que o tipo `ViaCepClient` existe; nenhuma tarefa anterior o referencia

### Within Each User Story

- Testes unitários e de integração são escritos e devem falhar **antes** da implementação correspondente (Princípio IV)
- Value objects e entidades antes dos casos de uso
- Casos de uso antes dos controllers
- Controllers antes das páginas Web que os consomem
- Migrations depois da configuração EF Core correspondente
- Comportamentos de tela (T031, T077, T078) depois da página/seção que os hospeda

### Parallel Opportunities

- Tarefas de Setup marcadas [P] podem rodar em paralelo
- As duas fixtures de Testcontainers (T010 e T011) podem ser criadas em paralelo — projetos de teste distintos
- Os testes [P] de uma mesma fase podem ser escritos em paralelo (arquivos distintos)
- `PersonType` (T013) e `Email` (T014) em paralelo; `Document` (T015) depende de `PersonType`
- `Phone`/`PhoneMessagingApp` (T051/T052) e `Address` (T067) podem ser implementados em paralelo entre histórias diferentes, desde que as extensões do agregado `Customer` (T053, T068) sejam serializadas
- US3 e US4 podem ser tocadas por pessoas diferentes após o Foundational, coordenando as edições a `Customer.cs`, `CreateCustomer.cs`, `CustomersController.cs` e `CustomerForm.razor`
- T031, T077 e T078 tocam o mesmo arquivo (`CustomerForm.razor`) e **não** são paralelizáveis entre si nem com T030/T058/T076
- Com uma única integração externa (FR-032a), há **um** cliente HTTP a implementar na US4 (T069) — não há mais par de clientes externos a paralelizar

---

## Parallel Example: User Story 1

```bash
# Testes da História 1, escritos em paralelo antes da implementação:
Task: "Teste unitário CreateCustomer em tests/CadastroCliente.Application.Tests/Customers/CreateCustomerTests.cs"
Task: "Teste de integração CustomerRepository em tests/CadastroCliente.Infrastructure.Tests/Persistence/CustomerRepositoryTests.cs"
Task: "Teste de contrato POST /api/customers em tests/CadastroCliente.Api.Tests/Customers/CreateCustomerContractTests.cs"
```

---

## Implementation Strategy

### MVP First (User Story 1 Only)

1. Completar Phase 1 (Setup) e Phase 2 (Foundational), incluindo as duas fixtures de Testcontainers
2. Completar Phase 3 (User Story 1)
3. **PARAR e VALIDAR**: testar a História 1 isoladamente (cadastro de pessoa física e jurídica, com sinalização de erros, recusa por duplicidade e botão salvar bloqueado durante o envio)
4. Esse é o MVP: cadastro de cliente com tipo de pessoa, nome, documento, e-mail e data opcional

### Incremental Delivery

1. Setup + Foundational → base pronta
2. US1 (cadastro) → testar isoladamente → MVP
3. US2 (consulta + modal de auditoria) → testar isoladamente
4. US3 (telefones) → testar isoladamente
5. US4 (endereços validados) → testar isoladamente
6. Cada história soma valor sem quebrar as anteriores
