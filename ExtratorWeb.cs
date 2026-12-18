using System.Net;
using System.Text.RegularExpressions;
using HtmlAgilityPack;

namespace RagEstudo;

// ============================================================
// PASSO 3 - INGESTAO DE PAGINA WEB
// Baixa o HTML, remove script, estilo, menu, cabecalho e
// rodape, e extrai so titulo e paragrafos de conteudo.
// Indexar HTML cru enche o banco de lixo de navegacao.
// ============================================================
public static class ExtratorWeb
{
    // Baixa a pagina, limpa o HTML e devolve so o texto de conteudo.
    public static async Task<string> ExtrairTextoAsync(HttpClient http, string url)
    {
        using var requisicao = new HttpRequestMessage(HttpMethod.Get, url);
        requisicao.Headers.UserAgent.ParseAdd("RagEstudo/1.0 (estudo local)");
        using var respostaHttp = await http.SendAsync(requisicao);
        respostaHttp.EnsureSuccessStatusCode();
        var html = await respostaHttp.Content.ReadAsStringAsync();

        var documento = new HtmlDocument();
        documento.LoadHtml(html);

        var lixo = documento.DocumentNode.SelectNodes(
            "//script|//style|//nav|//header|//footer|//noscript");
        if (lixo != null)
            foreach (var no in lixo)
                no.Remove();

        var partes = documento.DocumentNode
                         .SelectNodes("//h1|//h2|//h3|//p|//li")
                         ?.Select(no => WebUtility.HtmlDecode(no.InnerText))
                         .Select(texto => Regex.Replace(texto, @"\s+", " ").Trim())
                         .Where(texto => texto.Length > 40)
                     ?? Enumerable.Empty<string>();

        return string.Join("\n", partes);
    }
}