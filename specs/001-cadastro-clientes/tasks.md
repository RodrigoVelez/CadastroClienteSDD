---
description: "Task list for feature implementation"
---

# Tasks: Cadastro de Clientes

**Input**: Design documents from `/specs/001-cadastro-clientes/`

**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/clientes-api.md, quickstart.md, `.specify/memory/constitution.md` (v2.0.0)

**Tests**: INCLUÍDOS por exigência do Princípio IV da Constituição — toda regra de negócio em Domain/Application DEVE ter teste unitário (xUnit, sem FluentAssertions) e o acesso a dados DEVE ser validado por teste de integração com banco real (Testcontainers, Postgres 18). Em cada história, as tarefas de teste aparecem **antes** das tarefas de implementação correspondentes e devem falhar antes de a implementação existir.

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

- [ ] T001 Criar `CadastroClienteSDD.sln` na raiz e os 5 projetos de `src/` (`CadastroCliente.Domain`, `CadastroCliente.Application`, `CadastroCliente.Infrastructure`, `CadastroCliente.Api`, `CadastroCliente.Web`) e os 4 projetos de `tests/` (`CadastroCliente.Domain.Tests`, `CadastroCliente.Application.Tests`, `CadastroCliente.Infrastructure.Tests`, `CadastroCliente.Api.Tests`), com referências de projeto respeitando a direção de dependência do Princípio II (Web → Api via HTTP apenas; Api → Application/Infrastructure; Infrastructure/Application → Domain)
- [ ] T002 [P] Adicionar pacotes NuGet de produção: `Microsoft.EntityFrameworkCore` e `Npgsql.EntityFrameworkCore.PostgreSQL` em `src/CadastroCliente.Infrastructure`; ASP.NET Core Web API em `src/CadastroCliente.Api`; Blazor em `src/CadastroCliente.Web`
- [ ] T003 [P] Adicionar pacotes NuGet de teste: `xunit`, `xunit.runner.visualstudio` nos 4 projetos de `tests/`; `Testcontainers.PostgreSql` em `tests/CadastroCliente.Infrastructure.Tests` e `tests/CadastroCliente.Api.Tests`; `Microsoft.AspNetCore.Mvc.Testing` em `tests/CadastroCliente.Api.Tests`; `Microsoft.Extensions.TimeProvider.Testing` em `tests/CadastroCliente.Application.Tests` e `tests/CadastroCliente.Domain.Tests`
- [ ] T004 Configurar leitura da connection string do PostgreSQL a partir de `.env`/variáveis de ambiente em `src/CadastroCliente.Api/appsettings.json` e `src/CadastroCliente.Infrastructure`, apontando para `localhost:5433` conforme `docker-compose.yml` da raiz (research.md seção 1)

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: infraestrutura e agregado `Customer` mínimo, comuns a todas as histórias — nenhuma história pode começar antes desta fase

**⚠️ CRITICAL**: nenhuma tarefa de história pode começar até esta fase estar concluída

### Testes (OBRIGATÓRIOS pelo Princípio IV — escritos e falhando antes da implementação)

- [ ] T005 [P] Teste unitário do value object `Cpf` (estrutura, dígitos verificadores, normalização somente dígitos) em `tests/CadastroCliente.Domain.Tests/Customers/CpfTests.cs` — cobre `data-model.md` `Customer.Cpf` (FR-003, FR-004)
- [ ] T006 [P] Teste unitário do value object `Email` (formato válido/inválido) em `tests/CadastroCliente.Domain.Tests/Customers/EmailTests.cs` — cobre `data-model.md` `Customer.Email` (FR-005)
- [ ] T007 [P] Teste unitário do agregado `Customer` (criação preenche `CreatedAt` via `TimeProvider` injetado e `UpdatedAt` nulo, usando `FakeTimeProvider`) em `tests/CadastroCliente.Domain.Tests/Customers/CustomerTests.cs` — cobre `data-model.md` `Customer.CreatedAt`/`Customer.UpdatedAt` (FR-009, FR-010, Princípio VII)

### Implementação

- [ ] T008 [P] Implementar value object `Cpf` em `src/CadastroCliente.Domain/Customers/Cpf.cs` (data-model.md `Customer.Cpf`)
- [ ] T009 [P] Implementar value object `Email` em `src/CadastroCliente.Domain/Customers/Email.cs` (data-model.md `Customer.Email`)
- [ ] T010 Implementar agregado raiz `Customer` (Id, FullName, Cpf, Email, BirthDate, CreatedAt, UpdatedAt) em `src/CadastroCliente.Domain/Customers/Customer.cs`, preenchendo auditoria via `TimeProvider` injetado (depende de T008, T009) — cobre `data-model.md` `Customer.Id`/`FullName`/`BirthDate`/`CreatedAt`/`UpdatedAt`
- [ ] T011 [P] Teste de integração do mapeamento EF Core de `Customer` via Testcontainers (colunas `created_at`/`updated_at` como `timestamp with time zone`, `updated_at` anulável, índice único em `cpf`) em `tests/CadastroCliente.Infrastructure.Tests/Persistence/CustomerPersistenceTests.cs`
- [ ] T012 Implementar `CadastroClienteDbContext` e configuração EF Core de `Customer` em `src/CadastroCliente.Infrastructure/Persistence/CadastroClienteDbContext.cs` e `src/CadastroCliente.Infrastructure/Persistence/Configurations/CustomerConfiguration.cs` (depende de T010)
- [ ] T013 Criar migration inicial do EF Core (tabela `customers`, índice único em `cpf`) em `src/CadastroCliente.Infrastructure/Persistence/Migrations/` (depende de T012)
- [ ] T014 Configurar middleware/handler de exceções para respostas `ProblemDetails` (RFC 7807) em `src/CadastroCliente.Api/Program.cs`, sem vazar detalhes de infraestrutura (Princípio VI)
- [ ] T015 Implementar serviço HTTP tipado base da Web para consumir a Api em `src/CadastroCliente.Web/Services/CadastroClienteApiClient.cs`

**Checkpoint**: fundação pronta — as histórias de usuário podem começar

---

## Phase 3: User Story 1 - Cadastrar um cliente pela tela web (Priority: P1) 🎯 MVP

**Goal**: usuário preenche nome, CPF, e-mail e data de nascimento (opcional) na tela e salva, com sinalização clara de erros (FR-001 a FR-018)

**Independent Test**: abrir a tela de cadastro, preencher um cliente novo e salvar com sucesso; separadamente, tentar salvar com campos vazios/inválidos/CPF duplicado e conferir a sinalização na tela

### Tests for User Story 1 ⚠️

- [ ] T016 [P] [US1] Teste de contrato `POST /api/customers` (201 com sucesso; 422 para nome/CPF/e-mail vazios, CPF estruturalmente inválido, e-mail inválido, data de nascimento futura; 409 para CPF duplicado) usando `WebApplicationFactory` em `tests/CadastroCliente.Api.Tests/Customers/CreateCustomerContractTests.cs`
- [ ] T017 [P] [US1] Teste de integração de `CustomerRepository` (persistência e violação de unicidade de `cpf` sob concorrência) via Testcontainers em `tests/CadastroCliente.Infrastructure.Tests/Persistence/CustomerRepositoryTests.cs`
- [ ] T018 [P] [US1] Teste unitário do caso de uso `CreateCustomer` (validações obrigatórias, CPF inválido/duplicado, e-mail inválido, nome só com espaços, data futura, idempotência de duplo clique) com repositório fake e `FakeTimeProvider` em `tests/CadastroCliente.Application.Tests/Customers/CreateCustomerTests.cs`

### Implementation for User Story 1

- [ ] T019 [US1] Implementar `ICustomerRepository` em `src/CadastroCliente.Domain/Customers/ICustomerRepository.cs`
- [ ] T020 [US1] Implementar `CustomerRepository` (EF Core) em `src/CadastroCliente.Infrastructure/Persistence/CustomerRepository.cs` (depende de T019, T012)
- [ ] T021 [US1] Implementar caso de uso `CreateCustomer` em `src/CadastroCliente.Application/Customers/CreateCustomer.cs` (depende de T019; valida `data-model.md` `Customer.FullName` 200, `Customer.Email` 254, `Customer.BirthDate` não futura, trata nome só com espaços como vazio)
- [ ] T022 [US1] Implementar `CustomersController` com `POST /api/customers` (apenas orquestração HTTP, tradução de erros de negócio para `ProblemDetails` 422/409) em `src/CadastroCliente.Api/Controllers/CustomersController.cs` (depende de T021, T014)
- [ ] T023 [US1] Implementar página de cadastro com campos nome/CPF/e-mail/data de nascimento, limite de digitação (`data-model.md` `Customer.FullName` 200, `Customer.Email` 254) e sinalização de borda vermelha + mensagem por campo, simultânea e removida ao corrigir (FR-013 a FR-017), em `src/CadastroCliente.Web/Pages/CustomerForm.razor`
- [ ] T024 [US1] Implementar chamada de criação de cliente no serviço HTTP tipado da Web em `src/CadastroCliente.Web/Services/CustomersApiClient.cs` (depende de T015, T022), exibindo confirmação de sucesso (FR-018)

**Checkpoint**: História 1 funcional e testável isoladamente

---

## Phase 4: User Story 2 - Consultar e localizar clientes (Priority: P2)

**Goal**: listar clientes paginados, buscar por nome/CPF em campo único, abrir detalhe completo e ver modal de auditoria (FR-041 a FR-048b)

**Independent Test**: cadastrar clientes com nomes/CPFs distintos; verificar listagem paginada, busca por nome (com acentuação diferente) e por CPF, abertura do detalhe e modal de auditoria

### Tests for User Story 2 ⚠️

- [ ] T025 [P] [US2] Teste de contrato `GET /api/customers` (paginação padrão 20, ordenação alfabética, busca por nome ignorando caixa/acentuação, busca por CPF com/sem pontuação, lista vazia com `total: 0` sem erro, página além da última) em `tests/CadastroCliente.Api.Tests/Customers/ListCustomersContractTests.cs`
- [ ] T026 [P] [US2] Teste de contrato `GET /api/customers/{id}` (200 com dados completos incluindo indicação de principal; 404 para id inexistente; ausência de código IBGE e de campos de auditoria em filhos) em `tests/CadastroCliente.Api.Tests/Customers/GetCustomerContractTests.cs`
- [ ] T027 [P] [US2] Teste de integração da busca (índice funcional `lower(unaccent(full_name))`, busca por CPF exato) via Testcontainers em `tests/CadastroCliente.Infrastructure.Tests/Persistence/CustomerSearchTests.cs`
- [ ] T028 [P] [US2] Teste unitário dos casos de uso `ListCustomers` (paginação, ordenação, detecção automática CPF vs. nome) e `GetCustomer` (404 lógico) com repositório fake em `tests/CadastroCliente.Application.Tests/Customers/ListCustomersTests.cs` e `tests/CadastroCliente.Application.Tests/Customers/GetCustomerTests.cs`

### Implementation for User Story 2

- [ ] T029 [US2] Criar migration habilitando a extensão `unaccent` e o índice funcional `lower(unaccent(full_name))` em `src/CadastroCliente.Infrastructure/Persistence/Migrations/` (research.md seção 1.1)
- [ ] T030 [US2] Implementar caso de uso `ListCustomers` (paginação padrão 20 — FR-041, detecção de CPF vs. trecho de nome — FR-042/FR-043) em `src/CadastroCliente.Application/Customers/ListCustomers.cs`
- [ ] T031 [US2] Implementar caso de uso `GetCustomer` (dados completos, indicação de principal em endereços/telefones — FR-045/FR-046) em `src/CadastroCliente.Application/Customers/GetCustomer.cs`
- [ ] T032 [US2] Implementar `GET /api/customers` e `GET /api/customers/{id}` em `src/CadastroCliente.Api/Controllers/CustomersController.cs` (depende de T030, T031)
- [ ] T033 [US2] Implementar página de listagem/busca com paginação e indicação de "nenhum resultado" (FR-047) em `src/CadastroCliente.Web/Pages/CustomerSearch.razor`
- [ ] T034 [US2] Implementar página de detalhe do cliente exibindo todos os dados, com indicação visual do endereço e telefone principal, em `src/CadastroCliente.Web/Pages/CustomerDetail.razor`
- [ ] T035 [US2] Implementar componente de modal de auditoria com `<dialog>`/`showModal()` (botão de fechar e `Esc` fecham; clique fora não fecha; foco retorna ao elemento que abriu; `—` quando `updatedAt` nulo) em `src/CadastroCliente.Web/Components/AuditModal.razor` (FR-048, FR-048b)
- [ ] T036 [US2] Implementar conversão de `createdAt`/`updatedAt` (UTC) para `America/Sao_Paulo` no formato `dd/MM/yyyy HH:mm:ss` em `src/CadastroCliente.Web/Services/AuditDateFormatter.cs` (FR-048a)

**Checkpoint**: Histórias 1 e 2 funcionais independentemente

---

## Phase 5: User Story 3 - Registrar vários telefones do cliente (Priority: P3)

**Goal**: múltiplos telefones por cliente, um principal, com indicação de aplicativos de mensagem (FR-019 a FR-027)

**Independent Test**: cadastrar cliente com dois ou mais telefones, um principal, com aplicativos distintos; conferir na consulta que todos aparecem com suas marcações

### Tests for User Story 3 ⚠️

- [ ] T037 [P] [US3] Teste unitário das regras de `Phone`/`PhoneMessagingApp` (único telefone vira principal automaticamente, troca de principal remove a marcação anterior, `OtherAppName` obrigatório quando `App = Other`) em `tests/CadastroCliente.Domain.Tests/Phones/PhoneTests.cs` — cobre `data-model.md` `Phone.IsPrimary`, `PhoneMessagingApp.App`/`OtherAppName`
- [ ] T038 [P] [US3] Teste unitário do caso de uso `CreateCustomer` estendido para telefones (sem principal entre vários → erro; número duplicado para o mesmo cliente; formato inválido) em `tests/CadastroCliente.Application.Tests/Customers/CreateCustomerPhonesTests.cs`
- [ ] T039 [P] [US3] Teste de contrato `POST /api/customers` com telefones (sucesso com múltiplos telefones e apps; 422 `phones` sem principal; 422 `phones[i].number` duplicado/formato inválido; 422 `phones[i].messagingApps[j].otherAppName`) em `tests/CadastroCliente.Api.Tests/Customers/CreateCustomerPhonesContractTests.cs`
- [ ] T040 [P] [US3] Teste de integração de persistência de `Phone`/`PhoneMessagingApp` (índice único composto `customer_id`+`number`) via Testcontainers em `tests/CadastroCliente.Infrastructure.Tests/Persistence/PhonePersistenceTests.cs`

### Implementation for User Story 3

- [ ] T041 [P] [US3] Implementar entidade `Phone` em `src/CadastroCliente.Domain/Phones/Phone.cs` — `data-model.md` `Phone.Number` (formato BR com DDD), `Phone.IsPrimary`
- [ ] T042 [P] [US3] Implementar `PhoneMessagingApp` e enum `MessagingApp` em `src/CadastroCliente.Domain/Phones/PhoneMessagingApp.cs` — `data-model.md` `PhoneMessagingApp.App`, `PhoneMessagingApp.OtherAppName` (100, condicional)
- [ ] T043 [US3] Estender agregado `Customer` com coleção `Phones` e invariante "exatamente um principal quando houver itens" (FR-020 a FR-022) em `src/CadastroCliente.Domain/Customers/Customer.cs` (depende de T041, T042)
- [ ] T044 [US3] Adicionar configuração EF Core e migration das tabelas `phones`/`phone_messaging_apps` (índice único `customer_id`+`number`) em `src/CadastroCliente.Infrastructure/Persistence/Configurations/` e `Migrations/` (depende de T043)
- [ ] T045 [US3] Estender `CreateCustomer` para validar e persistir telefones e aplicativos de mensagem em `src/CadastroCliente.Application/Customers/CreateCustomer.cs` (depende de T043)
- [ ] T046 [US3] Estender DTOs e validação de `CustomersController` para os erros indexados de telefone (`phones[i].number`, `phones[i].messagingApps[j].otherAppName`, `phones`) em `src/CadastroCliente.Api/Controllers/CustomersController.cs` (depende de T045)
- [ ] T047 [US3] Estender `GetCustomer` para incluir telefones e aplicativos de mensagem com indicação de principal em `src/CadastroCliente.Application/Customers/GetCustomer.cs` (depende de T043)
- [ ] T048 [US3] Implementar seção de telefones no formulário de cadastro (adicionar/remover, escolher principal, marcar apps, nome do app "outro") em `src/CadastroCliente.Web/Pages/CustomerForm.razor` (depende de T024)
- [ ] T049 [US3] Exibir telefones com indicação de principal e apps na página de detalhe em `src/CadastroCliente.Web/Pages/CustomerDetail.razor` (depende de T034, T047)

**Checkpoint**: Histórias 1, 2 e 3 funcionais independentemente

---

## Phase 6: User Story 4 - Registrar vários endereços validados do cliente (Priority: P4)

**Goal**: múltiplos endereços por cliente, validados contra ViaCEP/IBGE na inclusão e revalidados pela Api no salvamento (FR-028 a FR-040c)

**Independent Test**: cadastrar cliente com dois endereços, um principal; CEP válido confirma e inclui, CEP inexistente é recusado na inclusão sem afetar o resto; na consulta, ambos aparecem com a marcação de principal

### Tests for User Story 4 ⚠️

- [ ] T050 [P] [US4] Teste unitário das regras de `Address` (único endereço vira principal automaticamente, troca de principal remove marcação anterior, número exigido exceto quando `HasNoNumber`) em `tests/CadastroCliente.Domain.Tests/Addresses/AddressTests.cs` — cobre `data-model.md` `Address.Number`, `Address.HasNoNumber`, `Address.IsPrimary`
- [ ] T051 [P] [US4] Teste unitário do caso de uso `ResolveAddress` (ViaCEP + IBGE: CEP não encontrado, município/UF inexistente no IBGE, divergência CEP×município/UF, código `ibge` do ViaCEP ignorado, timeout/erro classificado como indisponibilidade) com `HttpMessageHandler` fake em `tests/CadastroCliente.Application.Tests/Addresses/ResolveAddressTests.cs` — cobre `data-model.md` `Address.CityIbgeCode`
- [ ] T052 [P] [US4] Teste unitário do caso de uso `CreateCustomer` estendido para revalidação de todos os endereços recebidos (fonte da verdade, 422 para dado inválido, 503 para indisponibilidade/IBGE sem código) em `tests/CadastroCliente.Application.Tests/Customers/CreateCustomerAddressesTests.cs`
- [ ] T053 [P] [US4] Teste de contrato `GET /api/addresses/zip-code/{zipCode}` (200 com logradouro/bairro/município/UF; 422 formato de CEP inválido sem chamada externa; 404 CEP não encontrado; 422 divergência/combinação inexistente via `city`/`state`; 503 indisponibilidade) com `HttpMessageHandler` fake em `tests/CadastroCliente.Api.Tests/Addresses/ZipCodeLookupContractTests.cs`
- [ ] T054 [P] [US4] Teste de contrato `POST /api/customers` com endereços (sucesso enviando apenas endereços já validados; 422 indexado `addresses[i].zipCode`/`city`/`state`; 503 com `extensions.failedAddressIndex`; resposta nunca contém código IBGE) em `tests/CadastroCliente.Api.Tests/Customers/CreateCustomerAddressesContractTests.cs`
- [ ] T055 [P] [US4] Teste de integração de persistência de `Address` (constraint `NOT NULL` em `city_ibge_code`, campo nunca exposto) via Testcontainers em `tests/CadastroCliente.Infrastructure.Tests/Persistence/AddressPersistenceTests.cs`

### Implementation for User Story 4

- [ ] T056 [P] [US4] Implementar entidade `Address` em `src/CadastroCliente.Domain/Addresses/Address.cs` — `data-model.md` `Address.ZipCode` (8 dígitos), `Street`(100), `Number`(10)/`HasNoNumber`, `Complement`(100), `District`(100), `City`(100), `State`(2), `CityIbgeCode`(7), `IsPrimary`
- [ ] T057 [US4] Estender agregado `Customer` com coleção `Addresses` e invariante "exatamente um principal quando houver itens" (FR-029 a FR-031) em `src/CadastroCliente.Domain/Customers/Customer.cs` (depende de T056)
- [ ] T058 [P] [US4] Implementar `ViaCepClient` (named `HttpClient`, timeout 5s) em `src/CadastroCliente.Infrastructure/ExternalServices/ViaCepClient.cs`
- [ ] T059 [P] [US4] Implementar `IbgeLocalidadesClient` (named `HttpClient`, timeout 5s, resolução do código IBGE a partir de `/estados/{uf}/municipios`) em `src/CadastroCliente.Infrastructure/ExternalServices/IbgeLocalidadesClient.cs`
- [ ] T060 [US4] Implementar caso de uso `ResolveAddress` (CEP → ViaCEP → IBGE, ignora `ibge` do ViaCEP, classifica dado inválido (422) vs. indisponibilidade (503) conforme research.md seção 4) em `src/CadastroCliente.Application/Addresses/ResolveAddress.cs` (depende de T058, T059)
- [ ] T061 [US4] Adicionar configuração EF Core e migration da tabela `addresses` (`city_ibge_code NOT NULL`) em `src/CadastroCliente.Infrastructure/Persistence/Configurations/` e `Migrations/` (depende de T057)
- [ ] T062 [US4] Estender `CreateCustomer` para revalidar todos os endereços recebidos via `ResolveAddress` antes de persistir, tudo-ou-nada (FR-040c) em `src/CadastroCliente.Application/Customers/CreateCustomer.cs` (depende de T057, T060)
- [ ] T063 [US4] Implementar `AddressesController` com `GET /api/addresses/zip-code/{zipCode}` (query opcionais `city`/`state`) em `src/CadastroCliente.Api/Controllers/AddressesController.cs` (depende de T060)
- [ ] T064 [US4] Estender DTOs e validação de `CustomersController` para erros indexados de endereço (422 `addresses[i].*`; 503 `extensions.failedAddressIndex`), garantindo que `CityIbgeCode` nunca apareça na resposta, em `src/CadastroCliente.Api/Controllers/CustomersController.cs` (depende de T062)
- [ ] T065 [US4] Estender `GetCustomer` para incluir endereços com indicação de principal, sem o código IBGE, em `src/CadastroCliente.Application/Customers/GetCustomer.cs` (depende de T057)
- [ ] T066 [US4] Implementar seção de endereços no formulário de cadastro (CEP dispara lookup de inclusão, exibe logradouro/bairro/município/UF para conferência, sinaliza falha sem afetar os demais, escolher principal, remover) em `src/CadastroCliente.Web/Pages/CustomerForm.razor` (depende de T048, T063)
- [ ] T067 [US4] Exibir endereços com indicação de principal na página de detalhe em `src/CadastroCliente.Web/Pages/CustomerDetail.razor` (depende de T049, T065)

**Checkpoint**: todas as histórias funcionais independentemente

---

## Phase 7: Polish & Cross-Cutting Concerns

**Purpose**: validação final de conformidade com a Constituição e com a spec

- [ ] T068 [P] Executar os cenários de validação manual do `quickstart.md` para as quatro histórias
- [ ] T069 [P] Executar as consultas SQL de conformidade do `quickstart.md` (ausência de auditoria em entidades filhas, auditoria completa em `customers`, nenhum endereço sem `city_ibge_code`, exatamente um principal por cliente em `addresses`/`phones` — SC-007, SC-008)
- [ ] T070 Revisar Domain/Application quanto a SOLID/Clean Code (Princípio III) e confirmar que nenhuma regra de negócio está em `CustomersController`/`AddressesController` ou no projeto Web (Princípio II)

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: sem dependências
- **Foundational (Phase 2)**: depende do Setup — BLOQUEIA todas as histórias
- **User Story 1 (Phase 3)**: depende apenas do Foundational
- **User Story 2 (Phase 4)**: depende do Foundational; reaproveita `CustomersController`/`CustomerForm.razor` criados na US1, mas sua funcionalidade (consulta) é testável de forma independente
- **User Story 3 (Phase 5)**: depende do Foundational e estende o agregado `Customer` e o fluxo de criação da US1 (telefones são enviados no mesmo `POST /api/customers`)
- **User Story 4 (Phase 6)**: depende do Foundational e estende o agregado `Customer`/fluxo de criação da US1; é a mais complexa e a última na ordem de prioridade
- **Polish (Phase 7)**: depende de todas as histórias desejadas estarem completas

### Within Each User Story

- Testes (unitários e de integração) são escritos e devem falhar **antes** da implementação correspondente (Princípio IV)
- Entidades/value objects antes de casos de uso
- Casos de uso antes de controllers
- Controllers antes das páginas Web que os consomem

### Parallel Opportunities

- Tarefas de Setup marcadas [P] podem rodar em paralelo
- Todos os testes [P] de uma mesma fase podem rodar em paralelo entre si (arquivos distintos)
- Entidades `Phone`/`PhoneMessagingApp` (T041/T042) e `Address` (T056) podem ser implementadas em paralelo entre histórias diferentes, uma vez concluído o Foundational, desde que a extensão do agregado `Customer` (T043/T057) seja serializada
- Diferentes pessoas podem tocar US3 e US4 em paralelo após o Foundational, coordenando as edições ao mesmo arquivo `Customer.cs`/`CreateCustomer.cs`/`CustomerForm.razor`

---

## Parallel Example: User Story 1

```bash
# Testes da História 1 em paralelo:
Task: "Contract test POST /api/customers em tests/CadastroCliente.Api.Tests/Customers/CreateCustomerContractTests.cs"
Task: "Integration test CustomerRepository em tests/CadastroCliente.Infrastructure.Tests/Persistence/CustomerRepositoryTests.cs"
Task: "Unit test CreateCustomer em tests/CadastroCliente.Application.Tests/Customers/CreateCustomerTests.cs"
```

---

## Implementation Strategy

### MVP First (User Story 1 Only)

1. Completar Phase 1 (Setup) e Phase 2 (Foundational)
2. Completar Phase 3 (User Story 1)
3. **PARAR e VALIDAR**: testar a História 1 isoladamente (cadastro básico com sinalização de erros)
4. Esse é o MVP: cadastro de cliente com nome, CPF, e-mail e data de nascimento

### Incremental Delivery

1. Setup + Foundational → base pronta
2. US1 (cadastro) → testar isoladamente → MVP
3. US2 (consulta + auditoria) → testar isoladamente
4. US3 (telefones) → testar isoladamente
5. US4 (endereços validados) → testar isoladamente
6. Cada história soma valor sem quebrar as anteriores
