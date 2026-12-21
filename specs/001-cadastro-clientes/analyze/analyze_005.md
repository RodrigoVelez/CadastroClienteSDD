# Relatório de Análise de Especificação — Cadastro de Clientes (revisão 5)

**Feature**: `001-cadastro-clientes` | **Data da análise**: 2026-12-20
**Constituição**: v2.0.0 (`.specify/memory/constitution.md`)
**Artefatos analisados**: `spec.md`, `plan.md`, `tasks.md`, `data-model.md`,
`contracts/clientes-api.md`, `research.md`, `quickstart.md`

**Motivo desta revisão**: `tasks.md` foi **regerado** pelo commit `58e8770`
("docs: regera tarefas sem a integração com IBGE"), depois de `plan.md`, `spec.md` e
`data-model.md` terem removido a consulta à API do IBGE (commits `7937420` e `6bfefb6`). A
numeração mudou de 84 para **83 tarefas** (T001–T083), de modo que todas as referências de
tarefa de `analyze_004.md` estão defasadas. Esta revisão reconfere a análise inteira sobre a
numeração atual.

**Extension hooks**: `.specify/extensions.yml` não existe — nenhum hook verificado
(nem `before_analyze`, nem `after_analyze`).

Este arquivo substitui `analyze_004.md`, que substituiu `analyze_003.md`, `analyze_002.md` e
`analyze_001.md`. Os identificadores de achado são mantidos idênticos aos das revisões
anteriores para preservar a rastreabilidade; `I1` e `U1` seguem vagos por terem sido
resolvidos na revisão 4.

---

## 1. Efeito da regeneração de `tasks.md`

A eliminação da segunda fonte oficial (API de localidades do IBGE) foi propagada de forma
consistente para as tarefas:

- **Nenhuma tarefa registra, implementa ou isola um cliente HTTP do IBGE.** T005 registra
  apenas o `HttpClient` do ViaCEP e afirma explicitamente que "nenhum cliente HTTP para a API
  do IBGE é registrado"; T011 substitui "o único" cliente externo nos testes; T069 implementa
  `ViaCepClient` como "única integração externa"; T083 verifica a ausência de cliente do IBGE
  no código.
- **O código IBGE vem do campo `ibge` da mesma resposta** em todas as tarefas que o tocam
  (T062, T065, T066, T069, T070, T071), coerente com FR-032a, com `data-model.md:110` e com
  `contracts/clientes-api.md:30-31,62-63`.
- **FR-035 não é citado por nenhuma tarefa** (aparece só na nota de rastreabilidade de
  `tasks.md:15`, declarando a remoção), como a spec exige.
- **As referências cruzadas internas da nova numeração estão corretas**: as duas fixtures
  (T010 → T012, T022, T034, T049, T064; T011 → T023, T035, T036, T050, T065, T066) conferem
  com a seção "Dependências de fixture"; T081 cita T030, T077, T078, T031, T045 e T076
  corretamente; não há referência a identificadores acima de T083 (resquício da numeração
  antiga).
- **Os quatro endpoints do contrato têm tarefa**: `POST /api/customers` (T028),
  `GET /api/customers` e `GET /api/customers/{id}` (T040),
  `GET /api/addresses/zip-code/{zipCode}` (T073).

Um único problema novo surgiu da regeneração (**I6**, ordenação de T005 × T069). Todos os
demais achados são herdados das revisões anteriores e nenhum deles foi resolvido por estes
commits.

---

## 2. Achados

| ID | Categoria | Severidade | Localização | Resumo | Recomendação |
|----|-----------|------------|-------------|--------|--------------|
| I6 | Inconsistência (ordenação) | MEDIUM | `tasks.md:42` (T005), `:199` (T069) | T005, na **Phase 1 (Setup)**, manda registrar "o `HttpClient` **tipado** do ViaCEP … com `Timeout = TimeSpan.FromSeconds(5)`" em `Program.cs`, mas a classe `ViaCepClient` só é criada em T069, na **Phase 6**; T069, por sua vez, declara depender do cliente "registrado em T005". Executadas na ordem declarada, as fases 1–5 não compilam (registro tipado de um tipo inexistente) — ou T005 precisa antecipar silenciosamente parte de T069. | Uma das duas: (a) reescrever T005 para registrar um `HttpClient` **nomeado** (`AddHttpClient("viacep")` com `BaseAddress` + timeout de 5s) e deixar a ligação ao tipo em T069; ou (b) mover a registração para T069 e deixar em T005 apenas a URL base/timeout em `appsettings`. A opção (a) preserva a dependência declarada por T069. |
| I2 | Inconsistência | LOW | `plan.md:127` ("Scale/Scope"); `spec.md:404-648` | "Scale/Scope" declara **64 requisitos funcionais vigentes** (FR-001 a FR-048b, "descontando o FR-035"). A spec tem **67** identificadores FR distintos; descontado FR-035, são **66** vigentes. A contagem errava em 2 antes da remoção do FR-035 (dizia 65 para 67) e continua errando em 2 depois dela. | Corrigir para 66 em `plan.md:127`. |
| I3 | Inconsistência | LOW | `plan.md:92-94` ("Performance Goals"); `spec.md:722-728`; `tasks.md:219` | O plano enuncia SC-004, SC-005 e SC-010 como metas de desempenho sem nenhuma ressalva, enquanto a spec ("Nota sobre os critérios de desempenho") e a Phase 7 de `tasks.md` declaram que os três estão **fora da verificação automatizada desta feature**. Quem ler só o plano conclui que há benchmark/teste de carga entre os entregáveis. | Acrescentar a "Performance Goals" uma frase remetendo à nota da spec e à da Phase 7 de `tasks.md`. |
| I4 | Inconsistência | LOW | `spec.md:528-538` (FR-032); `contracts/clientes-api.md:62-63`; `tasks.md:193` (T066) | FR-032 afirma que o código IBGE "DEVE ser obtido automaticamente na validação do endereço contra o serviço oficial de consulta de CEP feita **no momento da inclusão** (FR-040a)". O contrato diz o contrário de forma explícita: a obtenção autoritativa — a que de fato é gravada — acontece na revalidação do `POST` ("inclusive a obtenção do código IBGE do município, que é feita aqui de forma autoritativa"), e T066 verifica exatamente isso (`201` "com o código IBGE gravado a partir do campo `ibge` da mesma resposta … FR-040c"). O código persistido nunca vem da inclusão. | Ajustar FR-032 para "obtido automaticamente na validação contra a fonte oficial, tanto na inclusão (FR-040a) quanto na revalidação do salvamento (FR-040c), sendo esta última a que grava o valor". |
| U2 | Subespecificação | LOW | `plan.md:258-292` ("Project Structure"); `tasks.md:41,100,167,204` (T004, T027, T056, T074) | Dois caminhos citados por tarefas não existem na árvore do plano: `src/CadastroCliente.Api/Contracts/` (o plano lista apenas `Controllers/` sob a Api) e `src/CadastroCliente.Infrastructure/DependencyInjection.cs` (o plano lista apenas `Persistence/` e `ExternalServices/`). Não há conflito de camada, apenas lacuna de documentação. | Acrescentar `Contracts/` (DTOs de requisição/resposta) e `DependencyInjection.cs` à árvore de `plan.md`. |
| D1 | Duplicação | LOW | `spec.md:528-538` (FR-032); `:539-543` (FR-032a), `:576-586` (FR-038), `:591-596` (FR-040a) | FR-032 reproduz no próprio corpo regras já normatizadas por FR-032a (fonte do código IBGE), FR-038 (tratamento de indisponibilidade) e FR-040a (momento da validação), criando três pontos a manter em sincronia — e é essa reprodução que produz I4. | Reduzir FR-032 à composição do endereço e referenciar FR-032a/FR-038/FR-040a em vez de reproduzi-los. |
| D2 | Duplicação | LOW | `spec.md:44` (Clarifications), `:576-586` (FR-038), `:699-703` (SC-005); `plan.md:102`; `research.md` seção 4 | A conciliação "2 segundos é meta desejável, 5 segundos é o único critério de indisponibilidade" aparece com redação própria em **quatro** artefatos. Todas concordam hoje, mas qualquer ajuste futuro do timeout exige editar quatro lugares. | Manter a regra normativa apenas em FR-038; SC-005, Clarifications e plano apenas remetem a ele. |
| A1 | Ambiguidade | LOW | `spec.md:718-720` (SC-010) | "Sem degradação perceptível no tempo de resposta" não é mensurável. Mitigado pela nota que coloca o critério fora da verificação automatizada desta feature, com a conversão em p95/p99 adiada. | Nenhuma ação nesta feature; converter em limite numérico quando o critério for retomado. |
| C1 | Cobertura | LOW | `spec.md:495-496` (FR-021), `:524-525` (FR-030); `tasks.md:152,164` (T047, T053), `:185,198` (T061, T068) | FR-021 (telefone único vira principal automaticamente) e FR-030 (endereço único vira principal automaticamente) continuam sendo os **únicos** requisitos citados exclusivamente por **faixa** ("FR-019 a FR-022", "FR-028 a FR-031"), nunca nominalmente. A prosa das tarefas cobre o comportamento de forma explícita (T047: "telefone único vira principal automaticamente"; T061: idem para endereço), então não há lacuna de implementação — só de rastreabilidade granular exigida pelo "Fluxo de Desenvolvimento" da constituição. | Opcional: citar FR-021 nominalmente em T047/T053 e FR-030 em T061/T068. |
| C2 | Cobertura | LOW | `tasks.md:222` (T081); `spec.md:690-692` (SC-002) | T081 afirma cobrir "SC-001, SC-002, SC-003 e SC-009" pelos cenários manuais de `quickstart.md`. SC-002 exige explicitamente "um teste de usabilidade **com usuários reais**" (90% concluem na primeira tentativa) — um roteiro manual executado por quem implementa exercita o fluxo, mas não produz a medição que o critério define. SC-001, SC-003 e SC-009 são, de fato, observáveis nos cenários manuais. | Reescrever a frase final de T081 para "exercita SC-001, SC-003 e SC-009; SC-002 depende de teste de usabilidade com usuários reais, fora dos entregáveis desta feature" — ou acrescentar a SC-002 a mesma ressalva que SC-004/SC-005/SC-010 já têm na spec. |
| I5 | Inconsistência | LOW | `.specify/memory/constitution.md:123-135` (Princípio VII); `data-model.md:39-45`; `plan.md:150` | O Princípio VII nomeia os campos de auditoria como `CriadoEm`/`AlteradoEm` (pt-BR), enquanto o Princípio I exige identificadores de código em inglês e todos os artefatos da feature usam `CreatedAt`/`UpdatedAt`. Os artefatos estão corretos quanto ao Princípio I; a deriva está na própria constituição. | **Fora do escopo de `/speckit-analyze`**: tratar via `/speckit-constitution`, citando os campos como conceito em pt-BR e os identificadores em inglês. |

**Sem achados nas demais passagens**: não há placeholders não resolvidos
(TODO/TKTK/`???`/`<placeholder>`/`[NEEDS CLARIFICATION]`) em nenhum dos sete artefatos; não há
requisitos funcionais duplicados nem conflitantes (as superações registradas nas
Clarifications são explícitas e datadas); não há tarefa referenciando arquivo ou componente
fora do que plano e contrato definem (exceto U2, acima). Fora de I6, as fases respeitam
Setup → Foundational → US1..US4 → Polish, as tarefas de teste precedem as de implementação em
todas as fases, e as dependências declaradas (T013→T015→T016→T017→T018;
T024→T025/T026→T028→T029→T030; T053/T068 serializadas sobre `Customer.cs`; T031/T077/T078
serializadas sobre `CustomerForm.razor`) são coerentes com os caminhos de arquivo. Os
marcadores `[P]` não colidem: nenhum par `[P]` da mesma fase compartilha arquivo.

---

## 3. Cobertura de requisitos

**66/66 requisitos funcionais vigentes possuem ao menos uma tarefa associada** (FR-035 está
removido da spec e, corretamente, não é citado por nenhuma tarefa).

| Bloco de requisitos | Tem tarefa? | Tarefas | Observações |
|---|---|---|---|
| FR-001, FR-001a, FR-001b, FR-001c (tela, tipo de pessoa, rótulos) | Sim | T008, T013, T023, T028, T030 | FR-001b/FR-001c citados nominalmente em T030 |
| FR-002 a FR-007 (obrigatoriedade, documento, e-mail, data, nome em branco) | Sim | T006–T009, T014–T016, T021, T026, T083 | Inclui FR-003a/FR-003b (CNPJ alfanumérico) e FR-004a |
| FR-004, FR-004a (unicidade do documento) | Sim | T012, T018, T022, T023, T025, T028 | — |
| FR-008, FR-008a (limites de tamanho) | Sim | T017, T023, T027, T030, T064, T066, T071, T074, T077, T082 | Lado da tela verificado por T081 |
| FR-009, FR-010, FR-010a (identidade e auditoria do agregado) | Sim | T009, T012, T016, T047, T049, T053, T061, T064, T068 | — |
| FR-011 (duplo salvar) | Sim | T021, T022, T026, T031, T081 | Espelho antecipado registrado em `plan.md:219` |
| FR-012 (durabilidade) | Sim | T004, T012, T017, T018, T024, T025 | — |
| FR-013 a FR-018 (validação na tela) | Sim | T020, T023, T029, T030, T076, T078 | — |
| FR-019 a FR-027 (telefones) | Sim | T046–T059 | FR-021 só por faixa — ver C1 |
| FR-028 a FR-031 (endereços, principal) | Sim | T061, T063, T066, T068, T074, T076 | FR-030 só por faixa — ver C1 |
| FR-032, FR-032a (código IBGE, fonte única) | Sim | T005, T033, T036, T039, T060, T062, T064–T067, T069–T076, T083 | Momento da obtenção impreciso — ver I4 |
| FR-033 (sem número) | Sim | T060, T066, T067, T074, T078, T081 | Espelho antecipado registrado em `plan.md:217` |
| FR-034, FR-036 a FR-039 (CEP, divergência, indisponibilidade) | Sim | T005, T060, T062, T063, T065, T066, T069–T074, T076 | FR-039 é responsabilidade exclusiva da Api (T062, T065, T070, T073) |
| FR-040, FR-040a, FR-040b, FR-040c | Sim | T061, T063, T066, T068, T070, T072–T074, T076 | FR-040b citado em T076 |
| FR-041, FR-041a (listagem e ordenação) | Sim | T032, T034, T035, T037, T038, T040–T042 | Critério fixado em `lower(unaccent(name))` + desempate por `id` |
| FR-042, FR-042a, FR-043, FR-044 (busca única e total) | Sim | T032, T034, T035, T037, T038, T040, T042 | — |
| FR-045, FR-046, FR-047 (detalhe, marcação de principal, vazio) | Sim | T033, T035, T036, T039–T043, T057, T059, T075, T079 | — |
| FR-048, FR-048a, FR-048b (modal de auditoria) | Sim | T033, T036, T039, T044, T045, T081 | — |

### Critérios de sucesso

| Critério | Exige trabalho construível? | Tem tarefa? | Tarefas | Observações |
|---|---|---|---|---|
| SC-006 (unicidade sob concorrência) | Sim | Sim | T018, T022, T025 | Índice único é a garantia atômica |
| SC-006a (dígitos verificadores de CNPJ nos dois formatos) | Sim | Sim | T006, T015 | — |
| SC-007 (endereços válidos na base) | Sim | Sim | T064, T071, T072, T082 | Auditoria SQL em `quickstart.md` |
| SC-008 (exatamente um principal) | Sim | Sim | T047, T053, T061, T068, T082 | Auditoria SQL em `quickstart.md` |
| SC-001, SC-003, SC-009 | Não (observáveis nos cenários manuais) | N/A | T081 | Não exigem entregável |
| SC-002 | Não (exige usuários reais) | N/A | T081 (declarada, mas não produz a medição) | Ver C2 |
| SC-004, SC-005, SC-010 | Excluídos por decisão explícita | N/A | — | `spec.md:722-728` e `tasks.md:219`; ver I3 |

---

## 4. Cobertura de campos restritos (`data-model.md`)

Os **20** campos com restrição explícita continuam com citação de `data-model.md` e
identidade `Entidade.campo` em pelo menos uma tarefa de implementação, agora conferida sobre
a numeração regerada. **Nenhuma restrição declarada nas tarefas contradiz o `data-model.md`**
e **nenhuma citação ficou irresolvida**.

| Campo (`Entidade.campo`) | Localização canônica | Tarefas de implementação | Cobertura / consistência |
|---|---|---|---|
| `Customer.PersonType` (`char(1)`, `'F'`/`'J'`, `CHECK`) | `data-model.md:56`, `:166` | T013, T016, T017 | Consistente (T012 confere o `CHECK`) |
| `Customer.Name` (200) | `data-model.md:57` | T016, T017 (200), T027 (200), T030 (200) | Consistente |
| `Customer.Document` (14, normalizado, único) | `data-model.md:58`, `:161` | T015, T016, T017 (14), T025 | Consistente (`varchar(14)` em T012/T017) |
| `Customer.Email` (254) | `data-model.md:59` | T014, T016, T017 (254), T027 (254), T030 (254) | Consistente |
| `Customer.BirthOrFoundationDate` (opcional, sem data futura) | `data-model.md:60` | T016, T026 | Consistente |
| `Customer.CreatedAt` / `Customer.UpdatedAt` (UTC, `UpdatedAt` anulável) | `data-model.md:61-62`, `:179` | T016, T017 | Consistente (T012 confere `timestamptz` + nulidade) |
| `Address.ZipCode` (8) | `data-model.md:102` | T067, T071 (8) | Consistente; formato validado só na Api (FR-039) |
| `Address.Street` (100, obrigatório) | `data-model.md:103` | T067, T071 (100), T074 (100), T077 (100) | Consistente; obrigatoriedade no CEP geral resolvida por FR-037b |
| `Address.Number` (10, condicional) | `data-model.md:104` | T067, T071 (10), T074 (10), T077 (10) | Consistente |
| `Address.HasNoNumber` | `data-model.md:105` | T067, T078 | Consistente |
| `Address.Complement` (100, opcional) | `data-model.md:106` | T067, T071 (100), T074 (100), T077 (100) | Consistente |
| `Address.District` (100, obrigatório) | `data-model.md:107` | T067, T071 (100), T074 (100), T077 (100) | Consistente |
| `Address.City` (100, somente leitura) | `data-model.md:108` | T067, T070, T071 (100) | Consistente (T077 registra a ausência de `maxlength`) |
| `Address.State` (2, somente leitura) | `data-model.md:109` | T067, T070, T071 (2) | Consistente |
| `Address.CityIbgeCode` (7, `NOT NULL`, nunca exposto) | `data-model.md:110`, `:181` | T067, T070, T071 (7) | Consistente; ausência nas respostas garantida por T039, T073, T074, T075 |
| `Address.IsPrimary` | `data-model.md:111` | T067, T068 | Consistente |
| `Phone.Number` (11, só dígitos, DDD 11-99) | `data-model.md:139`, `:174` | T051, T054 (11) | Consistente (`varchar(11)` em T049) |
| `Phone.IsPrimary` | `data-model.md:140` | T051, T053, T054 | Consistente |
| `PhoneMessagingApp.App` (enum `MessagingApp`) | `data-model.md:154` | T052, T054 | Consistente |
| `PhoneMessagingApp.OtherAppName` (100, condicional) | `data-model.md:155` | T052, T054 (100) | Consistente |

---

## 5. Conformidade com a Constituição

**Nenhuma violação de princípio MUST identificada.**

- **Princípio I (Idioma)**: identificadores em inglês em todos os artefatos; `'F'`/`'J'`
  tratados como valores de dado, com justificativa em `plan.md:144` e `data-model.md:24-28`.
  A deriva de nome dos campos de auditoria (I5) está na própria constituição, não nos
  artefatos da feature.
- **Princípio II (Camadas)**: a "Nota de espelho antecipado" (`plan.md:209-233`) e a
  Constitution Check (`plan.md:145`) listam exatamente os três comportamentos que a tela
  decide localmente — limites de digitação (FR-008/FR-008a), exigência de número (FR-033) e
  bloqueio do salvar (FR-011) —, idênticos aos de `tasks.md:17`, e cada um tem tarefa (T030,
  T077; T078; T031). Nenhuma tarefa coloca regra de negócio em controller ou na Web; T083
  verifica isso ao final.
- **Princípio III (SOLID/Clean Code)**: verificação delegada a T083; a regra "qual documento
  o tipo exige" está só no value object `Document` (T015), e a resolução
  CEP → logradouro/bairro/município/UF/código IBGE só em `ResolveAddress` (T070), reutilizado
  nos dois momentos de validação.
- **Princípio IV (Testes)**: xUnit nativo, sem FluentAssertions, sem EF Core InMemory,
  Testcontainers com `postgres:18` nas duas fixtures (T010, T011), testes antes da
  implementação em todas as fases, `HttpMessageHandler` fake para o ViaCEP (agora um único
  dublê externo) e `FakeTimeProvider` para auditoria. Verificado por T080.
- **Princípio V (Simplicidade)**: nada além da spec; a eliminação da API do IBGE reduziu o
  plano a uma integração externa; o método que atualiza `UpdatedAt` tem justificativa
  explícita em `plan.md:235-239`; a ausência de framework de teste de componente Blazor é
  decisão consciente registrada em `tasks.md:17`.
- **Princípio VI (Validação/erros)**: ProblemDetails em todos os caminhos de erro (T019),
  limites validados na borda (T027, T074), tradução da violação de índice único em resultado
  de negócio (T025), erros de endereço e telefone indexados.
- **Princípio VII (Auditoria de agregados)**: auditoria só na raiz, `UpdatedAt` anulável,
  UTC, `TimeProvider` injetado, campos ausentes dos DTOs de entrada — verificado por T009,
  T012, T023, T036, T049, T064 e T082.
- **Fluxo de Desenvolvimento (rastreabilidade)**: as 83 tarefas citam FR, SC e/ou princípio.
  Apenas FR-021 e FR-030 dependem exclusivamente de faixas (C1), classificado como
  rastreabilidade (LOW), não como violação.

---

## 6. Tarefas sem requisito mapeado

T001, T002, T003, T010, T011, T019 (Setup/Foundational) e T080, T083 (Polish) não mapeiam
para um FR específico — referenciam princípios da constituição, `plan.md` ("Project
Structure") e `research.md`. Isso é esperado para tarefas de infraestrutura de solução e de
verificação final e **não** é tratado como achado. (T005, que na revisão 4 estava nesta lista,
agora cita FR-032a e FR-038.)

---

## 7. Métricas

- **Requisitos funcionais**: 67 identificadores distintos; **66 vigentes** (FR-035 removido)
- **Critérios de sucesso**: 11 (4 exigem trabalho construível: SC-006, SC-006a, SC-007,
  SC-008; 3 excluídos por decisão explícita: SC-004, SC-005, SC-010; 4 são métricas de
  usabilidade: SC-001, SC-002, SC-003, SC-009)
- **Tarefas**: 83 (T001–T083)
- **Cobertura de requisitos (≥ 1 tarefa)**: 66/66 = **100%** (por citação nominal:
  64/66 = 97%; FR-021 e FR-030 apenas por faixa)
- **Cobertura de critérios de sucesso construíveis**: 4/4 = **100%**
- **Cobertura de campos restritos**: 20/20 = **100%**; **0** contradições de restrição;
  **0** citações irresolvidas
- **Contagem de ambiguidades**: 1 (A1, mitigada por decisão explícita)
- **Contagem de duplicações**: 2 (D1, D2)
- **Problemas CRITICAL**: **0**
- **Problemas HIGH**: **0**
- **Problemas MEDIUM**: **1** (I6, novo)
- **Total de achados**: 11 (1 MEDIUM + 10 LOW)

---

## 8. Próximas ações

**Não há achados CRITICAL nem HIGH.** O único MEDIUM (I6) não afeta arquitetura nem escopo,
mas afeta a **ordem de execução**: vale corrigi-lo antes de `/speckit-implement`, porque
quem executar T005 literalmente terá de antecipar parte de T069 ou produzir um registro que
não compila.

1. `tasks.md` — **recomendado antes de implementar**: reescrever T005 para registrar um
   `HttpClient` **nomeado** do ViaCEP (URL base + timeout de 5s), deixando a ligação ao tipo
   `ViaCepClient` em T069 (I6); opcionalmente, citar FR-021 em T047/T053 e FR-030 em
   T061/T068 (C1) e ajustar a frase de cobertura de SC-002 em T081 (C2).
2. `plan.md`: contagem de 64 → 66 FRs vigentes (I2); ressalva de desempenho em "Performance
   Goals" remetendo à nota da spec e à da Phase 7 (I3); `Contracts/` e
   `DependencyInjection.cs` na árvore de "Project Structure" (U2).
3. `spec.md`: redação de FR-032 quanto ao momento da obtenção do código IBGE (I4) e sua
   redução à composição do endereço, referenciando FR-032a/FR-038/FR-040a (D1); remissão a
   FR-038 em SC-005 em vez de repetir a regra dos 2s/5s (D2).
4. `/speckit-constitution` (fora do escopo desta análise): alinhar o Princípio VII ao
   Princípio I quanto a `CriadoEm`/`AlteradoEm` × `CreatedAt`/`UpdatedAt` (I5).
5. A1: nenhuma ação nesta feature; converter SC-010 em limite numérico (p95/p99 sob carga
   definida) quando o critério for retomado.

Nenhuma reexecução de `/speckit-specify`, `/speckit-plan`, `/speckit-clarify` ou
`/speckit-tasks` é necessária — os itens 1 a 3 são edições pontuais.
