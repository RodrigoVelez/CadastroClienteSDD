---
description: "Task list for feature implementation"
---

# Tasks: Cadastro de Clientes

**Input**: Design documents from `/specs/001-cadastro-clientes/`

**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/clientes-api.md, quickstart.md, `.specify/memory/constitution.md` (v2.0.0)

**Tests**: INCLUÍDOS por exigência do Princípio IV da Constituição. Toda regra de negócio em Domain/Application tem teste unitário em xUnit (asserções nativas, FluentAssertions PROIBIDA) e todo acesso a dados tem teste de integração com PostgreSQL 18 real via Testcontainers (EF Core InMemory PROIBIDO). Em cada fase, as tarefas de teste aparecem **antes** das tarefas de implementação correspondentes e devem ser escritas e falhar antes de a implementação existir. ViaCEP/IBGE são isolados por `HttpMessageHandler` fake (research.md seção 7) e as datas de auditoria verificadas com `FakeTimeProvider` (research.md seção 9).

**Organization**: Tarefas agrupadas por história de usuário (spec.md), em ordem de prioridade (P1 → P4), para permitir implementação e teste independentes de cada uma.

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

- [ ] T001 Criar `CadastroClienteSDD.sln` na raiz com os 5 projetos de `src/` (`CadastroCliente.Domain`, `CadastroCliente.Application`, `CadastroCliente.Infrastructure`, `CadastroCliente.Api`, `CadastroCliente.Web`) e os 4 projetos de `tests/` (`CadastroCliente.Domain.Tests`, `CadastroCliente.Application.Tests`, `CadastroCliente.Infrastructure.Tests`, `CadastroCliente.Api.Tests`), em .NET 10/C# 14, com referências de projeto respeitando a direção de dependência do Princípio II (Api → Application/Infrastructure; Infrastructure/Application → Domain; Web sem referência a Domain/Application/Infrastructure, consumindo a Api só por HTTP)
- [ ] T002 [P] Adicionar pacotes NuGet de produção: `Microsoft.EntityFrameworkCore` e `Npgsql.EntityFrameworkCore.PostgreSQL` em `src/CadastroCliente.Infrastructure/CadastroCliente.Infrastructure.csproj`; ASP.NET Core Web API em `src/CadastroCliente.Api/CadastroCliente.Api.csproj`; Blazor em `src/CadastroCliente.Web/CadastroCliente.Web.csproj`
- [ ] T003 [P] Adicionar pacotes NuGet de teste nos 4 projetos de `tests/`: `xunit` e `xunit.runner.visualstudio` (sem FluentAssertions — Princípio IV); `Testcontainers.PostgreSql` em `tests/CadastroCliente.Infrastructure.Tests` e `tests/CadastroCliente.Api.Tests`; `Microsoft.AspNetCore.Mvc.Testing` em `tests/CadastroCliente.Api.Tests`; `Microsoft.Extensions.TimeProvider.Testing` em `tests/CadastroCliente.Domain.Tests` e `tests/CadastroCliente.Application.Tests`
- [ ] T004 Configurar a connection string do PostgreSQL a partir de `.env`/variáveis de ambiente em `src/CadastroCliente.Api/appsettings.json` e no registro do `DbContext` em `src/CadastroCliente.Infrastructure/DependencyInjection.cs`, apontando para `localhost:5433` conforme o `docker-compose.yml` da raiz (research.md seção 1)
- [ ] T005 [P] Registrar `TimeProvider.System` e os `HttpClient` nomeados de ViaCEP e IBGE com `Timeout = 5s` em `src/CadastroCliente.Api/Program.cs` (research.md seções 4 e 9)

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: agregado `Customer` mínimo, persistência e contrato de erro, comuns a todas as histórias

**⚠️ CRITICAL**: nenhuma tarefa de história pode começar até esta fase estar concluída

### Testes unitários (Princípio IV — escritos e falhando antes da implementação)

- [ ] T006 [P] Teste unitário do value object `Document` em `tests/CadastroCliente.Domain.Tests/Customers/DocumentTests.cs`: normalização (remoção de `.`/`-`/`/`/espaços, letras para maiúsculas), CPF válido/inválido, CPF com letras recusado, CNPJ numérico válido/inválido, CNPJ alfanumérico válido/inválido, CNPJ com dígitos verificadores não numéricos recusado, caracteres repetidos recusados — conjunto de casos exigido por SC-006a; cobre o campo `Customer.Document` definido em `data-model.md` (FR-003, FR-003a, FR-003b, FR-004a)
- [ ] T007 [P] Teste unitário do value object `Email` (formato válido/inválido) em `tests/CadastroCliente.Domain.Tests/Customers/EmailTests.cs` — cobre o campo `Customer.Email` definido em `data-model.md` (FR-005)
- [ ] T008 [P] Teste unitário do enum `PersonType` e de sua seleção de regra de documento em `tests/CadastroCliente.Domain.Tests/Customers/PersonTypeTests.cs`: `NaturalPerson` exige CPF e `LegalPerson` exige CNPJ — cobre o campo `Customer.PersonType` definido em `data-model.md` (FR-001a, FR-003)
- [ ] T009 [P] Teste unitário do agregado `Customer` em `tests/CadastroCliente.Domain.Tests/Customers/CustomerTests.cs`: criação preenche `CreatedAt` em UTC a partir do `TimeProvider` injetado (`FakeTimeProvider`) e deixa `UpdatedAt` nulo; o método de marcação de alteração atualiza `UpdatedAt` para instante igual ou posterior a `CreatedAt`; nome só com espaços é tratado como vazio; data futura recusada — cobre os campos `Customer.Id`, `Customer.Name`, `Customer.BirthOrFoundationDate`, `Customer.CreatedAt` e `Customer.UpdatedAt` definidos em `data-model.md` (FR-006, FR-007, FR-009, FR-010, FR-010a, Princípio VII)

### Testes de integração (Princípio IV — banco real em container)

- [ ] T010 [P] Fixture compartilhada de Testcontainers (`postgres:18`) que aplica as migrations do EF Core antes da suíte em `tests/CadastroCliente.Infrastructure.Tests/PostgresFixture.cs` (research.md seção 7)
- [ ] T011 Teste de integração do mapeamento EF Core de `Customer` em `tests/CadastroCliente.Infrastructure.Tests/Persistence/CustomerPersistenceTests.cs` (depende de T010): `customers.document` é `varchar(14) NOT NULL` com índice único global aos dois tipos; `customers.person_type` é `char(1)` com `CHECK (person_type IN ('F','J'))` e o `ValueConverter` grava `'F'`/`'J'`; `created_at`/`updated_at` são `timestamp with time zone` com `updated_at` anulável; inexistência de colunas `cpf`/`cnpj` — cobre os campos `Customer.Document`, `Customer.PersonType`, `Customer.CreatedAt` e `Customer.UpdatedAt` definidos em `data-model.md`

### Implementação

- [ ] T012 [P] Implementar enum `PersonType` (`NaturalPerson`, `LegalPerson`) em `src/CadastroCliente.Domain/Customers/PersonType.cs` — campo `Customer.PersonType` em `data-model.md`
- [ ] T013 [P] Implementar value object `Email` em `src/CadastroCliente.Domain/Customers/Email.cs` — campo `Customer.Email` em `data-model.md`
- [ ] T014 Implementar value object `Document` com `Document.Create(string raw, PersonType personType)` em `src/CadastroCliente.Domain/Customers/Document.cs`, com uma única conta de módulo 11 para os dois formatos de CNPJ (research.md seção 5.1) e depende de T012 — campo `Customer.Document` em `data-model.md`
- [ ] T015 Implementar o agregado raiz `Customer` em `src/CadastroCliente.Domain/Customers/Customer.cs` (depende de T013, T014), com auditoria preenchida via `TimeProvider` injetado e método de domínio que marca alteração do agregado — campos `Customer.Id`, `Customer.PersonType`, `Customer.Name`, `Customer.Document`, `Customer.Email`, `Customer.BirthOrFoundationDate`, `Customer.CreatedAt` e `Customer.UpdatedAt` em `data-model.md`
- [ ] T016 Implementar `CadastroClienteDbContext` em `src/CadastroCliente.Infrastructure/Persistence/CadastroClienteDbContext.cs` e `CustomerConfiguration` em `src/CadastroCliente.Infrastructure/Persistence/Configurations/CustomerConfiguration.cs` (depende de T015), com o `ValueConverter` `PersonType` ↔ `'F'`/`'J'` (research.md seção 5) — campos `Customer.PersonType`, `Customer.Name`, `Customer.Document`, `Customer.Email`, `Customer.CreatedAt` e `Customer.UpdatedAt` em `data-model.md`
- [ ] T017 Criar a migration inicial do EF Core em `src/CadastroCliente.Infrastructure/Persistence/Migrations/` (depende de T016), com a tabela `customers`, o índice único sobre `document`, o `CHECK` de `person_type` e `created_at`/`updated_at` como `timestamp with time zone` — seção "Índices e constraints" de `data-model.md`
- [ ] T018 [P] Configurar o handler de exceções e a fábrica de `ProblemDetails` (RFC 7807) em `src/CadastroCliente.Api/Program.cs`, sem vazar detalhes de infraestrutura nas respostas (Princípio VI)
- [ ] T019 [P] Implementar o serviço HTTP tipado base da Web em `src/CadastroCliente.Web/Services/CadastroClienteApiClient.cs`, com leitura de `ProblemDetails` para alimentar a sinalização visual dos campos

**Checkpoint**: fundação pronta — as histórias de usuário podem começar

---

## Phase 3: User Story 1 - Cadastrar um cliente pela tela web (Priority: P1) 🎯 MVP

**Goal**: o usuário escolhe pessoa física ou jurídica, preenche nome, documento, e-mail e data (opcional) e salva, com sinalização clara de todos os campos faltantes ou inválidos (FR-001 a FR-018)

**Independent Test**: abrir a tela de cadastro, cadastrar um cliente como pessoa física e outro como pessoa jurídica (CNPJ numérico e alfanumérico) e confirmar o registro; separadamente, tentar salvar com campos vazios, documento inválido, e-mail inválido, data futura e documento duplicado (inclusive em caixa diferente) e conferir a sinalização e as mensagens na própria tela

### Testes unitários para a História 1 ⚠️ (antes da implementação)

- [ ] T020 [P] [US1] Teste unitário do caso de uso `CreateCustomer` em `tests/CadastroCliente.Application.Tests/Customers/CreateCustomerTests.cs` com repositório fake e `FakeTimeProvider`: campos obrigatórios ausentes, nome só com espaços, documento inválido para o tipo, e-mail inválido, data futura, documento duplicado traduzido para resultado de negócio (sem vazar exceção do provider), e salvar duas vezes o mesmo preenchimento registra um único cliente — cobre os campos `Customer.Name`, `Customer.Document`, `Customer.Email` e `Customer.BirthOrFoundationDate` definidos em `data-model.md` (FR-002 a FR-007, FR-011)

### Testes de integração para a História 1 ⚠️ (antes da implementação)

- [ ] T021 [P] [US1] Teste de integração de `CustomerRepository` em `tests/CadastroCliente.Infrastructure.Tests/Persistence/CustomerRepositoryTests.cs` via Testcontainers: persistência e recuperação do cliente, e violação do índice único de `document` sob inserções concorrentes do mesmo documento resultando em exatamente um cliente (SC-006), inclusive para o mesmo CNPJ alfanumérico em caixas diferentes — cobre o campo `Customer.Document` definido em `data-model.md` (FR-004, FR-004a)
- [ ] T022 [P] [US1] Teste de contrato/integração de `POST /api/customers` em `tests/CadastroCliente.Api.Tests/Customers/CreateCustomerContractTests.cs` via `WebApplicationFactory` + Testcontainers: `201` com `Location` para pessoa física e para pessoa jurídica (CNPJ numérico e alfanumérico); `422` com `ProblemDetails` e chaves `name`, `document`, `email`, `birthOrFoundationDate`, `personType`, com todas as chaves inválidas presentes na mesma resposta (FR-015); `409` para documento já cadastrado; e requisição com `createdAt`/`updatedAt` no corpo tem esses valores ignorados (Princípio VII)

### Implementação para a História 1

- [ ] T023 [P] [US1] Implementar `ICustomerRepository` em `src/CadastroCliente.Domain/Customers/ICustomerRepository.cs`
- [ ] T024 [US1] Implementar `CustomerRepository` (EF Core) em `src/CadastroCliente.Infrastructure/Persistence/CustomerRepository.cs` (depende de T016, T023), traduzindo a violação do índice único de `document` em resultado de negócio "documento já cadastrado" (research.md seção 6)
- [ ] T025 [US1] Implementar o caso de uso `CreateCustomer` em `src/CadastroCliente.Application/Customers/CreateCustomer.cs` (depende de T023), validando os campos `Customer.Name`, `Customer.Document`, `Customer.Email` e `Customer.BirthOrFoundationDate` conforme `data-model.md`
- [ ] T026 [US1] Implementar os DTOs de entrada/saída de cliente (sem declarar `createdAt`/`updatedAt` na entrada, Princípio VII) em `src/CadastroCliente.Api/Contracts/CustomerRequests.cs` e `src/CadastroCliente.Api/Contracts/CustomerResponses.cs`, conforme `contracts/clientes-api.md`
- [ ] T027 [US1] Implementar `CustomersController` com `POST /api/customers` em `src/CadastroCliente.Api/Controllers/CustomersController.cs` (depende de T018, T025, T026), apenas orquestrando HTTP e traduzindo o resultado do caso de uso em `201`/`422`/`409` com `ProblemDetails` (Princípio II)
- [ ] T028 [US1] Implementar a chamada de criação de cliente no cliente HTTP tipado em `src/CadastroCliente.Web/Services/CustomersApiClient.cs` (depende de T019, T027), mapeando as chaves de `errors` do `ProblemDetails` para os campos do formulário
- [ ] T029 [US1] Implementar a página de cadastro em `src/CadastroCliente.Web/Pages/CustomerForm.razor` (depende de T028): seletor de tipo de pessoa com pessoa física pré-selecionada (FR-001a), mapa estático de rótulos por tipo (research.md seção 11), preservação do documento digitado ao trocar o tipo (FR-001c), limite de digitação dos campos `Customer.Name` (200) e `Customer.Email` (254) conforme `data-model.md` (FR-008, FR-008a), sinalização simultânea de borda vermelha e mensagem por campo removida ao corrigir (FR-013 a FR-017) e confirmação na tela em caso de sucesso (FR-018)

**Checkpoint**: História 1 funcional e testável isoladamente — este é o MVP

---

## Phase 4: User Story 2 - Consultar e localizar clientes (Priority: P2)

**Goal**: listar clientes paginados em ordem alfabética, buscar por trecho de nome ou de documento em campo único, abrir o detalhe completo e consultar a modal de auditoria (FR-041 a FR-048b)

**Independent Test**: cadastrar clientes com nomes e documentos distintos (físicas e jurídicas) e verificar a listagem paginada com total, a busca por trecho de nome (acentuação/caixa diferentes), a busca por trecho de documento (com e sem pontuação), a união de resultados de nome e documento para o mesmo termo, a abertura do detalhe e a modal de auditoria

### Testes unitários para a História 2 ⚠️ (antes da implementação)

- [ ] T030 [P] [US2] Teste unitário do caso de uso `ListCustomers` em `tests/CadastroCliente.Application.Tests/Customers/ListCustomersTests.cs` com repositório fake: paginação com `pageSize` padrão 20 (FR-041), ordenação alfabética por nome, normalização do termo de busca para o formato do documento (sem pontuação, maiúsculas) antes de compor o predicado, ausência de qualquer detecção de tipo do termo (FR-042), total correto e página além da última devolvendo lista vazia — cobre os campos `Customer.Name` e `Customer.Document` definidos em `data-model.md` (FR-042a, FR-043, FR-044)
- [ ] T031 [P] [US2] Teste unitário do caso de uso `GetCustomer` em `tests/CadastroCliente.Application.Tests/Customers/GetCustomerTests.cs`: cliente inexistente resulta em "não encontrado"; o resultado traz o tipo de pessoa, o documento e a auditoria da raiz, e **não** traz o campo `Address.CityIbgeCode` definido em `data-model.md` (FR-032, FR-045)

### Testes de integração para a História 2 ⚠️ (antes da implementação)

- [ ] T032 [P] [US2] Teste de integração da busca em `tests/CadastroCliente.Infrastructure.Tests/Persistence/CustomerSearchTests.cs` via Testcontainers: `unaccent` e `pg_trgm` habilitadas, índices GIN de trigrama presentes sobre `lower(unaccent(name))` e sobre `document`, correspondência parcial de nome ignorando caixa e acentuação (`jose` encontra "José"), correspondência parcial de documento sobre a forma normalizada (`456.789` encontra o CPF correspondente) e união dos resultados para um termo que casa com o nome de um cliente e com o documento de outro — cobre os campos `Customer.Name` e `Customer.Document` definidos em `data-model.md` (FR-042, FR-042a, FR-043)
- [ ] T033 [P] [US2] Teste de contrato/integração de `GET /api/customers` em `tests/CadastroCliente.Api.Tests/Customers/ListCustomersContractTests.cs`: formato de resposta (`total`, `page`, `pageSize`, `items`), `pageSize` padrão 20, ordenação por `name`, busca única aplicada a nome e documento simultaneamente, `items: []` com `total: 0` sem erro e página além da última com o `total` real
- [ ] T034 [P] [US2] Teste de contrato/integração de `GET /api/customers/{id}` em `tests/CadastroCliente.Api.Tests/Customers/GetCustomerContractTests.cs`: `200` com os dados completos, `createdAt` em UTC com sufixo `Z` e `updatedAt: null`; `404` com `ProblemDetails` para id inexistente; a resposta não contém código IBGE nem campos de auditoria em endereços/telefones (FR-032, Princípio VII)

### Implementação para a História 2

- [ ] T035 [US2] Criar a migration que habilita as extensões `unaccent` e `pg_trgm` e cria os índices GIN de trigrama sobre `lower(unaccent(name))` e sobre `document` em `src/CadastroCliente.Infrastructure/Persistence/Migrations/` (depende de T017; research.md seções 1.1 e 1.2) — seção "Índices e constraints" de `data-model.md`
- [ ] T036 [US2] Implementar o caso de uso `ListCustomers` em `src/CadastroCliente.Application/Customers/ListCustomers.cs` (depende de T023), aplicando o termo simultaneamente aos campos `Customer.Name` e `Customer.Document` definidos em `data-model.md`, com `pageSize` padrão 20 (FR-041, FR-042, FR-042a, FR-043, FR-044)
- [ ] T037 [US2] Implementar o caso de uso `GetCustomer` em `src/CadastroCliente.Application/Customers/GetCustomer.cs` (depende de T023), projetando o cliente sem o campo `Address.CityIbgeCode` definido em `data-model.md` (FR-032, FR-045)
- [ ] T038 [US2] Implementar `GET /api/customers` e `GET /api/customers/{id}` em `src/CadastroCliente.Api/Controllers/CustomersController.cs` (depende de T036, T037), conforme `contracts/clientes-api.md`
- [ ] T039 [US2] Implementar a chamada de listagem/busca e de detalhe no cliente HTTP tipado em `src/CadastroCliente.Web/Services/CustomersApiClient.cs` (depende de T028, T038)
- [ ] T040 [US2] Implementar a página de listagem/busca com campo único, paginação e indicação própria de "nenhum resultado" em `src/CadastroCliente.Web/Pages/CustomerSearch.razor` (depende de T039) (FR-041, FR-044, FR-047)
- [ ] T041 [US2] Implementar a página de detalhe do cliente em `src/CadastroCliente.Web/Pages/CustomerDetail.razor` (depende de T039), exibindo o tipo de pessoa e o documento, e a marcação de principal exclusivamente no item marcado de cada lista (FR-045, FR-046)
- [ ] T042 [P] [US2] Implementar a formatação das datas de auditoria (UTC → `America/Sao_Paulo`, `dd/MM/yyyy HH:mm:ss`, `—` quando nulo) em `src/CadastroCliente.Web/Services/AuditDateFormatter.cs` (FR-048, FR-048a; research.md seção 10)
- [ ] T043 [US2] Implementar o componente de modal de auditoria com `<dialog>`/`showModal()` em `src/CadastroCliente.Web/Components/AuditModal.razor` (depende de T041, T042): fecha por botão e por `Esc`, não fecha por clique fora, devolve o foco ao elemento que a abriu (FR-048b)

**Checkpoint**: Histórias 1 e 2 funcionais independentemente

---

## Phase 5: User Story 3 - Registrar vários telefones do cliente (Priority: P3)

**Goal**: vários telefones por cliente, exatamente um principal quando houver itens, com indicação dos aplicativos de mensagem de cada número (FR-019 a FR-027)

**Independent Test**: cadastrar um cliente com dois ou mais telefones, um marcado como principal e com aplicativos distintos, e verificar na consulta que todos aparecem, que só o principal exibe a marcação e que os aplicativos de cada telefone são exibidos

### Testes unitários para a História 3 ⚠️ (antes da implementação)

- [ ] T044 [P] [US3] Teste unitário das entidades `Phone` e `PhoneMessagingApp` em `tests/CadastroCliente.Domain.Tests/Phones/PhoneTests.cs`: formato de número brasileiro com DDD, normalização para apenas dígitos e exigência do nome do aplicativo quando o app é `Other` — cobre os campos `Phone.Number`, `PhoneMessagingApp.App` e `PhoneMessagingApp.OtherAppName` definidos em `data-model.md` (FR-023, FR-025, FR-026)
- [ ] T045 [P] [US3] Teste unitário dos invariantes de telefone no agregado em `tests/CadastroCliente.Domain.Tests/Customers/CustomerPhonesTests.cs`: telefone único vira principal automaticamente, marcar outro como principal remove a marcação anterior, remover o principal volta a exigir a marcação entre os restantes, número repetido para o mesmo cliente recusado e lista vazia permitida — cobre o campo `Phone.IsPrimary` definido em `data-model.md` (FR-019 a FR-022, FR-024, FR-027)
- [ ] T046 [P] [US3] Teste unitário de `CreateCustomer` com telefones em `tests/CadastroCliente.Application.Tests/Customers/CreateCustomerPhonesTests.cs`: vários telefones sem principal recusado, número em formato inválido recusado, número duplicado recusado, nome do aplicativo ausente para `Other` recusado e cliente sem telefones aceito — cobre os campos `Phone.Number`, `Phone.IsPrimary` e `PhoneMessagingApp.OtherAppName` definidos em `data-model.md` (FR-019, FR-020, FR-023, FR-024, FR-026)

### Testes de integração para a História 3 ⚠️ (antes da implementação)

- [ ] T047 [P] [US3] Teste de integração de persistência de `Phone`/`PhoneMessagingApp` em `tests/CadastroCliente.Infrastructure.Tests/Persistence/PhonePersistenceTests.cs` via Testcontainers: índice único composto (`customer_id`, `number`), ausência de colunas `created_at`/`updated_at` nas tabelas `phones` e `phone_messaging_apps` (Princípio VII) e gravação do cliente com telefones e apps em uma única transação — cobre o campo `Phone.Number` definido em `data-model.md` (FR-024)
- [ ] T048 [P] [US3] Teste de contrato/integração de `POST /api/customers` com telefones em `tests/CadastroCliente.Api.Tests/Customers/CreateCustomerPhonesContractTests.cs`: `201` com vários telefones e apps; `422` com as chaves `phones` (sem principal ou número duplicado), `phones[i].number` (formato inválido) e `phones[i].messagingApps[j].otherAppName`, conforme `contracts/clientes-api.md`

### Implementação para a História 3

- [ ] T049 [P] [US3] Implementar a entidade `Phone` em `src/CadastroCliente.Domain/Phones/Phone.cs`, sem campos de auditoria (Princípio VII) — campos `Phone.Id`, `Phone.CustomerId`, `Phone.Number` e `Phone.IsPrimary` em `data-model.md`
- [ ] T050 [P] [US3] Implementar `PhoneMessagingApp` e o enum `MessagingApp` (`WhatsApp`, `Telegram`, `Other`) em `src/CadastroCliente.Domain/Phones/PhoneMessagingApp.cs`, sem campos de auditoria — campos `PhoneMessagingApp.Id`, `PhoneMessagingApp.PhoneId`, `PhoneMessagingApp.App` e `PhoneMessagingApp.OtherAppName` em `data-model.md`
- [ ] T051 [US3] Estender o agregado `Customer` com a coleção `Phones` e seus invariantes em `src/CadastroCliente.Domain/Customers/Customer.cs` (depende de T049, T050), marcando a alteração do agregado a cada inclusão/remoção de telefone (FR-010a, FR-020 a FR-022, FR-024)
- [ ] T052 [US3] Adicionar `PhoneConfiguration` e `PhoneMessagingAppConfiguration` em `src/CadastroCliente.Infrastructure/Persistence/Configurations/` e a migration das tabelas `phones` e `phone_messaging_apps` com o índice único composto (`customer_id`, `number`) em `src/CadastroCliente.Infrastructure/Persistence/Migrations/` (depende de T051) — campos `Phone.Number`, `Phone.IsPrimary`, `PhoneMessagingApp.App` e `PhoneMessagingApp.OtherAppName` (100) em `data-model.md`
- [ ] T053 [US3] Estender `CreateCustomer` para validar e persistir telefones e aplicativos em `src/CadastroCliente.Application/Customers/CreateCustomer.cs` (depende de T051)
- [ ] T054 [US3] Estender os DTOs de cliente e o `CustomersController` para os erros indexados de telefone (`phones`, `phones[i].number`, `phones[i].messagingApps[j].otherAppName`) em `src/CadastroCliente.Api/Contracts/CustomerRequests.cs` e `src/CadastroCliente.Api/Controllers/CustomersController.cs` (depende de T053)
- [ ] T055 [US3] Estender `GetCustomer` para incluir telefones e aplicativos com a indicação de principal em `src/CadastroCliente.Application/Customers/GetCustomer.cs` (depende de T051)
- [ ] T056 [US3] Implementar a seção de telefones no formulário em `src/CadastroCliente.Web/Pages/CustomerForm.razor` (depende de T029, T054): adicionar/remover telefone, escolher o principal, marcar os aplicativos e informar o nome do aplicativo "outro", refletindo a sinalização devolvida pela Api (FR-019 a FR-027)
- [ ] T057 [US3] Exibir os telefones com a marcação de principal apenas no item principal e os aplicativos de cada número em `src/CadastroCliente.Web/Pages/CustomerDetail.razor` (depende de T041, T055) (FR-046)

**Checkpoint**: Histórias 1, 2 e 3 funcionais independentemente

---

## Phase 6: User Story 4 - Registrar vários endereços validados do cliente (Priority: P4)

**Goal**: vários endereços por cliente, exatamente um principal, validados contra ViaCEP/IBGE no momento da inclusão na tela e revalidados pela Api no salvamento como fonte da verdade (FR-028 a FR-040c)

**Independent Test**: cadastrar um cliente com dois endereços, um principal; confirmar que um CEP válido inclui o endereço já validado, que um CEP inexistente é recusado na inclusão sem afetar o restante do preenchimento, e que na consulta os dois endereços aparecem com a marcação de principal só no item marcado

### Testes unitários para a História 4 ⚠️ (antes da implementação)

- [ ] T058 [P] [US4] Teste unitário da entidade `Address` em `tests/CadastroCliente.Domain.Tests/Addresses/AddressTests.cs`: formato de CEP validado localmente, número exigido exceto quando não há número, complemento opcional e código IBGE obrigatório — cobre os campos `Address.ZipCode`, `Address.Number`, `Address.HasNoNumber`, `Address.Complement` e `Address.CityIbgeCode` definidos em `data-model.md` (FR-032, FR-033, FR-039)
- [ ] T059 [P] [US4] Teste unitário dos invariantes de endereço no agregado em `tests/CadastroCliente.Domain.Tests/Customers/CustomerAddressesTests.cs`: endereço único vira principal automaticamente, marcar outro como principal remove a marcação anterior, remoção do principal volta a exigir a marcação e lista vazia permitida — cobre o campo `Address.IsPrimary` definido em `data-model.md` (FR-028 a FR-031, FR-040)
- [ ] T060 [P] [US4] Teste unitário do caso de uso `ResolveAddress` em `tests/CadastroCliente.Application.Tests/Addresses/ResolveAddressTests.cs` com `HttpMessageHandler` fake: CEP com formato inválido não chega a consultar a fonte externa (FR-039); CEP não encontrado (`{"erro": true}`) recusado (FR-034); combinação município/UF inexistente no IBGE classificada como dado inválido (FR-035); divergência entre município/UF informado e o retornado pelo ViaCEP recusada (FR-036); campo `ibge` do ViaCEP ignorado e código obtido do `id` do município no IBGE (FR-032a); timeout de 5s, erro de rede, HTTP 5xx e município sem `id` utilizável classificados como indisponibilidade (FR-038) — cobre o campo `Address.CityIbgeCode` definido em `data-model.md` (research.md seções 3.1 e 4)
- [ ] T061 [P] [US4] Teste unitário de `CreateCustomer` com endereços em `tests/CadastroCliente.Application.Tests/Customers/CreateCustomerAddressesTests.cs`: todos os endereços recebidos são revalidados mesmo tendo sido aprovados na inclusão; falha de qualquer um recusa o salvamento por inteiro identificando o índice do endereço; dado inválido e indisponibilidade são distinguidos; vários endereços sem principal recusado; cliente sem endereços aceito — cobre os campos `Address.ZipCode`, `Address.City`, `Address.State`, `Address.CityIbgeCode` e `Address.IsPrimary` definidos em `data-model.md` (FR-028, FR-029, FR-038, FR-040c)

### Testes de integração para a História 4 ⚠️ (antes da implementação)

- [ ] T062 [P] [US4] Teste de integração de persistência de `Address` em `tests/CadastroCliente.Infrastructure.Tests/Persistence/AddressPersistenceTests.cs` via Testcontainers: `addresses.city_ibge_code` é `NOT NULL` e a tentativa de gravar endereço sem o código falha no banco; ausência de colunas `created_at`/`updated_at` na tabela `addresses` (Princípio VII) — cobre o campo `Address.CityIbgeCode` definido em `data-model.md` (FR-032)
- [ ] T063 [P] [US4] Teste de contrato/integração de `GET /api/addresses/zip-code/{zipCode}` em `tests/CadastroCliente.Api.Tests/Addresses/ZipCodeLookupContractTests.cs` com `HttpMessageHandler` fake: `200` com `zipCode`/`street`/`district`/`city`/`state` e **sem** código IBGE no corpo; `422` para formato de CEP inválido sem nenhuma chamada externa; `404` para CEP não encontrado; `422` com as chaves `city`/`state` para combinação inexistente no IBGE ou divergente do CEP quando os query params `city`/`state` são enviados; `503` para indisponibilidade das fontes ou código IBGE não obtido, conforme `contracts/clientes-api.md`
- [ ] T064 [P] [US4] Teste de contrato/integração de `POST /api/customers` com endereços em `tests/CadastroCliente.Api.Tests/Customers/CreateCustomerAddressesContractTests.cs` com `HttpMessageHandler` fake: `201` com vários endereços revalidados; `422` com chaves indexadas `addresses[i].zipCode`/`city`/`state` e `addresses` (sem principal); `503` com `extensions.failedAddressIndex`; nenhum cliente registrado em caso de falha de qualquer endereço; e nenhuma resposta contendo o código IBGE (FR-032, FR-040c)

### Implementação para a História 4

- [ ] T065 [P] [US4] Implementar a entidade `Address` em `src/CadastroCliente.Domain/Addresses/Address.cs`, sem campos de auditoria (Princípio VII) — campos `Address.Id`, `Address.CustomerId`, `Address.ZipCode`, `Address.Street`, `Address.Number`, `Address.HasNoNumber`, `Address.Complement`, `Address.District`, `Address.City`, `Address.State`, `Address.CityIbgeCode` e `Address.IsPrimary` em `data-model.md`
- [ ] T066 [US4] Estender o agregado `Customer` com a coleção `Addresses` e seus invariantes em `src/CadastroCliente.Domain/Customers/Customer.cs` (depende de T065), marcando a alteração do agregado a cada inclusão/remoção de endereço (FR-010a, FR-029 a FR-031)
- [ ] T067 [P] [US4] Implementar `ViaCepClient` (`HttpClient` nomeado, timeout 5s, resposta `{"erro": true}` tratada como CEP não encontrado) em `src/CadastroCliente.Infrastructure/ExternalServices/ViaCepClient.cs` (research.md seção 2)
- [ ] T068 [P] [US4] Implementar `IbgeLocalitiesClient` (`HttpClient` nomeado, timeout 5s, consulta `/localidades/estados/{uf}/municipios` com comparação de nome normalizado) em `src/CadastroCliente.Infrastructure/ExternalServices/IbgeLocalitiesClient.cs` (research.md seções 3 e 3.1)
- [ ] T069 [US4] Implementar o caso de uso `ResolveAddress` em `src/CadastroCliente.Application/Addresses/ResolveAddress.cs` (depende de T067, T068), único ponto da resolução CEP → município/UF → código IBGE, reutilizado pelo lookup de inclusão (FR-040a) e pela revalidação do `POST` (FR-040c), classificando dado inválido (422) e indisponibilidade (503) conforme research.md seção 4 — campo `Address.CityIbgeCode` em `data-model.md`
- [ ] T070 [US4] Adicionar `AddressConfiguration` em `src/CadastroCliente.Infrastructure/Persistence/Configurations/AddressConfiguration.cs` e a migration da tabela `addresses` com `city_ibge_code NOT NULL` em `src/CadastroCliente.Infrastructure/Persistence/Migrations/` (depende de T066) — campos `Address.ZipCode` (8), `Address.Street` (100), `Address.Number` (10), `Address.Complement` (100), `Address.District` (100), `Address.City` (100), `Address.State` (2) e `Address.CityIbgeCode` (7) em `data-model.md`
- [ ] T071 [US4] Estender `CreateCustomer` para revalidar **todos** os endereços recebidos via `ResolveAddress` antes de qualquer gravação, de forma tudo-ou-nada e identificando o índice do endereço que falhou, em `src/CadastroCliente.Application/Customers/CreateCustomer.cs` (depende de T066, T069) (FR-040c)
- [ ] T072 [US4] Implementar `AddressesController` com `GET /api/addresses/zip-code/{zipCode}` e os query params opcionais `city`/`state` em `src/CadastroCliente.Api/Controllers/AddressesController.cs` (depende de T069), sem expor o código IBGE na resposta (FR-032, FR-037, FR-040a)
- [ ] T073 [US4] Estender os DTOs de cliente e o `CustomersController` para os erros indexados de endereço (`addresses`, `addresses[i].zipCode`/`city`/`state`) e para o `503` com `extensions.failedAddressIndex`, garantindo que o campo `Address.CityIbgeCode` definido em `data-model.md` nunca apareça na resposta, em `src/CadastroCliente.Api/Contracts/CustomerRequests.cs` e `src/CadastroCliente.Api/Controllers/CustomersController.cs` (depende de T071)
- [ ] T074 [US4] Estender `GetCustomer` para incluir endereços com a indicação de principal, sem o campo `Address.CityIbgeCode` definido em `data-model.md`, em `src/CadastroCliente.Application/Customers/GetCustomer.cs` (depende de T066) (FR-032, FR-045)
- [ ] T075 [US4] Implementar a seção de endereços no formulário em `src/CadastroCliente.Web/Pages/CustomerForm.razor` (depende de T056, T072): a inclusão do endereço chama o lookup de CEP e só adiciona à lista quando a resposta é `200`, exibindo logradouro/bairro/município/UF para conferência (FR-037); em `404`/`422`/`503` o endereço não entra na lista e o motivo é exibido junto ao campo, sem afetar os endereços já incluídos nem o restante do preenchimento (FR-040a); permite escolher o principal e remover endereços; o código IBGE não aparece em nenhum campo (FR-032)
- [ ] T076 [US4] Exibir os endereços com a marcação de principal apenas no item principal em `src/CadastroCliente.Web/Pages/CustomerDetail.razor` (depende de T057, T074) (FR-046)

**Checkpoint**: todas as histórias funcionais independentemente

---

## Phase 7: Polish & Cross-Cutting Concerns

**Purpose**: verificação final de conformidade com a Constituição e com a spec

- [ ] T077 [P] Executar `dotnet test` na solução e confirmar que toda regra de negócio de Domain/Application tem teste unitário correspondente e que nenhum teste usa EF Core InMemory ou FluentAssertions (Princípio IV)
- [ ] T078 [P] Executar os cenários de validação manual das quatro histórias descritos em `specs/001-cadastro-clientes/quickstart.md`
- [ ] T079 [P] Executar as consultas SQL de conformidade de `specs/001-cadastro-clientes/quickstart.md` (ausência de auditoria em entidades filhas, auditoria completa em `customers`, documento normalizado e coerente com `person_type`, nenhum endereço sem `city_ibge_code`, exatamente um principal por cliente em `addresses`/`phones` — SC-007, SC-008)
- [ ] T080 Revisar Domain/Application quanto a SOLID/Clean Code (Princípio III) e confirmar que nenhuma regra de negócio está em `src/CadastroCliente.Api/Controllers/` nem em `src/CadastroCliente.Web/` (Princípio II), e que todos os caminhos de erro devolvem `ProblemDetails` (Princípio VI)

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

### Within Each User Story

- Testes unitários e de integração são escritos e devem falhar **antes** da implementação correspondente (Princípio IV)
- Value objects e entidades antes dos casos de uso
- Casos de uso antes dos controllers
- Controllers antes das páginas Web que os consomem
- Migrations depois da configuração EF Core correspondente

### Parallel Opportunities

- Tarefas de Setup marcadas [P] podem rodar em paralelo
- Os testes [P] de uma mesma fase podem ser escritos em paralelo (arquivos distintos)
- `PersonType` (T012) e `Email` (T013) em paralelo; `Document` (T014) depende de `PersonType`
- `Phone`/`PhoneMessagingApp` (T049/T050) e `Address` (T065) podem ser implementados em paralelo entre histórias diferentes, desde que as extensões do agregado `Customer` (T051, T066) sejam serializadas
- `ViaCepClient` (T067) e `IbgeLocalitiesClient` (T068) em paralelo
- US3 e US4 podem ser tocadas por pessoas diferentes após o Foundational, coordenando as edições a `Customer.cs`, `CreateCustomer.cs`, `CustomersController.cs` e `CustomerForm.razor`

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

1. Completar Phase 1 (Setup) e Phase 2 (Foundational)
2. Completar Phase 3 (User Story 1)
3. **PARAR e VALIDAR**: testar a História 1 isoladamente (cadastro de pessoa física e jurídica, com sinalização de erros e recusa por duplicidade)
4. Esse é o MVP: cadastro de cliente com tipo de pessoa, nome, documento, e-mail e data opcional

### Incremental Delivery

1. Setup + Foundational → base pronta
2. US1 (cadastro) → testar isoladamente → MVP
3. US2 (consulta + modal de auditoria) → testar isoladamente
4. US3 (telefones) → testar isoladamente
5. US4 (endereços validados) → testar isoladamente
6. Cada história soma valor sem quebrar as anteriores
