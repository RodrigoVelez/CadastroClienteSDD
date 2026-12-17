# Implementation Plan: Cadastro de Clientes

**Branch**: `001-cadastro-clientes` | **Date**: 2026-12-17 | **Spec**: [spec.md](./spec.md)

**Note**: This template is filled in by the `/speckit-plan` command; its definition describes the execution workflow.

## Summary

Cadastro web de clientes (pessoa física) com nome completo, CPF (único, validado
estruturalmente), e-mail e data de nascimento opcional, permitindo múltiplos endereços
(validados contra ViaCEP e a API de localidades do IBGE) e múltiplos telefones (com
indicação de aplicativos de mensagem), cada lista com exatamente um item marcado como
principal quando não vazia. Inclui consulta paginada com busca única por nome ou CPF.
Abordagem técnica: solução .NET 10 em camadas (Domain, Application, Infrastructure, Api,
Web/Blazor) conforme a Constituição, persistindo em PostgreSQL 18 (via
`docker-compose.yml` já existente na raiz) através de EF Core 10, com validação de CEP
via ViaCEP e de município/UF via API de localidades do IBGE, ambas com timeout de 5s; a
Web API é a única fonte da verdade das regras de negócio, e a Web apenas espelha a
sinalização visual.

## Technical Context

**Language/Version**: C# 14 sobre .NET 10 (conforme Constituição — Stack Tecnológica).

**Primary Dependencies**: ASP.NET Core Web API (Api), Blazor sobre .NET 10 (Web),
Entity Framework Core 10 com `Npgsql.EntityFrameworkCore.PostgreSQL` (Infrastructure),
`HttpClient` nomeado para ViaCEP e para a API de localidades do IBGE.

**Storage**: PostgreSQL 18, já configurado em `docker-compose.yml` na raiz do
repositório (porta `5433` no host, credenciais em `.env`/`.env.example`). Nenhum
`docker-compose` adicional é criado — ver [research.md](./research.md) seção 1.

**Testing**: xUnit (asserções nativas, sem FluentAssertions — Princípio IV);
Testcontainers (`Testcontainers.PostgreSql`, imagem `postgres:18`) para testes de
integração de Infrastructure e Api; `WebApplicationFactory` para testes de contrato da
Api; `HttpMessageHandler` fake para isolar ViaCEP/IBGE nos testes (ver
[research.md](./research.md) seção 7).

**Target Platform**: Api como serviço ASP.NET Core (Linux/Docker ou execução local);
Web como aplicação Blazor consumindo a Api via HTTP.

**Project Type**: Web application — dois projetos executáveis (.NET): `Api` (backend) e
`Web` (Blazor, frontend), ambos sobre as camadas internas (Domain, Application,
Infrastructure) definidas pela Constituição.

**Performance Goals**: 95% das listagens/buscas em menos de 1s com 10.000 clientes
cadastrados (SC-004); confirmação do endereço a partir do CEP em menos de 2s em 95% das
vezes (SC-005); suportar 100 usuários simultâneos sem degradação perceptível (SC-010).

**Constraints**: timeout de 5s para considerar ViaCEP/IBGE indisponíveis (FR-038,
esclarecido na spec); nenhum endereço não confirmado é persistido; paginação padrão de
20 itens por página (FR-041); limites de tamanho de campo (nome 200, e-mail 254,
logradouro/complemento/bairro 100, número do endereço 10 — FR-008, FR-008a).

**Scale/Scope**: 4 histórias de usuário, 47 requisitos funcionais, 4 entidades
(Cliente, Endereco, Telefone, AplicativoMensagem — ver [data-model.md](./data-model.md)),
2 integrações externas (ViaCEP, IBGE), sem autenticação (fora de escopo desta feature).

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Princípio | Avaliação |
|---|---|
| I. Idioma e Convenções | Specs/plano/pesquisa em pt-BR; identificadores de código em inglês (`Cliente` → `Customer`? **Não**: a Constituição exige identificadores em inglês seguindo convenções .NET, mas os nomes de domínio desta feature são conceitos de negócio em pt-BR nos documentos — no código, classes/propriedades serão nomeadas em inglês, ex. `Customer`, `Address`, `Phone`, `MessagingApp`, mantendo os documentos de spec/plano em pt-BR. Sem violação. |
| II. Arquitetura em Camadas | Plano usa exatamente Domain, Application, Infrastructure, Api, Web, com Web consumindo somente a Api via HTTP e sem regra de negócio na Web nem nos controllers da Api (orquestração HTTP apenas). Sem violação. |
| III. Qualidade de Código (SOLID/Clean Code) | Será verificado na implementação/tasks; nenhuma decisão de plano colide com o princípio. |
| IV. Testes Automatizados | xUnit, Testcontainers com Postgres real, proibição de EF InMemory e de FluentAssertions respeitadas no plano de testes (ver Technical Context e research.md seção 7). Sem violação. |
| V. Simplicidade e Escopo da Spec | Nenhum elemento do plano excede o que a spec descreve (sem autenticação, sem edição/exclusão, sem retry automático de CEP). Sem violação. |
| VI. Validação e Tratamento de Erros | Todas as respostas de erro do contrato (`contracts/clientes-api.md`) usam ProblemDetails; validação ocorre na borda (Api) antes de alcançar Application/Domain. Sem violação. |

**Resultado**: nenhuma violação identificada. Seção "Complexity Tracking" não é
necessária.

## Project Structure

### Documentation (this feature)

```text
specs/001-cadastro-clientes/
├── plan.md              # This file (/speckit-plan command output)
├── research.md          # Phase 0 output (/speckit-plan command)
├── data-model.md        # Phase 1 output (/speckit-plan command)
├── quickstart.md        # Phase 1 output (/speckit-plan command)
├── contracts/
│   └── clientes-api.md  # Phase 1 output (/speckit-plan command)
└── tasks.md             # Phase 2 output (/speckit-tasks command - NOT created by /speckit-plan)
```

### Source Code (repository root)

```text
CadastroClienteSDD.sln

src/
├── CadastroCliente.Domain/
│   ├── Clientes/            # entidade Customer, value objects (Cpf, Email)
│   ├── Enderecos/           # entidade Address
│   └── Telefones/           # entidades Phone, MessagingApp
├── CadastroCliente.Application/
│   ├── Clientes/            # casos de uso: CriarCliente, ListarClientes, ObterCliente
│   └── Enderecos/           # caso de uso: ConsultarCep (orquestra ViaCEP + IBGE)
├── CadastroCliente.Infrastructure/
│   ├── Persistencia/        # DbContext, configurações EF Core, migrations
│   └── IntegracoesExternas/ # clientes HTTP para ViaCEP e IBGE
├── CadastroCliente.Api/
│   └── Controllers/         # ClientesController, EnderecosController (orquestração HTTP)
└── CadastroCliente.Web/
    ├── Pages/               # Cadastro.razor, Consulta.razor, DetalheCliente.razor
    └── Services/            # cliente HTTP da Web API (HttpClient tipado)

tests/
├── CadastroCliente.Domain.Tests/          # regras de negócio (Cpf, agregado Customer)
├── CadastroCliente.Application.Tests/     # casos de uso (com fakes de repositório/HTTP)
├── CadastroCliente.Infrastructure.Tests/  # EF Core + Testcontainers (Postgres real)
└── CadastroCliente.Api.Tests/             # contrato/integração via WebApplicationFactory
```

**Structure Decision**: aplicação web com dois executáveis .NET (Api e Web/Blazor) sobre
três camadas internas compartilhadas (Domain, Application, Infrastructure), em
`src/`, conforme Princípio II da Constituição. Testes espelham a mesma divisão em
`tests/`, um projeto por camada relevante, conforme Princípio IV.

## Complexity Tracking

*Nenhuma violação da Constitution Check — seção não aplicável.*
