<!--
Sync Impact Report
Version change: 1.3.0 → 2.0.0
Tipo de bump: MAJOR (redefinição incompatível do Princípio VII. O escopo dos campos de
  auditoria passa de "toda entidade persistida" para "entidade raiz do agregado":
  entidades filhas que antes DEVIAM expor CriadoEm/AlteradoEm agora NÃO DEVEM expô-los,
  e alterações nelas passam a atualizar o AlteradoEm da raiz. Modelos de dados e
  migrations criados sob a v1.3.0 ficam fora de conformidade, o que caracteriza quebra
  de compatibilidade de governança.)
Princípios modificados:
  - VII. Auditoria de Entidades Persistidas → VII. Auditoria de Agregados Persistidos
    (campos de auditoria restritos à entidade raiz do agregado; alteração em entidade
    filha atualiza o AlteradoEm da raiz)
Princípios adicionados: nenhum
Princípios removidos: nenhum
Seções adicionadas: nenhuma
Seções modificadas:
  - Governance → Revisão de conformidade (verificação ajustada para raiz de agregado)
Seções removidas: nenhuma
Templates verificados quanto à consistência:
  - .specify/templates/plan-template.md ✅ (Constitution Check genérico, compatível)
  - .specify/templates/spec-template.md ✅ (sem dependência de campos de auditoria)
  - .specify/templates/tasks-template.md ✅ (sem dependência de campos de auditoria)
Artefatos de feature a revisar (fora do escopo deste comando):
  - specs/001-cadastro-clientes/spec.md ⚠ (remover CriadoEm/AlteradoEm de Endereço e
    Telefone, se presentes; manter apenas em Cliente)
  - specs/001-cadastro-clientes/data-model.md ⚠ (mesma verificação)
Itens TODO pendentes: nenhum
-->

# CadastroClienteSDD Constitution

## Core Principles

### I. Idioma e Convenções de Código
Toda documentação do projeto — specs, planos, tasks, ADRs, comentários de design e
este documento — DEVE ser escrita em português do Brasil (pt-BR). Todo o código-fonte
— nomes de classes, métodos, variáveis, parâmetros, namespaces e identificadores em
geral — DEVE ser escrito em inglês, seguindo as convenções idiomáticas do .NET/C#.
Comentários dentro do código, incluindo comentários de documentação XML (`///`),
DEVEM ser escritos em português do Brasil (pt-BR), exceto quando citarem literalmente
um identificador, API ou termo técnico do código (que permanece em inglês).
**Racional**: specs e documentos em pt-BR garantem que stakeholders de negócio
entendam e validem os requisitos sem barreira de idioma; código em inglês mantém
compatibilidade com o ecossistema .NET, bibliotecas, ferramentas e convenções
amplamente documentadas em inglês; comentários em pt-BR mantêm a explicação da
intenção e das regras de negócio no mesmo idioma das specs que as originaram,
reduzindo perda de contexto na tradução entre documento e código.

### II. Arquitetura em Camadas
O projeto DEVE ser organizado nas camadas Domain, Application, Infrastructure, Api e
Web, com dependências apontando sempre para dentro (Web → Api, consumida como cliente
HTTP; Api → Application/Infrastructure → Application → Domain; Infrastructure →
Application/Domain). Regras de negócio DEVEM residir exclusivamente em Domain e
Application. Controllers na camada Api SÃO PROIBIDOS de conter lógica de negócio,
validação de regra de domínio, cálculos ou decisões condicionais de negócio — sua
responsabilidade é limitada a orquestração HTTP (roteamento, binding, chamada ao caso
de uso, tradução de resultado em resposta HTTP). A camada Infrastructure contém apenas
detalhes técnicos (persistência, acesso a dados via EF Core, integrações externas) e
implementa interfaces definidas em Domain/Application. A camada Web é o projeto
Blazor que consome exclusivamente a Web API (nunca Domain, Application ou
Infrastructure diretamente) e É PROIBIDA de conter regra de negócio, validação de
regra de domínio ou qualquer decisão que duplique lógica já aplicada pela Api. A Web
API é sempre a fonte da verdade das regras de negócio e de validação. Feedback
visual na Web (ex.: borda vermelha em campo inválido, mensagens de erro exibidas ao
usuário) DEVE apenas espelhar, de forma declarativa, as regras e mensagens já
impostas pela Web API — nunca redefinir, flexibilizar ou substituir essas regras —
e DEVE ser tratado como validação de experiência do usuário (feedback antecipado),
nunca como a validação autoritativa, que ocorre sempre no servidor.
**Racional**: a separação de camadas mantém as regras de negócio testáveis de forma
isolada, independentes de framework web ou banco de dados, e evita que a aplicação
Web API ou a interface Web se tornem o lugar de decisões que deveriam ser parte do
domínio; manter a Web API como única fonte da verdade evita divergência de regras
entre cliente e servidor, um risco comum quando a UI reimplementa validações.

### III. Qualidade de Código (SOLID e Clean Code)
Todo código produzido DEVE seguir os princípios SOLID e as práticas de Clean Code.
Métodos DEVEM ser pequenos e fazer uma única coisa; nomes de classes, métodos e
variáveis DEVEM expressar claramente sua intenção, sem abreviações obscuras. Código
duplicado em regras de negócio DEVE ser eliminado através de abstrações apropriadas
nas camadas Domain/Application. Revisões de código (ou autorrevisão, nesta aplicação
de estudo) DEVEM verificar aderência a este princípio antes de considerar uma tarefa
concluída.
**Racional**: por se tratar de uma aplicação de estudo de Spec-Driven Development, o
código serve também como material de referência — clareza e boas práticas têm valor
pedagógico equivalente ao funcional.

### IV. Testes Automatizados
Testes DEVEM ser escritos usando xUnit. Toda regra de negócio implementada em Domain
ou Application DEVE possuir teste unitário correspondente antes de a tarefa ser
considerada concluída; regra de negócio sem teste unitário é uma violação direta
deste princípio. Testes de integração DEVEM validar o comportamento real de acesso a
dados usando um banco de dados real executando em container (ex.: Testcontainers),
nunca um banco simulado. O uso de EF Core InMemory provider para qualquer finalidade
de teste é PROIBIDO, pois mascara comportamentos reais do provider relacional
(constraints, tipos, comportamento transacional). O uso da biblioteca FluentAssertions
é PROIBIDO; asserções DEVEM usar a API nativa do xUnit (`Assert`).
**Racional**: testes com InMemory ou dublês que não refletem o banco real geram falsa
confiança, escondendo problemas que só aparecem em produção; restringir a biblioteca
de asserções a xUnit nativo mantém a stack de testes enxuta e evita dependências
externas desnecessárias.

### V. Simplicidade e Escopo da Spec
A implementação DEVE se limitar estritamente ao que está descrito na spec e no plano
aprovados para a feature em andamento. É PROIBIDO antecipar funcionalidades,
configurações ou abstrações para necessidades futuras hipotéticas (YAGNI). Qualquer
necessidade percebida além do escopo da spec DEVE ser registrada como proposta de
nova spec ou alteração de spec existente, não implementada silenciosamente.
**Racional**: como aplicação de estudo de Spec-Driven Development, o valor do projeto
está em demonstrar que a spec é a fonte da verdade do que deve existir; implementar
além do combinado quebra esse princípio fundamental do método.

### VI. Validação e Tratamento de Erros
Toda entrada externa (requisições HTTP) DEVE ser validada na borda da aplicação antes
de alcançar as camadas internas. Erros de validação, de regra de negócio e erros não
tratados DEVEM ser retornados ao cliente no padrão ProblemDetails (RFC 7807), com
códigos de status HTTP apropriados. Exceptions de domínio não DEVEM vazar detalhes de
implementação interna (stack traces, mensagens de infraestrutura) nas respostas da
Api.
**Racional**: um contrato de erro consistente (ProblemDetails) facilita o consumo da
API por clientes e evita o vazamento de informações sensíveis de implementação.

### VII. Auditoria de Agregados Persistidos
Toda entidade raiz de agregado persistida DEVE possuir os campos de auditoria
`CriadoEm` e `AlteradoEm`, preenchidos automaticamente pelo sistema e sempre
armazenados em UTC. Entidades filhas de um agregado (ex.: endereços e telefones do
cliente) NÃO DEVEM possuir esses campos; a auditoria do agregado é responsabilidade
exclusiva de sua raiz. Qualquer alteração em entidade filha — inclusão, modificação ou
remoção — DEVE atualizar o `AlteradoEm` da raiz do agregado. `CriadoEm` DEVE ser
preenchido no momento da criação do agregado e NUNCA mais alterado. `AlteradoEm` DEVE
ser nulo na criação e DEVE ser atualizado a cada alteração do agregado. O preenchimento
desses campos É PROIBIDO de depender de entrada do cliente: valores enviados em
requisições para `CriadoEm` ou `AlteradoEm` DEVEM ser ignorados. A obtenção do instante
atual DEVE ser feita através de uma abstração de tempo injetável, para permitir
verificação determinística em testes.
**Racional**: rastrear quando um agregado foi criado e quando foi alterado pela última
vez é requisito transversal de diagnóstico e auditoria; concentrar os campos na raiz
evita duplicação de metadados em entidades que não têm ciclo de vida independente e
preserva o agregado como unidade única de consistência, de modo que uma única consulta
à raiz responde "quando este cliente mudou pela última vez" sem varrer suas filhas;
centralizar o preenchimento no sistema (e não no cliente) garante que os valores sejam
confiáveis e não falsificáveis, e armazenar em UTC elimina ambiguidade de fuso horário
entre ambientes; a abstração de tempo torna a regra testável, conforme exigido pelo
Princípio IV.

## Stack Tecnológica

A aplicação DEVE ser construída em .NET 10, usando C# 14, expondo uma ASP.NET Core
Web API. O acesso a dados DEVE ser feito via Entity Framework Core 10. A interface
web DEVE ser construída em Blazor sobre .NET 10, como projeto Web separado, consumindo
exclusivamente a Web API via HTTP (nunca acesso direto a Domain, Application ou
Infrastructure). O banco de dados relacional utilizado em cada ambiente (exceto testes
de integração, regidos pelo Princípio IV) é definido no plano (`plan.md`) de cada
feature, não nesta constituição, para permitir que o plano avalie o contexto
específico da feature. Qualquer alteração de versão major do framework (.NET) ou da
linguagem (C#) DEVE ser tratada como uma emenda a esta constituição.

## Fluxo de Desenvolvimento (Spec-Driven Development)

O projeto segue o fluxo Spec-Driven Development do Spec Kit: `/speckit-specify` →
`/speckit-clarify` (quando houver ambiguidade) → `/speckit-plan` → `/speckit-tasks` →
`/speckit-implement`. Nenhuma implementação DEVE iniciar sem uma spec aprovada e um
plano correspondente. Tasks geradas DEVEM referenciar a regra de negócio ou requisito
da spec que atendem, para rastreabilidade. Antes de uma feature ser considerada
concluída, DEVE ser verificada a conformidade com todos os princípios desta
constituição (camadas, testes, validação de entrada, uso do padrão ProblemDetails).

## Governance

Esta constituição tem precedência sobre qualquer outra prática, convenção ou decisão
ad hoc tomada durante o desenvolvimento. Em caso de conflito entre esta constituição e
qualquer outro documento (spec, plano, código existente), esta constituição prevalece
até que seja formalmente emendada.

**Procedimento de emenda**: alterações a esta constituição DEVEM ser propostas via
`/speckit-constitution`, descrevendo a mudança desejada e sua justificativa. A emenda
é registrada diretamente neste arquivo, com atualização do Sync Impact Report no topo
do documento e da seção de versionamento abaixo.

**Política de versionamento**: esta constituição segue versionamento semântico
(MAJOR.MINOR.PATCH):
- MAJOR: remoção ou redefinição incompatível de um princípio existente.
- MINOR: adição de novo princípio ou expansão material de uma seção existente.
- PATCH: correções de redação, esclarecimentos ou ajustes não semânticos.

**Revisão de conformidade**: a cada feature implementada via `/speckit-implement`,
DEVE ser verificado que nenhuma regra de negócio foi colocada em um controller ou no
projeto Web, que validações visuais na Web apenas espelham regras já impostas pela
Web API, que testes unitários cobrem as regras de negócio novas, que testes de
integração usam banco real em container, que erros são retornados no padrão
ProblemDetails, que toda raiz de agregado persistida expõe `CriadoEm` e `AlteradoEm`
preenchidos automaticamente em UTC, que nenhuma entidade filha expõe esses campos e que
alterações em entidades filhas atualizam o `AlteradoEm` da raiz, conforme o Princípio
VII. Violações encontradas DEVEM ser corrigidas antes de a feature ser considerada
concluída; exceções DEVEM ser justificadas explicitamente no plano da feature.

**Version**: 2.0.0 | **Ratified**: 2026-12-16 | **Last Amended**: 2026-12-17
