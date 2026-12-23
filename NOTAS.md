# Dia 1: ciclo de tool use

## O que é uma ferramenta para o modelo?

Ele recebe o nome, a descrição e os parâmetros que ela aceita. A descrição é o que mais ajuda ele a decidir quando usar. Ele não sabe o código que tem dentro dela e nem executa ela.

## O ciclo, passo a passo

1. Primeira chamada com a pergunta do usuário. Ex.: "Quais horários eu tenho disponíveis amanhã? Se precisar, tenho uma ferramenta que você pode usar para verificar isso."
2. Retorno do modelo: "Chame a sua ferramenta passando os parâmetros necessários para retornar os horários de amanhã" (`stop_reason: tool_use`).
3. Meu código executa a ferramenta, que retorna: 09, 12 e 13.
4. Manda tudo de novo, pois a API não tem memória: a pergunta, o pedido do modelo e o resultado da ferramenta.
5. Com base nisso, o modelo responde que temos os horários 09, 12 e 13 (`stop_reason: end_turn`).

## Quem executa a ferramenta e quem decide usá-la?

Quem executa a ferramenta é o C#, e quem decide usá-la é o modelo. Eu fico sabendo pelo retorno da API, que vem com `stop_reason: tool_use`.

## Por que a segunda chamada tem mais tokens de entrada?

Porque ela reenvia a conversa inteira: a pergunta, mais o pedido do modelo, mais o resultado da ferramenta. Por isso a lista de mensagens passa de 1 para 3 itens.

Números de um teste meu com a pergunta "Quais horários estão livres amanhã?":

| Chamada | Entrada | Saída | Custo estimado |
|---|---|---|---|
| 1 (o modelo pede a ferramenta) | 481 tokens | 56 tokens | US$ 0,000076 |
| 2 (o modelo responde) | 580 tokens | 48 tokens | US$ 0,000082 |
| Total | | | US$ 0,000158 |

A entrada subiu 99 tokens de uma chamada para a outra.

## O que acontece se a data vier inválida?

A ferramenta só aceita o formato `AAAA-MM-DD`. Se vier outra coisa, como "amanhã", o C# não consulta a agenda e devolve uma mensagem de erro para o modelo. Ele pode corrigir a data e pedir de novo. O programa não quebra, e tem um limite de 5 chamadas para não ficar em laço.

## O que mais me surpreendeu

Que temos que pensar bem na arquitetura para economizar nos tokens.
