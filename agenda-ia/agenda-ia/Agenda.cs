using System.Globalization;
using System.Text.Json;
using Anthropic;
using Anthropic.Models.Messages;

namespace agenda_ia;

/// <summary>Ciclo de tool use: o modelo pede a ferramenta, o código executa e devolve o resultado.</summary>
static class Agenda
{
	const int MaximoDeVoltas = 5;

	static readonly Tool ConsultarHorariosTool = new()
	{
		Name = "consultar_horarios",
		Description = "Consulta os horários livres da agenda em uma data. Use sempre que precisar saber a disponibilidade de um dia.",
		InputSchema = new()
		{
			Properties = new Dictionary<string, JsonElement>
			{
				["data"] = JsonSerializer.SerializeToElement(new { type = "string", description = "Data no formato AAAA-MM-DD" }),
			},
			Required = ["data"],
		},
	};

	public static async Task ExecutarAsync(AnthropicClient client, string pergunta)
	{
		if (string.IsNullOrWhiteSpace(pergunta))
			pergunta = "Quais horários estão livres amanhã?";
		Console.WriteLine($"Você: {pergunta}");

		var hoje = DateTime.Today.ToString("yyyy-MM-dd (dddd)", CultureInfo.GetCultureInfo("pt-BR"));
		List<MessageParam> mensagens = [new UserMessageParam { Content = pergunta }];
		decimal total = 0;

		for (int volta = 1; volta <= MaximoDeVoltas; volta++)
		{
			// A API não guarda estado: cada chamada reenvia a conversa inteira.
			Message resposta = await client.Messages.Create(new MessageCreateParams
			{
				Model = Custos.Modelo,
				MaxTokens = 4000,
				System = $"Você é o assistente de uma agenda. Hoje é {hoje}. Responda em português, de forma breve.",
				Tools = [ConsultarHorariosTool],
				Messages = mensagens,
			});
			total += Custos.Mostrar($"horarios, chamada {volta}", resposta.Usage);

			if (resposta.StopReason != "tool_use")
			{
				if (resposta.StopReason != "end_turn")
					throw new RespostaInvalidaException($"O modelo não concluiu a resposta (stop_reason: {resposta.StopReason?.Raw()}).");

				Console.WriteLine($"Claude: {string.Concat(resposta.Content.Select(b => b.Value).OfType<TextBlock>().Select(t => t.Text))}");
				Console.WriteLine($"Custo total estimado: US$ {total:F6}");
				return;
			}

			// 1. Devolvemos a resposta do modelo como veio, incluindo o raciocínio e o pedido da ferramenta.
			mensagens.Add(new AssistantMessageParam
			{
				Content = resposta.Content.Select(b => new ContentBlockParam(b.Json)).ToList(),
			});

			// 2. Executamos cada ferramenta pedida. Todos os resultados vão em uma única mensagem.
			List<ContentBlockParam> resultados = [];
			foreach (var pedido in resposta.Content.Select(b => b.Value).OfType<ToolUseBlock>())
			{
				var (conteudo, erro) = ExecutarFerramenta(pedido.Name, pedido.Input);
				Console.WriteLine($"  ferramenta {pedido.Name}({JsonSerializer.Serialize(pedido.Input)}) => {conteudo}");
				resultados.Add(new ToolResultBlockParam { ToolUseID = pedido.ID, Content = conteudo, IsError = erro });
			}
			mensagens.Add(new UserMessageParam { Content = resultados });
		}

		throw new RespostaInvalidaException($"O modelo não chegou a uma resposta em {MaximoDeVoltas} chamadas.");
	}

	// Em caso de erro, o texto volta para o modelo, que pode corrigir o pedido.
	static (string Conteudo, bool Erro) ExecutarFerramenta(string nome, IReadOnlyDictionary<string, JsonElement> entrada)
	{
		if (nome != "consultar_horarios")
			return ($"Ferramenta desconhecida: {nome}", true);

		if (!entrada.TryGetValue("data", out var valor) || valor.ValueKind != JsonValueKind.String
			|| !DateOnly.TryParseExact(valor.GetString(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var data))
			return ("Informe a data no formato AAAA-MM-DD.", true);

		return (JsonSerializer.Serialize(new { data, horarios_livres = ConsultarHorarios(data) }), false);
	}

	// Ferramenta falsa: dados fixos no lugar de uma agenda de verdade.
	static string[] ConsultarHorarios(DateOnly data) => data.DayOfWeek switch
	{
		DayOfWeek.Saturday or DayOfWeek.Sunday => [],
		DayOfWeek.Friday => ["09:00", "10:30"],
		_ => ["09:00", "11:00", "14:30", "16:00"],
	};
}
