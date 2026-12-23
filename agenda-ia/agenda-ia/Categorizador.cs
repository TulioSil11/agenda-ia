using System.Text.Json;
using Anthropic;
using Anthropic.Models.Messages;

namespace agenda_ia;

record ItemCategorizado(string Produto, string Categoria);

record Categorizacao(List<ItemCategorizado> Itens);

class RespostaInvalidaException(string mensagem) : Exception(mensagem);

/// <summary>Categorizador de alimentos do curso, com saída em JSON em vez de texto livre.</summary>
static class Categorizador
{
	const string NaoEhAlimento = "Não é alimento";

	static readonly string[] Categorias =
		["Frutas", "Verduras e Legumes", "Carnes", "Laticínios", "Grãos e Massas", "Bebidas", "Doces", NaoEhAlimento];

	static readonly string PromptDeSistema = $"""
		Você é um categorizador de alimentos.
		O usuário envia um produto por linha. Devolva cada produto exatamente uma vez, na mesma ordem e com o mesmo nome.
		Escolha a categoria somente entre estas: {string.Join(", ", Categorias)}.
		Use "{NaoEhAlimento}" para tudo o que não for comida nem bebida.
		""";

	public static async Task ExecutarAsync(AnthropicClient client, string[] itens)
	{
		if (itens.Length == 0)
			itens = ["Maçã", "Queijo minas", "Picanha", "Suco de uva", "Teclado"];

		Message resposta = await client.Messages.Create(new MessageCreateParams
		{
			Model = Custos.Modelo,
			MaxTokens = 4000,
			System = PromptDeSistema,
			OutputConfig = Saida,
			Messages = [CriarMensagem(itens)],
		});

		Custos.Mostrar("categorizar", resposta.Usage);
		Imprimir(LerResposta(resposta));
	}

	public static string Sistema => PromptDeSistema;

	public static UserMessageParam CriarMensagem(IEnumerable<string> itens) =>
		new() { Content = string.Join('\n', itens) };

	// O schema obriga o modelo a responder neste formato; o enum limita as categorias.
	public static OutputConfig Saida { get; } = new()
	{
		Effort = Effort.Low, // tarefa simples: menos raciocínio, menos tokens de saída
		Format = new JsonOutputFormat
		{
			Schema = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>($$"""
				{
				  "type": "object",
				  "properties": {
				    "itens": {
				      "type": "array",
				      "items": {
				        "type": "object",
				        "properties": {
				          "produto": { "type": "string" },
				          "categoria": { "type": "string", "enum": {{JsonSerializer.Serialize(Categorias)}} }
				        },
				        "required": ["produto", "categoria"],
				        "additionalProperties": false
				      }
				    }
				  },
				  "required": ["itens"],
				  "additionalProperties": false
				}
				""")!,
		},
	};

	public static Categorizacao LerResposta(Message resposta)
	{
		// Uma resposta cortada (max_tokens) ou recusada (refusal) pode trazer JSON incompleto.
		if (resposta.StopReason != "end_turn")
			throw new RespostaInvalidaException($"O modelo não concluiu a resposta (stop_reason: {resposta.StopReason?.Raw()}).");

		// O conteúdo pode começar com blocos de raciocínio, então buscamos o de texto.
		string json = resposta.Content.Select(b => b.Value).OfType<TextBlock>().LastOrDefault()?.Text ?? "";
		try
		{
			return JsonSerializer.Deserialize<Categorizacao>(json, JsonSerializerOptions.Web)
				?? throw new RespostaInvalidaException("O modelo devolveu um JSON vazio.");
		}
		catch (JsonException e)
		{
			throw new RespostaInvalidaException($"O modelo devolveu um JSON inválido: {e.Message}");
		}
	}

	public static void Imprimir(Categorizacao resultado)
	{
		foreach (var item in resultado.Itens)
			Console.WriteLine($"  {item.Produto} -> {item.Categoria}");
	}
}
