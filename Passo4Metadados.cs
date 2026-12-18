namespace RagEstudo;

// ============================================================
// PASSO 4 - METADADOS E FILTRO
// Cada trecho guarda tipo e data junto do texto. A busca
// pode filtrar por tipo: so politica, so manual, so web.
// E a base para vigencia e, depois, permissao de acesso.
// ============================================================
public static class Passo4Metadados
{
    private const string Sistema = """
        Voce e um assistente que responde perguntas usando SOMENTE os trechos de contexto fornecidos.
        Responda em portugues brasileiro, direto, em no maximo 3 linhas.
        Cite a fonte no final da resposta, no formato [fonte].
        Se a resposta nao estiver nos trechos, responda exatamente: Nao encontrei essa informacao nos documentos.
        Nunca invente informacao fora dos trechos.
        """;

    // Roda o passo: indexa tres tipos de documento e pergunta com e sem filtro.
    public static async Task ExecutarAsync(
        OllamaEmbeddings embeddings, BancoVetorial banco, OllamaChat chat)
    {
        Console.WriteLine();
        Console.WriteLine("=== Passo 4: metadados e filtro ===");

        var documentos = new (string Fonte, string Tipo, string Data, string Texto)[]
        {
            ("manual-ajuda.txt", "manual", "2026-12-01",
             "Para cancelar a conta, acesse Configuracoes, depois Conta, e confirme o cancelamento. " +
             "Apos o cancelamento, os dados pessoais sao excluidos em ate 30 dias, conforme a LGPD."),
            ("politica-privacidade.pdf", "politica", "2026-11-15",
             "A politica de privacidade vigente determina que, apos o encerramento da conta, " +
             "os dados pessoais sao excluidos em ate 15 dias uteis, salvo obrigacao legal de retencao."),
            ("blog-empresa", "web", "2026-10-20",
             "No blog da empresa contamos como a exclusao de dados apos o cancelamento " +
             "funcionava antigamente, com prazo de 90 dias, antes da atualizacao da politica.")
        };

        await banco.RecriarColecaoAsync(1024);

        var id = 1;
        foreach (var documento in documentos)
        {
            foreach (var trecho in Chunking.DividirEmTrechos(documento.Texto, 500))
            {
                var vetor = await embeddings.GerarAsync($"search_document: {trecho}");
                await banco.IndexarAsync(id++, vetor, trecho,
                    documento.Fonte, documento.Tipo, documento.Data);
            }
        }

        Console.WriteLine($"{id - 1} trechos indexados com metadados.");

        await PerguntarAsync(embeddings, banco, chat,
            "em quantos dias os dados sao excluidos apos cancelar?", tipo: null);
        await PerguntarAsync(embeddings, banco, chat,
            "em quantos dias os dados sao excluidos apos cancelar?", tipo: "politica");
    }

    // Busca com ou sem filtro de tipo e manda o LLM responder so com os trechos.
    private static async Task PerguntarAsync(
        OllamaEmbeddings embeddings, BancoVetorial banco, OllamaChat chat,
        string pergunta, string? tipo)
    {
        var vetorPergunta = await embeddings.GerarAsync($"search_query: {pergunta}");
        var trechos = await banco.BuscarAsync(vetorPergunta, 3, tipo);

        var contexto = string.Join("\n\n",
            trechos.Select(t => $"[{t.Fonte}] {t.Texto}"));

        var prompt = $"""
            Trechos de contexto:
            {contexto}

            Pergunta: {pergunta}
            """;

        var resposta = await chat.PerguntarAsync(Sistema, prompt);

        Console.WriteLine();
        Console.WriteLine($"Pergunta: {pergunta} (filtro: {tipo ?? "nenhum"})");
        Console.WriteLine($"Resposta: {resposta}");
    }
}