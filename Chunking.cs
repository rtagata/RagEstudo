namespace RagEstudo;

// ============================================================
// PASSO 1 - RAG BASICO
// Documento vira trechos por frase inteira, com a ultima
// frase do trecho anterior repetida como sobreposicao.
// ============================================================
public static class Chunking
{
    // Quebra o documento em trechos por frase inteira, com sobreposicao.
    public static List<string> DividirEmTrechos(string documento, int tamanhoMaximo)
    {
        var frases = documento
            .Split(['.', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(f => f + ".")
            .ToList();

        var trechos = new List<string>();
        var atual = new List<string>();

        foreach (var frase in frases)
        {
            var tamanhoAtual = string.Join(" ", atual).Length;

            if (tamanhoAtual + frase.Length + 1 > tamanhoMaximo && atual.Count > 0)
            {
                trechos.Add(string.Join(" ", atual));
                atual = [atual[^1], frase];
            }
            else
            {
                atual.Add(frase);
            }
        }

        if (atual.Count > 0)
            trechos.Add(string.Join(" ", atual));

        return trechos;
    }
}