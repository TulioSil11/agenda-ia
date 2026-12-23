using Anthropic.Models.Messages;

namespace agenda_ia;

/// <summary>Mostra os tokens de cada chamada e estima o custo em dólar.</summary>
static class Custos
{
	public const string Modelo = "claude-haiku-5-5";

	// Preços do Claude Haiku 5.5 em US$ por milhão de tokens (dez/2026).
	// Se trocar o modelo, troque os preços: https://platform.claude.com/docs/en/about-claude/pricing
	const long LimitePromptCurto = 100_000;

	public static decimal Calcular(long entrada, long saida, bool emLote = false)
	{
		var (precoEntrada, precoSaida) = entrada <= LimitePromptCurto ? (0.10m, 0.50m) : (0.50m, 2.50m);
		decimal custo = (entrada * precoEntrada + saida * precoSaida) / 1_000_000m;
		return emLote ? custo / 2 : custo; // a Batch API cobra metade do preço
	}

	public static decimal Mostrar(string chamada, Usage uso, bool emLote = false)
	{
		decimal custo = Calcular(uso.InputTokens, uso.OutputTokens, emLote);
		Console.WriteLine($"[{chamada}] entrada: {uso.InputTokens} tokens | saída: {uso.OutputTokens} tokens | custo estimado: US$ {custo:F6}");
		return custo;
	}
}
