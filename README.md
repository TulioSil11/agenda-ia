# Agenda IA

Aplicação de console em C# que usa a API da Anthropic (Claude) para classificar itens em JSON, consultar uma agenda com *tool use* e processar requisições em lote, mostrando os tokens e o custo estimado de cada chamada.

É um projeto de estudo. Parti do curso [Claude e Python: desenvolva assistentes com a API da Anthropic](https://cursos.alura.com.br/course/claude-python-desenvolva-assistentes-api-anthropic), da Alura, e refiz as ideias em .NET, com alguns recursos a mais.

## O que ele faz

- **Categorizador de alimentos:** recebe uma lista de itens e devolve JSON no formato definido por um schema, desserializado em um `record`.
- **Tool use:** o modelo decide quando chamar a ferramenta `consultar_horarios(data)`. O código em C# executa e devolve o resultado. Os horários são fictícios.
- **Custo por chamada:** tokens de entrada, de saída e valor estimado em dólar.
- **Tratamento de erros:** novas tentativas automáticas para falhas passageiras (rede, 429, 5xx) e mensagens claras para as demais.
- **Lote:** várias listas em um único envio pela Batch API, pela metade do preço.

## Exemplo

```text
> dotnet run -- horarios "Quais horários estão livres amanhã?"

Você: Quais horários estão livres amanhã?
[horarios, chamada 1] entrada: 481 tokens | saída: 56 tokens | custo estimado: US$ 0,000076
  ferramenta consultar_horarios({"data":"2026-12-23"}) => {"data":"2026-12-23","horarios_livres":["09:00","11:00","14:30","16:00"]}
[horarios, chamada 2] entrada: 580 tokens | saída: 48 tokens | custo estimado: US$ 0,000082
Claude: Amanhã, quarta-feira (23/12), estão livres os horários: 09:00, 11:00, 14:30 e 16:00.
Custo total estimado: US$ 0,000158
```

São duas chamadas porque o modelo não executa a ferramenta, ele só pede. Como a API não guarda memória, a segunda chamada reenvia a conversa inteira com o resultado.

```mermaid
sequenceDiagram
    participant U as Usuário
    participant C as Código C#
    participant M as Claude
    U->>C: Quais horários estão livres amanhã?
    C->>M: Pergunta + descrição da ferramenta
    M-->>C: Chame consultar_horarios (tool_use)
    C->>C: Executa a ferramenta
    C->>M: Conversa inteira + resultado
    M-->>C: Resposta final (end_turn)
    C-->>U: Horários livres
```

Minhas anotações sobre esse ciclo estão em [NOTAS.md](NOTAS.md).

## Como rodar

Você precisa do [SDK do .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0) e de uma chave da API da Anthropic, com créditos, criada no [Claude Console](https://platform.claude.com/).

```bash
git clone https://github.com/TulioSil11/agenda-ia.git
cd agenda-ia/agenda-ia/agenda-ia
dotnet user-secrets set ANTHROPIC_API_KEY "sua-chave"
```

O `user-secrets` guarda a chave fora da pasta do projeto, então ela não vai para o Git. Se preferir, use a variável de ambiente `ANTHROPIC_API_KEY`.

| Comando | O que faz |
|---|---|
| `dotnet run -- categorizar` | Classifica uma lista de exemplo |
| `dotnet run -- categorizar "Pão de queijo" Alface Notebook` | Classifica os seus itens |
| `dotnet run -- horarios "Tem horário na sexta?"` | Pergunta sobre a agenda |
| `dotnet run -- lote` | Envia três listas em lote (de minutos a 24 horas) |
| `dotnet run -- lote <id>` | Retoma um lote já enviado |

Cada execução consome créditos da API. O modelo usado é o Claude Haiku 5.5.

## Estrutura

| Arquivo | Responsabilidade |
|---|---|
| [Program.cs](agenda-ia/agenda-ia/Program.cs) | Lê o comando, cria o cliente e trata os erros |
| [Categorizador.cs](agenda-ia/agenda-ia/Categorizador.cs) | Prompt, schema e leitura do JSON |
| [Agenda.cs](agenda-ia/agenda-ia/Agenda.cs) | Ciclo de tool use e a ferramenta |
| [Lote.cs](agenda-ia/agenda-ia/Lote.cs) | Envio, espera e leitura do lote |
| [Custos.cs](agenda-ia/agenda-ia/Custos.cs) | Preços e cálculo do custo |
