namespace RagEstudo;

// ============================================================
// PASSO 1 - RAG BASICO DE PONTA A PONTA
// Ingestao: documento vira trechos indexados com a fonte.
// Consulta: pergunta busca trechos, trechos viram contexto
// e o LLM responde so com base neles, citando a fonte.
// Sem resposta no contexto, ele diz que nao encontrou.
// ============================================================
public static class Passo1Rag
{
    private const string Fonte = "manual-ajuda.txt";

    private const string Sistema = """
        Voce e um assistente que responde perguntas usando SOMENTE os trechos de contexto fornecidos.
        Responda em portugues brasileiro, direto, em no maximo 3 linhas.
        Cite a fonte no final da resposta, no formato [fonte].
        Se a resposta nao estiver nos trechos, responda exatamente: Nao encontrei essa informacao nos documentos.
        Nunca invente informacao fora dos trechos.
        """;

    // Roda o passo: indexa o documento de texto no Qdrant e faz as tres perguntas.
    public static async Task ExecutarAsync(
        OllamaEmbeddings embeddings, BancoVetorial banco, OllamaChat chat)
    {
        Console.WriteLine("=== Passo 1: RAG basico ===");

        const string documento = """
            Para cancelar sua conta, acesse Configuracoes, depois Conta e por fim Encerrar conta. O sistema pede sua senha para confirmar a identidade antes de concluir o cancelamento.

            O cancelamento e imediato e irreversivel. Depois de confirmado, nao e possivel reativar a conta nem recuperar o historico de pedidos, pontos e beneficios acumulados.

            Seus dados pessoais sao excluidos dos nossos servidores em ate 30 dias apos o cancelamento, conforme a LGPD. Notas fiscais sao mantidas pelo prazo legal de 5 anos.
            """;

        var trechos = Chunking.DividirEmTrechos(documento, tamanhoMaximo: 160);

        await banco.RecriarColecaoAsync(1024);

        for (var i = 0; i < trechos.Count; i++)
        {
            var vetor = await embeddings.GerarAsync($"search_document: {trechos[i]}");
            await banco.IndexarAsync(i + 1, vetor, trechos[i], Fonte);
        }

        Console.WriteLine($"{trechos.Count} trechos indexados de {Fonte}.");

        await PerguntarAsync(embeddings, banco, chat,
            "quanto tempo demora para excluir meus dados depois de cancelar?");
        await PerguntarAsync(embeddings, banco, chat,
            "posso reativar a conta depois de cancelar?");
        await PerguntarAsync(embeddings, banco, chat,
            "qual e o limite do cartao de credito?");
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