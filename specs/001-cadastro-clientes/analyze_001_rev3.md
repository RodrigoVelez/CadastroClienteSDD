# Relatório de Análise de Especificação — Cadastro de Clientes (revisão 3)

**Feature**: `001-cadastro-clientes` | **Data da análise**: 2026-12-20
**Constituição**: v2.0.0 (`.specify/memory/constitution.md`)
**Artefatos analisados**: `spec.md`, `plan.md`, `tasks.md`, `data-model.md`,
`contracts/clientes-api.md`, `research.md`, `quickstart.md`

**Extension hooks**: `.specify/extensions.yml` não existe — nenhum hook verificado
(nem `before_analyze`, nem `after_analyze`).

---

## Relação com `analyze_001_rev2.md`

Os commits `9107566`, `f21adac` e `36e57d1` resolveram **12 dos 14 achados** da revisão 2:

| Achado rev2 | Situação | Evidência |
|---|---|---|
| G1 (HIGH) — cenários manuais inexistentes em `quickstart.md` | ✅ Resolvido | `quickstart.md:94-129` (limite de digitação e duplo salvar), `:269-302` ("não possui número" e limites de endereço); T082 os referencia corretamente |
| U1 (MEDIUM) — fixture de Testcontainers para `Api.Tests` | ✅ Resolvido | T011 cria `ApiTestFixture`; `tasks.md:13` e `:244` declaram as dependências |
| U2 (MEDIUM) — modelo de hospedagem do Blazor indefinido | ✅ Resolvido | `research.md` seção 8.1; `plan.md:57-90`; T001, T002, T044, T045 |
| U3 (MEDIUM) — logradouro/bairro vazios (CEP geral) | ✅ Resolvido | FR-037b; `research.md` 2.1; T060, T062, T065, T066, T069, T074, T075, T077 |
| I1 (MEDIUM) — classificação de FR-035 (422 × 503) | ✅ Resolvido | FR-035 passa a distinguir por momento/origem, alinhado ao contrato e a T062 |
| I2 (MEDIUM) — espelho antecipado não registrado no plano | ✅ Resolvido (parcialmente) | `plan.md:205-229` ("Nota de espelho antecipado") — mas ver **I1** abaixo |
| I3 (LOW) — contagem de requisitos no plano | ⚠️ Persiste com novo valor | `plan.md:126` passou de 62 → 65; a spec tem **67** |
| I4 (LOW) — redação "em vez de" em FR-008/FR-008a | ✅ Resolvido | FR-008 e FR-008a agora dizem "a tela DEVE impedir … **e** a API DEVE validar" |
| I5 (LOW) — `CriadoEm`/`AlteradoEm` na constituição | ⚠️ Persiste | Fora do escopo de `/speckit-analyze` — ver **I5** abaixo |
| C1 (LOW) — FR-012 sem citação | ✅ Resolvido | T004, T012, T017, T018, T024, T025 |
| C2 (LOW) — FR-001b e FR-040b sem citação | ✅ Resolvido | T030 (FR-001b), T077 (FR-040b) |
| C3 (LOW) — critério de ordenação indefinido | ✅ Resolvido | FR-041a; T032, T034, T035, T037, T038 |
| D1 (LOW) — duplicação interna de FR-032 | ⚠️ Persiste | Ver **D1** abaixo |
| A1 (LOW) — SC-010 não mensurável | ⚠️ Persiste (mitigado) | Ver **A1** abaixo |

Este arquivo substitui `analyze_001.md` e `analyze_001_rev2.md`.

---

## Achados

| ID | Categoria | Severidade | Localização | Resumo | Recomendação |
|----|-----------|------------|-------------|--------|--------------|
| I1 | Inconsistência | MEDIUM | `tasks.md:17`; `plan.md:205-216` (tabela da "Nota de espelho antecipado") | `tasks.md:17` afirma que os **três** comportamentos de tela que cita — limites de digitação (FR-008/FR-008a), controle "não possui número" (FR-033) e **bloqueio do botão salvar durante o envio (FR-011)** — estão "registrado[s] na 'Nota de espelho antecipado' de `plan.md`". A tabela do plano tem outras três linhas: número do endereço (FR-033), `maxlength` (FR-008/FR-008a) e **validação do formato do CEP (FR-039)**. O bloqueio do botão salvar (T031) **não** consta do plano, embora seja igualmente uma decisão tomada localmente pela Web sem resposta da Api que a autorize. | Acrescentar à tabela de `plan.md` a linha do bloqueio do botão salvar (regra autoritativa espelhada: índice único de `document` + `409`, requisito FR-011), ou corrigir `tasks.md:17` para citar FR-039 no lugar de FR-011. |
| U1 | Subespecificação | MEDIUM | `plan.md:215` (linha FR-039 da tabela); `tasks.md:207` (T077); `quickstart.md:211-213` | A tabela de espelho antecipado declara que **a tela valida o formato do CEP antes de consultar a fonte oficial** (FR-039), mas nenhuma tarefa implementa essa verificação na Web: T077 descreve apenas "a inclusão chama o lookup de CEP e só adiciona à lista quando a resposta é `200`", tratando `422` como mais um motivo de recusa vindo da Api. T082 também não lista FR-039 entre os comportamentos de tela sem teste automatizado. O passo 4 da História 4 em `quickstart.md` é ambíguo quanto a isso ("conferir na aba de rede do navegador **ou** no log da Api"): a primeira leitura exige que a tela nem chame a Api; a segunda aceita a chamada ao lookup desde que não haja consulta externa. FR-039 em si **está** coberto no servidor (T062, T065, T071, T074). | Decidir e registrar um dos dois caminhos: (a) remover a linha FR-039 da tabela do plano e deixar a verificação só na Api — ajustando o passo 4 de `quickstart.md` para "nenhuma chamada ao ViaCEP/IBGE (conferir no log da Api)"; ou (b) acrescentar a T077 (ou nova tarefa) a validação local do formato do CEP antes de chamar o lookup e incluí-la em T082. |
| I2 | Inconsistência | LOW | `plan.md:126` ("Scale/Scope"); `spec.md:404-639` | "Scale/Scope" declara **65 requisitos funcionais (FR-001 a FR-048b, contando os identificadores sufixados)**. A spec contém **67** identificadores FR distintos, sem duplicidades — a contagem não foi atualizada após a inclusão de FR-037b e FR-041a. | Corrigir para 67 em `plan.md:126`. |
| I3 | Inconsistência | LOW | `plan.md:92-94` ("Performance Goals"); `spec.md:709-715`; `tasks.md:220` | O plano enuncia SC-004, SC-005 e SC-010 como metas de desempenho sem nenhuma ressalva, enquanto a spec ("Nota sobre os critérios de desempenho") e a Phase 7 de `tasks.md` declaram explicitamente que os três estão **fora da verificação automatizada desta feature**. Leitor que consulte só o plano conclui que há benchmark/teste de carga entre os entregáveis. | Acrescentar a "Performance Goals" uma frase remetendo à nota da spec e à nota da Phase 7 de `tasks.md`. |
| I4 | Inconsistência | LOW | `spec.md:522-530` (FR-032); `contracts/clientes-api.md:256-261`; `tasks.md:201,203` (T071, T073) | FR-032 afirma que o código IBGE "DEVE ser obtido automaticamente na validação do endereço contra as fontes oficiais feita **no momento da inclusão** (FR-040a)". O contrato é explícito em sentido diferente: o lookup de inclusão resolve o código apenas para poder recusar cedo, "o resultado deste lookup **não** é reaproveitado pelo servidor", e a resolução autoritativa — a que de fato é gravada — é refeita na revalidação do `POST` (FR-040c, T073). O código IBGE persistido nunca vem da inclusão. | Ajustar FR-032 para "obtido automaticamente na validação contra as fontes oficiais, tanto na inclusão (FR-040a) quanto na revalidação do salvamento (FR-040c), sendo esta última a que grava o valor". |
| U2 | Subespecificação | LOW | `tasks.md:41,100,167,205` (T004, T027, T056, T075); `plan.md:255-287` ("Project Structure") | Duas pastas/arquivos citados por tarefas não existem na árvore de "Project Structure" do plano: `src/CadastroCliente.Api/Contracts/` (o plano lista apenas `Controllers/` sob a Api) e `src/CadastroCliente.Infrastructure/DependencyInjection.cs` (o plano lista apenas `Persistence/` e `ExternalServices/`). Não há conflito de camada, apenas lacuna de documentação. | Acrescentar `Contracts/` (DTOs de requisição/resposta) e `DependencyInjection.cs` à árvore de `plan.md`. |
| D1 | Duplicação | LOW | `spec.md:522-530` (FR-032); `spec.md:531-533` (FR-032a), `:572-579` (FR-038), `:584-588` (FR-040a) | FR-032 reproduz no próprio corpo regras já normatizadas por FR-032a (fonte do código IBGE), FR-038 (tratamento de indisponibilidade) e FR-040a (momento da validação), criando três pontos a manter em sincronia — e é justamente essa reprodução que produz I4. | Reduzir FR-032 à composição do endereço e referenciar FR-032a/FR-038/FR-040a em vez de reproduzi-los. |
| D2 | Duplicação | LOW | `spec.md:44` (Clarifications), `:572-579` (FR-038), `:688-692` (SC-005); `plan.md:102-103`; `research.md` seção 4 | A conciliação "2 segundos é meta desejável, 5 segundos é o único critério de indisponibilidade" aparece com redação própria em **quatro** artefatos. Todas as formulações concordam hoje, mas qualquer ajuste futuro do timeout exige editar quatro lugares. | Manter a regra normativa apenas em FR-038 e deixar SC-005/Clarifications/plano apenas remetendo a ele. |
| A1 | Ambiguidade | LOW | `spec.md:705-707` (SC-010) | "Sem degradação perceptível no tempo de resposta" não é mensurável. Mitigado pela nota que coloca o critério fora da verificação automatizada desta feature, com a conversão em p95/p99 adiada para iniciativa posterior. | Nenhuma ação nesta feature; converter em limite numérico quando o critério for retomado. |
| C1 | Cobertura | LOW | `spec.md:489-490` (FR-021), `spec.md:518-519` (FR-030); `tasks.md:152,164,169` (T047, T053, T058), `:185,198,207` (T061, T068, T077) | FR-021 (telefone único vira principal automaticamente) e FR-030 (endereço único vira principal automaticamente) são os **únicos** requisitos citados exclusivamente por **faixa** de identificadores ("FR-019 a FR-022", "FR-028 a FR-031"), nunca individualmente. A prosa das tarefas cobre o comportamento explicitamente ("telefone único vira principal automaticamente" em T047; "endereço único vira principal automaticamente" em T061), então não há lacuna real de implementação — apenas de rastreabilidade granular exigida pelo "Fluxo de Desenvolvimento" da constituição. | Opcional: citar FR-021 e FR-030 nominalmente em T047/T053 e T061/T068. |
| I5 | Inconsistência | LOW | `.specify/memory/constitution.md:123-135` (Princípio VII); `data-model.md:39-45`; `plan.md:147` | O Princípio VII nomeia os campos de auditoria como `CriadoEm`/`AlteradoEm` (pt-BR), enquanto o Princípio I exige identificadores de código em inglês e todos os artefatos da feature usam `CreatedAt`/`UpdatedAt`. Os artefatos estão corretos quanto ao Princípio I; a deriva está na própria constituição. | **Fora do escopo de `/speckit-analyze`**: tratar via `/speckit-constitution`, citando os campos como conceito em pt-BR e os identificadores em inglês. |

**Sem achados nas demais passagens**: não há placeholders não resolvidos (TODO/TKTK/`???`/`[NEEDS CLARIFICATION]`) em nenhum dos sete artefatos; não há requisitos funcionais duplicados nem conflitantes; não há contradições de ordenação de tarefas. As fases de `tasks.md` respeitam Setup → Foundational → US1..US4 → Polish; em todas as fases as tarefas de teste precedem as de implementação; as dependências declaradas (T010/T011 → testes de integração; T013→T015→T016→T017→T018; T024→T025/T026→T028→T029→T030; T053/T068 serializadas sobre `Customer.cs`; T031/T078/T079 serializadas sobre `CustomerForm.razor`) são coerentes com os caminhos de arquivo. Os marcadores `[P]` não colidem: nenhum par de tarefas marcadas `[P]` na mesma fase compartilha arquivo.

---

## Cobertura de requisitos

**67/67 requisitos funcionais possuem ao menos uma tarefa associada.** Resumo por bloco
(IDs conferidos tarefa a tarefa; faixas de identificadores contabilizadas como citação):

| Bloco de requisitos | Tem tarefa? | Tarefas | Observações |
|---|---|---|---|
| FR-001, FR-001a, FR-001b, FR-001c (tela, tipo de pessoa, rótulos) | Sim | T008, T013, T023, T028, T030 | FR-001b/FR-001c citados nominalmente em T030 |
| FR-002 a FR-007 (obrigatoriedade, documento, e-mail, data, nome em branco) | Sim | T006–T009, T014–T016, T021, T026, T083 | Inclui FR-003a/FR-003b (CNPJ alfanumérico) e FR-004a |
| FR-004, FR-004a (unicidade do documento) | Sim | T012, T018, T022, T023, T025, T028, T083 | — |
| FR-008, FR-008a (limites de tamanho) | Sim | T017, T023, T027, T030, T064, T066, T072, T075, T078, T082, T083 | Lado da tela verificado por T082 (`quickstart.md` passos 12-15 e 17-19) |
| FR-009, FR-010, FR-010a (identidade e auditoria do agregado) | Sim | T009, T012, T016, T047, T049, T053, T061, T064, T068 | — |
| FR-011 (duplo salvar) | Sim | T021, T022, T026, T031, T082 | Ver I1 |
| FR-012 (durabilidade) | Sim | T004, T012, T017, T018, T024, T025 | Resolvido desde a rev2 |
| FR-013 a FR-018 (validação na tela) | Sim | T020, T023, T029, T030, T077, T079 | — |
| FR-019 a FR-027 (telefones) | Sim | T046–T058 | FR-021 só por faixa — ver C1 |
| FR-028 a FR-031 (endereços, principal) | Sim | T061, T063, T066, T068, T075, T077 | FR-030 só por faixa — ver C1 |
| FR-032, FR-032a (código IBGE) | Sim | T033, T036, T039, T060, T062, T064–T067, T070–T072, T074–T077, T083 | Momento da obtenção impreciso — ver I4 |
| FR-033 (sem número) | Sim | T060, T066, T067, T075, T079, T082 | Espelho antecipado registrado no plano |
| FR-034 a FR-039 (fontes oficiais, município/UF, CEP) | Sim | T005, T060, T062, T063, T065, T066, T069–T075, T077, T078, T082 | FR-039 na tela — ver U1 |
| FR-040, FR-040a, FR-040b, FR-040c | Sim | T061, T063, T066, T068, T071, T073–T075, T077 | FR-040b citado em T077 |
| FR-041, FR-041a (listagem e ordenação) | Sim | T032, T034, T035, T037, T038, T040, T041, T042 | Critério fixado em `lower(unaccent(name))` + desempate por `id` |
| FR-042, FR-042a, FR-043, FR-044 (busca única e total) | Sim | T032, T034, T035, T037, T038, T040, T042 | — |
| FR-045, FR-046, FR-047 (detalhe, marcação de principal, vazio) | Sim | T033, T035, T036, T039–T043, T057, T059, T076, T080 | — |
| FR-048, FR-048a, FR-048b (modal de auditoria) | Sim | T033, T036, T039, T044, T045, T082 | — |

### Critérios de sucesso

| Critério | Exige trabalho construível? | Tem tarefa? | Tarefas | Observações |
|---|---|---|---|---|
| SC-006 (unicidade sob concorrência) | Sim | Sim | T018, T022, T025 | Índice único é a garantia atômica |
| SC-006a (dígitos verificadores de CNPJ nos dois formatos) | Sim | Sim | T006, T015 | — |
| SC-007 (endereços válidos na base) | Sim | Sim | T064, T072, T073, T083 | Auditoria SQL em `quickstart.md` |
| SC-008 (exatamente um principal) | Sim | Sim | T047, T053, T061, T068, T083 | Auditoria SQL em `quickstart.md` |
| SC-001, SC-002, SC-003, SC-009 | Não (métricas de usabilidade com usuários reais) | N/A | T082 (parcial) | Exercitados pelos cenários manuais; não exigem entregável |
| SC-004, SC-005, SC-010 | Excluídos por decisão explícita | N/A | — | `spec.md:709-715` e `tasks.md:220`; ver I3 |

---

## Cobertura de campos restritos (`data-model.md`)

Todos os **20** campos com restrição explícita possuem citação de `data-model.md` com
identidade `Entidade.campo` em pelo menos uma tarefa de implementação, e **nenhuma restrição
declarada nas tarefas contradiz o `data-model.md`**.

| Campo (`Entidade.campo`) | Localização canônica | Tarefas de implementação | Cobertura / consistência |
|---|---|---|---|
| `Customer.PersonType` (`char(1)`, `'F'`/`'J'`, `CHECK`) | `data-model.md:56`, `:165` | T013, T016, T017 | Consistente (T012 confere o `CHECK`) |
| `Customer.Name` (200) | `data-model.md:57` | T016, T017 (200), T027 (200), T030 (200) | Consistente |
| `Customer.Document` (14, normalizado, único) | `data-model.md:58`, `:160` | T015, T016, T017 (14), T025 | Consistente (`varchar(14)` em T012/T017) |
| `Customer.Email` (254) | `data-model.md:59` | T014, T016, T017 (254), T027 (254), T030 (254) | Consistente |
| `Customer.BirthOrFoundationDate` (opcional, sem data futura) | `data-model.md:60` | T016, T026 | Consistente |
| `Customer.CreatedAt` / `Customer.UpdatedAt` (UTC, `UpdatedAt` anulável) | `data-model.md:61-62`, `:178` | T016, T017 | Consistente (T012 confere `timestamptz` + nulidade) |
| `Address.ZipCode` (8) | `data-model.md:102` | T067, T072 (8) | Consistente |
| `Address.Street` (100, obrigatório) | `data-model.md:103` | T067, T072 (100), T075 (100), T078 (100) | Consistente; obrigatoriedade no CEP geral resolvida por FR-037b |
| `Address.Number` (10, condicional) | `data-model.md:104` | T067, T072 (10), T075 (10), T078 (10) | Consistente |
| `Address.HasNoNumber` | `data-model.md:105` | T067, T079 | Consistente |
| `Address.Complement` (100, opcional) | `data-model.md:106` | T067, T072 (100), T075 (100), T078 (100) | Consistente |
| `Address.District` (100, obrigatório) | `data-model.md:107` | T067, T072 (100), T075 (100), T078 (100) | Consistente |
| `Address.City` (100, somente leitura) | `data-model.md:108` | T067, T072 (100) | Consistente (T078 registra explicitamente a ausência de `maxlength`) |
| `Address.State` (2, somente leitura) | `data-model.md:109` | T067, T072 (2) | Consistente |
| `Address.CityIbgeCode` (7, `NOT NULL`, nunca exposto) | `data-model.md:110`, `:180` | T067, T071, T072 (7) | Consistente; ausência nas respostas garantida por T039, T074, T075, T076 |
| `Address.IsPrimary` | `data-model.md:111` | T067, T068 | Consistente |
| `Phone.Number` (11, só dígitos, DDD 11-99) | `data-model.md:138`, `:173` | T051, T054 (11) | Consistente (`varchar(11)` em T049) |
| `Phone.IsPrimary` | `data-model.md:139` | T051, T053, T054 | Consistente |
| `PhoneMessagingApp.App` (enum `MessagingApp`) | `data-model.md:153` | T052, T054 | Consistente |
| `PhoneMessagingApp.OtherAppName` (100, condicional) | `data-model.md:154` | T052, T054 (100) | Consistente |

**Citações irresolvidas**: nenhuma. Todas as referências a `data-model.md` nas tarefas
identificam um `Entidade.campo` existente, com associação explícita entre o campo citado e
sua definição canônica.

---

## Conformidade com a Constituição

**Nenhuma violação de princípio MUST identificada.** Observações:

- **Princípio I (Idioma)**: identificadores em inglês em todos os artefatos; `'F'`/`'J'`
  tratados como valores de dado, com justificativa em `plan.md:141` e `data-model.md:24-28`.
  A deriva de nome dos campos de auditoria (I5) está na própria constituição, não nos
  artefatos da feature.
- **Princípio II (Camadas)**: camadas e direção de dependência corretas em T001 (Web sem
  referência a Domain/Application/Infrastructure); nenhuma regra de negócio na Web ou nos
  controllers. Os três comportamentos decididos localmente pela tela estão registrados como
  espelho antecipado em `plan.md:205-229` — **com a lacuna de I1/U1** (bloqueio do salvar
  ausente da tabela; validação de formato de CEP na tabela sem tarefa correspondente).
  Nenhuma das duas lacunas é violação do princípio: são de registro/rastreabilidade.
- **Princípio III (SOLID/Clean Code)**: verificação delegada a T084; nenhuma decisão de
  design força duplicação — a regra "qual documento o tipo exige" está só no value object
  `Document`, e a resolução CEP → município/UF → IBGE só em `ResolveAddress` (T071),
  reutilizado nos dois momentos de validação.
- **Princípio IV (Testes)**: xUnit nativo, sem FluentAssertions, sem EF Core InMemory,
  Testcontainers com `postgres:18` nas duas fixtures (T010, T011), testes antes da
  implementação em todas as fases, `HttpMessageHandler` fake para ViaCEP/IBGE e
  `FakeTimeProvider` para auditoria. Verificado por T081.
- **Princípio V (Simplicidade)**: nada além da spec; o método que atualiza `UpdatedAt` tem
  justificativa explícita em `plan.md:231-235` ("Nota de escopo"); a ausência de framework
  de teste de componente Blazor é decisão consciente registrada em `tasks.md:17`.
- **Princípio VI (Validação/erros)**: ProblemDetails em todos os caminhos de erro (T019),
  limites validados na borda (T027, T075), tradução da violação de índice único em resultado
  de negócio (T025), erros de endereço e telefone indexados.
- **Princípio VII (Auditoria de agregados)**: auditoria só na raiz, `UpdatedAt` anulável,
  UTC, `TimeProvider` injetado, campos ausentes dos DTOs de entrada — verificado por T009,
  T012, T023, T036, T049, T064 e T083.
- **Fluxo de Desenvolvimento (rastreabilidade)**: todas as 84 tarefas citam FR, SC e/ou
  princípio. Apenas FR-021 e FR-030 dependem exclusivamente de faixas de identificadores
  (C1), classificado como rastreabilidade (LOW), não como violação.

---

## Tarefas sem requisito mapeado

T001, T002, T003, T005, T010, T011, T019 (Setup/Foundational) e T081, T084 (Polish) não
mapeiam para um FR específico — referenciam princípios da constituição, `plan.md`
("Project Structure") e `research.md`. Isso é esperado para tarefas de infraestrutura de
solução e de verificação final e **não** é tratado como achado.

---

## Métricas

- **Requisitos funcionais**: 67 (FR-001 a FR-048b, identificadores distintos)
- **Critérios de sucesso**: 11 (4 exigem trabalho construível: SC-006, SC-006a, SC-007,
  SC-008; 3 excluídos por decisão explícita: SC-004, SC-005, SC-010; 4 são métricas de
  usabilidade com usuários reais)
- **Tarefas**: 84 (T001–T084)
- **Cobertura de requisitos (≥ 1 tarefa)**: 67/67 = **100%** (por citação nominal:
  65/67 = 97%; FR-021 e FR-030 apenas por faixa)
- **Cobertura de critérios de sucesso construíveis**: 4/4 = **100%**
- **Cobertura de campos restritos**: 20/20 = **100%**; **0** contradições de restrição;
  **0** citações irresolvidas
- **Contagem de ambiguidades**: 1 (A1, mitigada por decisão explícita)
- **Contagem de duplicações**: 2 (D1, D2)
- **Problemas CRITICAL**: **0**
- **Problemas HIGH**: **0**
- **Total de achados**: 11 (2 MEDIUM, 9 LOW)

---

## Próximas ações

Não há problemas CRITICAL nem HIGH: **a feature está liberada para `/speckit-implement`.**
Os dois MEDIUM são de registro/documentação e não bloqueiam a implementação, mas são baratos
de resolver agora:

1. **I1 (MEDIUM)** — alinhar `tasks.md:17` com a tabela de `plan.md:211-215`: acrescentar a
   linha do bloqueio do botão salvar (FR-011) à "Nota de espelho antecipado" **ou** corrigir
   a frase de `tasks.md` para citar FR-039 no lugar de FR-011. Edição manual em `plan.md`
   (recomendado) ou `tasks.md`.
2. **U1 (MEDIUM)** — decidir se a validação do formato do CEP acontece também na tela: ou
   remover a linha FR-039 da tabela do plano e desambiguar o passo 4 da História 4 em
   `quickstart.md`, ou acrescentar a verificação local a T077 e incluí-la em T082.
3. **LOW agrupáveis em um único passe de edição**:
   - `plan.md`: contagem de 65 → 67 FRs (I2), ressalva de desempenho em "Performance Goals"
     (I3), `Contracts/` e `DependencyInjection.cs` na árvore de estrutura (U2).
   - `spec.md`: redação de FR-032 quanto ao momento da obtenção do código IBGE (I4) e sua
     redução à composição do endereço, referenciando FR-032a/FR-038/FR-040a (D1); remissão
     a FR-038 em SC-005 em vez de repetir a regra dos 2s/5s (D2).
   - `tasks.md`: citar FR-021 em T047/T053 e FR-030 em T061/T068 (C1).
4. **I5 (LOW)** — pertence a uma emenda de constituição (`/speckit-constitution`), fora do
   escopo desta análise. Nenhuma ação em `spec.md`/`plan.md`/`tasks.md`.
5. **A1 (LOW)** — nenhuma ação nesta feature; converter SC-010 em limite numérico
   (p95/p99 sob carga definida) quando o critério for retomado em iniciativa posterior.

Comandos sugeridos: edição manual de `plan.md` (I1, I2, I3, U2), `spec.md` (I4, D1, D2),
`tasks.md` (C1) e `quickstart.md` (U1). Nenhuma reexecução de `/speckit-specify`,
`/speckit-plan`, `/speckit-clarify` ou `/speckit-tasks` é necessária — nenhum achado afeta
arquitetura, escopo ou decomposição de tarefas.
