# Especificação de Feature: Cadastro de Clientes

**Branch da Feature**: `001-cadastro-clientes`

**Criada em**: 2026-12-16

**Status**: Rascunho

**Entrada**: Descrição do usuário: "Cadastro de clientes. Como usuário, quero cadastrar clientes e consultá-los por uma interface web, para ter os dados de contato sempre à mão. Dados: nome completo, CPF, e-mail e data de nascimento. Endereços: o cliente pode ter vários endereços; um deles deve ser marcado como principal. O endereço deve ser válido conforme fontes oficiais (CEP dos Correios e município/UF do IBGE). Telefones: o cliente pode ter vários telefones; um deles deve ser marcado como contato principal. Cada telefone pode indicar se é usado em aplicativo de mensagem: WhatsApp, Telegram ou outro. Regras: nome, CPF e e-mail são obrigatórios; CPF deve ser válido e não pode se repetir; e-mail deve ter formato válido. Validação na tela: ao tentar salvar, cada campo obrigatório não preenchido ou inválido deve ficar com a borda avermelhada e exibir uma mensagem indicando o problema. Consulta: listar todos e buscar por nome ou CPF. Fora do escopo: editar e excluir clientes; autenticação (será uma feature separada)."

## Clarifications

### Session 2026-12-16

- Q: Quando um cliente tiver muitos endereços e telefones, quantos itens a tela de consulta deve exibir por página, por padrão? → A: 20 por página
- Q: A busca na tela de consulta deve ser feita em um único campo que detecta automaticamente nome ou CPF, ou em dois campos separados? → A: campo único que detecta automaticamente nome ou CPF *(superada na sessão 2026-12-20: o campo único passa a buscar por correspondência parcial em nome ou documento, sem detecção de tipo)*
- Q: Além do nome completo (200 caracteres), os demais campos de texto livre devem ter tamanho máximo definido? → A: sim, usar limites usuais (e-mail 254, logradouro/bairro/complemento 100, número 10 caracteres)
- Q: Existe um número máximo de endereços e de telefones que um cliente pode cadastrar? → A: não, sem limite máximo nesta especificação
- Q: Qual deve ser o tempo máximo de espera (timeout) para considerar a fonte oficial de CEP indisponível? → A: 5 segundos

### Session 2026-12-17

- Q: Em que fuso horário e formato as datas de criação e de última alteração devem ser exibidas na modal de auditoria? → A: armazenadas em UTC e exibidas convertidas para o horário de Brasília (America/Sao_Paulo), no formato `dd/MM/yyyy HH:mm:ss`
- Q: O que o sistema deve fazer quando o CEP existe na fonte oficial, mas não é possível obter o código IBGE do município? → A: recusar o cadastro tratando como indisponibilidade da fonte oficial (mesmo tratamento do FR-038) *(mantida na sessão 2026-12-20 com a fonte atualizada: o código IBGE passa a vir do próprio serviço oficial de CEP, e a recusa se aplica quando a resposta vier sem esse código — tanto na inclusão quanto na revalidação do salvamento)*
- Q: O código IBGE do município deve ficar visível para o usuário em algum ponto da tela? → A: não, é dado apenas interno do registro — gravado no endereço e nunca exibido na interface
- Q: Como o usuário deve conseguir fechar a janela modal de auditoria? → A: por botão de fechar e pela tecla Esc; clique fora da modal não fecha
- Q: Qual deve ser a fonte autoritativa do código IBGE gravado no endereço? → A: sempre a fonte oficial do IBGE, resolvido a partir do município/UF confirmados pelo CEP; código devolvido pelo serviço de CEP é ignorado *(**superada na sessão 2026-12-20**: não há mais consulta à API do IBGE — o serviço oficial de consulta de CEP passa a ser a única fonte do endereço, inclusive do código IBGE do município; ver FR-032a)*
- Q: Em que momento cada endereço deve ser validado contra a fonte oficial? → A: na inclusão do endereço na tela, antes de salvar o cliente — endereço reprovado não entra na lista e o usuário vê o motivo, sem afetar os demais endereços nem o restante do cadastro; ao salvar são enviados apenas os endereços já validados; a API revalida todos no salvamento como fonte da verdade e, se algum falhar, recusa o salvamento indicando qual endereço falhou

### Session 2026-12-19

- Q: A spec deve nomear o fornecedor da consulta de CEP? → A: não; usar "serviço oficial de consulta de CEP" (sem fornecedor); a escolha do serviço é decisão técnica do plano
- Q: Na consulta de um cliente com vários endereços (ou telefones), a marcação de "principal" aparece em todos os itens da lista ou apenas no item marcado? → A: todos os itens aparecem na consulta, mas a marcação de principal é exibida exclusivamente no item marcado como principal; os demais aparecem sem essa marcação

### Session 2026-12-20

- Q: Para um cliente pessoa jurídica, o campo de nome deve continuar sendo um único campo (razão social) ou passar a ter razão social e nome fantasia? → A: um único campo de nome, com rótulo variável por tipo ("Nome completo" para pessoa física, "Razão social" para pessoa jurídica); nome fantasia não faz parte desta feature
- Q: Para um cliente pessoa jurídica, o que acontece com o campo "data de nascimento"? → A: é o mesmo campo, apenas com rótulo variável por tipo ("Data de nascimento" / "Data de fundação"); continua opcional e com a mesma regra de não aceitar data futura
- Q: No campo único de busca, como o sistema decide se o texto digitado é documento ou trecho de nome, agora que o CNPJ pode conter letras? → A: não há detecção de tipo; a busca é por correspondência parcial no nome OU no documento, apresentando a união dos resultados (digitar "AB" traz todos os clientes cujo nome contém "AB" e todos cujo documento contém "AB")
- Q: Como o documento deve ser armazenado e comparado para garantir que não se repita na base, agora que o CNPJ pode ter letras? → A: normalizado para maiúsculas e sem pontuação ao gravar; unicidade e busca ignoram pontuação e diferenças de maiúsculas/minúsculas
- Q: Ao abrir a tela de cadastro, o tipo de pessoa já vem com uma opção marcada? → A: sim, "Pessoa física" vem pré-selecionado; o usuário troca para jurídica se quiser, e o tipo nunca fica em branco
- Q: O município e a UF, preenchidos a partir do CEP, podem ser editados pelo usuário? → A: não; são preenchidos pelo CEP e exibidos somente para conferência, em modo somente leitura — a divergência entre município/UF e CEP só é verificável na revalidação da API
- Q: Qual é exatamente o formato válido de um número de telefone? → A: 10 ou 11 dígitos após remover a formatação, sendo os dois primeiros o DDD, que deve estar entre 11 e 99
- Q: Como conciliar a meta de 2 segundos da conferência do CEP com o timeout de 5 segundos da fonte oficial? → A: os 2 segundos são meta desejável de experiência, não critério de recusa; apenas o timeout de 5 segundos define a indisponibilidade da fonte oficial
- Q: Os critérios de desempenho SC-004 (listagem/busca < 1s com 10.000 clientes) e SC-010 (100 usuários simultâneos) fazem parte da verificação automatizada desta feature? → A: não; ficam explicitamente fora da verificação automatizada desta feature
- Q: O que acontece quando o serviço oficial de CEP devolve logradouro e/ou bairro vazios (CEP geral de localidade)? → A: o usuário passa a preencher esses campos manualmente, e eles continuam obrigatórios; município e UF continuam vindo do CEP e permanecem não editáveis
- Q: A combinação município/UF inexistente na fonte oficial do IBGE deve ser tratada como indisponibilidade da fonte (503) ou como dado inválido (422)? → A: depende do momento — no lookup da inclusão é indisponibilidade da fonte oficial; no salvamento é dado inválido, já que a tela não permite editar município e UF *(**superada**, ainda nesta sessão: não há mais verificação de município/UF contra o IBGE — o FR-035 foi removido; o que resta é a comparação de município, UF e código IBGE recebidos contra o que o serviço oficial de CEP devolve, tratada como dado inválido no salvamento — ver FR-036)*
- Q: O limite de tamanho dos campos de texto é aplicado apenas impedindo a digitação na tela? → A: não; a tela limita a digitação e a API também valida o limite, recusando valores acima dele
- Q: Qual é o critério de ordenação alfabética da listagem de clientes? → A: ordenação por nome ignorando acentuação e diferenças entre maiúsculas e minúsculas
- Q: Quando o serviço oficial de CEP encontrar o CEP mas devolver a resposta sem o código IBGE do município, o que o sistema deve fazer? → A: recusar o endereço tratando como indisponibilidade da fonte oficial (mesmo tratamento do FR-038) — na inclusão o endereço não entra na lista e na revalidação o salvamento é recusado; o endereço nunca é gravado sem o código IBGE
- Q: O FR-036 (a API recusa o salvamento quando município/UF recebidos divergem dos correspondentes ao CEP) deve continuar valendo, agora contra o serviço de CEP? → A: sim; o FR-036 passa a comparar município, UF **e código IBGE** recebidos com os devolvidos pelo serviço oficial de CEP na revalidação do salvamento, e apenas o FR-035 (verificação contra o IBGE) é removido

## Cenários de Usuário e Testes *(obrigatório)*

### História de Usuário 1 - Cadastrar um cliente pela tela web (Prioridade: P1)

Como usuário, quero escolher na tela web se o cliente é pessoa física ou jurídica e
preencher o nome, o documento (CPF ou CNPJ), o e-mail e a data de nascimento/fundação e
salvá-lo, recebendo na própria tela a indicação clara de
qualquer campo que esteja faltando ou inválido, para registrar o cliente sem precisar
adivinhar o que o sistema espera.

**Por que esta prioridade**: é a razão de existir da feature. Sem o cadastro não há base
de clientes e nenhuma outra história tem sentido. Entregue sozinha já gera valor: a
empresa deixa de depender de planilhas e anotações avulsas e passa a ter um cadastro com
documento único e validado.

**Teste Independente**: pode ser testada integralmente abrindo a tela de cadastro,
preenchendo os dados de um cliente novo — uma vez como pessoa física e uma vez como pessoa
jurídica —, salvando e confirmando que o cliente foi
registrado; e, separadamente, tentando salvar com campos vazios ou inválidos e conferindo
a sinalização visual e as mensagens na própria tela.

**Cenários de Aceite**:

1. **Dado** que não existe cliente cadastrado com o documento informado, **Quando** o
   usuário mantém o tipo "pessoa física" e preenche nome completo, CPF, e-mail e data de
   nascimento válidos e aciona salvar,
   **Então** o cliente é registrado e o usuário recebe a confirmação de que o cadastro
   foi concluído.
2. **Dado** que não existe cliente cadastrado com o documento informado, **Quando** o
   usuário escolhe o tipo "pessoa jurídica" e preenche razão social, CNPJ, e-mail e data
   de fundação válidos e aciona salvar, **Então** o cliente é registrado como pessoa
   jurídica e o usuário recebe a confirmação de que o cadastro foi concluído.
3. **Dado** a tela de cadastro recém-aberta, **Quando** o usuário a observa antes de
   preencher qualquer campo, **Então** o tipo "pessoa física" já está marcado e os rótulos
   exibidos são "Nome completo", "CPF" e "Data de nascimento".
4. **Dado** a tela de cadastro com o tipo "pessoa física" marcado, **Quando** o usuário
   troca o tipo para "pessoa jurídica", **Então** os rótulos passam a ser "Razão social",
   "CNPJ" e "Data de fundação", e o documento passa a ser validado como CNPJ.
5. **Dado** um formulário de cadastro com nome, documento e e-mail vazios, **Quando** o
   usuário aciona salvar, **Então** nenhum cliente é registrado e os três campos ficam com
   a borda avermelhada, cada um exibindo a mensagem de que o preenchimento é obrigatório.
6. **Dado** um formulário de pessoa física com CPF estruturalmente inválido, **Quando** o
   usuário aciona salvar, **Então** nenhum cliente é registrado e o campo do documento fica
   com a borda avermelhada exibindo a mensagem de que o CPF é inválido.
7. **Dado** um formulário de pessoa jurídica com CNPJ numérico cujos dígitos
   verificadores não conferem, **Quando** o usuário aciona salvar, **Então** nenhum cliente
   é registrado e o campo do documento fica com a borda avermelhada exibindo a mensagem de
   que o CNPJ é inválido.
8. **Dado** um formulário de pessoa jurídica com um CNPJ no formato alfanumérico válido
   (14 caracteres, com letras nas 12 primeiras posições e dígitos verificadores corretos),
   **Quando** o usuário aciona salvar, **Então** o cliente é registrado normalmente, pois o
   formato alfanumérico é aceito.
9. **Dado** um formulário de pessoa jurídica com um CNPJ alfanumérico cujos dígitos
   verificadores não conferem, **Quando** o usuário aciona salvar, **Então** nenhum cliente
   é registrado e o campo do documento é sinalizado em vermelho com a mensagem de que o
   CNPJ é inválido.
10. **Dado** que já existe um cliente cadastrado com o documento informado, **Quando** o
    usuário aciona salvar, **Então** nenhum cliente novo é registrado, o campo do documento
    fica com a borda avermelhada exibindo a mensagem de que já existe cliente com aquele
    documento, e os demais dados preenchidos permanecem no formulário.
11. **Dado** que já existe um cliente pessoa jurídica com determinado CNPJ alfanumérico,
    **Quando** o usuário informa o mesmo CNPJ com as letras em minúsculas e aciona salvar,
    **Então** nenhum cliente novo é registrado e o campo do documento é sinalizado em
    vermelho com a mensagem de duplicidade, pois o documento é comparado em forma
    normalizada.
12. **Dado** um formulário com e-mail em formato inválido, **Quando** o usuário aciona
    salvar, **Então** nenhum cliente é registrado e o campo e-mail fica com a borda
    avermelhada exibindo a mensagem de que o formato é inválido.
13. **Dado** um formulário com vários campos obrigatórios inválidos ao mesmo tempo,
    **Quando** o usuário aciona salvar, **Então** todos os campos com problema são
    sinalizados simultaneamente, e não apenas o primeiro.
14. **Dado** um campo que foi sinalizado em vermelho, **Quando** o usuário corrige o valor
    e aciona salvar novamente, **Então** a sinalização e a mensagem daquele campo
    desaparecem.
15. **Dado** um formulário preenchido sem a data de nascimento/fundação, **Quando** o
    usuário aciona salvar, **Então** o cliente é registrado normalmente, pois essa data não é
    obrigatória em nenhum dos dois tipos de pessoa.

---

### História de Usuário 2 - Consultar e localizar clientes (Prioridade: P2)

Como usuário, quero listar todos os clientes cadastrados, buscá-los por trecho do nome ou
do documento (CPF ou CNPJ) e
abrir os dados completos de um deles, para ter os dados de contato à mão durante um
atendimento.

**Por que esta prioridade**: é o que cumpre o objetivo declarado ("ter os dados de
contato sempre à mão"). Sem ela o cadastro é um depósito de dados que ninguém consegue
usar. Vem depois do cadastro apenas porque sem registros não há o que consultar.

**Teste Independente**: pode ser testada cadastrando alguns clientes com nomes e documentos
distintos (pessoas físicas e jurídicas) e verificando que a listagem os apresenta, que a
busca por trecho do nome e por trecho do documento
retorna exatamente os clientes esperados, e que a abertura de um cliente mostra todos
os seus dados.

**Cenários de Aceite**:

1. **Dado** que existem clientes cadastrados, **Quando** o usuário abre a tela de
   consulta, **Então** o sistema apresenta os clientes de forma paginada, em ordem
   alfabética por nome — ignorando acentuação e diferenças entre maiúsculas e minúsculas na
   comparação —, informando o total de clientes encontrados. Com os nomes "Ávila", "avila",
   "AVILA" e "Barros" cadastrados, os três primeiros aparecem em posições adjacentes e todos
   antes de "Barros".
2. **Dado** que existem clientes cadastrados, **Quando** o usuário busca por um trecho do
   nome, **Então** o sistema apresenta os clientes cujo nome contém aquele
   trecho, ignorando diferenças entre maiúsculas, minúsculas e acentuação.
3. **Dado** que existe um cliente com determinado CPF ou CNPJ, **Quando** o usuário busca
   por esse documento inteiro ou por um trecho dele, **Então** o sistema apresenta aquele
   cliente, aceitando o valor digitado com ou sem pontuação e em qualquer caixa.
4. **Dado** um cliente cujo nome contém "AB" e outro cliente cujo CNPJ alfanumérico contém
   "AB", **Quando** o usuário busca por "AB", **Então** o sistema apresenta os dois
   clientes, pois a busca considera o nome e o documento ao mesmo tempo e apresenta a união
   dos resultados.
5. **Dado** um cliente apresentado na listagem, **Quando** o usuário abre esse cliente,
   **Então** o sistema apresenta seus dados completos, incluindo o tipo de pessoa, o
   documento e todos os endereços e
   telefones, exibindo a marcação de principal apenas no endereço principal e no telefone
   principal, e os demais itens sem essa marcação.
6. **Dado** um critério de busca que não corresponde a nenhum cliente, **Quando** o
   usuário realiza a busca, **Então** o sistema apresenta uma listagem vazia com a
   indicação de que nenhum cliente foi encontrado, sem erro.
7. **Dado** que nenhum cliente foi cadastrado ainda, **Quando** o usuário abre a tela de
   consulta, **Então** o sistema apresenta uma listagem vazia com a indicação de que não
   há clientes cadastrados, sem erro.
8. **Dado** um cliente aberto na tela de consulta, **Quando** o usuário aciona a opção de
   ver os dados de auditoria, **Então** o sistema abre uma janela modal exibindo a data de
   criação e a data da última alteração do cliente.
9. **Dado** um cliente que ainda não sofreu nenhuma alteração, **Quando** o usuário abre a
   janela modal de auditoria, **Então** o sistema exibe "—" no lugar da data da última
   alteração.
10. **Dado** a janela modal de auditoria aberta, **Quando** o usuário aciona o botão de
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
6. **Dado** um telefone com número em formato inválido — menos de 10 ou mais de 11
   dígitos, ou DDD fora da faixa de 11 a 99 —, **Quando** o usuário aciona salvar, **Então**
   nenhum cliente é registrado e aquele telefone é sinalizado em vermelho com a mensagem de
   que o número é inválido.
7. **Dado** um telefone com 10 dígitos (fixo) e outro com 11 dígitos (móvel), ambos com DDD
   válido, **Quando** o usuário aciona salvar, **Então** os dois telefones são aceitos, pois
   ambos os comprimentos são válidos.
8. **Dado** um cadastro sem nenhum telefone informado, **Quando** o usuário aciona salvar,
   **Então** o cliente é registrado normalmente, pois telefones não são obrigatórios.
9. **Dado** um telefone adicionado por engano, **Quando** o usuário o remove antes de
   salvar, **Então** o telefone não é registrado e, se ele era o principal, o sistema
   volta a exigir a marcação de um telefone principal entre os restantes.

---

### História de Usuário 4 - Registrar vários endereços validados do cliente (Prioridade: P4)

Como usuário, quero informar, no cadastro do cliente, vários endereços, marcando um deles
como principal, e quero que o sistema confira cada endereço contra o serviço oficial de
consulta de CEP no momento em que eu o incluo na lista, para corrigir o erro na hora e
ter endereços confiáveis e sem erro de digitação.

**Por que esta prioridade**: é a parte mais complexa (depende de fonte externa) e a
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
   conferência do usuário — com município e UF em modo somente leitura —, registra junto ao
   endereço o código IBGE do município devolvido na mesma resposta do serviço de CEP e inclui
   o endereço na lista já
   validado. Se a fonte oficial devolver o logradouro e/ou o bairro vazios (CEP geral de
   localidade), esses campos são apresentados em branco e editáveis para que o usuário os
   preencha, enquanto município e UF continuam somente leitura.
2. **Dado** um endereço cujo CEP não existe na fonte oficial, **Quando** o usuário aciona a
   inclusão desse endereço, **Então** o endereço não é incluído na lista, o campo CEP é
   sinalizado em vermelho com a mensagem de que o CEP não foi encontrado, e os endereços já
   incluídos e o restante do cadastro permanecem inalterados.
3. **Dado** um CEP existente na fonte oficial cuja resposta vem **sem o código IBGE do
   município**, **Quando** o usuário aciona a inclusão desse endereço, **Então** o endereço
   não é incluído na lista e o sistema informa que não foi possível confirmar o município do
   CEP, pedindo nova tentativa — o endereço nunca é incluído sem o código IBGE.
4. **Dado** um endereço cujo CEP foi confirmado, **Quando** o usuário tenta alterar o
   município ou a UF apresentados, **Então** não consegue: os dois campos são preenchidos
   exclusivamente a partir do CEP e exibidos em modo somente leitura, de forma que nunca
   divergem do CEP no preenchimento da tela.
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
    salvar, **Então** apenas esses endereços são enviados, a API revalida todos contra o
    serviço oficial de consulta de CEP e, confirmando-se todos, o cliente é registrado com os
    endereços.
12. **Dado** um endereço que foi validado na inclusão mas falha na revalidação feita pela
    API no salvamento, **Quando** o usuário aciona salvar, **Então** nenhum cliente é
    registrado, o sistema indica qual endereço falhou e o motivo, e preserva os dados na
    tela para que o usuário remova aquele endereço ou tente salvar novamente.

---

### Casos de Borda

- O que acontece quando o mesmo documento é informado com formatações diferentes
  (`123.456.789-09` e `12345678909`)? É tratado como o mesmo documento, e o segundo cadastro
  é recusado por duplicidade.
- O que acontece quando o mesmo CNPJ alfanumérico é informado em caixas diferentes
  (`ab1234560001` e `AB1234560001`, com os mesmos dígitos verificadores)? É tratado como o
  mesmo documento, pois o documento é normalizado para maiúsculas, e o segundo cadastro é
  recusado por duplicidade.
- O que acontece quando dois cadastros com o mesmo documento são salvos ao mesmo tempo?
  Apenas um cliente é registrado; o outro é recusado por duplicidade, com o documento
  sinalizado em vermelho.
- O que acontece quando um cliente pessoa física e um cliente pessoa jurídica têm
  documentos cujos caracteres coincidem? Não acontece — CPF tem 11 caracteres e CNPJ tem 14,
  então a coincidência é impossível. A unicidade é verificada sobre o documento
  normalizado, sem distinção por tipo de pessoa.
- O que acontece quando o usuário digita letras no documento com o tipo "pessoa física"
  selecionado? O campo é sinalizado em vermelho com a mensagem de que o CPF é inválido, pois
  o CPF só admite dígitos.
- O que acontece quando o usuário informa um CNPJ de 14 caracteres cujos dois últimos
  caracteres são letras? O campo é sinalizado em vermelho com a mensagem de formato
  inválido, pois os dígitos verificadores do CNPJ são sempre numéricos.
- O que acontece quando o usuário preenche o documento e depois troca o tipo de pessoa? O
  documento informado passa a ser validado conforme o novo tipo e, se não for compatível, o
  campo é sinalizado em vermelho ao salvar — o valor digitado não é apagado.
- O que acontece quando o nome completo é informado apenas com espaços em branco? É
  tratado como nome não preenchido e o campo é sinalizado em vermelho.
- O que acontece quando o nome excede o tamanho máximo permitido? Pela tela não acontece: a
  digitação é limitada ao tamanho máximo do campo. Se ainda assim a API receber um nome acima
  do limite, o salvamento é recusado pela validação da própria API.
- O que acontece quando dois clientes diferentes informam o mesmo e-mail ou o mesmo
  telefone? O cadastro é aceito — apenas o documento é único na base.
- O que acontece quando a data de nascimento (ou de fundação) informada está no futuro? O
  campo é sinalizado em vermelho com a mensagem de que a data é inválida.
- O que acontece quando o mesmo número de telefone é informado duas vezes para o mesmo
  cliente? O telefone repetido é sinalizado em vermelho com a mensagem de que já foi
  informado.
- O que acontece quando há exatamente um telefone (ou endereço) informado e ele não foi
  marcado como principal? O sistema o marca como principal automaticamente, por ser o
  único.
- O que acontece quando o telefone é informado com 9 dígitos, com 12 dígitos ou com DDD
  fora da faixa de 11 a 99 (por exemplo `0912345678`)? O telefone é sinalizado em vermelho
  com a mensagem de que o número é inválido.
- O que acontece quando o telefone é digitado com formatação (`(11) 98765-4321`)? É aceito:
  a pontuação e os espaços são desconsiderados, e a validação de 10/11 dígitos e de DDD
  recai sobre os dígitos restantes.
- O que acontece quando o usuário quer corrigir o município ou a UF trazidos pelo CEP? Não
  consegue — os dois campos vêm do CEP em modo somente leitura. Se os dados do CEP
  estiverem errados, o caminho é informar outro CEP; a correção da base é responsabilidade
  da fonte oficial.
- O que acontece quando o usuário informa o aplicativo de mensagem "outro" sem dizer qual?
  O campo do nome do aplicativo é sinalizado em vermelho.
- O que acontece quando o CEP é informado com menos dígitos do que o esperado? O endereço
  não é incluído na lista e o campo CEP é sinalizado em vermelho com a mensagem de formato
  inválido, sem consulta à fonte oficial.
- O que acontece quando o CEP é encontrado na fonte oficial, mas a resposta vem sem o código
  IBGE do município? O endereço não é incluído na lista e o sistema informa a
  indisponibilidade da fonte oficial, pedindo nova tentativa — o endereço nunca é
  gravado sem o código IBGE. Na revalidação do salvamento, a mesma situação recusa o
  salvamento (FR-032, FR-038).
- O que acontece quando a API recebe, no salvamento, um município, uma UF ou um código IBGE
  que divergem do que o serviço oficial de CEP devolve para aquele CEP? O salvamento é
  recusado tratando o dado como **inválido**, e não como indisponibilidade de fonte: como a
  tela não permite editar município e UF (FR-037a) e o código IBGE nunca é informado pelo
  usuário (FR-032), essa divergência só pode ter sido adulterada ou ter envelhecido entre a
  inclusão e o salvamento (ver FR-036).
- O que acontece quando a fonte oficial de CEP devolve o logradouro e/ou o bairro vazios
  (CEP geral de localidade)? O endereço não é recusado por isso: o campo vazio é apresentado
  editável e em branco para o usuário preencher manualmente, e segue obrigatório — a inclusão
  só é aceita depois de preenchido. Município e UF continuam vindo do CEP e permanecem não
  editáveis.
- O que acontece quando a API recebe um valor de texto acima do tamanho máximo do campo,
  apesar de a tela limitar a digitação? O salvamento é recusado pela validação da própria API
  — o limite é aplicado nos dois pontos (FR-008, FR-008a).
- O que acontece quando dois clientes têm nomes que diferem apenas por acento ou por caixa
  ("Ávila" e "avila")? Ambos aparecem na listagem em posições adjacentes, pois a ordenação
  alfabética ignora acentuação e maiúsculas/minúsculas (FR-041a).
- O que acontece quando um endereço validado na inclusão deixa de ser válido até o
  salvamento (CEP removido do serviço oficial de CEP ou serviço indisponível na
  revalidação)? O
  salvamento é recusado, nenhum cliente é registrado e o sistema indica qual endereço
  falhou, para o usuário removê-lo ou tentar novamente — a revalidação da API prevalece
  sobre a validação feita na tela.
- O que acontece quando o usuário pede uma página da listagem além da última? O sistema
  apresenta uma listagem vazia, informando o total de clientes encontrados.
- O que acontece quando a busca por nome é feita com acentuação diferente da cadastrada
  (`Jose` para "José")? O cliente é encontrado — a busca ignora acentuação.
- O que acontece quando o usuário busca por um trecho de documento com pontuação
  (`456.789`)? O sistema compara o trecho com o documento normalizado (sem pontuação),
  desconsiderando a pontuação digitada.
- O que acontece quando o usuário aciona salvar duas vezes seguidas rapidamente? Apenas um
  cliente é registrado.

## Requisitos *(obrigatório)*

### Requisitos Funcionais

#### Cadastro do cliente

- **FR-001**: O sistema DEVE oferecer uma tela web para o cadastro de um novo cliente com
  os dados: tipo de pessoa, nome, documento, e-mail e data de nascimento/fundação.
- **FR-001a**: O sistema DEVE permitir que o usuário escolha na tela o tipo de pessoa do
  cliente, entre **pessoa física** e **pessoa jurídica**, apresentando "pessoa física"
  pré-selecionada na abertura da tela. O tipo de pessoa nunca fica em branco e, portanto,
  nunca é sinalizado como campo obrigatório não preenchido.
- **FR-001b**: O sistema DEVE adaptar ao tipo de pessoa escolhido os rótulos e a validação
  dos campos dependentes do tipo, mantendo um único campo de nome, um único campo de
  documento e um único campo de data:
  - pessoa física: "Nome completo", "CPF" e "Data de nascimento";
  - pessoa jurídica: "Razão social", "CNPJ" e "Data de fundação".
  Nome fantasia NÃO faz parte desta feature.
- **FR-001c**: Quando o usuário trocar o tipo de pessoa após preencher o documento, o
  sistema DEVE preservar o valor digitado e passar a validá-lo conforme o novo tipo,
  sinalizando o campo ao salvar caso o valor não seja compatível.
- **FR-002**: O sistema DEVE exigir nome, documento e e-mail como dados obrigatórios, e
  DEVE tratar a data de nascimento/fundação como dado opcional, para os dois tipos de
  pessoa.
- **FR-003**: O sistema DEVE recusar o cadastro quando o documento informado não for
  estruturalmente válido para o tipo de pessoa escolhido: CPF para pessoa física e CNPJ
  para pessoa jurídica, em ambos os casos conferindo a quantidade de caracteres e os
  dígitos verificadores.
- **FR-003a**: O sistema DEVE aceitar o CNPJ tanto no formato numérico tradicional quanto
  no formato alfanumérico da Receita Federal: 14 caracteres, admitindo letras e dígitos nas
  12 primeiras posições e exigindo que os 2 dígitos verificadores finais sejam numéricos. Em
  ambos os formatos, o sistema DEVE validar os dígitos verificadores e recusar o cadastro
  quando não conferirem.
- **FR-003b**: O sistema DEVE recusar o cadastro quando o documento de um cliente pessoa
  física contiver letras, pois o CPF admite apenas dígitos.
- **FR-004**: O sistema DEVE garantir que não existam dois clientes com o mesmo documento,
  comparando os documentos pela sua forma normalizada, independentemente da formatação
  informada e do tipo de pessoa.
- **FR-004a**: O sistema DEVE armazenar o documento em forma normalizada — sem pontuação e
  com as letras em maiúsculas — e DEVE tratar a verificação de unicidade e a busca como
  insensíveis à pontuação e a diferenças entre maiúsculas e minúsculas.
- **FR-005**: O sistema DEVE recusar o cadastro quando o e-mail não estiver em formato
  válido.
- **FR-006**: O sistema DEVE recusar o cadastro quando a data de nascimento/fundação
  informada for posterior à data atual.
- **FR-007**: O sistema DEVE tratar o nome informado apenas com espaços em branco
  como não preenchido.
- **FR-008**: O sistema DEVE limitar o nome ao tamanho máximo do campo (200 caracteres): a
  tela DEVE impedir a digitação além desse limite **e** a API DEVE validar o limite,
  recusando o cadastro quando receber um nome acima dele.
- **FR-008a**: O sistema DEVE limitar os demais campos de texto livre ao tamanho máximo do
  campo — e-mail (254 caracteres); logradouro, complemento e bairro (100 caracteres cada); e
  número do endereço (10 caracteres) — aplicando o limite nos dois pontos: a tela impede a
  digitação além do limite **e** a API valida o limite, recusando valores acima dele.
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
  estiver em formato válido. Um número é válido quando, desconsiderada toda a formatação
  (pontuação e espaços), restarem **10 ou 11 dígitos**, sendo os **2 primeiros o DDD**, que
  DEVE estar **entre 11 e 99**. Qualquer outro comprimento ou um DDD fora dessa faixa torna
  o número inválido. O DDD NÃO é conferido contra a lista de DDDs efetivamente em uso no
  país — a validação é de faixa, não de existência.
- **FR-023a**: O sistema DEVE armazenar o número de telefone contendo apenas os dígitos,
  sem a formatação digitada pelo usuário, e DEVE aplicar a regra de telefone repetido
  (FR-024) sobre essa forma normalizada.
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
  ser obtido automaticamente na validação do endereço contra o serviço oficial de consulta
  de CEP feita no momento da inclusão (FR-040a). Quando o CEP existir no serviço oficial de
  consulta de CEP mas a resposta vier **sem o código IBGE do município**, o sistema DEVE
  recusar o endereço com o mesmo tratamento de indisponibilidade de fonte oficial previsto no
  FR-038 — na inclusão, o endereço não entra na lista; na revalidação do salvamento
  (FR-040c), o salvamento é recusado —, nunca registrando o endereço sem o código IBGE. O
  código IBGE é dado interno do registro e NÃO DEVE ser exibido ao
  usuário em nenhuma tela, nem no preenchimento nem na visualização do cliente.
- **FR-032a**: O sistema DEVE tratar o **serviço oficial de consulta de CEP como única fonte
  dos dados de endereço** — logradouro, bairro, município, UF e código IBGE do município —,
  obtendo o código IBGE da mesma resposta que confirma o CEP. NÃO DEVE existir consulta a
  nenhuma outra fonte oficial (em particular, não há consulta à API do IBGE) para obter ou
  conferir esses dados.
- **FR-033**: O sistema DEVE permitir indicar que um endereço não possui número, caso em
  que o número deixa de ser exigido.
- **FR-034**: O sistema DEVE recusar a inclusão do endereço na lista quando o CEP informado
  não existir na base do serviço oficial de consulta de CEP.
- **FR-035**: *(removido na sessão de esclarecimentos de 2026-12-20 — não há mais consulta à
  API do IBGE nem verificação da existência do par município/UF contra ela; o serviço oficial
  de consulta de CEP é a única fonte desses dados, conforme FR-032a. O identificador é
  mantido sem renumeração para preservar a rastreabilidade dos artefatos derivados.)*
- **FR-036**: A API DEVE recusar o salvamento quando o município, a UF **ou o código IBGE do
  município** recebidos divergirem dos devolvidos pelo serviço oficial de consulta de CEP
  para aquele CEP, como parte da revalidação prevista no FR-040c. Como a tela não permite
  editar município e UF (FR-037a) e o código IBGE nunca é informado pelo usuário (FR-032),
  essa divergência não pode ser produzida pelo preenchimento normal: a verificação existe
  como garantia da borda contra dados adulterados ou envelhecidos entre a inclusão e o
  salvamento, e é tratada como **dado inválido**, não como indisponibilidade de fonte.
- **FR-037**: O sistema DEVE apresentar ao usuário, a partir do CEP informado, o
  logradouro, o bairro, o município e a UF obtidos da fonte oficial, para conferência, no
  momento da validação da inclusão do endereço.
- **FR-037a**: O sistema DEVE preencher o município e a UF exclusivamente a partir do CEP
  confirmado na fonte oficial e DEVE apresentá-los em modo somente leitura. O usuário NÃO
  DEVE conseguir editar esses dois campos em nenhum momento; para alterá-los, é preciso
  informar outro CEP. Por não serem editáveis, município e UF nunca são sinalizados como
  campos inválidos no preenchimento da tela.
- **FR-037b**: Quando a fonte oficial de CEP devolver o logradouro e/ou o bairro **vazios**
  — situação própria do CEP geral de localidade —, o sistema NÃO DEVE recusar o endereço por
  esse motivo. O sistema DEVE apresentar o campo correspondente editável e em branco, para
  que o usuário o preencha manualmente, mantendo logradouro e bairro como dados
  obrigatórios do endereço (FR-032): a inclusão do endereço na lista DEVE ser recusada
  enquanto o campo permanecer vazio, com o campo sinalizado em vermelho. Município e UF NÃO
  são afetados por essa regra: continuam vindo exclusivamente do CEP e em modo somente
  leitura (FR-037a). Quando a fonte oficial devolver logradouro e bairro preenchidos, eles
  permanecem apenas para conferência, conforme FR-037.
- **FR-038**: O sistema DEVE informar a indisponibilidade quando não for possível consultar
  o serviço oficial de consulta de CEP, sem registrar endereço não confirmado: na inclusão, o
  endereço NÃO DEVE ser incluído na lista; na revalidação do salvamento (FR-040c), o
  salvamento DEVE ser recusado. O serviço oficial é considerado indisponível quando não
  responde dentro de 5
  segundos — esse timeout é o **único** limite que define indisponibilidade. Recebe o mesmo
  tratamento a resposta que confirma o CEP mas vem sem o código IBGE do município
  (FR-032). A meta de 2
  segundos para a conferência do CEP (SC-005) é alvo desejável de experiência e NÃO DEVE ser
  usada como critério de recusa: uma resposta que chegue entre 2 e 5 segundos é aceita
  normalmente.
- **FR-039**: O sistema DEVE validar o formato do CEP antes de consultar a fonte oficial, e
  DEVE sinalizar o campo sem realizar a consulta quando o formato for inválido.
- **FR-040**: Usuários DEVEM conseguir remover, antes de salvar, um endereço adicionado por
  engano.
- **FR-040a**: O sistema DEVE validar cada endereço contra o serviço oficial de consulta de
  CEP no momento em
  que o usuário o inclui na tela, antes de salvar o cliente. O endereço que falhar na
  validação NÃO DEVE ser incluído na lista, e o sistema DEVE exibir o motivo da recusa
  junto ao campo correspondente; os endereços já incluídos e o restante do cadastro NÃO
  DEVEM ser afetados pela recusa.
- **FR-040b**: Ao salvar o cliente, o sistema DEVE enviar apenas os endereços já validados
  na inclusão.
- **FR-040c**: A API DEVE revalidar todos os endereços recebidos contra o serviço oficial de
  consulta de CEP
  no momento do salvamento, sendo essa revalidação a fonte da verdade. Se algum endereço
  falhar nessa revalidação, a API DEVE recusar o salvamento sem registrar o cliente, e o
  sistema DEVE indicar ao usuário qual endereço falhou e o motivo, preservando os dados na
  tela para que o usuário remova aquele endereço ou tente salvar novamente.

#### Consulta

- **FR-041**: Usuários DEVEM conseguir listar, de forma paginada, todos os clientes
  cadastrados, ordenados alfabeticamente por nome, com 20 clientes por página
  como tamanho padrão de página.
- **FR-041a**: O sistema DEVE ordenar a listagem pelo nome do cliente **ignorando a
  acentuação e as diferenças entre maiúsculas e minúsculas** — ou seja, a comparação de
  ordenação é feita sobre o nome sem acentos e em caixa única, de modo que "Ávila", "avila" e
  "AVILA" ocupem posições adjacentes e o resultado não dependa da configuração de
  ordenação (collation) do banco de dados. Esse critério vale tanto para a listagem completa
  quanto para a listagem de resultados de busca.
- **FR-042**: O sistema DEVE oferecer um único campo de busca que aplica o texto digitado
  simultaneamente ao nome e ao documento do cliente, apresentando a união dos resultados:
  são apresentados todos os clientes cujo nome contém o texto digitado e todos os clientes
  cujo documento contém o texto digitado. O sistema NÃO DEVE tentar deduzir se o texto
  digitado é um nome ou um documento.
- **FR-042a**: O sistema DEVE tratar a busca por nome como correspondência parcial,
  desconsiderando diferenças de maiúsculas, minúsculas e acentuação.
- **FR-043**: O sistema DEVE tratar a busca por documento como correspondência parcial
  sobre o documento normalizado, aceitando tanto CPF quanto CNPJ, com ou sem pontuação e em
  qualquer caixa — tanto o documento completo quanto um trecho dele localizam o cliente.
- **FR-044**: O sistema DEVE informar, junto da listagem, o total de clientes que atendem
  ao critério de busca, para permitir a navegação entre páginas.
- **FR-045**: Usuários DEVEM conseguir abrir um cliente da listagem e visualizar todos os
  seus dados, incluindo o tipo de pessoa, o documento e a lista completa de endereços e de
  telefones.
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

- **Cliente**: pessoa física ou jurídica registrada na base, raiz do agregado. Possui
  identificador único e imutável, tipo de pessoa (física ou jurídica), nome (nome completo
  da pessoa física ou razão social da pessoa jurídica), documento (CPF para pessoa física
  ou CNPJ para pessoa jurídica — único na base, armazenado em forma normalizada), e-mail,
  data de nascimento/fundação
  (opcional), a data/hora de criação e a data/hora da última alteração (vazia até a
  primeira alteração). Pode ter vários endereços e vários telefones. Nesta feature, um
  cliente, uma vez cadastrado, não é alterado nem removido pelos fluxos desta spec;
  ainda assim, o campo de última alteração existe desde já por se tratar de dado do
  agregado como um todo — inclusão, alteração ou remoção de um endereço ou de um
  telefone é tratada como alteração do cliente (ver FR-010a).
- **Endereço**: localização associada a um cliente, confirmada contra o serviço oficial de
  consulta de CEP no
  momento em que é incluído na tela e revalidada pela API no salvamento. Composto por CEP,
  logradouro e bairro (trazidos do CEP quando a fonte oficial os devolve preenchidos e
  informados manualmente pelo usuário quando vierem vazios — ver FR-037b), número (ou a
  indicação de que não possui número), complemento (opcional),
  município e UF (estes dois preenchidos a partir do CEP e não editáveis pelo
  usuário — ver FR-037a) e o código IBGE do município (obtido na mesma resposta do serviço
  oficial de consulta de CEP, não informado pelo usuário e não exibido na interface).
  Exatamente um endereço do cliente é o
  principal. Não possui data de criação ou de alteração própria — pertence ao agregado
  do Cliente.
- **Telefone**: número de contato associado a um cliente, armazenado apenas com os dígitos
  (10 ou 11, iniciados por um DDD entre 11 e 99 — ver FR-023). Exatamente um telefone do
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
  10.000 clientes cadastrados na base. *(Meta de desempenho — **fora da verificação
  automatizada desta feature**; ver nota abaixo.)*
- **SC-005**: a conferência do endereço a partir do CEP é apresentada ao usuário, no
  momento da inclusão do endereço, em menos de 2 segundos em 95% das vezes. *(Meta desejável
  de experiência, não critério de recusa: a indisponibilidade da fonte oficial é definida
  exclusivamente pelo timeout de 5 segundos do FR-038, de modo que uma resposta entre 2 e 5
  segundos é aceita. **Fora da verificação automatizada desta feature**.)*
- **SC-006**: 100% das tentativas de cadastrar um cliente com documento já existente são
  recusadas — ao final de um teste com 1.000 cadastros concorrentes do mesmo documento,
  existe exatamente um cliente na base.
- **SC-006a**: 100% dos CNPJ aceitos pelo sistema passam na validação de dígitos
  verificadores nos dois formatos, verificado por um conjunto de teste que contém CNPJ
  numéricos e alfanuméricos válidos e inválidos.
- **SC-007**: 100% dos endereços registrados na base correspondem a um CEP existente no
  serviço oficial de consulta de CEP, com município, UF e código IBGE iguais aos devolvidos
  por esse serviço para aquele CEP e com o código IBGE sempre preenchido, verificado por
  auditoria da base.
- **SC-008**: 100% dos clientes que possuem ao menos um endereço têm exatamente um
  endereço principal, e o mesmo vale para telefones, verificado por auditoria da base.
- **SC-009**: um usuário localiza um cliente específico por nome ou documento em menos de 30
  segundos a partir da tela de consulta.
- **SC-010**: o sistema atende 100 usuários usando o cadastro e a consulta simultaneamente
  sem degradação perceptível no tempo de resposta. *(Meta de capacidade, de caráter
  qualitativo — **fora da verificação automatizada desta feature**; ver nota abaixo.)*

**Nota sobre os critérios de desempenho (SC-004, SC-005 e SC-010)**: por decisão explícita,
esses três critérios **não** fazem parte da verificação automatizada desta feature — não há
teste de carga, benchmark nem teste de concorrência entre os entregáveis. Eles permanecem
registrados como metas de desempenho a serem medidas em uma iniciativa posterior, quando
serão convertidos em limites numéricos verificáveis (por exemplo, p95/p99 sob carga
definida). Nenhuma recusa funcional do sistema depende deles. Os demais critérios de sucesso
permanecem verificáveis nesta feature.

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
- **Obrigatoriedade**: a descrição enumerou nome, documento e e-mail como os únicos dados
  obrigatórios. Assume-se, portanto, que é possível cadastrar um cliente **sem nenhum
  endereço e sem nenhum telefone**. A exigência de "um deles marcado como principal" é
  interpretada como condicional: vale quando houver ao menos um item na lista.
- **Tipo de pessoa**: o cadastro atende pessoas físicas e jurídicas, com o tipo escolhido
  na tela (FR-001a). O tipo determina o documento exigido (CPF ou CNPJ) e os rótulos do
  nome e da data (FR-001b). Os demais dados — e-mail, endereços, telefones e aplicativos de
  mensagem — são idênticos nos dois tipos, sem campos adicionais para pessoa jurídica
  (nome fantasia, inscrição estadual, porte e ramo de atividade não fazem parte desta
  feature). Como editar está fora do escopo, o tipo de pessoa é definido no cadastro e não
  muda depois de salvo.
- **Validação do documento** é estrutural (quantidade de caracteres e dígitos
  verificadores). Não há consulta à Receita Federal para confirmar a existência do CPF ou do
  CNPJ nem sua situação cadastral. O formato alfanumérico do CNPJ é aceito conforme o
  padrão da Receita Federal descrito no FR-003a (12 primeiras posições alfanuméricas,
  dígitos verificadores numéricos).
- **Validação do e-mail** é de formato. Não há envio de mensagem de confirmação nem
  verificação de que a caixa postal existe.
- **Fonte oficial**: o **serviço oficial de consulta de CEP é a única fonte externa** desta
  feature e a única fonte dos dados de endereço — logradouro, bairro, município, UF e código
  IBGE do município vêm todos da mesma resposta (FR-032a). Não há consulta à API do IBGE: a
  descrição original mencionava "município/UF do IBGE", mas por decisão explícita de
  2026-12-20 essa segunda dependência foi eliminada. O serviço de CEP é tratado
  como dependência externa obrigatória. Como a descrição afirma que "o endereço deve ser
  válido conforme fontes oficiais", assume-se que um endereço **não confirmado nunca é
  gravado** — se a fonte estiver indisponível, a operação é recusada com a orientação de
  tentar novamente, em vez de ser aceita como não verificada.
- **Momento da validação do endereço**: a validação ocorre em dois momentos. Na tela, cada
  endereço é validado quando o usuário o inclui na lista (FR-040a), de modo que o erro é
  corrigido na hora e isolado àquele endereço, sem comprometer o restante do preenchimento;
  no salvamento, a API revalida todos os endereços recebidos contra o serviço oficial de
  consulta de CEP (FR-040c) e é a fonte da
  verdade, pois a validação feita na tela pode ter envelhecido entre a inclusão e o
  salvamento. A validação da tela é, portanto, conveniência de usabilidade, e não a
  garantia do invariante.
- **Unicidade**: apenas o documento (CPF ou CNPJ) é único na base, em um mesmo espaço de
  unicidade para os dois tipos de pessoa — não há risco de colisão entre tipos, pois CPF tem
  11 caracteres e CNPJ tem 14. E-mail e telefone podem se repetir entre
  clientes (casos reais: familiares que compartilham contato; filiais que compartilham
  central de atendimento).
- **Busca**: o campo único de busca aplica o texto digitado ao nome e ao documento ao mesmo
  tempo, por correspondência parcial, e apresenta a união dos resultados (FR-042). Não há
  detecção automática do tipo de texto digitado — decisão tomada porque o CNPJ alfanumérico
  contém letras e qualquer heurística de detecção poderia esconder clientes existentes.
- **Campos do endereço** (CEP, logradouro, número, complemento, bairro, município, UF)
  seguem o padrão usual de endereçamento brasileiro; a descrição citou explicitamente
  apenas CEP, município e UF. O CEP é o único campo de endereço que dispara a consulta ao
  serviço oficial; município, UF e código IBGE são **derivados** do CEP e não editáveis
  (FR-037a, FR-032), de modo
  que a tela não tem como produzir divergência entre eles e o CEP — a verificação de
  divergência (FR-036) atua apenas na revalidação da API. Logradouro e bairro vêm do CEP
  quando a fonte oficial os devolve preenchidos, mas, como o CEP geral de localidade os
  devolve vazios, assume-se que o usuário pode preenchê-los manualmente nesse caso
  (FR-037b) — eles não são, portanto, estritamente derivados do CEP como município e UF.
- **Formato do telefone**: assume-se número brasileiro, fixo ou móvel, com DDD — 10 dígitos
  para fixo e 11 para móvel, com DDD entre 11 e 99 (FR-023). A validação do DDD é de faixa
  numérica, e não de existência: não se mantém nesta feature uma lista dos DDDs em uso no
  país, para evitar uma tabela que envelhece sem dono. Código de país e ramal não fazem
  parte desta feature.
- A **data de nascimento/fundação** é opcional por não constar na lista de campos
  obrigatórios da descrição. É um único campo no registro do cliente, apenas rotulado
  conforme o tipo de pessoa, e a regra de não aceitar data futura vale para os dois tipos.
- Não há importação em massa, exportação de relatórios, integração com CRM nem histórico
  de alterações nesta feature.
- **Desempenho**: as metas de desempenho e capacidade (SC-004, SC-005 e SC-010) ficam fora
  da verificação automatizada desta feature, conforme a nota em "Critérios de Sucesso".
  Assume-se que o dimensionamento adequado (índices de busca, por exemplo) é feito no
  desenho, mas nenhum teste de carga, benchmark ou teste de concorrência é entregue aqui.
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
