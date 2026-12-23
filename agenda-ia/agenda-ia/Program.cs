using System.Text;
using Anthropic;
using Anthropic.Exceptions;
using Microsoft.Extensions.Configuration;
using agenda_ia;

Console.OutputEncoding = Encoding.UTF8;

string? chave = new ConfigurationBuilder().AddUserSecrets<Program>().Build()["ANTHROPIC_API_KEY"];
if (!string.IsNullOrWhiteSpace(chave))
	Environment.SetEnvironmentVariable("ANTHROPIC_API_KEY", chave);

var client = new AnthropicClient { MaxRetries = 4, Timeout = TimeSpan.FromMinutes(2) };

string comando = args.FirstOrDefault() ?? "";
string[] resto = args.Skip(1).ToArray();

try
{
	switch (comando)
	{
		case "categorizar":
			await Categorizador.ExecutarAsync(client, resto);
			break;
		case "horarios":
			await Agenda.ExecutarAsync(client, string.Join(' ', resto));
			break;
		case "lote":
			await Lote.ExecutarAsync(client, resto.FirstOrDefault());
			break;
		default:
			Console.WriteLine("""
				Uso:
				  dotnet run -- categorizar [item1 item2 ...]
				  dotnet run -- horarios [pergunta]
				  dotnet run -- lote [id de um lote já enviado]
				""");
			break;
	}
	return 0;
}
catch (AnthropicUnauthorizedException)
{
	Console.Error.WriteLine("Credencial ausente ou inválida (401). Confira a chave salva com `dotnet user-secrets`.");
}
catch (AnthropicRateLimitException)
{
	Console.Error.WriteLine("Limite de uso atingido (429), mesmo após as novas tentativas. Aguarde e tente de novo.");
}
catch (AnthropicApiException e)
{
	Console.Error.WriteLine($"A API respondeu com o erro {(int)e.StatusCode}: {e.Message}");
}
catch (AnthropicIOException e)
{
	Console.Error.WriteLine($"Não foi possível acessar o servidor: {e.InnerException?.Message ?? e.Message}");
}
catch (TaskCanceledException)
{
	Console.Error.WriteLine("A API demorou demais para responder (timeout).");
}
catch (RespostaInvalidaException e)
{
	Console.Error.WriteLine(e.Message);
}
return 1;
