# Especificação de Feature: Cadastro de Clientes

**Branch da Feature**: `001-cadastro-clientes`

**Criada em**: 2026-12-16

**Status**: Rascunho

**Entrada**: Descrição do usuário: "Cadastro de clientes. Como usuário, quero cadastrar clientes e consultá-los por uma interface web, para ter os dados de contato sempre à mão. Dados: nome completo, CPF, e-mail e data de nascimento. Endereços: o cliente pode ter vários endereços; um deles deve ser marcado como principal. O endereço deve ser válido conforme fontes oficiais (CEP dos Correios e município/UF do IBGE). Telefones: o cliente pode ter vários telefones; um deles deve ser marcado como contato principal. Cada telefone pode indicar se é usado em aplicativo de mensagem: WhatsApp, Telegram ou outro. Regras: nome, CPF e e-mail são obrigatórios; CPF deve ser válido e não pode se repetir; e-mail deve ter formato válido. Validação na tela: ao tentar salvar, cada campo obrigatório não preenchido ou inválido deve ficar com a borda avermelhada e exibir uma mensagem indicando o problema. Consulta: listar todos e buscar por nome ou CPF. Fora do escopo: editar e excluir clientes; autenticação (será uma feature separada)."

## Clarifications

### Session 2026-12-16

- Q: Quando um cliente tiver muitos endereços e telefones, quantos itens a tela de consulta deve exibir por página, por padrão? → A: 20 por página
- Q: A busca na tela de consulta deve ser feita em um único campo que detecta automaticamente nome ou CPF, ou em dois campos separados? → A: campo único que detecta automaticamente nome ou CPF
- Q: Além do nome completo (200 caracteres), os demais campos de texto livre devem ter tamanho máximo definido? → A: sim, usar limites usuais (e-mail 254, logradouro/bairro/complemento 100, número 10 caracteres)
- Q: Existe um número máximo de endereços e de telefones que um cliente pode cadastrar? → A: não, sem limite máximo nesta especificação
- Q: Qual deve ser o tempo máximo de espera (timeout) para considerar a fonte oficial de CEP/IBGE indisponível? → A: 5 segundos

### Session 2026-12-19

- Q: A spec deve nomear o fornecedor da consulta de CEP? → A: não; usar "serviço oficial de consulta de CEP" (sem fornecedor); a escolha do serviço é decisão técnica do plano

### Session 2026-12-17

- Q: Em que fuso horário e formato as datas de criação e de última alteração devem ser exibidas na modal de auditoria? → A: armazenadas em UTC e exibidas convertidas para o horário de Brasília (America/Sao_Paulo), no formato `dd/MM/yyyy HH:mm:ss`
- Q: O que o sistema deve fazer quando o CEP existe na fonte oficial, mas não é possível obter o código IBGE do município? → A: recusar o cadastro tratando como indisponibilidade da fonte oficial (mesmo tratamento do FR-038)
- Q: O código IBGE do município deve ficar visível para o usuário em algum ponto da tela? → A: não, é dado apenas interno do registro — gravado no endereço e nunca exibido na interface
- Q: Como o usuário deve conseguir fechar a janela modal de auditoria? → A: por botão de fechar e pela tecla Esc; clique fora da modal não fecha
- Q: Qual deve ser a fonte autoritativa do código IBGE gravado no endereço? → A: sempre a fonte oficial do IBGE, resolvido a partir do município/UF confirmados pelo CEP; código devolvido pelo serviço de CEP é ignorado
- Q: Em que momento cada endereço deve ser validado contra as fontes oficiais? → A: na inclusão do endereço na tela, antes de salvar o cliente — endereço reprovado não entra na lista e o usuário vê o motivo, sem afetar os demais endereços nem o restante do cadastro; ao salvar são enviados apenas os endereços já validados; a API revalida todos no salvamento como fonte da verdade e, se algum falhar, recusa o salvamento indicando qual endereço falhou

### Session 2026-12-19

- Q: Na consulta de um cliente com vários endereços (ou telefones), a marcação de "principal" aparece em todos os itens da lista ou apenas no item marcado? → A: todos os itens aparecem na consulta, mas a marcação de principal é exibida exclusivamente no item marcado como principal; os demais aparecem sem essa marcação

## Cenários de Usuário e Testes *(obrigatório)*

### História de Usuário 1 - Cadastrar um cliente pela tela web (Prioridade: P1)

Como usuário, quero preencher na tela web o nome completo, o CPF, o e-mail e a data de
nascimento de um cliente e salvá-lo, recebendo na própria tela a indicação clara de
qualquer campo que esteja faltando ou inválido, para registrar o cliente sem precisar
adivinhar o que o sistema espera.

**Por que esta prioridade**: é a razão de existir da feature. Sem o cadastro não há base
de clientes e nenhuma outra história tem sentido. Entregue sozinha já gera valor: a
empresa deixa de depender de planilhas e anotações avulsas e passa a ter um cadastro com
CPF único e validado.

**Teste Independente**: pode ser testada integralmente abrindo a tela de cadastro,
preenchendo os dados de um cliente novo, salvando e confirmando que o cliente foi
registrado; e, separadamente, tentando salvar com campos vazios ou inválidos e conferindo
a sinalização visual e as mensagens na própria tela.

**Cenários de Aceite**:

1. **Dado** que não existe cliente cadastrado com o CPF informado, **Quando** o usuário
   preenche nome completo, CPF, e-mail e data de nascimento válidos e aciona salvar,
   **Então** o cliente é registrado e o usuário recebe a confirmação de que o cadastro
   foi concluído.
2. **Dado** um formulário de cadastro com nome, CPF e e-mail vazios, **Quando** o usuário
   aciona salvar, **Então** nenhum cliente é registrado e os três campos ficam com a
   borda avermelhada, cada um exibindo a mensagem de que o preenchimento é obrigatório.
3. **Dado** um formulário com CPF estruturalmente inválido, **Quando** o usuário aciona
   salvar, **Então** nenhum cliente é registrado e o campo CPF fica com a borda
   avermelhada exibindo a mensagem de que o CPF é inválido.
4. **Dado** que já existe um cliente cadastrado com o CPF informado, **Quando** o usuário
   aciona salvar, **Então** nenhum cliente novo é registrado, o campo CPF fica com a borda
   avermelhada exibindo a mensagem de que já existe cliente com aquele CPF, e os demais
   dados preenchidos permanecem no formulário.
5. **Dado** um formulário com e-mail em formato inválido, **Quando** o usuário aciona
   salvar, **Então** nenhum cliente é registrado e o campo e-mail fica com a borda
   avermelhada exibindo a mensagem de que o formato é inválido.
6. **Dado** um formulário com vários campos obrigatórios inválidos ao mesmo tempo,
   **Quando** o usuário aciona salvar, **Então** todos os campos com problema são
   sinalizados simultaneamente, e não apenas o primeiro.
7. **Dado** um campo que foi sinalizado em vermelho, **Quando** o usuário corrige o valor
   e aciona salvar novamente, **Então** a sinalização e a mensagem daquele campo
   desaparecem.
8. **Dado** um formulário preenchido sem data de nascimento, **Quando** o usuário aciona
   salvar, **Então** o cliente é registrado normalmente, pois a data de nascimento não é
   obrigatória.

---

### História de Usuário 2 - Consultar e localizar clientes (Prioridade: P2)

Como usuário, quero listar todos os clientes cadastrados, buscá-los por nome ou CPF e
abrir os dados completos de um deles, para ter os dados de contato à mão durante um
atendimento.

**Por que esta prioridade**: é o que cumpre o objetivo declarado ("ter os dados de
contato sempre à mão"). Sem ela o cadastro é um depósito de dados que ninguém consegue
usar. Vem depois do cadastro apenas porque sem registros não há o que consultar.

**Teste Independente**: pode ser testada cadastrando alguns clientes com nomes e CPFs
distintos e verificando que a listagem os apresenta, que a busca por trecho do nome e por
CPF retorna exatamente os clientes esperados, e que a abertura de um cliente mostra todos
os seus dados.

**Cenários de Aceite**:

1. **Dado** que existem clientes cadastrados, **Quando** o usuário abre a tela de
   consulta, **Então** o sistema apresenta os clientes de forma paginada, em ordem
   alfabética por nome completo, informando o total de clientes encontrados.
2. **Dado** que existem clientes cadastrados, **Quando** o usuário busca por um trecho do
   nome, **Então** o sistema apresenta apenas os clientes cujo nome completo contém aquele
   trecho, ignorando diferenças entre maiúsculas, minúsculas e acentuação.
3. **Dado** que existe um cliente com determinado CPF, **Quando** o usuário busca por esse
   CPF, **Então** o sistema apresenta aquele cliente, aceitando o CPF digitado com ou sem
   pontuação.
4. **Dado** um cliente apresentado na listagem, **Quando** o usuário abre esse cliente,
   **Então** o sistema apresenta seus dados completos, incluindo todos os endereços e
   telefones, exibindo a marcação de principal apenas no endereço principal e no telefone
   principal, e os demais itens sem essa marcação.
5. **Dado** um critério de busca que não corresponde a nenhum cliente, **Quando** o
   usuário realiza a busca, **Então** o sistema apresenta uma listagem vazia com a
   indicação de que nenhum cliente foi encontrado, sem erro.
6. **Dado** que nenhum cliente foi cadastrado ainda, **Quando** o usuário abre a tela de
   consulta, **Então** o sistema apresenta uma listagem vazia com a indicação de que não
   há clientes cadastrados, sem erro.
7. **Dado** um cliente aberto na tela de consulta, **Quando** o usuário aciona a opção de
   ver os dados de auditoria, **Então** o sistema abre uma janela modal exibindo a data de
   criação e a data da última alteração do cliente.
8. **Dado** um cliente que ainda não sofreu nenhuma alteração, **Quando** o usuário abre a
   janela modal de auditoria, **Então** o sistema exibe "—" no lugar da data da última
   alteração.
9. **Dado** a janela modal de auditoria aberta, **Quando** o usuário aciona o botão de
   fechar ou pressiona a tecla Esc, **Então** a modal é fechada e o foco retorna ao
   elemento que a abriu.

---

### História de Usuário 3 - Registrar vários telefones do cliente (Prioridade: P3)

Como usuário, quero informar, no cadastro do cliente, vários telefones, marcando um deles
como contato principal e indicando em quais aplicativos de mensagem cada número é usado,
para saber por onde falar com o cliente e qual é o canal preferencial.

**Por que esta prioridade**: enriquece bastante os dados de contato, mas o cadastro e a
consulta já entregam valor sem ela — um cliente pode ser registrado e localizado antes de
esta história existir.

**Teste Independente**: pode ser testada cadastrando um cliente com dois ou mais
telefones, um marcado como contato principal e com aplicativos de mensagem distintos, e
verificando na consulta que todos os telefones informados aparecem, que apenas o telefone
marcado como contato principal exibe essa marcação e que os aplicativos de mensagem de cada
telefone são exibidos.

**Cenários de Aceite**:

1. **Dado** um cadastro em preenchimento, **Quando** o usuário adiciona dois ou mais
   telefones e marca um deles como contato principal, **Então** o cliente é registrado com
   todos os telefones informados e com a marcação de principal preservada.
2. **Dado** um cadastro com dois ou mais telefones e nenhum marcado como principal,
   **Quando** o usuário aciona salvar, **Então** nenhum cliente é registrado e a seção de
   telefones é sinalizada em vermelho com a mensagem de que um telefone deve ser marcado
   como contato principal.
3. **Dado** um cadastro em que um telefone já está marcado como principal, **Quando** o
   usuário marca outro telefone como principal, **Então** a marcação anterior é removida
   automaticamente, permanecendo exatamente um telefone principal.
4. **Dado** um telefone sendo informado, **Quando** o usuário indica que ele é usado em
   WhatsApp e em Telegram, **Então** ambas as indicações são registradas para aquele
   telefone.
5. **Dado** um telefone sendo informado, **Quando** o usuário indica o aplicativo "outro",
   **Então** o sistema exige o nome do aplicativo e o registra junto ao telefone.
6. **Dado** um telefone com número em formato inválido, **Quando** o usuário aciona
   salvar, **Então** nenhum cliente é registrado e aquele telefone é sinalizado em
   vermelho com a mensagem de que o número é inválido.
7. **Dado** um cadastro sem nenhum telefone informado, **Quando** o usuário aciona salvar,
   **Então** o cliente é registrado normalmente, pois telefones não são obrigatórios.
8. **Dado** um telefone adicionado por engano, **Quando** o usuário o remove antes de
   salvar, **Então** o telefone não é registrado e, se ele era o principal, o sistema
   volta a exigir a marcação de um telefone principal entre os restantes.

---

### História de Usuário 4 - Registrar vários endereços validados do cliente (Prioridade: P4)

Como usuário, quero informar, no cadastro do cliente, vários endereços, marcando um deles
como principal, e quero que o sistema confira cada endereço contra as fontes oficiais de
CEP e de municípios no momento em que eu o incluo na lista, para corrigir o erro na hora e
ter endereços confiáveis e sem erro de digitação.

**Por que esta prioridade**: é a parte mais complexa (depende de fontes externas) e a
última necessária para o objetivo da feature. O cadastro, a consulta e os telefones
entregam valor sem ela.

**Teste Independente**: pode ser testada cadastrando um cliente com dois endereços, um
marcado como principal, verificando que um CEP válido confirma o endereço e o inclui na
lista, que um CEP inexistente é recusado na inclusão sem afetar o que já foi preenchido, e
que na consulta os dois endereços aparecem, exibindo a marcação de principal apenas no
endereço que foi marcado como principal.

**Cenários de Aceite**:

1. **Dado** um cadastro em preenchimento, **Quando** o usuário informa um CEP existente na
   base do serviço oficial de consulta de CEP e aciona a inclusão do endereço, **Então** o
   sistema
   apresenta o logradouro, o bairro, o município e a UF correspondentes àquele CEP para
   conferência do usuário, obtém o código IBGE daquele município para registro junto ao
   endereço e inclui o endereço na lista já validado.
2. **Dado** um endereço cujo CEP não existe na fonte oficial, **Quando** o usuário aciona a
   inclusão desse endereço, **Então** o endereço não é incluído na lista, o campo CEP é
   sinalizado em vermelho com a mensagem de que o CEP não foi encontrado, e os endereços já
   incluídos e o restante do cadastro permanecem inalterados.
3. **Dado** um endereço cujo município e UF não correspondem a um município existente na
   fonte oficial do IBGE, **Quando** o usuário aciona a inclusão desse endereço, **Então**
   o endereço não é incluído na lista e os campos município e UF são sinalizados em
   vermelho com a mensagem de que a combinação não é válida.
4. **Dado** um endereço cujo município e UF divergem dos retornados pela fonte oficial
   para o CEP informado, **Quando** o usuário aciona a inclusão desse endereço, **Então** o
   endereço não é incluído na lista e o sistema sinaliza a divergência entre o CEP e o
   município informado.
5. **Dado** um cadastro em preenchimento, **Quando** o usuário adiciona dois ou mais
   endereços e marca um deles como principal, **Então** o cliente é registrado com todos os
   endereços informados e com a marcação de principal preservada.
6. **Dado** um cadastro com dois ou mais endereços e nenhum marcado como principal,
   **Quando** o usuário aciona salvar, **Então** nenhum cliente é registrado e a seção de
   endereços é sinalizada em vermelho com a mensagem de que um endereço deve ser marcado
   como principal.
7. **Dado** um cadastro em que um endereço já está marcado como principal, **Quando** o
   usuário marca outro endereço como principal, **Então** a marcação anterior é removida
   automaticamente, permanecendo exatamente um endereço principal.
8. **Dado** um endereço com CEP válido e sem o número do imóvel, **Quando** o usuário
   aciona a inclusão desse endereço, **Então** o endereço não é incluído na lista e o campo
   número é sinalizado em vermelho, exceto quando o usuário tiver indicado que o endereço
   não possui número.
9. **Dado** que a fonte oficial de consulta está indisponível, **Quando** o usuário aciona a
   inclusão de um endereço, **Então** o endereço não é incluído na lista e o sistema informa
   que não foi possível confirmar o endereço no momento e que a inclusão deve ser tentada
   novamente, sem afetar os endereços já incluídos nem o restante do cadastro.
10. **Dado** um cadastro sem nenhum endereço informado, **Quando** o usuário aciona salvar,
    **Então** o cliente é registrado normalmente, pois endereços não são obrigatórios.
11. **Dado** um cadastro com endereços já validados na inclusão, **Quando** o usuário aciona
    salvar, **Então** apenas esses endereços são enviados, a API revalida todos contra as
    fontes oficiais e, confirmando-se todos, o cliente é registrado com os endereços.
12. **Dado** um endereço que foi validado na inclusão mas falha na revalidação feita pela
    API no salvamento, **Quando** o usuário aciona salvar, **Então** nenhum cliente é
    registrado, o sistema indica qual endereço falhou e o motivo, e preserva os dados na
    tela para que o usuário remova aquele endereço ou tente salvar novamente.

---

### Casos de Borda

- O que acontece quando o mesmo CPF é informado com formatações diferentes (`123.456.789-09`
  e `12345678909`)? É tratado como o mesmo CPF, e o segundo cadastro é recusado por
  duplicidade.
- O que acontece quando dois cadastros com o mesmo CPF são salvos ao mesmo tempo? Apenas
  um cliente é registrado; o outro é recusado por duplicidade, com o CPF sinalizado em
  vermelho.
- O que acontece quando o nome completo é informado apenas com espaços em branco? É
  tratado como nome não preenchido e o campo é sinalizado em vermelho.
- O que acontece quando o nome excede o tamanho máximo permitido? Não acontece nada. O
  cadastro é limitado ao tamanho máximo do campo.
- O que acontece quando dois clientes diferentes informam o mesmo e-mail ou o mesmo
  telefone? O cadastro é aceito — apenas o CPF é único na base.
- O que acontece quando a data de nascimento informada está no futuro? O campo é
  sinalizado em vermelho com a mensagem de que a data é inválida.
- O que acontece quando o mesmo número de telefone é informado duas vezes para o mesmo
  cliente? O telefone repetido é sinalizado em vermelho com a mensagem de que já foi
  informado.
- O que acontece quando há exatamente um telefone (ou endereço) informado e ele não foi
  marcado como principal? O sistema o marca como principal automaticamente, por ser o
  único.
- O que acontece quando o usuário informa o aplicativo de mensagem "outro" sem dizer qual?
  O campo do nome do aplicativo é sinalizado em vermelho.
- O que acontece quando o CEP é informado com menos dígitos do que o esperado? O endereço
  não é incluído na lista e o campo CEP é sinalizado em vermelho com a mensagem de formato
  inválido, sem consulta à fonte oficial.
- O que acontece quando o CEP é encontrado na fonte oficial, mas o código IBGE do
  município não pode ser obtido? O endereço não é incluído na lista e o sistema informa a
  indisponibilidade da fonte oficial, pedindo nova tentativa — o endereço nunca é gravado
  sem o código IBGE.
- O que acontece quando um endereço validado na inclusão deixa de ser válido até o
  salvamento (CEP removido da fonte oficial ou fonte indisponível na revalidação)? O
  salvamento é recusado, nenhum cliente é registrado e o sistema indica qual endereço
  falhou, para o usuário removê-lo ou tentar novamente — a revalidação da API prevalece
  sobre a validação feita na tela.
- O que acontece quando o usuário pede uma página da listagem além da última? O sistema
  apresenta uma listagem vazia, informando o total de clientes encontrados.
- O que acontece quando a busca por nome é feita com acentuação diferente da cadastrada
  (`Jose` para "José")? O cliente é encontrado — a busca ignora acentuação.
- O que acontece quando o usuário aciona salvar duas vezes seguidas rapidamente? Apenas um
  cliente é registrado.

## Requisitos *(obrigatório)*

### Requisitos Funcionais

#### Cadastro do cliente

- **FR-001**: O sistema DEVE oferecer uma tela web para o cadastro de um novo cliente com
  os dados: nome completo, CPF, e-mail e data de nascimento.
- **FR-002**: O sistema DEVE exigir nome completo, CPF e e-mail como dados obrigatórios, e
  DEVE tratar a data de nascimento como dado opcional.
- **FR-003**: O sistema DEVE recusar o cadastro quando o CPF informado não for um CPF
  estruturalmente válido (quantidade de dígitos e dígitos verificadores).
- **FR-004**: O sistema DEVE garantir que não existam dois clientes com o mesmo CPF,
  comparando os CPFs pelos seus dígitos, independentemente da formatação informada.
- **FR-005**: O sistema DEVE recusar o cadastro quando o e-mail não estiver em formato
  válido.
- **FR-006**: O sistema DEVE recusar o cadastro quando a data de nascimento informada for
  posterior à data atual.
- **FR-007**: O sistema DEVE tratar o nome completo informado apenas com espaços em branco
  como não preenchido.
- **FR-008**: O sistema DEVE limitar o nome completo ao tamanho máximo do campo (200
  caracteres), impedindo a digitação além desse limite em vez de recusar o cadastro.
- **FR-008a**: O sistema DEVE limitar os demais campos de texto livre ao tamanho máximo
  do campo, impedindo a digitação além desse limite: e-mail (254 caracteres);
  logradouro, complemento e bairro (100 caracteres cada); e número do endereço (10
  caracteres).
- **FR-009**: O sistema DEVE atribuir a cada cliente cadastrado um identificador único e
  imutável.
- **FR-010**: O sistema DEVE registrar a data e hora em que cada cliente foi cadastrado
  (data de criação) e a data e hora da última alteração do cliente, permanecendo esta
  última vazia até que ocorra a primeira alteração.
- **FR-010a**: O sistema DEVE tratar a auditoria (data de criação e data da última
  alteração) como pertencente exclusivamente ao Cliente, raiz do agregado. Endereço e
  Telefone não possuem data de criação ou de alteração próprias; a inclusão, a
  alteração ou a remoção de um endereço ou de um telefone DEVE ser tratada como uma
  alteração do cliente ao qual pertence, atualizando a data da última alteração desse
  cliente.
- **FR-011**: O sistema DEVE garantir que o acionamento repetido de salvar para o mesmo
  preenchimento registre um único cliente.
- **FR-012**: O sistema DEVE persistir os clientes de forma durável, de modo que
  permaneçam disponíveis após reinicializações da aplicação.

#### Validação na tela

- **FR-013**: Ao tentar salvar, o sistema DEVE apresentar com borda avermelhada todo campo
  obrigatório não preenchido ou com valor inválido.
- **FR-014**: Ao tentar salvar, o sistema DEVE exibir, junto de cada campo sinalizado, uma
  mensagem indicando o problema específico daquele campo.
- **FR-015**: O sistema DEVE sinalizar simultaneamente todos os campos com problema de uma
  mesma tentativa de salvar, e não apenas o primeiro encontrado.
- **FR-016**: O sistema DEVE remover a sinalização e a mensagem de um campo assim que o
  valor corrigido for aceito.
- **FR-017**: Quando o cadastro for recusado, o sistema DEVE preservar na tela os dados já
  preenchidos pelo usuário, incluindo telefones e endereços adicionados.
- **FR-018**: O sistema DEVE confirmar ao usuário, na tela, quando o cadastro for
  concluído com sucesso.

#### Telefones

- **FR-019**: O sistema DEVE permitir que um cliente tenha vários telefones, e DEVE tratar
  os telefones como dado opcional do cliente, sem limite máximo de quantidade.
- **FR-020**: O sistema DEVE exigir que, havendo ao menos um telefone informado,
  exatamente um deles esteja marcado como contato principal.
- **FR-021**: O sistema DEVE marcar automaticamente como contato principal o telefone
  informado quando ele for o único.
- **FR-022**: O sistema DEVE remover automaticamente a marcação de principal do telefone
  anterior quando o usuário marcar outro telefone como principal.
- **FR-023**: O sistema DEVE recusar o cadastro quando um número de telefone informado não
  estiver em formato válido.
- **FR-024**: O sistema DEVE recusar o cadastro quando o mesmo número de telefone for
  informado mais de uma vez para o mesmo cliente.
- **FR-025**: O sistema DEVE permitir indicar, para cada telefone, em quais aplicativos de
  mensagem o número é usado, entre WhatsApp, Telegram e "outro", admitindo mais de um
  aplicativo por telefone e nenhum aplicativo.
- **FR-026**: O sistema DEVE exigir o nome do aplicativo quando a indicação "outro" for
  selecionada para um telefone.
- **FR-027**: Usuários DEVEM conseguir remover, antes de salvar, um telefone adicionado por
  engano.

#### Endereços

- **FR-028**: O sistema DEVE permitir que um cliente tenha vários endereços, e DEVE tratar
  os endereços como dado opcional do cliente, sem limite máximo de quantidade.
- **FR-029**: O sistema DEVE exigir que, havendo ao menos um endereço informado,
  exatamente um deles esteja marcado como principal.
- **FR-030**: O sistema DEVE marcar automaticamente como principal o endereço informado
  quando ele for o único.
- **FR-031**: O sistema DEVE remover automaticamente a marcação de principal do endereço
  anterior quando o usuário marcar outro endereço como principal.
- **FR-032**: O sistema DEVE registrar, para cada endereço: CEP, logradouro, número,
  complemento, bairro, município, UF e o código IBGE do município, sendo o complemento
  o único dado opcional. O código IBGE do município NÃO é informado pelo usuário: DEVE
  ser obtido automaticamente na validação do endereço contra as fontes oficiais feita no
  momento da inclusão (FR-040a). Quando o CEP existir na fonte oficial mas não for
  possível obter o código IBGE do município, o sistema DEVE recusar a inclusão do
  endereço com o mesmo tratamento de indisponibilidade de fonte oficial previsto no
  FR-038, nunca registrando o endereço sem o código IBGE. O código IBGE é dado interno do registro e NÃO DEVE ser exibido ao
  usuário em nenhuma tela, nem no preenchimento nem na visualização do cliente.
- **FR-032a**: O sistema DEVE obter o código IBGE do município sempre da fonte oficial do
  IBGE, resolvendo-o a partir do município e da UF confirmados para o CEP. Um código IBGE
  eventualmente devolvido pelo serviço de consulta de CEP DEVE ser ignorado.
- **FR-033**: O sistema DEVE permitir indicar que um endereço não possui número, caso em
  que o número deixa de ser exigido.
- **FR-034**: O sistema DEVE recusar a inclusão do endereço na lista quando o CEP informado
  não existir na base do serviço oficial de consulta de CEP.
- **FR-035**: O sistema DEVE recusar a inclusão do endereço na lista quando a combinação de
  município e UF informada não existir na fonte oficial de municípios do IBGE.
- **FR-036**: O sistema DEVE recusar a inclusão do endereço na lista quando o município ou a
  UF informados divergirem dos correspondentes ao CEP na fonte oficial.
- **FR-037**: O sistema DEVE apresentar ao usuário, a partir do CEP informado, o
  logradouro, o bairro, o município e a UF obtidos da fonte oficial, para conferência, no
  momento da validação da inclusão do endereço.
- **FR-038**: O sistema DEVE informar a indisponibilidade quando não for possível consultar
  as fontes oficiais, sem registrar endereço não confirmado: na inclusão, o endereço NÃO
  DEVE ser incluído na lista; na revalidação do salvamento (FR-040c), o salvamento DEVE ser
  recusado. Uma fonte oficial é considerada indisponível quando não responde dentro de 5
  segundos.
- **FR-039**: O sistema DEVE validar o formato do CEP antes de consultar a fonte oficial, e
  DEVE sinalizar o campo sem realizar a consulta quando o formato for inválido.
- **FR-040**: Usuários DEVEM conseguir remover, antes de salvar, um endereço adicionado por
  engano.
- **FR-040a**: O sistema DEVE validar cada endereço contra as fontes oficiais no momento em
  que o usuário o inclui na tela, antes de salvar o cliente. O endereço que falhar na
  validação NÃO DEVE ser incluído na lista, e o sistema DEVE exibir o motivo da recusa
  junto ao campo correspondente; os endereços já incluídos e o restante do cadastro NÃO
  DEVEM ser afetados pela recusa.
- **FR-040b**: Ao salvar o cliente, o sistema DEVE enviar apenas os endereços já validados
  na inclusão.
- **FR-040c**: A API DEVE revalidar todos os endereços recebidos contra as fontes oficiais
  no momento do salvamento, sendo essa revalidação a fonte da verdade. Se algum endereço
  falhar nessa revalidação, a API DEVE recusar o salvamento sem registrar o cliente, e o
  sistema DEVE indicar ao usuário qual endereço falhou e o motivo, preservando os dados na
  tela para que o usuário remova aquele endereço ou tente salvar novamente.

#### Consulta

- **FR-041**: Usuários DEVEM conseguir listar, de forma paginada, todos os clientes
  cadastrados, ordenados alfabeticamente por nome completo, com 20 clientes por página
  como tamanho padrão de página.
- **FR-042**: O sistema DEVE oferecer um único campo de busca que detecta
  automaticamente se o texto digitado é um CPF ou um trecho de nome, buscando clientes
  por trecho do nome completo, desconsiderando diferenças de maiúsculas, minúsculas e
  acentuação.
- **FR-043**: O sistema DEVE, no mesmo campo de busca, reconhecer quando o texto
  digitado corresponde a um CPF e buscar o cliente por CPF, aceitando o valor digitado
  com ou sem pontuação.
- **FR-044**: O sistema DEVE informar, junto da listagem, o total de clientes que atendem
  ao critério de busca, para permitir a navegação entre páginas.
- **FR-045**: Usuários DEVEM conseguir abrir um cliente da listagem e visualizar todos os
  seus dados, incluindo a lista completa de endereços e de telefones.
- **FR-046**: O sistema DEVE identificar visualmente, na visualização do cliente, qual é o
  endereço principal e qual é o telefone principal. A marcação de principal DEVE ser exibida
  exclusivamente no item marcado como principal de cada lista: todos os endereços e todos os
  telefones do cliente aparecem na visualização, mas os itens não principais aparecem sem
  essa marcação.
- **FR-047**: O sistema DEVE apresentar uma indicação própria de "nenhum resultado" quando
  a listagem ou a busca não retornar clientes, em vez de uma tela vazia sem explicação.
- **FR-048**: Usuários DEVEM conseguir abrir, a partir da visualização de um cliente, uma
  janela modal com os dados de auditoria do registro: a data de criação e a data da
  última alteração. Quando a data da última alteração estiver vazia (nenhuma alteração
  ocorrida), o sistema DEVE exibir "—" em seu lugar, em vez de um campo vazio ou erro.
- **FR-048a**: O sistema DEVE armazenar as datas de auditoria em UTC e DEVE exibi-las na
  modal de auditoria convertidas para o horário de Brasília (America/Sao_Paulo), no
  formato `dd/MM/yyyy HH:mm:ss`.
- **FR-048b**: O sistema DEVE permitir fechar a modal de auditoria por um botão de fechar
  e pela tecla Esc, devolvendo o foco ao elemento que a abriu. O clique fora da modal NÃO
  DEVE fechá-la.

### Entidades Principais *(incluir se a feature envolve dados)*

- **Cliente**: pessoa física registrada na base, raiz do agregado. Possui identificador
  único e imutável, nome completo, CPF (único na base), e-mail, data de nascimento
  (opcional), a data/hora de criação e a data/hora da última alteração (vazia até a
  primeira alteração). Pode ter vários endereços e vários telefones. Nesta feature, um
  cliente, uma vez cadastrado, não é alterado nem removido pelos fluxos desta spec;
  ainda assim, o campo de última alteração existe desde já por se tratar de dado do
  agregado como um todo — inclusão, alteração ou remoção de um endereço ou de um
  telefone é tratada como alteração do cliente (ver FR-010a).
- **Endereço**: localização associada a um cliente, confirmada contra as fontes oficiais no
  momento em que é incluído na tela e revalidada pela API no salvamento. Composto por CEP,
  logradouro, número (ou a indicação de que não possui número), complemento (opcional),
  bairro, município, UF e o código IBGE do município (obtido na validação junto à fonte
  oficial do IBGE, não informado pelo usuário e não exibido na interface). Exatamente um endereço do cliente é o
  principal. Não possui data de criação ou de alteração própria — pertence ao agregado
  do Cliente.
- **Telefone**: número de contato associado a um cliente. Exatamente um telefone do
  cliente é o contato principal. Um telefone pode estar associado a nenhum ou a vários
  aplicativos de mensagem. Não possui data de criação ou de alteração própria — pertence
  ao agregado do Cliente.
- **Aplicativo de mensagem**: indicação, em um telefone, de que o número é usado em
  WhatsApp, Telegram ou outro aplicativo — neste último caso acompanhado do nome do
  aplicativo.

## Critérios de Sucesso *(obrigatório)*

### Resultados Mensuráveis

- **SC-001**: um usuário conclui o cadastro de um cliente com um endereço e um telefone em
  menos de 3 minutos, contados da abertura da tela até a confirmação do cadastro.
- **SC-002**: 90% dos usuários concluem o cadastro de um cliente na primeira tentativa de
  salvar, sem recusa por erro de preenchimento, em um teste de usabilidade com usuários
  reais.
- **SC-003**: em 100% das recusas, o usuário identifica quais campos precisa corrigir
  apenas pela sinalização e pelas mensagens na tela, sem consultar documentação ou
  suporte.
- **SC-004**: 95% das listagens e buscas apresentam o resultado em menos de 1 segundo, com
  10.000 clientes cadastrados na base.
- **SC-005**: a conferência do endereço a partir do CEP é apresentada ao usuário, no
  momento da inclusão do endereço, em menos de 2 segundos em 95% das vezes.
- **SC-006**: 100% das tentativas de cadastrar um cliente com CPF já existente são
  recusadas — ao final de um teste com 1.000 cadastros concorrentes do mesmo CPF, existe
  exatamente um cliente na base.
- **SC-007**: 100% dos endereços registrados na base correspondem a um CEP existente e a
  um município/UF existentes nas fontes oficiais, verificado por auditoria da base.
- **SC-008**: 100% dos clientes que possuem ao menos um endereço têm exatamente um
  endereço principal, e o mesmo vale para telefones, verificado por auditoria da base.
- **SC-009**: um usuário localiza um cliente específico por nome ou CPF em menos de 30
  segundos a partir da tela de consulta.
- **SC-010**: o sistema atende 100 usuários usando o cadastro e a consulta simultaneamente
  sem degradação perceptível no tempo de resposta.

## Premissas

- **Escopo**: a feature contempla apenas **cadastrar** e **consultar** clientes. Editar e
  excluir clientes estão fora do escopo por decisão explícita do solicitante. Por
  consequência, endereços e telefones só podem ser informados, marcados como principais ou
  removidos **durante o preenchimento do cadastro**, antes de salvar — depois de salvo, o
  cliente não é alterado. Não existe inativação nem campo de situação do cliente, pois
  isso exigiria alterar um cliente já cadastrado.
- **Autenticação e autorização** estão fora do escopo e serão uma feature separada. Esta
  feature assume que o acesso é feito por usuários já identificados por outro meio e não
  impõe nenhuma restrição de permissão.
- **Obrigatoriedade**: a descrição enumerou nome, CPF e e-mail como os únicos dados
  obrigatórios. Assume-se, portanto, que é possível cadastrar um cliente **sem nenhum
  endereço e sem nenhum telefone**. A exigência de "um deles marcado como principal" é
  interpretada como condicional: vale quando houver ao menos um item na lista.
- **Pessoa física**: a descrição cita CPF e data de nascimento, portanto o cadastro atende
  apenas pessoas físicas. CNPJ e dados de pessoa jurídica não fazem parte desta feature.
- **Validação do CPF** é estrutural (dígitos verificadores). Não há consulta à Receita
  Federal para confirmar a existência do CPF nem sua situação cadastral.
- **Validação do e-mail** é de formato. Não há envio de mensagem de confirmação nem
  verificação de que a caixa postal existe.
- **Fontes oficiais**: a consulta de CEP (serviço oficial de consulta de CEP) e de
  municípios/UF (IBGE) é tratada
  como dependência externa obrigatória. Como a descrição afirma que "o endereço deve ser
  válido conforme fontes oficiais", assume-se que um endereço **não confirmado nunca é
  gravado** — se a fonte estiver indisponível, a operação é recusada com a orientação de
  tentar novamente, em vez de ser aceita como não verificada.
- **Momento da validação do endereço**: a validação ocorre em dois momentos. Na tela, cada
  endereço é validado quando o usuário o inclui na lista (FR-040a), de modo que o erro é
  corrigido na hora e isolado àquele endereço, sem comprometer o restante do preenchimento;
  no salvamento, a API revalida todos os endereços recebidos (FR-040c) e é a fonte da
  verdade, pois a validação feita na tela pode ter envelhecido entre a inclusão e o
  salvamento. A validação da tela é, portanto, conveniência de usabilidade, e não a
  garantia do invariante.
- **Unicidade**: apenas o CPF é único na base. E-mail e telefone podem se repetir entre
  clientes (casos reais: familiares que compartilham contato).
- **Campos do endereço** (CEP, logradouro, número, complemento, bairro, município, UF)
  seguem o padrão usual de endereçamento brasileiro; a descrição citou explicitamente
  apenas CEP, município e UF.
- **Formato do telefone**: assume-se número brasileiro, fixo ou móvel, com DDD. Código de
  país e ramal não fazem parte desta feature.
- A **data de nascimento** é opcional por não constar na lista de campos obrigatórios da
  descrição.
- Não há importação em massa, exportação de relatórios, integração com CRM nem histórico
  de alterações nesta feature.
- **LGPD**: os dados cadastrados são dados pessoais. Esta feature assume a coleta e o
  armazenamento mínimos descritos acima; gestão de consentimento, anonimização e
  atendimento a pedidos de titular não fazem parte desta feature.
- **Auditoria e agregado**: a data da última alteração do cliente existe desde esta
  feature (FR-010, FR-010a) por exigência transversal da constituição do projeto, mas,
  como editar e excluir estão fora do escopo e a inclusão/remoção de endereços e
  telefones só ocorre antes do primeiro salvamento do cliente (ver "Escopo" acima), nos
  fluxos desta spec a data da última alteração permanece sempre vazia ("—" na modal de
  auditoria). A regra do FR-010a passa a ter efeito prático quando uma feature futura
  permitir editar um cliente já cadastrado, incluindo seus endereços e telefones.
