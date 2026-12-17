# Guia de Validação: Cadastro de Clientes

**Feature**: `001-cadastro-clientes` | **Data**: 2026-12-17

## Pré-requisitos

- .NET 10 SDK instalado.
- Docker (para o PostgreSQL via `docker-compose.yml` da raiz e para os testes de
  integração via Testcontainers).
- Arquivo `.env` na raiz, copiado de `.env.example` (`POSTGRES_DB`, `POSTGRES_USER`,
  `POSTGRES_PASSWORD`, `POSTGRES_PORT=5433`).

## Subir o banco de dados

```bash
docker compose up -d
docker compose ps   # aguardar healthcheck "healthy"
```

A connection string da Api/Infrastructure aponta para `localhost:5433`, banco e
credenciais definidos no `.env` (ver [research.md](./research.md) seção 1).

## Aplicar migrations

```bash
dotnet ef database update --project src/CadastroCliente.Infrastructure --startup-project src/CadastroCliente.Api
```

Isso cria o schema (`Clientes`, `Enderecos`, `Telefones`, `TelefoneAplicativosMensagem`)
e habilita a extensão `unaccent` (ver [data-model.md](./data-model.md)).

## Executar a Api e a Web

```bash
dotnet run --project src/CadastroCliente.Api
dotnet run --project src/CadastroCliente.Web
```

## Rodar os testes

```bash
dotnet test
```

Os testes de integração (Infrastructure e Api) sobem um container PostgreSQL 18 via
Testcontainers automaticamente — não dependem do `docker-compose.yml` nem de rede
externa (ViaCEP/IBGE são simulados via `HttpMessageHandler` fake — ver
[research.md](./research.md) seção 7).

## Cenários de validação manual (mapeados às Histórias de Usuário da spec)

### História 1 — Cadastrar um cliente (P1)

1. Abrir a tela de cadastro na Web.
2. Preencher nome completo, CPF válido, e-mail válido; deixar data de nascimento em
   branco; salvar. **Esperado**: confirmação de cadastro concluído (cenário de aceite 1
   e 8 da spec).
3. Tentar salvar com nome, CPF e e-mail vazios. **Esperado**: os três campos com borda
   avermelhada e mensagem de obrigatoriedade (cenário 2).
4. Repetir o cadastro do passo 2 com o mesmo CPF. **Esperado**: recusa por duplicidade,
   somente o campo CPF sinalizado, demais dados preservados na tela (cenário 4).

Ver contrato `POST /api/clientes` em
[contracts/clientes-api.md](./contracts/clientes-api.md).

### História 2 — Consultar e localizar clientes (P2)

1. Com ao menos um cliente cadastrado, abrir a tela de consulta. **Esperado**: listagem
   paginada, ordenada por nome, com total exibido (cenário 1).
2. Buscar por um trecho do nome em caixa/acentuação diferente da cadastrada (ex.: `jose`
   para "José"). **Esperado**: cliente encontrado (cenário 2; caso de borda de
   acentuação).
3. Buscar pelo CPF sem pontuação. **Esperado**: cliente encontrado (cenário 3).
4. Buscar um termo sem correspondência. **Esperado**: listagem vazia com indicação de
   "nenhum resultado", sem erro (cenário 5).

Ver contrato `GET /api/clientes` e `GET /api/clientes/{id}` em
[contracts/clientes-api.md](./contracts/clientes-api.md).

### História 3 — Vários telefones (P3)

1. No cadastro, adicionar dois telefones, marcar um como principal, indicar WhatsApp em
   um deles. Salvar. **Esperado**: cliente registrado com os dois telefones e a marcação
   preservada (cenário 1).
2. Adicionar dois telefones sem marcar nenhum como principal e salvar. **Esperado**:
   recusa, seção de telefones sinalizada (cenário 2).
3. Indicar aplicativo "outro" sem informar o nome. **Esperado**: campo do nome do
   aplicativo sinalizado (cenário 5).

### História 4 — Vários endereços validados (P4)

1. No cadastro, informar um CEP existente. **Esperado**: logradouro, bairro, município e
   UF preenchidos automaticamente a partir do ViaCEP, em até 2s (SC-005) — ver
   `GET /api/enderecos/consulta-cep/{cep}`.
2. Informar um CEP inexistente e salvar. **Esperado**: recusa, campo CEP sinalizado
   (cenário 2).
3. Informar um município/UF que não corresponde ao retornado pelo ViaCEP para o CEP.
   **Esperado**: recusa, divergência sinalizada (cenário 4).
4. Simular indisponibilidade do ViaCEP/IBGE (ex.: desconectar a rede ou usar ambiente de
   teste com fake configurado para atraso > 5s) e salvar com um endereço informado.
   **Esperado**: recusa, mensagem de indisponibilidade, nenhum cliente registrado
   (cenário 9, FR-038).
