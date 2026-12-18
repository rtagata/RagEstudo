using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace RagEstudo;

// ============================================================
// PASSO 5 - JOB AUTOMATICO DE INGESTAO
// Varre a pasta documentos, indexa arquivo novo, reindexa
// o alterado apagando os trechos velhos e ignora o que nao
// mudou, comparando o hash do conteudo com o estado salvo.
// ============================================================
public static class Passo5JobIngestao
{
    private const string Pasta = "documentos";
    private const string ArquivoEstado = "documentos-estado.json";

    private const string Sistema = """
        Voce e um assistente que responde perguntas usando SOMENTE os trechos de contexto fornecidos.
        Responda em portugues brasileiro, direto, em no maximo 3 linhas.
        Cite a fonte no final da resposta, no formato [fonte].
        Se a resposta nao estiver nos trechos, responda exatamente: Nao encontrei essa informacao nos documentos.
        Nunca invente informacao fora dos trechos.
        """;

    // Roda o job: varre a pasta, atualiza o indice e faz uma pergunta de prova.
    public static async Task ExecutarAsync(
        OllamaEmbeddings embeddings, BancoVetorial banco, OllamaChat chat)
    {
        Console.WriteLine();
        Console.WriteLine("=== Passo 5: job automatico de ingestao ===");

        PrepararPastaDeExemplo();
        await banco.GarantirColecaoAsync(1024);

        var estado = LerEstado();
        var arquivos = Directory.GetFiles(Pasta)
            .Where(a => a.EndsWith(".txt") || a.EndsWith(".pdf"))
            .ToList();

        foreach (var caminho in arquivos)
        {
            var fonte = Path.GetFileName(caminho);
            var hash = CalcularHash(caminho);

            if (estado.TryGetValue(fonte, out var hashAnterior) && hashAnterior == hash)
            {
                Console.WriteLine($"Sem mudanca, ignorado: {fonte}");
                continue;
            }

            var acao = estado.ContainsKey(fonte) ? "Alterado, reindexando" : "Novo, indexando";
            Console.WriteLine($"{acao}: {fonte}");

            await banco.ApagarPorFonteAsync(fonte);

            var tipo = caminho.EndsWith(".pdf") ? "pdf" : "texto";
            var data = File.GetLastWriteTime(caminho).ToString("yyyy-MM-dd");
            var textos = ExtrairTextos(caminho);

            var indice = 0;
            foreach (var texto in textos)
            {
                foreach (var trecho in Chunking.DividirEmTrechos(texto, 500))
                {
                    var vetor = await embeddings.GerarAsync($"search_document: {trecho}");
                    await banco.IndexarAsync(
                        GerarId(fonte, indice++), vetor, trecho, fonte, tipo, data);
                }
            }

            estado[fonte] = hash;
        }

        SalvarEstado(estado);

        await PerguntarAsync(embeddings, banco, chat,
            "como recupero minha senha?");
    }

    // Cria a pasta documentos com dois arquivos de exemplo, se ela nao existir.
    private static void PrepararPastaDeExemplo()
    {
        if (Directory.Exists(Pasta))
            return;

        Directory.CreateDirectory(Pasta);

        File.WriteAllText(Path.Combine(Pasta, "senhas.txt"),
            "Para recuperar sua senha, clique em Esqueci minha senha na tela de login. " +
            "Voce recebe um link por email valido por 30 minutos. " +
            "Se o link expirar, solicite um novo na mesma tela.");

        File.WriteAllText(Path.Combine(Pasta, "entregas.txt"),
            "O prazo de entrega padrao e de 5 dias uteis apos a confirmacao do pagamento. " +
            "Voce pode acompanhar o pedido pelo codigo de rastreio enviado por email.");
    }

    // Extrai o texto do arquivo conforme a extensao, txt direto e pdf por pagina.
    private static List<string> ExtrairTextos(string caminho)
    {
        if (caminho.EndsWith(".pdf"))
            return ExtratorPdf.ExtrairPaginas(caminho).Select(p => p.Texto).ToList();

        return new List<string> { File.ReadAllText(caminho) };
    }

    // Calcula o hash SHA256 do conteudo, a impressao digital do arquivo.
    private static string CalcularHash(string caminho)
    {
        using var arquivo = File.OpenRead(caminho);
        var hash = SHA256.HashData(arquivo);
        return Convert.ToHexString(hash);
    }

    // Gera um id estavel para o trecho a partir da fonte e da posicao.
    private static int GerarId(string fonte, int indice)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"{fonte}:{indice}"));
        return BitConverter.ToInt32(hash, 0) & int.MaxValue;
    }

    // Le o estado salvo com o hash de cada arquivo ja indexado.
    private static Dictionary<string, string> LerEstado()
    {
        if (!File.Exists(ArquivoEstado))
            return new Dictionary<string, string>();

        var json = File.ReadAllText(ArquivoEstado);
        return JsonSerializer.Deserialize<Dictionary<string, string>>(json)
               ?? new Dictionary<string, string>();
    }

    // Salva o estado com o hash atualizado de cada arquivo.
    private static void SalvarEstado(Dictionary<string, string> estado)
    {
        var json = JsonSerializer.Serialize(estado,
            new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(ArquivoEstado, json);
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