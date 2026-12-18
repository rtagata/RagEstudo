using System.Text.RegularExpressions;
using UglyToad.PdfPig;

namespace RagEstudo;

// ============================================================
// PASSO 2 - INGESTAO DE PDF
// PDF nao e texto puro: a PdfPig extrai o texto pagina por
// pagina, normaliza espacos e devolve pagina e texto para
// o chunking. Pagina guardada permite citar arquivo e
// pagina na resposta.
// ============================================================
public static class ExtratorPdf
{
    // Abre o PDF e devolve o texto extraido de cada pagina, com o numero da pagina.
    public static List<(int Pagina, string Texto)> ExtrairPaginas(string caminho)
    {
        var paginas = new List<(int, string)>();

        using var documento = PdfDocument.Open(caminho);

        foreach (var pagina in documento.GetPages())
        {
            var texto = Regex.Replace(pagina.Text, @"\s+", " ").Trim();

            if (texto.Length > 0)
                paginas.Add((pagina.Number, texto));
        }

        return paginas;
    }
}