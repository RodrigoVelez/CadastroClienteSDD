# Relatório de Análise de Especificação: Cadastro de Clientes

**Feature**: `001-cadastro-clientes` | **Data da análise**: 2026-12-20
**Constituição**: v2.0.0 (`.specify/memory/constitution.md`)

**Artefatos analisados**: `spec.md`, `plan.md`, `tasks.md`, `data-model.md`,
`contracts/clientes-api.md`

**Extension hooks**: `.specify/extensions.yml` não existe — nenhum hook verificado.

---

## Achados

| ID | Categoria | Severidade | Localização | Resumo | Recomendação |
|----|-----------|------------|-------------|--------|--------------|
| G1 | Cobertura | MEDIUM | spec.md:594 (SC-004); tasks.md:206-213 | SC-004 (95% das listagens/buscas < 1s com 10.000 clientes) exige trabalho construível (massa de dados + medição) e não tem nenhuma tarefa. T035 cria os índices GIN, mas nada verifica a meta. | Adicionar tarefa na Phase 7: teste de carga/benchmark com 10.000 clientes via Testcontainers medindo p95 de `GET /api/customers`. |
| G2 | Cobertura | MEDIUM | spec.md:610 (SC-010); tasks.md:206-213 | SC-010 (100 usuários simultâneos sem degradação) não tem tarefa nem critério objetivo de verificação. | Tornar o critério mensurável (ex.: p95 ≤ X ms com 100 conexões) e adicionar tarefa de teste de concorrência, ou declará-lo explicitamente fora de verificação automatizada. |
| G3 | Cobertura | MEDIUM | spec.md:596 (SC-005); tasks.md:206-213 | SC-005 (conferência do CEP < 2s em 95% das vezes) não tem tarefa. O timeout de 5s (T005) é o oposto do alvo: um lookup dentro do timeout ainda pode violar SC-005. | Adicionar tarefa de medição do `GET /api/addresses/zip-code/{zipCode}` ou reconciliar o alvo de 2s com o timeout de 5s na spec/plan. |
| G4 | Cobertura | MEDIUM | spec.md:405-407 (FR-008a); tasks.md:199 (T075), tasks.md:96 (T029) | FR-008a exige impedir digitação acima do limite em logradouro, complemento, bairro (100) e número (10). T029 cobre apenas `Customer.Name` (200) e `Customer.Email` (254); T075 (seção de endereços) não menciona limite algum. | Acrescentar em T075 os limites de digitação de `Address.Street`, `Address.Complement`, `Address.District` (100) e `Address.Number` (10) conforme `data-model.md`. |
| G5 | Cobertura | MEDIUM | spec.md:483 (FR-033); tasks.md:199 (T075) | FR-033 (indicar que o endereço não possui número) só aparece em tarefas de domínio (T058, T065 — `Address.HasNoNumber`). Nenhuma tarefa de UI cria o controle que o usuário aciona, embora o cenário 8 da US4 dependa dele. | Incluir em T075 o controle de "não possui número" e a supressão da exigência do campo número. |
| G6 | Cobertura | LOW | spec.md:419 (FR-011); tasks.md:81 (T020), tasks.md:96 (T029) | FR-011 e o caso de borda "salvar duas vezes rapidamente" têm teste (T020) e garantia atômica no banco (T024), mas nenhuma tarefa implementa a guarda no formulário (desabilitar o botão durante o envio). | Adicionar a guarda de duplo acionamento em T029, ou registrar que a proteção é exclusivamente servidor-side. |
| A1 | Ambiguidade | MEDIUM | spec.md:487-493 (FR-035/036/037); contracts/clientes-api.md:246-252 | A spec não diz se município/UF são editáveis pelo usuário após o preenchimento automático pelo CEP: FR-037 os trata como "conferência", mas FR-035/FR-036 falam em município/UF "informados". O contrato resolveu assumindo edição (query params `city`/`state`), premissa que não existe na spec. | Esclarecer na spec se os campos são editáveis; se não forem, FR-035/FR-036 só se aplicam à revalidação do `POST` e os query params são desnecessários. |
| A2 | Ambiguidade | MEDIUM | spec.md:449-450 (FR-023); data-model.md:123 | "Formato válido" de telefone brasileiro não define os comprimentos aceitos (10 ou 11 dígitos), nem se o DDD é validado contra a lista de DDDs existentes. T044 terá de inventar o critério. | Fixar na spec/data-model a regra exata (ex.: 10 ou 11 dígitos, DDD entre 11 e 99). |
| A3 | Ambiguidade | LOW | spec.md:610-611 (SC-010) | "sem degradação perceptível no tempo de resposta" não é mensurável. | Substituir por um limite numérico de p95/p99. |
| A4 | Subespecificação | LOW | data-model.md:123; contracts/clientes-api.md:86 | `Phone.Number` é o único campo de texto persistido sem tamanho máximo declarado (`string`, sem comprimento), enquanto todos os demais têm. T052 configura a tabela `phones` sem um comprimento a aplicar. | Declarar o comprimento da coluna `phones.number` em `data-model.md`. |
| I1 | Inconsistência | MEDIUM | contracts/clientes-api.md:99-107; data-model.md:103,106,107 | O `422` não prevê chaves de erro para `addresses[i].street`, `addresses[i].district` e `addresses[i].complement`, embora tenham máx 100 no corpo e no banco. Excesso de tamanho nesses campos não tem caminho de erro validado na borda — tensão com o Princípio VI, hoje coberta só por UI e constraint de banco. | Acrescentar essas chaves à lista de `errors` do `POST /api/customers` e ao teste T064. |
| I2 | Inconsistência | LOW | plan.md:101; spec.md:361-552 | plan.md declara "63 requisitos funcionais"; a spec contém 62 (FR-001 a FR-048b, incluindo os sufixados). | Corrigir a contagem em "Scale/Scope". |
| I3 | Inconsistência | LOW | tasks.md:86 (T022); spec.md:363-366 (FR-001a) | T022 lista `personType` entre as chaves `422` de campos inválidos sem a ressalva de FR-001a (o tipo nunca é sinalizado como obrigatório não preenchido). O contrato explicita que a chave só aparece para valor fora do enum; a tarefa não. | Replicar a ressalva do contrato na descrição de T022. |
| D1 | Duplicação | LOW | spec.md:471-479 (FR-032); spec.md:480-482, 494-498, 503-507 | FR-032 reitera no próprio corpo as regras já normatizadas por FR-032a (fonte do código IBGE), FR-038 (indisponibilidade) e FR-040a (momento da validação), criando três lugares a manter em sincronia. | Reduzir FR-032 à composição do endereço e referenciar FR-032a/FR-038/FR-040a em vez de reproduzi-los. |
| D2 | Duplicação | LOW | spec.md:21, spec.md:34 | Dois cabeçalhos `### Session 2026-12-19` distintos na seção Clarifications (um deles fora de ordem cronológica em relação ao bloco de 2026-12-17). | Fundir os dois blocos de 2026-12-19 e reordenar as sessões cronologicamente. |

Nenhum achado adicional além dos 14 acima (limite de 50 não atingido).

---

## Cobertura de Requisitos Funcionais

Todos os 62 FRs têm ao menos uma tarefa associada. Abaixo apenas os casos com cobertura
**parcial** ou indireta:

| Requisito | Tem tarefa? | Tarefas | Observações |
|-----------|-------------|---------|-------------|
| FR-008a | parcial | T029 | Só nome (200) e e-mail (254); faltam os campos de endereço — ver G4 |
| FR-011 | parcial | T020, T024 | Teste + índice único; sem guarda de duplo clique na UI — ver G6 |
| FR-012 | indireta | T016, T017 | Durabilidade implícita na persistência/migration; sem citação explícita de FR-012 |
| FR-033 | parcial | T058, T065 | Domínio coberto; controle de UI ausente — ver G5 |
| Demais 58 FRs | sim | — | Mapeamento explícito por ID na descrição das tarefas |

## Cobertura de Critérios de Sucesso construíveis

| SC | Tem tarefa? | Tarefas | Observações |
|----|-------------|---------|-------------|
| SC-004 | **não** | — | G1 |
| SC-005 | **não** | — | G3 |
| SC-006 | sim | T021, T022 | Índice único sob concorrência |
| SC-006a | sim | T006 | Conjunto de CNPJ numéricos/alfanuméricos |
| SC-007 | sim | T062, T079 | `city_ibge_code NOT NULL` + auditoria SQL |
| SC-008 | sim | T045, T059, T079 | Invariantes + auditoria SQL |
| SC-010 | **não** | — | G2 |

Cobertura de SCs construíveis: **4/7 (57%)**. SC-001, SC-002, SC-003 e SC-009 são métricas
de usabilidade pós-entrega e foram excluídas do denominador.

---

## Cobertura de Campos com Restrição (`data-model.md`)

| Campo (`Entity.field`) | Localização canônica | Tarefas de implementação | Cobertura / Consistência |
|---|---|---|---|
| `Customer.Id` | data-model.md:55 | T009, T015 | OK |
| `Customer.PersonType` | data-model.md:56 | T008, T011, T012, T015, T016 | `char(1)` + CHECK `'F'/'J'` consistentes |
| `Customer.Name` (200) | data-model.md:57 | T009, T015, T016, T020, T029, T030, T036 | T029 cita 200 — coincide |
| `Customer.Document` (14) | data-model.md:58 | T006, T011, T014, T015, T016, T021 | `varchar(14)` + único — coincide |
| `Customer.Email` (254) | data-model.md:59 | T007, T013, T015, T016, T020, T029 | T029 cita 254 — coincide |
| `Customer.BirthOrFoundationDate` | data-model.md:60 | T009, T015, T020, T025 | OK |
| `Customer.CreatedAt` / `UpdatedAt` | data-model.md:61-62 | T009, T011, T015, T016, T017 | UTC, `updated_at` anulável — coincide |
| `Address.Id` / `CustomerId` | data-model.md:100-101 | T065 | OK |
| `Address.ZipCode` (8) | data-model.md:102 | T058, T061, T065, T070 | T070 cita 8 — coincide |
| `Address.Street` (100) | data-model.md:103 | T065, T070 | Coincide; sem chave de erro `422` — ver I1 |
| `Address.Number` (10) | data-model.md:104 | T058, T065, T070 | Coincide |
| `Address.HasNoNumber` | data-model.md:105 | T058, T065 | Sem tarefa de UI — ver G5 |
| `Address.Complement` (100) | data-model.md:106 | T058, T065, T070 | Coincide; sem chave de erro `422` — ver I1 |
| `Address.District` (100) | data-model.md:107 | T065, T070 | Coincide; sem chave de erro `422` — ver I1 |
| `Address.City` (100) | data-model.md:108 | T061, T065, T070 | Coincide |
| `Address.State` (2) | data-model.md:109 | T065, T070 | Coincide |
| `Address.CityIbgeCode` (7) | data-model.md:110 | T031, T060, T061, T062, T065, T069, T070, T073, T074 | `NOT NULL`, nunca exposto — coincide |
| `Address.IsPrimary` | data-model.md:111 | T059, T061, T065 | OK |
| `Phone.Id` / `CustomerId` | data-model.md:121-122 | T049 | OK |
| `Phone.Number` | data-model.md:123 | T044, T045, T046, T047, T049, T052 | Sem comprimento canônico — ver A4; formato vago — ver A2 |
| `Phone.IsPrimary` | data-model.md:124 | T045, T046, T049, T052 | OK |
| `PhoneMessagingApp.Id` / `PhoneId` | data-model.md:136-137 | T050 | OK |
| `PhoneMessagingApp.App` | data-model.md:138 | T044, T050, T052 | OK |
| `PhoneMessagingApp.OtherAppName` (100) | data-model.md:139 | T044, T046, T050, T052 | T052 cita 100 — coincide |

**28/28 campos com citação explícita `data-model.md` + `Entity.field` em ao menos uma
tarefa de implementação.** Nenhuma citação não resolvida e nenhuma restrição declarada em
tarefa que contradiga o `data-model.md`.

---

## Conformidade com a Constituição

Nenhuma violação CRITICAL. Um ponto de atenção:

- **Princípio VI (validação na borda)** — I1: campos de endereço com limite de 100
  caracteres não têm chave de erro `422` no contrato, deixando o limite a cargo da UI e da
  constraint de banco. Não é violação de um MUST explícito (há validação na borda para os
  demais campos), mas é a única entrada externa do contrato sem caminho de erro declarado.

Princípios I, II, III, IV, V e VII: sem conflito detectado entre spec, plan, tasks,
data-model e contrato. Auditoria restrita à raiz `Customer`, ausência de auditoria em
filhas, UTC, `TimeProvider` injetável, proibição de EF InMemory/FluentAssertions e ausência
de regra de negócio em controllers/Web estão consistentemente refletidas nas tarefas (T009,
T011, T047, T062, T077, T080).

---

## Tarefas sem Requisito Mapeado

T001–T005 (setup da solução), T010 (fixture Testcontainers), T018 (ProblemDetails), T019
(cliente HTTP base), T077–T080 (gates de conformidade). Todas rastreáveis a princípios da
Constituição ou à "Project Structure" do plan.md — nenhuma tarefa órfã sem justificativa.

---

## Métricas

- **Total de Requisitos Funcionais**: 62
- **Total de Critérios de Sucesso**: 11 (7 construíveis)
- **Total de Tarefas**: 80
- **Cobertura % (FR com ≥1 tarefa)**: 100% (4 com cobertura parcial)
- **Cobertura % (SC construíveis)**: 57% (4/7)
- **Cobertura de citação de campos restritos**: 100% (28/28)
- **Ambiguidades**: 4
- **Duplicações**: 2
- **Issues CRITICAL**: 0

---

## Próximas Ações

Nenhum problema CRITICAL — **`/speckit-implement` pode prosseguir**. Recomenda-se resolver
antes os itens de maior impacto na implementação (todos são edições pequenas):

1. **Editar `tasks.md`**: ampliar T075 com os limites de digitação dos campos de endereço e
   com o controle "não possui número" (G4, G5); acrescentar 1–2 tarefas de verificação de
   desempenho na Phase 7 (G1, G3, opcionalmente G2).
2. **Executar `/speckit-clarify`** para A1 (município/UF editáveis ou não) e A2 (formato
   exato do telefone) — as duas ambiguidades que o implementador teria de resolver por
   conta própria ao escrever T044 e T075.
3. **Editar `contracts/clientes-api.md` e `data-model.md`**: chaves `422` de tamanho para
   `addresses[i].street`/`district`/`complement` (I1) e comprimento de `phones.number` (A4).
4. **Edições cosméticas em `spec.md`/`plan.md`**: contagem de FRs (I2), cabeçalhos
   duplicados de sessão (D2), enxugar FR-032 (D1).
