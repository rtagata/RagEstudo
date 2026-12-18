using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;

namespace RagEstudo;

// ============================================================
// PASSO 2 - INGESTAO DE PDF
// Gera um PDF de teste se nao existir, extrai o texto com
// a PdfPig, quebra em trechos por pagina, indexa com fonte
// arquivo e pagina, e responde citando a pagina.
// ============================================================
public static class Passo2Pdf
{
    private const string Arquivo = "manual-ajuda.pdf";

    private const string Sistema = """
        Voce e um assistente que responde perguntas usando SOMENTE os trechos de contexto fornecidos.
        Responda em portugues brasileiro, direto, em no maximo 3 linhas.
        Cite a fonte no final da resposta, no formato [fonte].
        Se a resposta nao estiver nos trechos, responda exatamente: Nao encontrei essa informacao nos documentos.
        Nunca invente informacao fora dos trechos.
        """;

    // Roda o passo: gera o PDF se nao existir, extrai, indexa no Qdrant e pergunta.
    public static async Task ExecutarAsync(
        OllamaEmbeddings embeddings, BancoVetorial banco, OllamaChat chat)
    {
        Console.WriteLine();
        Console.WriteLine("=== Passo 2: ingestao de PDF ===");

        if (!File.Exists(Arquivo))
        {
            GerarPdfDeTeste(Arquivo);
            Console.WriteLine($"PDF de teste gerado: {Arquivo}");
        }

        var paginas = ExtratorPdf.ExtrairPaginas(Arquivo);
        Console.WriteLine($"{paginas.Count} pagina(s) extraida(s) do PDF.");

        await banco.RecriarColecaoAsync(1024);

        var id = 1;
        foreach (var (pagina, texto) in paginas)
        {
            var trechos = Chunking.DividirEmTrechos(texto, tamanhoMaximo: 160);

            foreach (var trecho in trechos)
            {
                var vetor = await embeddings.GerarAsync($"search_document: {trecho}");
                await banco.IndexarAsync(id++, vetor, trecho, $"{Arquivo}, pagina {pagina}");
            }
        }

        Console.WriteLine($"{id - 1} trechos indexados do PDF.");

        await PerguntarAsync(embeddings, banco, chat,
            "em quantos dias meus dados sao excluidos?");
        await PerguntarAsync(embeddings, banco, chat,
            "qual e o horario de atendimento?");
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

    // Cria o manual-ajuda.pdf de teste, com as linhas escritas na pagina.
    private static void GerarPdfDeTeste(string caminho)
    {
        var construtor = new PdfDocumentBuilder();
        var fonte = construtor.AddStandard14Font(Standard14Font.Helvetica);

        string[] linhas =
        [
            "Manual de ajuda ao cliente.",
            "Para cancelar sua conta, acesse Configuracoes, depois Conta e por fim Encerrar conta.",
            "O sistema pede sua senha para confirmar a identidade antes do cancelamento.",
            "O cancelamento e imediato e irreversivel, sem possibilidade de reativacao.",
            "Seus dados pessoais sao excluidos em ate 30 dias apos o cancelamento, conforme a LGPD.",
            "Nosso atendimento funciona de segunda a sexta, das 8h as 18h, exceto feriados."
        ];

        var pagina = construtor.AddPage(PageSize.A4);
        var y = 800;

        foreach (var linha in linhas)
        {
            pagina.AddText(linha, 11, new PdfPoint(40, y), fonte);
            y -= 24;
        }

        File.WriteAllBytes(caminho, construtor.Build());
    }
}