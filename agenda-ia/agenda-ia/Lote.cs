using Anthropic;
using Anthropic.Models.Messages;
using Anthropic.Models.Messages.Batches;

namespace agenda_ia;

/// <summary>Envia várias listas ao categorizador de uma vez pela Batch API, pela metade do preço.</summary>
static class Lote
{
	static readonly Dictionary<string, string[]> Listas = new()
	{
		["cafe-da-manha"] = ["Pão francês", "Manteiga", "Café"],
		["churrasco"] = ["Picanha", "Cerveja", "Carvão"],
		["feira"] = ["Banana", "Alface", "Tomate"],
	};

	public static async Task ExecutarAsync(AnthropicClient client, string? id)
	{
		MessageBatch lote;
		if (id is null)
		{
			lote = await client.Messages.Batches.Create(new BatchCreateParams
			{
				Requests = Listas.Select(lista => new Request
				{
					CustomID = lista.Key, // identifica o resultado, que pode voltar em outra ordem
					Params = new()
					{
						Model = Custos.Modelo,
						MaxTokens = 4000,
						System = Categorizador.Sistema,
						OutputConfig = Categorizador.Saida,
						Messages = [Categorizador.CriarMensagem(lista.Value)],
					},
				}).ToList(),
			});
			Console.WriteLine($"Lote enviado: {lote.ID}");
			Console.WriteLine($"Pode levar de minutos a 24 horas. Se fechar o programa, retome com: dotnet run -- lote {lote.ID}");
		}
		else
		{
			lote = await client.Messages.Batches.Retrieve(id);
		}

		while (lote.ProcessingStatus != "ended")
		{
			Console.WriteLine($"  {DateTime.Now:HH:mm:ss} processando...");
			await Task.Delay(TimeSpan.FromSeconds(15));
			lote = await client.Messages.Batches.Retrieve(lote.ID);
		}

		decimal total = 0;
		await foreach (var item in client.Messages.Batches.ResultsStreaming(lote.ID))
		{
			// Um item com erro não derruba os outros.
			if (item.Result.TryPickSucceeded(out var sucesso))
			{
				total += Custos.Mostrar(item.CustomID, sucesso.Message.Usage, emLote: true);
				try
				{
					Categorizador.Imprimir(Categorizador.LerResposta(sucesso.Message));
				}
				catch (RespostaInvalidaException e)
				{
					Console.WriteLine($"  {e.Message}");
				}
			}
			else if (item.Result.TryPickErrored(out var falha))
				Console.WriteLine($"[{item.CustomID}] erro: {falha.Error.Error.Type.Raw()}");
			else
				Console.WriteLine($"[{item.CustomID}] cancelado ou expirado");
		}
		Console.WriteLine($"Custo total estimado do lote: US$ {total:F6}");
	}
}
