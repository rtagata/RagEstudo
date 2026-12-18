namespace RagEstudo;

// ============================================================
// PASSO 3 - INGESTAO DE PAGINA WEB
// Pagina da Wikipedia sobre RAG: baixa, limpa, quebra em
// trechos, indexa com a URL como fonte e responde citando
// a pagina. Mesmo fluxo do PDF, so muda o coletor.
// ============================================================
public static class Passo3Web
{
    private const string Url =
        "https://pt.wikipedia.org/wiki/Gera%C3%A7%C3%A3o_aumentada_de_recupera%C3%A7%C3%A3o";

    private const string Sistema = """
        Voce e um assistente que responde perguntas usando SOMENTE os trechos de contexto fornecidos.
        Responda em portugues brasileiro, direto, em no maximo 3 linhas.
        Cite a fonte no final da resposta, no formato [fonte].
        Se a resposta nao estiver nos trechos, responda exatamente: Nao encontrei essa informacao nos documentos.
        Nunca invente informacao fora dos trechos.
        """;

    // Roda o passo: extrai a pagina, indexa os trechos no Qdrant e pergunta.
    public static async Task ExecutarAsync(
        HttpClient http, OllamaEmbeddings embeddings, BancoVetorial banco, OllamaChat chat)
    {
        Console.WriteLine();
        Console.WriteLine("=== Passo 3: ingestao de pagina web ===");

        var texto = await ExtratorWeb.ExtrairTextoAsync(http, Url);
        Console.WriteLine($"Texto limpo extraido: {texto.Length} caracteres.");

        var trechos = Chunking.DividirEmTrechos(texto, tamanhoMaximo: 500)
            .Take(40)
            .ToList();

        await banco.RecriarColecaoAsync(1024);

        for (var i = 0; i < trechos.Count; i++)
        {
            var vetor = await embeddings.GerarAsync($"search_document: {trechos[i]}");
            await banco.IndexarAsync(i + 1, vetor, trechos[i], Url);
        }

        Console.WriteLine($"{trechos.Count} trechos indexados da pagina.");

        await PerguntarAsync(embeddings, banco, chat,
            "o que e geracao aumentada de recuperacao, o RAG?");
        await PerguntarAsync(embeddings, banco, chat,
            "para que serve o RAG, qual problema ele resolve?");
    }

    // Busca os trechos mais parecidos com a pergunta e manda o LLM responder so com eles.
    private static async Task PerguntarAsync(
        OllamaEmbeddings embeddings, BancoVetorial banco, OllamaChat chat, string pergunta)
    {
        var vetorPergunta = await embeddings.GerarAsync($"search_query: {pergunta}");
        var trechos = await banco.BuscarAsync(vetorPergunta, 3);

        var contexto = string.Join("\n\n",
            trechos.Select(t => $"[{t.Fonte}] {t.Texto}"));

        var prompt = $"""
            Trechos de contexto:
            {contexto}

            Pergunta: {pergunta}
            """;

        var resposta = await chat.PerguntarAsync(Sistema, prompt);

        Console.WriteLine();
        Console.WriteLine($"Pergunta: {pergunta}");
        Console.WriteLine($"Resposta: {resposta}");
    }
}