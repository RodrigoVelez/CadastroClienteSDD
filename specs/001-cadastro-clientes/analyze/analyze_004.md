# Relatório de Análise de Especificação — Cadastro de Clientes (revisão 4)

**Feature**: `001-cadastro-clientes` | **Data da análise**: 2026-12-20
**Constituição**: v2.0.0 (`.specify/memory/constitution.md`)
**Artefatos analisados**: `spec.md`, `plan.md`, `tasks.md`, `data-model.md`,
`contracts/clientes-api.md`, `research.md`, `quickstart.md`

**Foco solicitado**: confirmar se os achados **I1** e **U1** de `analyze_003.md` foram
resolvidos. Os demais achados daquela revisão foram reconferidos e têm sua situação
registrada abaixo.

**Extension hooks**: `.specify/extensions.yml` não existe — nenhum hook verificado
(nem `before_analyze`, nem `after_analyze`).

---

## 1. Verificação dos achados em foco (I1 e U1 da revisão 3)

Ambos foram resolvidos pelo commit `98b6323` ("docs: alinha nota de espelho antecipado
(FR-011) e validação de CEP só na Api"), que alterou duas linhas de `plan.md` e quatro de
`quickstart.md`.

### I1 (MEDIUM) — ✅ **Resolvido**

A divergência era entre os três comportamentos de tela citados em `tasks.md:17`
(FR-008/FR-008a, FR-033, FR-011) e as três linhas da "Nota de espelho antecipado" do plano
(FR-033, FR-008/FR-008a, **FR-039**). Foi adotado o caminho recomendado — acrescentar o
bloqueio do salvar ao plano, em vez de corrigir `tasks.md`:

| Linha da tabela (`plan.md:211-215`) | Regra autoritativa espelhada | Requisito |
|---|---|---|
| Exigência do número do endereço na inclusão | `422 addresses[i].number` no `POST` | FR-033 |
| Limitação de digitação (`maxlength`) | validação de limite na borda da Api | FR-008, FR-008a |
| **Bloqueio do botão salvar durante o envio** | índice único de `document` + `409` do `POST` | **FR-011** |

Evidências conferidas:

- `plan.md:215` — nova linha do bloqueio do salvar, com a regra autoritativa correta (índice
  único de `document` + `409`), substituindo a antiga linha de FR-039.
- `plan.md:142` (Princípio II da Constitution Check) — a enumeração das verificações feitas
  pela tela antes de chamar a Api passou de "limites de digitação (FR-008a), formato do CEP
  (FR-039) e exigência de número (FR-033)" para "limites de digitação (FR-008a), exigência de
  número (FR-033) e bloqueio do botão salvar durante o envio (FR-011)" — idêntica a
  `tasks.md:17`.
- `tasks.md:17` permanece inalterado e agora é verdadeiro: os três comportamentos que cita
  são exatamente os três registrados na nota do plano.
- `tasks.md:209` (T079) e `tasks.md:104` (T031) continuam coerentes com a nota; `plan.md:217`
  ("o mais explícito dos três") segue válido com a tabela de três linhas.

### U1 (MEDIUM) — ✅ **Resolvido**

A tabela do plano declarava que a tela valida o formato do CEP antes de consultar a fonte
oficial (FR-039), sem nenhuma tarefa que implementasse essa verificação na Web, e o passo 4
da História 4 em `quickstart.md` era ambíguo quanto a isso. Foi adotado o **caminho (a)** da
recomendação — a verificação fica só na Api:

- `plan.md:215` — a linha de FR-039 foi removida da "Nota de espelho antecipado" (substituída
  pela de FR-011, ver I1). O plano deixou de atribuir à tela qualquer validação de formato de
  CEP.
- `quickstart.md:211-215` — o passo 4 foi reescrito: "campo CEP sinalizado por formato
  inválido, **a partir do `422` devolvido pelo lookup da Api**, e **nenhuma chamada ao
  ViaCEP/IBGE** (conferir no log da Api). A validação do formato do CEP é responsabilidade
  **exclusiva da Api** — a tela chama o lookup e apenas exibe a recusa (FR-039)." A
  alternativa "aba de rede do navegador **ou** log da Api", origem da ambiguidade,
  desapareceu.
- Varredura de FR-039 nos sete artefatos: todas as ocorrências remanescentes são de camada de
  servidor — `spec.md:580` (requisito, nível de sistema), `data-model.md:102`
  (`Address.ZipCode`), `research.md:82`, `contracts/clientes-api.md:264,282` (`422` do
  lookup restrito ao formato), e `tasks.md:184,186,192,201,204` (T060 Domain, T062/T071
  Application, T065/T074 Api). **Nenhuma tarefa da Web cita FR-039** — T077 descreve apenas
  "a inclusão chama o lookup de CEP e só adiciona à lista quando a resposta é `200`", que é
  agora a descrição correta e completa do comportamento da tela.
- T082 (`tasks.md:223`) não precisa mais listar FR-039 entre os comportamentos de tela sem
  teste automatizado, já que a tela não decide nada sobre o formato do CEP — a cobertura de
  FR-039 é automatizada por T062, T065, T071 e T074.

Consistência cruzada conferida: o caso de borda de `spec.md:360-362` ("CEP com menos dígitos
… sem consulta à fonte oficial") continua verdadeiro na leitura "sem consulta às fontes
oficiais externas (ViaCEP/IBGE)", que é exatamente o que o `422` do lookup garante — a
chamada ao lookup da Api não é consulta a fonte oficial.

---

## 2. Situação dos demais achados da revisão 3

| Achado rev3 | Severidade | Situação | Evidência |
|---|---|---|---|
| **I1** — FR-011 ausente da nota de espelho antecipado | MEDIUM | ✅ **Resolvido** | `plan.md:142,215` |
| **U1** — FR-039 na tela sem tarefa correspondente | MEDIUM | ✅ **Resolvido** | `plan.md:215`; `quickstart.md:211-215` |
| I2 — contagem de FRs no plano | LOW | ⚠️ Persiste | `plan.md:126` ainda diz 65; a spec tem 67 |
| I3 — "Performance Goals" sem ressalva | LOW | ⚠️ Persiste | `plan.md:92-94` inalterado |
| I4 — momento da obtenção do código IBGE em FR-032 | LOW | ⚠️ Persiste | `spec.md:522-530` inalterado |
| U2 — `Contracts/` e `DependencyInjection.cs` fora da árvore | LOW | ⚠️ Persiste | `plan.md:268-272` |
| D1 — duplicação interna de FR-032 | LOW | ⚠️ Persiste | `spec.md:522-530` |
| D2 — regra dos 2s/5s repetida em quatro artefatos | LOW | ⚠️ Persiste | `spec.md:44,572-579,688-692`; `plan.md:102-103`; `research.md` seção 4 |
| A1 — SC-010 não mensurável | LOW | ⚠️ Persiste (mitigado por decisão explícita) | `spec.md:705-707,709-715` |
| C1 — FR-021 e FR-030 citados só por faixa | LOW | ⚠️ Persiste | `tasks.md:152,164,185,198` |
| I5 — `CriadoEm`/`AlteradoEm` na constituição | LOW | ⚠️ Persiste (fora do escopo) | `.specify/memory/constitution.md:125-133` |

Este arquivo substitui `analyze_003.md`, que por sua vez substituiu `analyze_001.md` e
`analyze_002.md`.

---

## 3. Achados

Os identificadores dos achados persistentes são mantidos idênticos aos de `analyze_003.md`
para preservar a rastreabilidade entre revisões; os IDs `I1` e `U1` ficam vagos nesta revisão
por terem sido resolvidos.

| ID | Categoria | Severidade | Localização | Resumo | Recomendação |
|----|-----------|------------|-------------|--------|--------------|
| I2 | Inconsistência | LOW | `plan.md:126` ("Scale/Scope"); `spec.md:404-639` | "Scale/Scope" declara **65 requisitos funcionais (FR-001 a FR-048b, contando os identificadores sufixados)**. A spec contém **67** identificadores FR distintos, sem duplicidades — a contagem não foi atualizada após a inclusão de FR-037b e FR-041a. | Corrigir para 67 em `plan.md:126`. |
| I3 | Inconsistência | LOW | `plan.md:92-94` ("Performance Goals"); `spec.md:709-715`; `tasks.md:220` | O plano enuncia SC-004, SC-005 e SC-010 como metas de desempenho sem nenhuma ressalva, enquanto a spec ("Nota sobre os critérios de desempenho") e a Phase 7 de `tasks.md` declaram que os três estão **fora da verificação automatizada desta feature**. Leitor que consulte só o plano conclui que há benchmark/teste de carga entre os entregáveis. | Acrescentar a "Performance Goals" uma frase remetendo à nota da spec e à nota da Phase 7 de `tasks.md`. |
| I4 | Inconsistência | LOW | `spec.md:522-530` (FR-032); `contracts/clientes-api.md:256-261`; `tasks.md:201,203` (T071, T073) | FR-032 afirma que o código IBGE "DEVE ser obtido automaticamente na validação do endereço contra as fontes oficiais feita **no momento da inclusão** (FR-040a)". O contrato é explícito em sentido diferente: o lookup de inclusão resolve o código apenas para recusar cedo, "o resultado deste lookup **não** é reaproveitado pelo servidor", e a resolução autoritativa — a que de fato é gravada — é refeita na revalidação do `POST` (FR-040c, T073). O código IBGE persistido nunca vem da inclusão. | Ajustar FR-032 para "obtido automaticamente na validação contra as fontes oficiais, tanto na inclusão (FR-040a) quanto na revalidação do salvamento (FR-040c), sendo esta última a que grava o valor". |
| U2 | Subespecificação | LOW | `tasks.md:41,100,167,205` (T004, T027, T056, T075); `plan.md:252-287` ("Project Structure") | Duas pastas/arquivos citados por tarefas não existem na árvore de "Project Structure" do plano: `src/CadastroCliente.Api/Contracts/` (o plano lista apenas `Controllers/` sob a Api) e `src/CadastroCliente.Infrastructure/DependencyInjection.cs` (o plano lista apenas `Persistence/` e `ExternalServices/`). Não há conflito de camada, apenas lacuna de documentação. | Acrescentar `Contracts/` (DTOs de requisição/resposta) e `DependencyInjection.cs` à árvore de `plan.md`. |
| D1 | Duplicação | LOW | `spec.md:522-530` (FR-032); `spec.md:531-533` (FR-032a), `:572-579` (FR-038), `:584-588` (FR-040a) | FR-032 reproduz no próprio corpo regras já normatizadas por FR-032a (fonte do código IBGE), FR-038 (tratamento de indisponibilidade) e FR-040a (momento da validação), criando três pontos a manter em sincronia — e é essa reprodução que produz I4. | Reduzir FR-032 à composição do endereço e referenciar FR-032a/FR-038/FR-040a em vez de reproduzi-los. |
| D2 | Duplicação | LOW | `spec.md:44` (Clarifications), `:572-579` (FR-038), `:688-692` (SC-005); `plan.md:102-103`; `research.md` seção 4 | A conciliação "2 segundos é meta desejável, 5 segundos é o único critério de indisponibilidade" aparece com redação própria em **quatro** artefatos. Todas as formulações concordam hoje, mas qualquer ajuste futuro do timeout exige editar quatro lugares. | Manter a regra normativa apenas em FR-038 e deixar SC-005/Clarifications/plano apenas remetendo a ele. |
| A1 | Ambiguidade | LOW | `spec.md:705-707` (SC-010) | "Sem degradação perceptível no tempo de resposta" não é mensurável. Mitigado pela nota que coloca o critério fora da verificação automatizada desta feature, com a conversão em p95/p99 adiada para iniciativa posterior. | Nenhuma ação nesta feature; converter em limite numérico quando o critério for retomado. |
| C1 | Cobertura | LOW | `spec.md:489-490` (FR-021), `:518-519` (FR-030); `tasks.md:152,164,169` (T047, T053, T058), `:185,198,207` (T061, T068, T077) | FR-021 (telefone único vira principal automaticamente) e FR-030 (endereço único vira principal automaticamente) são os **únicos** requisitos citados exclusivamente por **faixa** de identificadores ("FR-019 a FR-022", "FR-028 a FR-031"), nunca individualmente. A prosa das tarefas cobre o comportamento explicitamente ("telefone único vira principal automaticamente" em T047; "endereço único vira principal automaticamente" em T061), então não há lacuna real de implementação — apenas de rastreabilidade granular exigida pelo "Fluxo de Desenvolvimento" da constituição. | Opcional: citar FR-021 e FR-030 nominalmente em T047/T053 e T061/T068. |
| I5 | Inconsistência | LOW | `.specify/memory/constitution.md:123-135` (Princípio VII); `data-model.md:39-45`; `plan.md:147` | O Princípio VII nomeia os campos de auditoria como `CriadoEm`/`AlteradoEm` (pt-BR), enquanto o Princípio I exige identificadores de código em inglês e todos os artefatos da feature usam `CreatedAt`/`UpdatedAt`. Os artefatos estão corretos quanto ao Princípio I; a deriva está na própria constituição. | **Fora do escopo de `/speckit-analyze`**: tratar via `/speckit-constitution`, citando os campos como conceito em pt-BR e os identificadores em inglês. |

**Sem achados nas demais passagens**: não há placeholders não resolvidos
(TODO/TKTK/`???`/`[NEEDS CLARIFICATION]`) em nenhum dos sete artefatos; não há requisitos
funcionais duplicados nem conflitantes; não há contradições de ordenação de tarefas. As fases
de `tasks.md` respeitam Setup → Foundational → US1..US4 → Polish; em todas as fases as
tarefas de teste precedem as de implementação; as dependências declaradas (T010/T011 →
testes de integração; T013→T015→T016→T017→T018; T024→T025/T026→T028→T029→T030; T053/T068
serializadas sobre `Customer.cs`; T031/T078/T079 serializadas sobre `CustomerForm.razor`) são
coerentes com os caminhos de arquivo. Os marcadores `[P]` não colidem: nenhum par de tarefas
marcadas `[P]` na mesma fase compartilha arquivo. **Nenhum achado novo surgiu em
consequência das edições do commit `98b6323`.**

---

## 4. Cobertura de requisitos

**67/67 requisitos funcionais possuem ao menos uma tarefa associada** (inalterado em relação
à revisão 3 — o commit `98b6323` não alterou `spec.md` nem `tasks.md`).

| Bloco de requisitos | Tem tarefa? | Tarefas | Observações |
|---|---|---|---|
| FR-001, FR-001a, FR-001b, FR-001c (tela, tipo de pessoa, rótulos) | Sim | T008, T013, T023, T028, T030 | FR-001b/FR-001c citados nominalmente em T030 |
| FR-002 a FR-007 (obrigatoriedade, documento, e-mail, data, nome em branco) | Sim | T006–T009, T014–T016, T021, T026, T083 | Inclui FR-003a/FR-003b (CNPJ alfanumérico) e FR-004a |
| FR-004, FR-004a (unicidade do documento) | Sim | T012, T018, T022, T023, T025, T028, T083 | — |
| FR-008, FR-008a (limites de tamanho) | Sim | T017, T023, T027, T030, T064, T066, T072, T075, T078, T082, T083 | Lado da tela verificado por T082; espelho antecipado registrado em `plan.md:214` |
| FR-009, FR-010, FR-010a (identidade e auditoria do agregado) | Sim | T009, T012, T016, T047, T049, T053, T061, T064, T068 | — |
| FR-011 (duplo salvar) | Sim | T021, T022, T026, T031, T082 | **I1 resolvido**: espelho antecipado agora registrado em `plan.md:215` |
| FR-012 (durabilidade) | Sim | T004, T012, T017, T018, T024, T025 | — |
| FR-013 a FR-018 (validação na tela) | Sim | T020, T023, T029, T030, T077, T079 | — |
| FR-019 a FR-027 (telefones) | Sim | T046–T058 | FR-021 só por faixa — ver C1 |
| FR-028 a FR-031 (endereços, principal) | Sim | T061, T063, T066, T068, T075, T077 | FR-030 só por faixa — ver C1 |
| FR-032, FR-032a (código IBGE) | Sim | T033, T036, T039, T060, T062, T064–T067, T070–T072, T074–T077, T083 | Momento da obtenção impreciso — ver I4 |
| FR-033 (sem número) | Sim | T060, T066, T067, T075, T079, T082 | Espelho antecipado registrado em `plan.md:213` |
| FR-034 a FR-039 (fontes oficiais, município/UF, CEP) | Sim | T005, T060, T062, T063, T065, T066, T069–T075, T077, T078, T082 | **U1 resolvido**: FR-039 é responsabilidade exclusiva da Api (T062, T065, T071, T074) |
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

## 5. Cobertura de campos restritos (`data-model.md`)

Reconferida integralmente: os **20** campos com restrição explícita continuam com citação de
`data-model.md` e identidade `Entidade.campo` em pelo menos uma tarefa de implementação, e
**nenhuma restrição declarada nas tarefas contradiz o `data-model.md`**. O commit `98b6323`
não tocou `tasks.md` nem `data-model.md`, de modo que a tabela permanece idêntica à da
revisão 3.

| Campo (`Entidade.campo`) | Localização canônica | Tarefas de implementação | Cobertura / consistência |
|---|---|---|---|
| `Customer.PersonType` (`char(1)`, `'F'`/`'J'`, `CHECK`) | `data-model.md:56`, `:165` | T013, T016, T017 | Consistente (T012 confere o `CHECK`) |
| `Customer.Name` (200) | `data-model.md:57` | T016, T017 (200), T027 (200), T030 (200) | Consistente |
| `Customer.Document` (14, normalizado, único) | `data-model.md:58`, `:160` | T015, T016, T017 (14), T025 | Consistente (`varchar(14)` em T012/T017) |
| `Customer.Email` (254) | `data-model.md:59` | T014, T016, T017 (254), T027 (254), T030 (254) | Consistente |
| `Customer.BirthOrFoundationDate` (opcional, sem data futura) | `data-model.md:60` | T016, T026 | Consistente |
| `Customer.CreatedAt` / `Customer.UpdatedAt` (UTC, `UpdatedAt` anulável) | `data-model.md:61-62`, `:178` | T016, T017 | Consistente (T012 confere `timestamptz` + nulidade) |
| `Address.ZipCode` (8) | `data-model.md:102` | T067, T072 (8) | Consistente; formato validado só na Api (FR-039 — ver seção 1) |
| `Address.Street` (100, obrigatório) | `data-model.md:103` | T067, T072 (100), T075 (100), T078 (100) | Consistente; obrigatoriedade no CEP geral resolvida por FR-037b |
| `Address.Number` (10, condicional) | `data-model.md:104` | T067, T072 (10), T075 (10), T078 (10) | Consistente |
| `Address.HasNoNumber` | `data-model.md:105` | T067, T079 | Consistente |
| `Address.Complement` (100, opcional) | `data-model.md:106` | T067, T072 (100), T075 (100), T078 (100) | Consistente |
| `Address.District` (100, obrigatório) | `data-model.md:107` | T067, T072 (100), T075 (100), T078 (100) | Consistente |
| `Address.City` (100, somente leitura) | `data-model.md:108` | T067, T072 (100) | Consistente (T078 registra a ausência de `maxlength`) |
| `Address.State` (2, somente leitura) | `data-model.md:109` | T067, T072 (2) | Consistente |
| `Address.CityIbgeCode` (7, `NOT NULL`, nunca exposto) | `data-model.md:110`, `:180` | T067, T071, T072 (7) | Consistente; ausência nas respostas garantida por T039, T074, T075, T076 |
| `Address.IsPrimary` | `data-model.md:111` | T067, T068 | Consistente |
| `Phone.Number` (11, só dígitos, DDD 11-99) | `data-model.md:138`, `:173` | T051, T054 (11) | Consistente (`varchar(11)` em T049) |
| `Phone.IsPrimary` | `data-model.md:139` | T051, T053, T054 | Consistente |
| `PhoneMessagingApp.App` (enum `MessagingApp`) | `data-model.md:153` | T052, T054 | Consistente |
| `PhoneMessagingApp.OtherAppName` (100, condicional) | `data-model.md:154` | T052, T054 (100) | Consistente |

**Citações irresolvidas**: nenhuma.

---

## 6. Conformidade com a Constituição

**Nenhuma violação de princípio MUST identificada.** Mudança em relação à revisão 3:

- **Princípio II (Camadas)**: a lacuna de registro apontada na revisão 3 **deixou de
  existir**. A "Nota de espelho antecipado" (`plan.md:205-229`) e a Constitution Check
  (`plan.md:142`) agora listam exatamente os três comportamentos que a tela decide
  localmente — limites de digitação (FR-008/FR-008a), exigência de número (FR-033) e bloqueio
  do botão salvar (FR-011) —, e nenhum comportamento registrado no plano ficou sem tarefa
  correspondente. A antiga linha de FR-039 saiu da tabela porque a validação do formato do
  CEP é feita apenas pela Api (lookup com `422`), com a tela limitando-se a exibir a recusa.

Os demais pontos permanecem como na revisão 3:

- **Princípio I (Idioma)**: identificadores em inglês em todos os artefatos; `'F'`/`'J'`
  tratados como valores de dado, com justificativa em `plan.md:141` e `data-model.md:24-28`.
  A deriva de nome dos campos de auditoria (I5) está na própria constituição.
- **Princípio III (SOLID/Clean Code)**: verificação delegada a T084; a regra "qual documento
  o tipo exige" está só no value object `Document`, e a resolução CEP → município/UF → IBGE
  só em `ResolveAddress` (T071), reutilizado nos dois momentos de validação.
- **Princípio IV (Testes)**: xUnit nativo, sem FluentAssertions, sem EF Core InMemory,
  Testcontainers com `postgres:18` nas duas fixtures (T010, T011), testes antes da
  implementação em todas as fases, `HttpMessageHandler` fake para ViaCEP/IBGE e
  `FakeTimeProvider` para auditoria. Verificado por T081.
- **Princípio V (Simplicidade)**: nada além da spec; o método que atualiza `UpdatedAt` tem
  justificativa explícita em `plan.md:231-235`; a ausência de framework de teste de
  componente Blazor é decisão consciente registrada em `tasks.md:17`.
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

## 7. Tarefas sem requisito mapeado

T001, T002, T003, T005, T010, T011, T019 (Setup/Foundational) e T081, T084 (Polish) não
mapeiam para um FR específico — referenciam princípios da constituição, `plan.md`
("Project Structure") e `research.md`. Isso é esperado para tarefas de infraestrutura de
solução e de verificação final e **não** é tratado como achado.

---

## 8. Métricas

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
- **Problemas MEDIUM**: **0** (eram 2 na revisão 3 — ambos resolvidos)
- **Total de achados**: 9 (todos LOW), contra 11 na revisão 3

---

## 9. Próximas ações

**Os dois achados MEDIUM da revisão 3 estão resolvidos e não há CRITICAL, HIGH nem MEDIUM
nesta revisão: a feature está liberada para `/speckit-implement`.** Os 9 achados restantes
são LOW — redação, contagem e rastreabilidade — e nenhum deles afeta arquitetura, escopo ou
decomposição de tarefas.

Se quiser zerá-los antes de implementar, cabem em um único passe de edição manual:

1. `plan.md`: contagem de 65 → 67 FRs (I2), ressalva de desempenho em "Performance Goals"
   remetendo à nota da spec e à da Phase 7 (I3), `Contracts/` e `DependencyInjection.cs` na
   árvore de "Project Structure" (U2).
2. `spec.md`: redação de FR-032 quanto ao momento da obtenção do código IBGE (I4) e sua
   redução à composição do endereço, referenciando FR-032a/FR-038/FR-040a (D1); remissão a
   FR-038 em SC-005 em vez de repetir a regra dos 2s/5s (D2).
3. `tasks.md`: citar FR-021 em T047/T053 e FR-030 em T061/T068 (C1).
4. `/speckit-constitution` (fora do escopo desta análise): alinhar o Princípio VII ao
   Princípio I quanto a `CriadoEm`/`AlteradoEm` × `CreatedAt`/`UpdatedAt` (I5).
5. A1: nenhuma ação nesta feature; converter SC-010 em limite numérico (p95/p99 sob carga
   definida) quando o critério for retomado em iniciativa posterior.

Nenhuma reexecução de `/speckit-specify`, `/speckit-plan`, `/speckit-clarify` ou
`/speckit-tasks` é necessária.
