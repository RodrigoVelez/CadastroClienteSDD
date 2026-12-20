# Relatório de Análise de Especificação — Cadastro de Clientes (revisão 2)

**Feature**: `001-cadastro-clientes` | **Data da análise**: 2026-12-20
**Constituição**: v2.0.0 (`.specify/memory/constitution.md`)
**Artefatos analisados**: `spec.md`, `plan.md`, `tasks.md`, `data-model.md`,
`contracts/clientes-api.md`, `research.md`, `quickstart.md`

**Extension hooks**: `.specify/extensions.yml` não existe — nenhum hook verificado.

**Relação com `analyze_001.md`**: aquele relatório refletia o estado anterior dos
artefatos. A maioria de seus achados foi resolvida (formato do telefone fixado em FR-023,
comprimento de `phones.number` declarado, editabilidade de município/UF resolvida por
FR-037a, chaves `422` de `street`/`district`/`complement` acrescentadas ao contrato, SC-004
/SC-005/SC-010 declarados fora da verificação automatizada, limites de digitação de
endereço em T077, controle "não possui número" em T078, guarda de duplo salvar em T030).
Permanecem válidos apenas os itens repetidos abaixo (contagem de requisitos no plano e
duplicação interna do FR-032). Este arquivo substitui `analyze_001.md`.

---

## Achados

| ID | Categoria | Severidade | Localização | Resumo | Recomendação |
|----|-----------|------------|-------------|--------|--------------|
| G1 | Cobertura | HIGH | `tasks.md:13`, `tasks.md:218` (T081); `quickstart.md:150-196` | T081 declara que os três comportamentos de tela sem teste automatizado — limite de digitação dos campos de endereço (T077), controle "não possui número" (T078) e bloqueio do botão salvar durante o envio (T030) — são verificados pelos cenários manuais de `quickstart.md`. **Esses cenários não existem em `quickstart.md`**: o guia não menciona `maxlength`, limite de 200/254/100/10 na digitação, controle de ausência de número, nem duplo acionamento do salvar (o passo 11 cobre apenas os limites na borda da Api, via `curl`). Logo, FR-008a (UI), FR-033 (UI) e FR-011 (UI) ficam sem **nenhum** caminho de verificação. | Acrescentar a `quickstart.md` os passos manuais correspondentes (digitar além do limite em nome/e-mail/logradouro/complemento/bairro/número; marcar e desmarcar "não possui número"; clicar salvar duas vezes seguidas) ou, alternativamente, remover a afirmação de T081 e assumir explicitamente que esses comportamentos não são verificados. |
| U1 | Subespecificação | MEDIUM | `tasks.md:88,119,120,153,187,188` (T022, T034, T035, T049, T064, T065); `tasks.md:57` (T010) | Seis tarefas de contrato/integração em `tests/CadastroCliente.Api.Tests` usam "WebApplicationFactory + Testcontainers", mas a única fixture de Testcontainers criada por tarefa é T010, declarada no caminho `tests/CadastroCliente.Infrastructure.Tests/PostgresFixture.cs`. Nenhuma tarefa cria (nem compartilha) a fixture de Postgres para `Api.Tests`, embora T003 adicione o pacote ao projeto. | Criar uma tarefa na Phase 2 para a fixture de `Api.Tests` (ou um projeto/`IClassFixture` compartilhado entre os dois projetos de teste de integração) e declarar a dependência em T022/T034/T035/T049/T064/T065. |
| U2 | Subespecificação | MEDIUM | `plan.md:53`, `plan.md:71-76`; `research.md` (ausente) | Nenhum artefato decide o modelo de hospedagem/renderização do Blazor (Server interativo, WebAssembly ou auto). A decisão afeta diretamente T001/T002, o interop de `<dialog>`/`showModal()` em T044 (FR-048b) e a conversão de fuso de T043 (FR-048a, `America/Sao_Paulo` em WASM depende de ICU/timezone data no navegador). | Registrar a decisão em `plan.md` ("Primary Dependencies"/"Project Type") e em `research.md`, e refletir o modelo escolhido em T001/T002, T043 e T044. |
| U3 | Subespecificação | MEDIUM | `data-model.md:103,107`; `contracts/clientes-api.md:114-116`; `spec.md:330-370` (Casos de Borda) | `Address.Street` e `Address.District` são obrigatórios e o contrato declara que as chaves `422` cobrem "valor ausente/vazio". Porém o serviço oficial de CEP devolve logradouro e bairro **vazios** para CEP único de localidade (CEP geral de município). Nessa situação um CEP válido e existente seria recusado no salvamento. A spec não trata esse caso de borda, e nenhuma tarefa o cobre. | Decidir na spec (novo caso de borda ou ajuste de FR-032/FR-037) se logradouro/bairro vazios tornam o endereço inválido ou se passam a ser preenchíveis pelo usuário; refletir em `data-model.md`, no contrato e em T059/T061/T064/T065. |
| I1 | Inconsistência | MEDIUM | `spec.md:511-514` (FR-035); `contracts/clientes-api.md:131-141`, `:267-271`; `tasks.md:181` (T061) | FR-035 determina que a combinação município/UF inexistente no IBGE recebe **o tratamento de indisponibilidade de fonte oficial do FR-038** (ou seja, `503`), sem ressalva. O contrato e T061 dividem o tratamento pela origem do par: `503` no lookup (par vindo do serviço de CEP) e `422` no `POST` (par vindo do corpo). A classificação `422` para FR-035 não está autorizada por nenhum requisito da spec. | Acrescentar à spec a distinção por origem (como esclarecimento de FR-035/FR-038) ou alinhar o contrato/T061/T065 para `503` em ambos os momentos. |
| I2 | Inconsistência | MEDIUM | `spec.md:279-282` (US4 cenário 8), `spec.md:508` (FR-033); `tasks.md:204` (T078); `contracts/clientes-api.md:231-274` | O cenário 8 da US4 exige que o endereço **não entre na lista** quando falta o número e "não possui número" não está marcado. Essa decisão é tomada exclusivamente na Web: o endpoint de lookup de CEP não recebe `number`/`hasNoNumber`, então nenhuma resposta da Api autoriza ou recusa a inclusão por esse motivo. A regra equivalente no servidor existe apenas no `POST` (T074/T065). A tensão com o Princípio II (Web não decide, apenas espelha) não está registrada em "Constitution Check". | Registrar explicitamente em `plan.md` que a exigência de número na inclusão é espelho antecipado da regra do `POST` (feedback de experiência, permitido pelo Princípio II), ou mover a verificação para um campo do lookup. A mesma justificativa já existe para os limites de digitação em `tasks.md:13` e deveria constar do plano. |
| I3 | Inconsistência | LOW | `plan.md:106`; `spec.md:378-589` | "Scale/Scope" declara **62 requisitos funcionais**; a spec contém **65** identificadores FR distintos (FR-001 a FR-048b, incluindo os sufixados), sem duplicidades. | Corrigir a contagem para 65 em `plan.md`. |
| I4 | Inconsistência | LOW | `spec.md:419-424` (FR-008, FR-008a); `contracts/clientes-api.md:101-116`; `tasks.md:88,200` (T022, T074) | FR-008/FR-008a definem o limite de tamanho como "impedindo a digitação além desse limite **em vez de** recusar o cadastro", enquanto o contrato e as tarefas devolvem `422` para valores acima do limite. A reconciliação (Princípio VI — a Api não confia na UI) está em `plan.md:97-102` e no contrato, mas a spec continua afirmando o oposto. | Ajustar a redação de FR-008/FR-008a para "limita a digitação na tela **e** valida o limite na borda da Api", eliminando o "em vez de". |
| I5 | Inconsistência | LOW | `.specify/memory/constitution.md:123-135` (Princípio VII); `data-model.md:39-45`; `plan.md:126` | O Princípio VII nomeia os campos de auditoria como `CriadoEm`/`AlteradoEm` (pt-BR), enquanto o Princípio I exige identificadores de código em inglês e os artefatos usam `CreatedAt`/`UpdatedAt`. Deriva de terminologia entre a constituição e os artefatos (os artefatos estão corretos quanto ao Princípio I). | Fora do escopo de `/speckit-analyze`: tratar em uma atualização de constituição (`/speckit-constitution`), citando os campos como conceito em pt-BR e os identificadores em inglês. |
| C1 | Cobertura | LOW | `spec.md:438-439` (FR-012); `tasks.md` | FR-012 (persistência durável entre reinicializações) não é citado por nenhuma tarefa. Está coberto na prática por T016/T017 (DbContext + migration) e pela nota de rastreabilidade do "Fluxo de Desenvolvimento" da constituição, que exige que as tasks referenciem o requisito atendido. | Citar FR-012 em T016 ou T017. |
| C2 | Cobertura | LOW | `spec.md:384-389` (FR-001b), `spec.md:545-546` (FR-040b); `tasks.md:98` (T029), `tasks.md:202` (T076) | FR-001b (rótulos por tipo de pessoa) e FR-040b (enviar apenas endereços já validados) não aparecem por identificador em nenhuma tarefa, embora estejam descritos na prosa de T029 ("mapa estático de rótulos por tipo") e de T076. Mesma exigência de rastreabilidade de C1. | Acrescentar os identificadores a T029 e T076. |
| C3 | Cobertura | LOW | `spec.md:555-557` (FR-041); `tasks.md:113,119,125` (T031, T034, T037) | "Ordenados alfabeticamente por nome" não define o tratamento de acentuação/caixa na **ordenação** (a spec só o define para a busca, FR-042a). As tarefas repetem "ordenação alfabética por nome" sem fixar o critério, deixando o resultado dependente da collation do PostgreSQL. | Fixar o critério na spec (ex.: ordenação por `lower(unaccent(name))`) e refleti-lo em T031/T034/T037. |
| D1 | Duplicação | LOW | `spec.md:495-503` (FR-032); `spec.md:504-506`, `:528-535`, `:540-544` | FR-032 reproduz no próprio corpo regras já normatizadas por FR-032a (fonte do código IBGE), FR-038 (indisponibilidade) e FR-040a (momento da validação), criando três pontos a manter em sincronia. | Reduzir FR-032 à composição do endereço e referenciar FR-032a/FR-038/FR-040a em vez de reproduzi-los. |
| A1 | Ambiguidade | LOW | `spec.md:653-655` (SC-010) | "Sem degradação perceptível no tempo de resposta" não é mensurável. Mitigado pela nota que o coloca fora da verificação automatizada desta feature, com a conversão em p95/p99 adiada para iniciativa posterior. | Nenhuma ação nesta feature; converter em limite numérico quando o critério for retomado. |

**Sem achados nas demais passagens**: não há placeholders não resolvidos (TODO/TKTK/`???`),
requisitos duplicados ou conflitantes, nem contradições de ordenação de tarefas. As fases de
`tasks.md` respeitam Setup → Foundational → US1..US4 → Polish, os testes precedem as
implementações em todas as fases e as dependências declaradas (T010→T011, T016→T024,
T029→T030→T057→T076→T077/T078) são coerentes com os caminhos de arquivo.

---

## Cobertura de requisitos

Todos os 65 FR possuem ao menos uma tarefa associada (por identificador, por faixa de
identificadores — ex.: "FR-013 a FR-017" em T029 — ou pela prosa da tarefa). Resumo por
bloco:

| Bloco de requisitos | Tem tarefa? | Tarefas | Observações |
|---|---|---|---|
| FR-001, FR-001a, FR-001c (tela, tipo de pessoa) | Sim | T022, T029 | — |
| FR-001b (rótulos por tipo) | Sim (implícito) | T029 | Sem citação do identificador — ver C2 |
| FR-002 a FR-007 (obrigatoriedade, documento, e-mail, data) | Sim | T006–T009, T014, T015, T020, T022, T025 | Inclui FR-003a/003b (CNPJ alfanumérico) e FR-004a |
| FR-008, FR-008a (limites de tamanho) | Sim | T029, T063, T074, T077 | Verificação de UI comprometida por G1; redação divergente em I4 |
| FR-009, FR-010, FR-010a (identidade e auditoria) | Sim | T009, T011, T015, T052, T067 | — |
| FR-011 (duplo salvar) | Sim | T020, T024, T030 | Verificação de UI comprometida por G1 |
| FR-012 (durabilidade) | Sim (implícito) | T016, T017 | Sem citação — ver C1 |
| FR-013 a FR-018 (validação na tela) | Sim | T029 (faixa "FR-013 a FR-017"), T022 | — |
| FR-019 a FR-027 (telefones) | Sim | T045–T049, T050–T058 | — |
| FR-028 a FR-031 (endereços, principal) | Sim | T060, T062, T067 | — |
| FR-032, FR-032a (código IBGE) | Sim | T059, T061, T064, T065, T070, T071, T074, T075 | — |
| FR-033 (sem número) | Sim | T059, T065, T078 | Verificação de UI comprometida por G1; ver I2 |
| FR-034 a FR-039 (fontes oficiais, município/UF) | Sim | T059, T061, T064, T065, T076 | Classificação de FR-035 divergente — ver I1 |
| FR-040, FR-040a, FR-040c | Sim | T060, T070, T072, T076 | — |
| FR-040b | Sim (implícito) | T076 | Sem citação — ver C2 |
| FR-041 a FR-048b (consulta, auditoria) | Sim | T031–T044 | Critério de ordenação indefinido — ver C3 |

### Critérios de sucesso

| Critério | Tem tarefa? | Tarefas | Observações |
|---|---|---|---|
| SC-006 (unicidade sob concorrência) | Sim | T021 | — |
| SC-006a (dígitos verificadores de CNPJ) | Sim | T006 | — |
| SC-007 (endereços válidos na base) | Sim | T082 | Auditoria SQL em `quickstart.md` |
| SC-008 (exatamente um principal) | Sim | T082 | Auditoria SQL em `quickstart.md` |
| SC-001, SC-002, SC-003, SC-009 | N/A | T081 (parcial) | Métricas de usabilidade com usuários reais — não exigem trabalho construível; apenas SC-003 é parcialmente exercitado pelos cenários manuais |
| SC-004, SC-005, SC-010 | N/A (por decisão) | — | Declarados **fora da verificação automatizada** em `spec.md` ("Nota sobre os critérios de desempenho") e em `tasks.md:215` |

---

## Cobertura de campos restritos (`data-model.md`)

Todos os campos com restrição explícita possuem citação de `data-model.md` com identidade
`Entidade.campo` em pelo menos uma tarefa de implementação, e **nenhuma restrição declarada
nas tarefas contradiz o `data-model.md`**.

| Campo (`Entidade.campo`) | Localização canônica | Tarefas de implementação | Observações |
|---|---|---|---|
| `Customer.PersonType` (`char(1)`, `'F'`/`'J'`) | `data-model.md:56`, `:157` | T012, T015, T016, T017 | Consistente (T011 confere o `CHECK`) |
| `Customer.Name` (200) | `data-model.md:57` | T015, T016, T029 (200) | Consistente |
| `Customer.Document` (14, normalizado) | `data-model.md:58`, `:152` | T014, T015, T016, T017 | Consistente (`varchar(14)` em T011/T017) |
| `Customer.Email` (254) | `data-model.md:59` | T013, T015, T016, T029 (254) | Consistente |
| `Customer.BirthOrFoundationDate` | `data-model.md:60` | T015, T025 | Consistente |
| `Customer.CreatedAt` / `Customer.UpdatedAt` (UTC, anulável) | `data-model.md:61-62`, `:170` | T015, T016, T017 | Consistente |
| `Address.ZipCode` (8) | `data-model.md:102` | T066, T071 (8) | Consistente |
| `Address.Street` (100) | `data-model.md:103` | T066, T071 (100), T074 (100), T077 (100) | Consistente — obrigatoriedade questionada em U3 |
| `Address.Number` (10) | `data-model.md:104` | T066, T071 (10), T074 (10), T077 (10) | Consistente |
| `Address.HasNoNumber` | `data-model.md:105` | T066, T078 | Consistente |
| `Address.Complement` (100) | `data-model.md:106` | T066, T071 (100), T074 (100), T077 (100) | Consistente |
| `Address.District` (100) | `data-model.md:107` | T066, T071 (100), T074 (100), T077 (100) | Consistente — ver U3 |
| `Address.City` (100) | `data-model.md:108` | T066, T071 (100) | Consistente |
| `Address.State` (2) | `data-model.md:109` | T066, T071 (2) | Consistente |
| `Address.CityIbgeCode` (7, `NOT NULL`) | `data-model.md:110`, `:172` | T066, T070, T071 (7) | Consistente; ausência garantida nas respostas por T074/T075 |
| `Address.IsPrimary` | `data-model.md:111` | T066, T067 | Consistente |
| `Phone.Number` (11, só dígitos) | `data-model.md:130`, `:165` | T050, T053 (11) | Consistente (`varchar(11)` em T048) |
| `Phone.IsPrimary` | `data-model.md:131` | T050, T052, T053 | Consistente |
| `PhoneMessagingApp.App` | `data-model.md:145` | T051, T053 | Consistente |
| `PhoneMessagingApp.OtherAppName` (100) | `data-model.md:146` | T051, T053 (100) | Consistente |

Nenhuma citação de campo ficou irresolvida (todas as referências a `data-model.md` nas
tarefas identificam um `Entidade.campo` existente).

---

## Conformidade com a Constituição

**Nenhuma violação de princípio MUST identificada.** Observações:

- **Princípio I**: identificadores em inglês em todos os artefatos; `'F'`/`'J'` tratados
  como valores de dado, com justificativa registrada em `plan.md:120` e
  `data-model.md:24-28`. A deriva de nome dos campos de auditoria (I5) está na própria
  constituição, não nos artefatos da feature.
- **Princípio II**: camadas e direção de dependência corretas em T001; nenhuma regra na Web
  ou nos controllers. A exigência de número na inclusão do endereço (I2) é a única decisão
  de tela sem endpoint que a autorize — espelho antecipado da regra do `POST`, permitido
  pelo princípio, mas não registrado no "Constitution Check".
- **Princípio IV**: xUnit nativo, sem FluentAssertions, sem EF InMemory, Testcontainers com
  `postgres:18`, testes antes da implementação em todas as fases. Pendência operacional em
  U1 (fixture de `Api.Tests` não criada por nenhuma tarefa).
- **Princípio V**: nada além da spec; o método que atualiza `UpdatedAt` tem justificativa
  explícita em `plan.md:181-185`.
- **Princípio VI**: ProblemDetails em todos os caminhos de erro (T018), limites validados na
  borda (T074), tradução da violação de índice único em resultado de negócio (T024).
- **Princípio VII**: auditoria só na raiz, `UpdatedAt` anulável, UTC, `TimeProvider`
  injetado, campos ausentes dos DTOs de entrada — verificado por T009, T011, T022, T035,
  T048, T063 e T082.
- **Fluxo de Desenvolvimento (rastreabilidade)**: três requisitos (FR-001b, FR-012,
  FR-040b) não são citados por identificador em nenhuma tarefa (C1, C2). Como todas as
  tarefas carregam referências e esses requisitos estão descritos na prosa das tarefas
  correspondentes, o item foi classificado como cobertura/rastreabilidade (LOW), não como
  violação do princípio.

---

## Tarefas sem requisito mapeado

T001–T005, T018, T019 (Setup/Foundational) e T080–T083 (Polish) não mapeiam para um FR
específico — referenciam princípios da constituição, `plan.md` ("Project Structure") e
`research.md`. Isso é esperado para tarefas de infraestrutura e de verificação final e
**não** é tratado como achado.

---

## Métricas

- **Requisitos funcionais**: 65 (FR-001 a FR-048b, identificadores distintos)
- **Critérios de sucesso**: 11 (4 exigem trabalho construível nesta feature: SC-006,
  SC-006a, SC-007, SC-008; 3 excluídos por decisão: SC-004, SC-005, SC-010; 4 são métricas
  de usabilidade)
- **Tarefas**: 83 (T001–T083)
- **Cobertura de requisitos (≥ 1 tarefa)**: 65/65 = **100%** (por identificador direto:
  58/65 = 89%; incluindo faixas de identificadores: 62/65 = 95%)
- **Cobertura de critérios de sucesso construíveis**: 4/4 = **100%**
- **Cobertura de campos restritos**: 20/20 campos com restrição explícita citados em
  tarefas de implementação = **100%**; **0** contradições de restrição
- **Contagem de ambiguidades**: 1 (A1, mitigada por decisão explícita)
- **Contagem de duplicações**: 1 (D1)
- **Problemas CRITICAL**: **0**
- **Total de achados**: 14 (1 HIGH, 5 MEDIUM, 8 LOW)

---

## Próximas ações

Não há problemas CRITICAL: **a feature pode seguir para `/speckit-implement`**. Recomenda-se
resolver antes o achado HIGH e os MEDIUM, por serem baratos agora e caros depois:

1. **G1 (HIGH)** — editar `quickstart.md` acrescentando os cenários manuais de limite de
   digitação, controle "não possui número" e bloqueio do botão salvar, que T081 já afirma
   existirem. Sem isso, três comportamentos de tela ficam sem qualquer verificação.
2. **U1 (MEDIUM)** — acrescentar a `tasks.md` a tarefa da fixture de Testcontainers para
   `tests/CadastroCliente.Api.Tests` (ou o compartilhamento da fixture), na Phase 2.
3. **U2 (MEDIUM)** — registrar em `plan.md`/`research.md` o modelo de hospedagem do Blazor
   e refleti-lo em T001/T002, T043 e T044.
4. **U3 (MEDIUM)** — decidir na spec o tratamento de logradouro/bairro vazios devolvidos
   pela fonte oficial de CEP (CEP único de localidade) — executar `/speckit-clarify` ou
   editar os Casos de Borda diretamente.
5. **I1 (MEDIUM)** — alinhar spec e contrato quanto à classificação de FR-035 (`422` × `503`).
6. **I2 (MEDIUM)** — registrar no "Constitution Check" do plano a justificativa da
   verificação de número na inclusão do endereço, como já feito para os limites de digitação.
7. **LOW (I3, I4, C1, C2, C3, D1, A1)** — edições de redação e de rastreabilidade em
   `spec.md`, `plan.md` e `tasks.md`; podem ser agrupadas em um único passe.
8. **I5 (LOW)** — pertence a uma emenda de constituição (`/speckit-constitution`), fora do
   escopo desta análise.

Comandos sugeridos: `/speckit-clarify` para U3; edição manual de `quickstart.md` (G1),
`tasks.md` (U1, C1, C2, C3), `plan.md` (U2, I2, I3) e `spec.md` (I1, I4, C3, D1).
