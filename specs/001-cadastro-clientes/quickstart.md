# Guia de Validação: Cadastro de Clientes

**Feature**: `001-cadastro-clientes` | **Data**: 2026-12-20 | **Constituição**: v2.0.0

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
credenciais definidos no `.env` (ver [research.md](./research.md) seção 1). Nenhum
`docker-compose` adicional é criado para esta feature.

## Aplicar migrations

```bash
dotnet ef database update --project src/CadastroCliente.Infrastructure --startup-project src/CadastroCliente.Api
```

Isso cria o schema (`customers`, `addresses`, `phones`, `phone_messaging_apps`) e habilita
as extensões `unaccent` e `pg_trgm` (ver [data-model.md](./data-model.md)).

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
[research.md](./research.md) seção 7). As datas de auditoria são verificadas de forma
determinística com `FakeTimeProvider` (seção 9).

## Cenários de validação manual (mapeados às Histórias de Usuário da spec)

### História 1 — Cadastrar um cliente (P1)

1. Abrir a tela de cadastro na Web. **Esperado**: tipo "pessoa física" já marcado e
   rótulos "Nome completo", "CPF" e "Data de nascimento" (cenário 3).
2. Preencher nome completo, CPF válido, e-mail válido; deixar a data em branco; salvar.
   **Esperado**: confirmação de cadastro concluído (cenários 1 e 15).
3. Trocar o tipo para "pessoa jurídica". **Esperado**: rótulos passam a "Razão social",
   "CNPJ" e "Data de fundação", e o valor já digitado no documento **permanece** no campo
   (cenário 4, FR-001c).
4. Com o tipo "pessoa jurídica", preencher razão social, um CNPJ **numérico** válido e
   e-mail; salvar. **Esperado**: cliente registrado como pessoa jurídica (cenário 2).
5. Repetir com um CNPJ **alfanumérico** válido (letras nas 12 primeiras posições, dígitos
   verificadores numéricos corretos). **Esperado**: cadastro aceito (cenário 8, FR-003a).
6. Informar um CNPJ alfanumérico com dígitos verificadores incorretos. **Esperado**: campo
   do documento sinalizado com "CNPJ inválido" (cenário 9).
7. Informar um CNPJ de 14 caracteres cujos dois últimos sejam letras. **Esperado**: campo
   sinalizado por formato inválido (caso de borda da spec).
8. Com o tipo "pessoa física", digitar letras no documento. **Esperado**: campo sinalizado
   com "CPF inválido" (cenário 6, FR-003b).
9. Tentar salvar com nome, documento e e-mail vazios. **Esperado**: os três campos com
   borda avermelhada e mensagem de obrigatoriedade; o tipo de pessoa **não** é sinalizado,
   pois nunca fica em branco (cenário 5, FR-001a).
10. Repetir o cadastro do passo 2 com o mesmo CPF. **Esperado**: recusa por duplicidade,
    somente o campo do documento sinalizado, demais dados preservados na tela (cenário 10).
11. Repetir o cadastro do passo 5 informando o mesmo CNPJ alfanumérico com as letras em
    **minúsculas**. **Esperado**: recusa por duplicidade — o documento é comparado na forma
    normalizada (cenário 11, FR-004a).

Ver contrato `POST /api/customers` em
[contracts/clientes-api.md](./contracts/clientes-api.md).

### História 2 — Consultar e localizar clientes (P2)

1. Com ao menos um cliente pessoa física e um pessoa jurídica cadastrados, abrir a tela de
   consulta. **Esperado**: listagem paginada, ordenada por nome, com total exibido
   (cenário 1).
2. Buscar por um trecho do nome em caixa/acentuação diferente da cadastrada (ex.: `jose`
   para "José"). **Esperado**: cliente encontrado (cenário 2; caso de borda de
   acentuação).
3. Buscar pelo CPF sem pontuação e, depois, por um **trecho** dele (ex.: `456789`).
   **Esperado**: cliente encontrado nos dois casos (cenário 3, FR-043).
4. Buscar por um trecho de documento **com** pontuação (ex.: `456.789`). **Esperado**:
   cliente encontrado — a pontuação digitada é descartada antes da comparação (caso de
   borda da spec).
5. Com um cliente cujo nome contém `AB` e outro cujo CNPJ alfanumérico contém `AB`, buscar
   por `AB`. **Esperado**: **os dois** clientes na listagem — a busca é a união de nome e
   documento, sem detecção de tipo (cenário 4, FR-042).
6. Abrir um cliente da listagem. **Esperado**: dados completos incluindo tipo de pessoa e
   documento (cenário 5, FR-045).
7. Buscar um termo sem correspondência. **Esperado**: listagem vazia com indicação de
   "nenhum resultado", sem erro (cenário 6).

Ver contrato `GET /api/customers` e `GET /api/customers/{id}` em
[contracts/clientes-api.md](./contracts/clientes-api.md).

### História 2 — Modal de auditoria (P2, FR-048/048a/048b)

1. Abrir um cliente recém-cadastrado e acionar a opção de ver os dados de auditoria.
   **Esperado**: modal aberta exibindo a data de criação no formato `dd/MM/yyyy HH:mm:ss`,
   já convertida para o horário de Brasília (cenário 8).
2. Conferir o campo de última alteração do mesmo cliente. **Esperado**: `—`, pois nenhuma
   alteração ocorreu — nos fluxos desta feature esse é sempre o caso (cenário 9,
   Premissas da spec).
3. Conferir o valor cru devolvido pela Api (`GET /api/customers/{id}`). **Esperado**:
   `createdAt` em UTC com sufixo `Z` e `updatedAt: null` — a conversão de fuso é feita na
   Web (FR-048a). Conferir também que a resposta **não** traz código IBGE em nenhum
   endereço (FR-032).
4. Com a modal aberta, pressionar `Esc`. **Esperado**: modal fecha e o foco volta ao
   elemento que a abriu (cenário 10).
5. Reabrir a modal e clicar fora dela. **Esperado**: a modal **permanece aberta**
   (FR-048b).
6. Fechar pelo botão de fechar. **Esperado**: modal fecha e o foco volta ao elemento que a
   abriu (cenário 10).

### História 3 — Vários telefones (P3)

1. No cadastro, adicionar dois telefones, marcar um como principal, indicar WhatsApp em
   um deles. Salvar. **Esperado**: cliente registrado com os dois telefones e a marcação
   preservada (cenário 1).
2. Adicionar dois telefones sem marcar nenhum como principal e salvar. **Esperado**:
   recusa, seção de telefones sinalizada (cenário 2).
3. Indicar aplicativo "outro" sem informar o nome. **Esperado**: campo do nome do
   aplicativo sinalizado (cenário 5).

### História 4 — Vários endereços validados (P4)

A validação acontece em dois momentos: na **inclusão** do endereço na lista (lookup de
CEP) e na **revalidação** feita pela Api ao salvar. Os passos abaixo exercitam os dois —
ver a seção "Validação de endereço em dois momentos" em
[contracts/clientes-api.md](./contracts/clientes-api.md).

**Na inclusão do endereço (FR-040a)**

1. No cadastro, informar um CEP existente e acionar a inclusão do endereço. **Esperado**:
   logradouro, bairro, município e UF apresentados para conferência a partir do ViaCEP, em
   até 2s (SC-005) — ver `GET /api/addresses/zip-code/{zipCode}` — e o endereço entra na
   lista já validado (cenário 1). O código IBGE é resolvido no servidor e não aparece em
   nenhum campo da tela (FR-032).
2. Informar um CEP inexistente e acionar a inclusão. **Esperado**: o endereço **não** entra
   na lista, campo CEP sinalizado com "CEP não encontrado", e os endereços já incluídos e
   o restante do formulário permanecem intactos (cenário 2).
3. Tentar alterar os campos município e UF preenchidos pelo CEP. **Esperado**: ambos estão
   em modo somente leitura e não aceitam digitação (FR-037a); só mudam ao informar outro
   CEP. A divergência município/UF × CEP (FR-036) e o município/UF inexistente no IBGE
   (FR-035) não são produzíveis pela tela — para exercitá-los, enviar o `POST` diretamente
   (passo 10).
4. Informar um CEP com menos dígitos que o esperado e acionar a inclusão. **Esperado**:
   campo CEP sinalizado por formato inválido **sem** nenhuma chamada à fonte oficial
   (FR-039 — conferir na aba de rede do navegador ou no log da Api).
5. Simular indisponibilidade do ViaCEP/IBGE (ex.: desconectar a rede ou usar ambiente de
   teste com fake configurado para atraso > 5s) e acionar a inclusão de um endereço.
   **Esperado**: endereço não incluído, mensagem de indisponibilidade pedindo nova
   tentativa, demais endereços e dados preservados (cenário 9, FR-038).
6. Simular CEP válido com falha apenas na obtenção do código IBGE (fake do IBGE
   respondendo erro/timeout) e acionar a inclusão. **Esperado**: mesmo tratamento do passo
   5 — endereço não incluído por indisponibilidade, nada gravado (esclarecimento da spec,
   FR-032/FR-038).

**No salvamento (FR-040b/c)**

7. Com dois endereços já incluídos e validados, um marcado como principal, salvar.
   **Esperado**: apenas esses endereços são enviados (FR-040b), a Api revalida todos e o
   cliente é registrado com ambos (cenário 11). Conferir no corpo do `POST` que nenhum
   endereço reprovado foi enviado.
8. Incluir um endereço com o fake respondendo sucesso, reconfigurar o fake para que aquele
   CEP passe a falhar (não encontrado ou fonte indisponível) e então salvar. **Esperado**:
   **nenhum** cliente é registrado, a Api responde `422` com chave indexada
   (`addresses[i].zipCode`) ou `503` com `extensions.failedAddressIndex`, a tela indica
   qual endereço falhou e o motivo, e preserva todos os dados preenchidos para remover
   aquele endereço ou tentar novamente (cenário 12, FR-040c).
9. Remover o endereço que falhou e salvar de novo. **Esperado**: cadastro concluído com os
   endereços restantes.
10. Sem passar pela tela (via `curl`/cliente HTTP), enviar um `POST /api/customers` com um
    endereço cujo município/UF não corresponda ao CEP, e outro com município inexistente no
    IBGE. **Esperado**: `422` com `addresses[i].city` / `addresses[i].state`, nenhum cliente
    registrado (FR-035, FR-036 — garantia de borda, já que a tela não permite editar esses
    campos).
11. Também fora da tela, enviar um `POST` com `street`, `district` ou `complement` acima de
    100 caracteres, `number` acima de 10, e um telefone com 9 ou 12 dígitos ou DDD `09`.
    **Esperado**: `422` com as chaves correspondentes (`addresses[i].street`,
    `addresses[i].district`, `addresses[i].complement`, `addresses[i].number`,
    `phones[i].number`) — os limites valem na borda da Api, não só na UI (FR-008a, FR-023,
    Princípio VI).

## Verificações de conformidade com a Constituição

Antes de considerar a feature concluída (Governance, Princípio VII):

```sql
-- Nenhuma entidade filha possui campos de auditoria.
SELECT table_name, column_name
  FROM information_schema.columns
 WHERE column_name IN ('created_at', 'updated_at')
   AND table_name IN ('addresses', 'phones', 'phone_messaging_apps');
-- Esperado: 0 linhas.

-- A raiz do agregado possui ambos, com updated_at anulável.
SELECT column_name, data_type, is_nullable
  FROM information_schema.columns
 WHERE table_name = 'customers' AND column_name IN ('created_at', 'updated_at');
-- Esperado: created_at timestamptz NOT NULL; updated_at timestamptz NULL.

-- Comprimentos canônicos das colunas de texto de endereço e telefone (FR-008a, FR-023).
SELECT table_name, column_name, character_maximum_length
  FROM information_schema.columns
 WHERE (table_name = 'addresses' AND column_name IN ('street', 'district', 'complement', 'number'))
    OR (table_name = 'phones' AND column_name = 'number');
-- Esperado: street/district/complement = 100; addresses.number = 10; phones.number = 11.

-- Documento em coluna única, dimensionada pelo maior documento, e tipo de pessoa restrito
-- a F/J (FR-003a, FR-004).
SELECT column_name, data_type, character_maximum_length, is_nullable
  FROM information_schema.columns
 WHERE table_name = 'customers' AND column_name IN ('document', 'person_type');
-- Esperado: document character varying(14) NOT NULL; person_type character(1) NOT NULL.
-- Esperado: nenhuma coluna cpf nem cnpj existe na tabela.

-- Documento sempre normalizado: sem pontuação, maiúsculas, 11 ou 14 caracteres (FR-004a).
SELECT count(*) FROM customers
 WHERE document <> upper(document)
    OR document ~ '[^0-9A-Z]'
    OR length(document) NOT IN (11, 14);
-- Esperado: 0.

-- Documento coerente com o tipo de pessoa (FR-003, FR-003b).
SELECT count(*) FROM customers
 WHERE (person_type = 'F' AND document !~ '^[0-9]{11}$')
    OR (person_type = 'J' AND document !~ '^[0-9A-Z]{12}[0-9]{2}$');
-- Esperado: 0.

-- Nenhum endereço gravado sem código IBGE (FR-032, SC-007).
SELECT count(*) FROM addresses WHERE city_ibge_code IS NULL OR city_ibge_code = '';
-- Esperado: 0.

-- Exatamente um principal por cliente, quando há itens (SC-008).
SELECT customer_id, count(*) FILTER (WHERE is_primary) AS primarios
  FROM addresses GROUP BY customer_id HAVING count(*) FILTER (WHERE is_primary) <> 1;
-- Esperado: 0 linhas (idem para phones).
```
