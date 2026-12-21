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

Em **dois terminais separados** (ambos são serviços de longa duração):

```bash
dotnet run --project src/CadastroCliente.Api
dotnet run --project src/CadastroCliente.Web
```

A Web é um **Blazor Web App em modo Interactive Server** (ver
[research.md](./research.md) seção 8.1): a interatividade depende do circuito SignalR, então
a página precisa estar com a conexão ativa para que os cenários manuais abaixo funcionem —
se o rodapé indicar perda de conexão, recarregue a página. A Web chama a Api a partir do seu
próprio servidor; a URL base da Api é configurada no `appsettings` da Web, e o navegador
nunca chama a Api diretamente (não há CORS a configurar).

## Rodar os testes

```bash
dotnet test
```

Os testes de integração (Infrastructure e Api) sobem um container PostgreSQL 18 via
Testcontainers automaticamente — não dependem do `docker-compose.yml` nem de rede
externa (o ViaCEP, única fonte externa da feature, é simulado via `HttpMessageHandler`
fake — ver [research.md](./research.md) seção 7). As datas de auditoria são verificadas de forma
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

#### Limite de digitação dos campos do cliente (FR-008, FR-008a)

Os passos 12 a 14 verificam o **lado da tela** do limite, que não tem teste automatizado —
são o único caminho de verificação desse comportamento. O passo 15 verifica o lado da Api
dos mesmos campos (o lado da Api dos campos de endereço e telefone está no passo 11 da
História 4).

12. No campo de nome, colar um texto de **250 caracteres** (ou segurar uma tecla até o campo
    parar de aceitar). **Esperado**: o campo retém exatamente **200** caracteres e recusa a
    digitação a partir daí, sem mensagem de erro — o limite impede a entrada, não sinaliza
    (FR-008). Conferir o total colando o conteúdo em um contador de caracteres.
13. Repetir no campo de e-mail com um texto de **300 caracteres**. **Esperado**: o campo
    retém exatamente **254** caracteres (FR-008a).
14. Conferir no inspetor do navegador que os campos de nome e e-mail declaram
    `maxlength="200"` e `maxlength="254"`. **Esperado**: atributos presentes — é o mecanismo
    que implementa os dois passos anteriores.
15. Fora da tela (via `curl`/cliente HTTP), enviar um `POST /api/customers` com `name` acima
    de 200 caracteres e, em outra tentativa, `email` acima de 254. **Esperado**: `422` com as
    chaves `name` e `email` — o limite vale também na borda da Api, que não confia na
    limitação de digitação da tela (FR-008, FR-008a, Princípio VI).

#### Bloqueio do botão salvar durante o envio (FR-011)

16. Com um formulário válido preenchido, acionar **salvar duas vezes seguidas, o mais rápido
    possível** (dois cliques rápidos; repetir também com `Enter` pressionado duas vezes).
    **Esperado**: o botão fica **desabilitado** a partir do primeiro acionamento e só volta a
    aceitar clique quando a resposta chega; **apenas um** cliente é registrado (caso de borda
    da spec, FR-011).
17. Confirmar na tela de consulta que existe **um único** cliente com aquele documento e, na
    aba de rede do navegador (ou no log da Api), que houve **uma única** requisição
    `POST /api/customers`. **Esperado**: 1 cliente, 1 requisição. Caso a segunda requisição
    tenha saído, o índice único do documento ainda garante um só cliente (o segundo recebe
    `409`), mas o bloqueio do botão é o comportamento exigido aqui e estaria falhando.
18. Para observar o bloqueio com folga, simular latência na Api (ex.: proxy local com atraso,
    ou parar o container do banco por alguns segundos). **Esperado**: durante toda a espera o
    botão permanece desabilitado e nenhum segundo envio é aceito.

### História 2 — Consultar e localizar clientes (P2)

1. Com ao menos um cliente pessoa física e um pessoa jurídica cadastrados, abrir a tela de
   consulta. **Esperado**: listagem paginada, ordenada por nome, com total exibido
   (cenário 1).
   - Cadastrar quatro clientes com os nomes "Ávila", "avila", "AVILA" e "Barros" e abrir a
     listagem. **Esperado**: os três primeiros aparecem em **posições adjacentes** e todos
     **antes** de "Barros" — a ordenação ignora acentuação e caixa (cenário 1, FR-041a). A
     ordem relativa entre os três empatados é estável entre recarregamentos (desempate por
     `id` — ver [research.md](./research.md) seção 1.1).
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
   endereço (FR-032), ainda que ele esteja gravado no banco.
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
   lista já validado (cenário 1). O código IBGE vem no campo `ibge` da **mesma** resposta do
   ViaCEP, é lido no servidor e não aparece em nenhum campo da tela (FR-032, FR-032a).
   Conferir no log da Api que houve **uma única** chamada externa (ao ViaCEP) e **nenhuma**
   chamada à API de localidades do IBGE.
2. Informar um CEP inexistente e acionar a inclusão. **Esperado**: o endereço **não** entra
   na lista, campo CEP sinalizado com "CEP não encontrado", e os endereços já incluídos e
   o restante do formulário permanecem intactos (cenário 2).
3. Tentar alterar os campos município e UF preenchidos pelo CEP. **Esperado**: ambos estão
   em modo somente leitura e não aceitam digitação (FR-037a); só mudam ao informar outro
   CEP. A divergência de município/UF/código IBGE × CEP (FR-036) não é produzível pela
   tela — para exercitá-la, enviar o `POST` diretamente (passo 10).
4. Informar um CEP com menos dígitos que o esperado e acionar a inclusão. **Esperado**:
   campo CEP sinalizado por formato inválido, a partir do `422` devolvido pelo lookup da
   Api, e **nenhuma chamada ao ViaCEP** (conferir no log da Api). A validação do
   formato do CEP é responsabilidade exclusiva da Api — a tela chama o lookup e apenas
   exibe a recusa (FR-039).
5. Simular indisponibilidade do ViaCEP (ex.: desconectar a rede ou usar ambiente de
   teste com fake configurado para atraso > 5s) e acionar a inclusão de um endereço.
   **Esperado**: endereço não incluído, mensagem de indisponibilidade pedindo nova
   tentativa, demais endereços e dados preservados (cenário 9, FR-038).
6. Configurar o fake do ViaCEP para devolver o CEP **sem o campo `ibge`** (ausente, nulo ou
   vazio), mantendo logradouro, bairro, município e UF preenchidos, e acionar a inclusão.
   **Esperado**: mesmo tratamento do passo 5 — `503`, endereço não incluído por
   indisponibilidade, mensagem pedindo nova tentativa, nada gravado (cenário 3 da História
   4, FR-032/FR-038). Conferir que **não** há chave `city`/`state` em `errors`: não é dado
   inválido, é fonte indisponível.

**CEP geral de localidade — logradouro/bairro vazios (FR-037b)**

Use um CEP geral de município (terminado em `-000`, de município pequeno) ou configure o
fake do ViaCEP para devolver `logradouro` e `bairro` como string vazia.

- Informar esse CEP e acionar a inclusão. **Esperado**: a consulta responde com sucesso
  (o CEP existe e a resposta trouxe município, UF e código IBGE), os campos logradouro e bairro
  aparecem **em branco e editáveis**, e município e UF aparecem preenchidos e **somente
  leitura** (cenário 1, FR-037b × FR-037a).
- Tentar incluir o endereço deixando o logradouro (ou o bairro) em branco. **Esperado**: o
  endereço **não** entra na lista e o campo vazio é sinalizado em vermelho — continua
  obrigatório (FR-032, FR-037b).
- Preencher logradouro e bairro manualmente e incluir. **Esperado**: endereço aceito e
  incluído na lista com os valores digitados.
- Em seguida, informar um CEP de logradouro específico (com logradouro e bairro preenchidos
  pela fonte oficial). **Esperado**: os dois campos voltam a ser exibidos apenas para
  conferência, em modo somente leitura (FR-037; ver a decisão de desenho em
  [research.md](./research.md) seção 2.1) — a editabilidade vale só quando a fonte os
  devolve vazios.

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
    endereço cujo `city`/`state` não corresponda ao que o serviço de CEP devolve para aquele
    CEP. **Esperado**: `422` com `addresses[i].city` / `addresses[i].state`, nenhum cliente
    registrado (FR-036 — garantia de borda, já que a tela não permite editar esses campos).
    Repetir com o fake do ViaCEP configurado para devolver, **no salvamento**, um código
    IBGE diferente do que foi devolvido na inclusão. **Esperado**: também `422` nas mesmas
    chaves — o código IBGE entra na comparação de FR-036 mesmo não existindo no contrato
    (ver [contracts/clientes-api.md](./contracts/clientes-api.md)).
10a. Ainda fora da tela, enviar um `POST` cujo endereço tenha CEP válido com o fake
    devolvendo a resposta **sem o campo `ibge`**. **Esperado**: `503` com
    `extensions.failedAddressIndex` apontando o índice do endereço, nenhum cliente
    registrado — a recusa por ausência do código IBGE vale também na revalidação do
    salvamento (FR-032, FR-038).
11. Também fora da tela, enviar um `POST` com `street`, `district` ou `complement` acima de
    100 caracteres, `number` acima de 10, e um telefone com 9 ou 12 dígitos ou DDD `09`.
    **Esperado**: `422` com as chaves correspondentes (`addresses[i].street`,
    `addresses[i].district`, `addresses[i].complement`, `addresses[i].number`,
    `phones[i].number`) — os limites valem na borda da Api, não só na UI (FR-008a, FR-023,
    Princípio VI).

**Controle "não possui número" (FR-033, US4 cenário 8)**

Esta é a única verificação desses comportamentos — não há teste automatizado para eles. A
exigência de número na **inclusão** é decidida na própria tela, como espelho antecipado da
regra do `POST` (ver "Nota de espelho antecipado" em [plan.md](./plan.md)).

12. Informar um CEP válido, deixar o campo **número em branco** com "não possui número"
    **desmarcado**, e acionar a inclusão. **Esperado**: o endereço **não** entra na lista e o
    campo número é sinalizado em vermelho (cenário 8).
13. Marcar "não possui número" e acionar a inclusão novamente, com o número ainda em branco.
    **Esperado**: o endereço **é incluído** na lista — o número deixa de ser exigido
    (FR-033). Verificar que o campo número fica desabilitado (ou é limpo) enquanto a marcação
    estiver ativa, e que a sinalização de erro do passo 12 desapareceu (FR-016).
14. Desmarcar "não possui número" com o campo número ainda vazio e tentar incluir de novo.
    **Esperado**: volta a ser recusado, com o campo número sinalizado — a exigência retorna
    junto com a desmarcação.
15. Salvar o cliente com o endereço incluído sem número. **Esperado**: cadastro concluído.
    Conferir na consulta do cliente que o endereço aparece sem número, e no banco que
    `addresses.has_no_number = true` e `addresses.number IS NULL`.
16. Fora da tela, enviar um `POST /api/customers` com um endereço sem `number` e com
    `hasNoNumber: false`. **Esperado**: `422` com `addresses[i].number` — a mesma regra
    existe na Api, que é quem a impõe de fato (FR-033).

**Limite de digitação dos campos de endereço (FR-008a)**

17. Nos campos **logradouro**, **complemento** e **bairro**, colar um texto de 150
    caracteres. **Esperado**: cada campo retém exatamente **100** caracteres (no caso de
    logradouro e bairro, usar um CEP geral de localidade — ver o bloco "CEP geral de
    localidade" acima — para que fiquem editáveis).
18. No campo **número**, digitar 20 caracteres. **Esperado**: o campo retém exatamente
    **10**.
19. Conferir no inspetor do navegador os atributos `maxlength="100"` (logradouro,
    complemento, bairro) e `maxlength="10"` (número). **Esperado**: atributos presentes. O
    lado da Api desses mesmos limites já foi verificado no passo 11.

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

-- Nenhum endereço gravado sem código IBGE (FR-032, SC-007). O código vem do campo `ibge`
-- do serviço oficial de consulta de CEP (FR-032a), com 7 dígitos.
SELECT count(*) FROM addresses
 WHERE city_ibge_code IS NULL OR city_ibge_code !~ '^[0-9]{7}$';
-- Esperado: 0.

-- Exatamente um principal por cliente, quando há itens (SC-008).
SELECT customer_id, count(*) FILTER (WHERE is_primary) AS primarios
  FROM addresses GROUP BY customer_id HAVING count(*) FILTER (WHERE is_primary) <> 1;
-- Esperado: 0 linhas (idem para phones).
```
