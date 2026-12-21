# Relatório de Análise de Especificação — Cadastro de Clientes (revisão 6)

**Feature**: `001-cadastro-clientes` | **Data da análise**: 2026-12-20
**Constituição**: v2.0.0 (`.specify/memory/constitution.md`)
**Artefatos analisados**: `spec.md`, `plan.md`, `tasks.md`, `data-model.md`,
`contracts/clientes-api.md`, `research.md`, `quickstart.md`

**Escopo pedido nesta revisão**: confirmar se o achado **I6** de `analyze_005.md`
(ordenação T005 × T069 do `HttpClient` do ViaCEP) foi resolvido pelo commit `aa4dbaf`
("docs: corrige ordem das tarefas do HttpClient do ViaCEP (I6)") e verificar se a correção
introduziu alguma **dependência de tarefa em fase posterior**. As demais passagens de
detecção foram reconferidas para registrar o estado dos achados herdados, sem reabrir a
análise completa (`tasks.md` é o único artefato alterado desde `analyze_005.md`).

**Extension hooks**: `.specify/extensions.yml` não existe — nenhum hook verificado
(nem `before_analyze`, nem `after_analyze`).

Este arquivo complementa `analyze_005.md`; os identificadores de achado são mantidos para
preservar a rastreabilidade.

---

## 1. I6 — veredito: **RESOLVIDO**

O commit `aa4dbaf` alterou somente `tasks.md` (15 inserções, 8 remoções) e eliminou a causa
raiz do achado: nenhuma tarefa de fase anterior referencia mais o tipo `ViaCepClient`.

| Elemento | Antes (`analyze_005.md`) | Agora | Efeito |
|---|---|---|---|
| T005 (`tasks.md:44`, Phase 1) | registrava "o `HttpClient` **tipado** do ViaCEP" com timeout de 5s em `Program.cs` | registra `AddHttpClient("viacep")` — **nomeado** — com `BaseAddress` (`https://viacep.com.br/ws/`) e `Timeout = TimeSpan.FromSeconds(5)`, declarando explicitamente que a ligação ao tipo pertence a T069 | Phase 1 não cita nenhum tipo inexistente |
| T069 (`tasks.md:201`, Phase 6) | dizia apenas "`HttpClient` tipado registrado em T005" | cria `ViaCepClient` **e** faz `AddHttpClient<ViaCepClient>("viacep")` em `Infrastructure/DependencyInjection.cs`, herdando `BaseAddress`/timeout "sem redefini-los aqui" | O registro tipado passa a ocorrer na primeira tarefa em que o tipo existe |
| T011 (`tasks.md:64`, Phase 2) | substituía "o `HttpClient` do ViaCEP" | substitui o handler primário do cliente **nomeado** via `AddHttpClient("viacep").ConfigurePrimaryHttpMessageHandler(...)`, "sem referenciar o tipo `ViaCepClient`" | A fixture da Api deixa de depender do tipo da Phase 6 |
| Nota de ordem (`tasks.md:15`) | inexistente | "**Ordem executável (sem dependência adiantada de tipo)**: nenhuma tarefa referencia um tipo criado em fase posterior" | A invariante fica declarada no topo do artefato |
| Seção de dependências (`tasks.md:247-250`) | inexistente | "Dependências do cliente HTTP do ViaCEP": T005 → T011 e T005 → T069; "T069 é a primeira tarefa em que o tipo `ViaCepClient` existe" | A dependência declarada por T069 é preservada, como recomendava a opção (a) de I6 |

Foi adotada exatamente a **opção (a)** recomendada em `analyze_005.md`. Reconferido:
executadas na ordem declarada, T001–T083 não contêm nenhum ponto em que um tipo seja
referenciado antes de ser criado; as fases 1–5 compilam com o cliente nomeado registrado e
ainda sem consumidor (registro ocioso é legítimo, não impede compilação nem teste).

### Dependência de fase posterior: **não surgiu nenhuma**

Todas as novas arestas de dependência apontam para **trás** na ordem de execução:

- T005 (Phase 1) → T011 (Phase 2): T011 configura por **nome**, não por tipo.
- T005 (Phase 1) → T069 (Phase 6): T069 apenas complementa a configuração já existente.
- T069 (Phase 6) edita `src/CadastroCliente.Infrastructure/DependencyInjection.cs`, arquivo
  criado em **T004** (Phase 1) — aresta também para trás.
- Nenhuma tarefa das Phases 2–5 consome o cliente do ViaCEP: os cenários do handler fake
  declarados em T011 (CEP encontrado, `{"erro": true}`, sem `ibge`, logradouro/bairro
  vazios, atraso > 5s, HTTP 5xx) só são exercidos por T065/T066, ambos na Phase 6, depois de
  T069/T070. T023, T035, T036 e T050 usam a fixture apenas pelo banco e pelo
  `FakeTimeProvider`.
- Marcadores `[P]`: T069 **não** é `[P]`, e nenhuma outra tarefa `[P]` da Phase 6 toca
  `Infrastructure/DependencyInjection.cs` (as únicas tarefas que escrevem nesse arquivo são
  T004 e T069, em fases distintas) — a correção não criou colisão de arquivo paralelo.

Como efeito colateral do mesmo commit, **C1 e C2 de `analyze_005.md` também foram
resolvidos**: FR-021 passou a ser citado nominalmente em T047 e T053, FR-030 em T061 e T068,
e T081 foi reescrito para "exercita também SC-001, SC-003 e SC-009 — SC-002 depende de teste
de usabilidade com usuários reais e fica fora dos entregáveis desta feature".

---

## 2. Achados

Um achado **novo** decorre da correção; os demais são herdados de `analyze_005.md` e seguem
abertos (nenhum artefato além de `tasks.md` foi tocado desde aquela revisão).

| ID | Categoria | Severidade | Localização | Resumo | Recomendação |
|----|-----------|------------|-------------|--------|--------------|
| I7 | Inconsistência (camada/colocação) — **novo** | LOW | `tasks.md:44` (T005), `:201` (T069), `:43` (T004); `plan.md:61-63` | A configuração do mesmo cliente HTTP ficou **repartida entre duas camadas**: T005 registra o nomeado `"viacep"` (`BaseAddress` + timeout) em `src/CadastroCliente.Api/Program.cs`, enquanto T069 faz a ligação tipada em `src/CadastroCliente.Infrastructure/DependencyInjection.cs`. `plan.md:61-63` situa o `HttpClient` do ViaCEP "na Infrastructure", e T004 já estabeleceu o precedente de pôr a fiação de Infrastructure (o `DbContext`) em `DependencyInjection.cs`. Funcionalmente não há quebra — as duas chamadas configuram o mesmo `HttpClientFactoryOptions` e T069 declara não redefinir `BaseAddress`/timeout —, mas quem implementar precisa olhar dois arquivos de duas camadas para entender um cliente só, e a Infrastructure passa a depender de uma configuração feita pela Api. | Mover o `AddHttpClient("viacep")` de T005 para `src/CadastroCliente.Infrastructure/DependencyInjection.cs` (arquivo já criado em T004, Phase 1), deixando em T005 apenas `TimeProvider.System` e a URL base da Api no `appsettings` da Web. Isso **não altera a ordem de fases** nem reintroduz I6: o registro continua nomeado na Phase 1 e a ligação tipada continua em T069. |
| I2 | Inconsistência | LOW | `plan.md:127`; `spec.md:404-648` | **Aberto.** "Scale/Scope" segue declarando 64 requisitos funcionais vigentes; a spec tem 67 identificadores FR distintos e, descontado FR-035, **66** vigentes (reconferido nesta revisão). | Corrigir para 66 em `plan.md:127`. |
| I3 | Inconsistência | LOW | `plan.md:92-94`; `spec.md:722-728`; `tasks.md:221` | **Aberto.** "Performance Goals" ainda enuncia SC-004, SC-005 e SC-010 sem a ressalva de que os três estão fora da verificação automatizada desta feature, ressalva presente na spec e na Phase 7 de `tasks.md`. | Acrescentar a "Performance Goals" uma frase remetendo à nota da spec e à da Phase 7. |
| I4 | Inconsistência | LOW | `spec.md:528-538` (FR-032); `contracts/clientes-api.md:62-63`; `tasks.md` (T066) | **Aberto.** FR-032 continua dizendo que o código IBGE é obtido "no momento da inclusão (FR-040a)", enquanto contrato e T066 gravam o valor obtido na **revalidação** do `POST` (FR-040c). | Ajustar FR-032 para citar os dois momentos, deixando claro que a revalidação é a que grava. |
| U2 | Subespecificação | LOW | `plan.md:258-292`; `tasks.md:41,100,167,204` | **Aberto.** `src/CadastroCliente.Api/Contracts/` e `src/CadastroCliente.Infrastructure/DependencyInjection.cs` seguem ausentes da árvore de "Project Structure" (confirmado: nenhuma ocorrência de `Contracts/` em `plan.md`). A relevância aumentou com I7, já que T069 passou a escrever em `DependencyInjection.cs`. | Acrescentar `Contracts/` e `DependencyInjection.cs` à árvore de `plan.md`. |
| D1 | Duplicação | LOW | `spec.md:528-538`, `:539-543`, `:576-586`, `:591-596` | **Aberto.** FR-032 reproduz regras já normatizadas por FR-032a, FR-038 e FR-040a. | Reduzir FR-032 à composição do endereço e referenciar os demais. |
| D2 | Duplicação | LOW | `spec.md:44`, `:576-586`, `:699-703`; `plan.md:102`; `research.md` seção 4 | **Aberto.** A conciliação "2s é meta, 5s é o critério de indisponibilidade" aparece com redação própria em quatro artefatos. | Manter a regra normativa só em FR-038. |
| A1 | Ambiguidade | LOW | `spec.md:718-720` (SC-010) | **Aberto, mitigado.** "Sem degradação perceptível" não é mensurável; o critério está fora da verificação automatizada desta feature. | Nenhuma ação nesta feature. |
| I5 | Inconsistência | LOW | `.specify/memory/constitution.md:123-135`; `data-model.md:39-45`; `plan.md:150` | **Aberto, fora do escopo.** Princípio VII nomeia `CriadoEm`/`AlteradoEm` enquanto os artefatos usam `CreatedAt`/`UpdatedAt` (corretos quanto ao Princípio I). | Tratar via `/speckit-constitution`. |

**Achados fechados nesta revisão**: **I6** (MEDIUM), **C1** e **C2** (LOW).

**Sem achados nas demais passagens**: nenhum placeholder não resolvido
(TODO/TKTK/`???`/`<placeholder>`/`[NEEDS CLARIFICATION]`) nos sete artefatos; nenhum
requisito duplicado ou conflitante além de D1/D2; nenhuma tarefa referenciando arquivo ou
componente fora do que plano e contrato definem além de U2; as fases seguem
Setup → Foundational → US1..US4 → Polish com os testes precedendo a implementação em todas
elas; as dependências declaradas (T013→T015→T016→T017→T018;
T024→T025/T026→T028→T029→T030; T053/T068 serializadas sobre `Customer.cs`;
T031/T077/T078 serializadas sobre `CustomerForm.razor`; e agora T005→T011/T069) são
coerentes com os caminhos de arquivo, e nenhum par `[P]` da mesma fase compartilha arquivo.

---

## 3. Cobertura de requisitos

**66/66 requisitos funcionais vigentes possuem ao menos uma tarefa associada** (FR-035 está
removido da spec e não é citado por nenhuma tarefa). O mapeamento por bloco permanece o de
`analyze_005.md` seção 3, com uma melhora: **a cobertura por citação nominal subiu de 64/66
para 66/66**, porque FR-021 (T047, T053) e FR-030 (T061, T068) deixaram de depender apenas
de faixas.

| Bloco de requisitos | Tem tarefa? | Tarefas | Observações |
|---|---|---|---|
| FR-019 a FR-027 (telefones) | Sim | T046–T059 | **FR-021 agora nominal** em T047 e T053 (C1 fechado) |
| FR-028 a FR-031 (endereços, principal) | Sim | T061, T063, T066, T068, T074, T076 | **FR-030 agora nominal** em T061 e T068 (C1 fechado) |
| FR-032, FR-032a (código IBGE, fonte única) | Sim | T005, T033, T036, T039, T060, T062, T064–T067, T069–T076, T083 | Momento da obtenção ainda impreciso — ver I4 |
| FR-034, FR-036 a FR-039 (CEP, divergência, indisponibilidade) | Sim | T005, T060, T062, T063, T065, T066, T069–T074, T076 | Timeout de 5s agora declarado no cliente nomeado (T005) e herdado pelo tipado (T069) |
| Demais blocos (FR-001 a FR-018, FR-040 a FR-048b) | Sim | Inalterados | Ver `analyze_005.md` seção 3 |

### Critérios de sucesso

Inalterados em relação a `analyze_005.md`, com uma correção de texto: **SC-002** não é mais
declarado como coberto por T081 — a tarefa agora registra explicitamente que a medição com
usuários reais está fora dos entregáveis desta feature (C2 fechado). SC-006, SC-006a, SC-007
e SC-008 seguem como os quatro critérios que exigem trabalho construível, todos com tarefa.

---

## 4. Cobertura de campos restritos (`data-model.md`)

Inalterada: os **20** campos com restrição explícita continuam com citação de `data-model.md`
e identidade `Entidade.campo` em pelo menos uma tarefa de implementação; **nenhuma restrição
declarada nas tarefas contradiz o `data-model.md`** e **nenhuma citação ficou irresolvida**.
O commit `aa4dbaf` não alterou nenhuma restrição de campo — as edições de T047, T053, T061,
T068 e T081 acrescentaram identificadores FR e prosa de comportamento, preservando as
citações e os limites já conferidos. A tabela completa permanece válida em
`analyze_005.md` seção 4.

---

## 5. Conformidade com a Constituição

**Nenhuma violação de princípio MUST identificada.**

- **Princípio II (Camadas)**: a correção de I6 melhorou a aderência ao reduzir o
  conhecimento que a Api tem do tipo de Infrastructure, mas deixou a configuração do cliente
  repartida entre `Api/Program.cs` e `Infrastructure/DependencyInjection.cs` (I7) —
  colocação, não violação: nenhuma regra de negócio migrou para a Api.
- **Princípio III (SOLID/Clean Code)**: a resolução CEP → logradouro/bairro/município/UF/
  código IBGE continua concentrada em `ResolveAddress` (T070), sobre o único cliente externo
  (T069).
- **Princípio IV (Testes)**: T011 passou a substituir o handler primário por nome, o que
  mantém o dublê externo único sem acoplar a fixture ao tipo — compatível com o princípio.
- **Princípio V (Simplicidade)**: o par nomeado + tipado usa apenas recursos nativos do
  `IHttpClientFactory`, sem camada extra.
- **Fluxo de Desenvolvimento (rastreabilidade)**: as 83 tarefas citam FR, SC e/ou princípio,
  e **nenhum requisito depende mais exclusivamente de faixa**.
- Princípios I, VI e VII: inalterados em relação a `analyze_005.md` seção 5 (a deriva de
  nome dos campos de auditoria, I5, segue na própria constituição).

---

## 6. Tarefas sem requisito mapeado

Inalterado: T001, T002, T003, T010, T011, T019 (Setup/Foundational) e T080, T083 (Polish)
referenciam princípios da constituição, `plan.md` e `research.md` em vez de um FR — esperado
para infraestrutura de solução e verificação final, e **não** tratado como achado.

---

## 7. Métricas

- **Requisitos funcionais**: 67 identificadores distintos; **66 vigentes** (FR-035 removido)
- **Critérios de sucesso**: 11 (4 exigem trabalho construível: SC-006, SC-006a, SC-007,
  SC-008; 3 excluídos por decisão explícita: SC-004, SC-005, SC-010; 4 são métricas de
  usabilidade: SC-001, SC-002, SC-003, SC-009)
- **Tarefas**: 83 (T001–T083) — contagem inalterada pelo commit `aa4dbaf`
- **Cobertura de requisitos (≥ 1 tarefa)**: 66/66 = **100%**; por citação nominal,
  **66/66 = 100%** (era 97% na revisão 5)
- **Cobertura de critérios de sucesso construíveis**: 4/4 = **100%**
- **Cobertura de campos restritos**: 20/20 = **100%**; **0** contradições de restrição;
  **0** citações irresolvidas
- **Dependências adiantadas de tipo (tarefa citando tipo criado em fase posterior)**: **0**
  (era 1 — I6)
- **Contagem de ambiguidades**: 1 (A1, mitigada por decisão explícita)
- **Contagem de duplicações**: 2 (D1, D2)
- **Problemas CRITICAL**: **0**
- **Problemas HIGH**: **0**
- **Problemas MEDIUM**: **0** (I6 fechado)
- **Total de achados abertos**: 9 (todos LOW) — 1 novo (I7) e 8 herdados
- **Achados fechados nesta revisão**: 3 (I6, C1, C2)

---

## 8. Próximas ações

**Não há achados CRITICAL, HIGH nem MEDIUM.** A ordem de execução de `tasks.md` está
consistente e `/speckit-implement` pode ser executado — I7 é uma melhoria de colocação, não
um bloqueio, e pode ser absorvida durante a implementação de T005/T069 sem retrabalho de
ordem.

1. `tasks.md` — opcional: mover o `AddHttpClient("viacep")` de T005 para
   `src/CadastroCliente.Infrastructure/DependencyInjection.cs`, concentrando o cliente numa
   camada só (I7).
2. `plan.md`: contagem de 64 → 66 FRs vigentes (I2); ressalva de desempenho em "Performance
   Goals" remetendo à nota da spec e à da Phase 7 (I3); `Contracts/` e
   `DependencyInjection.cs` na árvore de "Project Structure" (U2 — mais relevante agora que
   T069 escreve nesse arquivo).
3. `spec.md`: redação de FR-032 quanto ao momento da obtenção do código IBGE (I4) e sua
   redução à composição do endereço, referenciando FR-032a/FR-038/FR-040a (D1); remissão a
   FR-038 em SC-005 em vez de repetir a regra dos 2s/5s (D2).
4. `/speckit-constitution` (fora do escopo desta análise): alinhar o Princípio VII ao
   Princípio I quanto a `CriadoEm`/`AlteradoEm` × `CreatedAt`/`UpdatedAt` (I5).
5. A1: nenhuma ação nesta feature; converter SC-010 em limite numérico quando o critério for
   retomado.

Nenhuma reexecução de `/speckit-specify`, `/speckit-plan`, `/speckit-clarify` ou
`/speckit-tasks` é necessária — os itens 1 a 3 são edições pontuais.
