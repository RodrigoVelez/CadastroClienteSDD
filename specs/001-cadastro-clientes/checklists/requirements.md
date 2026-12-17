# Checklist de Qualidade da Especificação: Cadastro de Clientes

**Objetivo**: validar a completude e a qualidade da especificação antes de avançar para o planejamento
**Criado em**: 2026-12-16
**Feature**: [spec.md](../spec.md)

## Qualidade do Conteúdo

- [x] Sem detalhes de implementação (linguagens, frameworks, APIs)
- [x] Focado em valor para o usuário e necessidades de negócio
- [x] Escrito para stakeholders não técnicos
- [x] Todas as seções obrigatórias preenchidas

## Completude dos Requisitos

- [x] Nenhum marcador [NEEDS CLARIFICATION] remanescente
- [x] Requisitos testáveis e não ambíguos
- [x] Critérios de sucesso mensuráveis
- [x] Critérios de sucesso independentes de tecnologia (sem detalhes de implementação)
- [x] Todos os cenários de aceite definidos
- [x] Casos de borda identificados
- [x] Escopo claramente delimitado
- [x] Dependências e premissas identificadas

## Prontidão da Feature

- [x] Todos os requisitos funcionais possuem critérios de aceite claros
- [x] Os cenários de usuário cobrem os fluxos principais
- [x] A feature atende aos resultados mensuráveis definidos nos Critérios de Sucesso
- [x] Nenhum detalhe de implementação vazou para a especificação

## Notas

Validação executada em 2026-12-16 sobre a spec reescrita a partir da descrição completa da
feature. Todos os 16 itens aprovados. Ajustes aplicados durante a validação:

- **Testabilidade**: FR-008 passou a fixar 200 caracteres como tamanho máximo do nome
  (antes "tamanho máximo" indefinido). FR-015 explicitou que todos os campos com problema
  são sinalizados de uma vez. FR-025 explicitou que um telefone admite mais de um
  aplicativo de mensagem e também nenhum.
- **Delimitação de escopo**: a seção Premissas registra que, como editar está fora do
  escopo, endereços e telefones só podem ser adicionados/removidos **durante o
  preenchimento do cadastro**, antes de salvar.

### Pontos de atenção para `/speckit-clarify` ou `/speckit-plan`

Três decisões foram assumidas por não constarem na descrição da feature. Todas estão na
seção Premissas da spec e devem ser confirmadas:

1. **Endereço e telefone são opcionais.** A descrição listou apenas nome, CPF e e-mail como
   obrigatórios, então a spec permite cadastrar cliente sem nenhum endereço e sem nenhum
   telefone, e a exigência de "um marcado como principal" vale só quando houver ao menos um
   item (FR-019, FR-020, FR-028, FR-029). Se a intenção era exigir ao menos um endereço e
   um telefone, esses requisitos mudam.
2. **Fonte oficial indisponível bloqueia o cadastro** (FR-038). Lido literalmente de "o
   endereço deve ser válido conforme fontes oficiais": endereço não confirmado nunca é
   gravado. A alternativa — gravar marcado como "não verificado" e conferir depois — não
   foi adotada.
3. **Campos do endereço**: a descrição citou apenas CEP, município e UF. A spec assume o
   conjunto usual brasileiro (CEP, logradouro, número, complemento, bairro, município, UF),
   com complemento opcional e a opção "sem número" (FR-032, FR-033).

A sinalização visual exigida ("borda avermelhada" e mensagem por campo, FR-013 e FR-014) e a
interface web foram mantidas como requisitos de produto por constarem explicitamente na
descrição da feature, não como detalhe de implementação — nenhuma tecnologia de front-end é
mencionada na spec.
