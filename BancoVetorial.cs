using System.Net.Http.Json;
using System.Text.Json;

namespace RagEstudo;

// ============================================================
// BANCO VETORIAL - QDRANT
// Guarda trechos com vetor e metadados, busca por
// similaridade com filtro opcional e apaga por fonte,
// que e o que o job de ingestao precisa para atualizar.
// ============================================================
public class BancoVetorial
{
    private readonly HttpClient _http;
    private readonly string _colecao;
    private const string Url = "http://localhost:6333";

    // Guarda o HttpClient e o nome da colecao que esta instancia usa.
    public BancoVetorial(HttpClient http, string colecao = "rag")
    {
        _http = http;
        _colecao = colecao;
    }

    // Apaga a colecao se existir e cria uma nova vazia.
    public async Task RecriarColecaoAsync(int dimensoes)
    {
        await _http.DeleteAsync($"{Url}/collections/{_colecao}");
        await CriarColecaoAsync(dimensoes);
    }

    // Cria a colecao so se ela ainda nao existir, sem apagar nada.
    public async Task GarantirColecaoAsync(int dimensoes)
    {
        var resposta = await _http.GetAsync($"{Url}/collections/{_colecao}");
        if (!resposta.IsSuccessStatusCode)
            await CriarColecaoAsync(dimensoes);
    }

    // Cria a colecao no Qdrant com distancia de cosseno.
    private async Task CriarColecaoAsync(int dimensoes)
    {
        var corpo = new
        {
            vectors = new { size = dimensoes, distance = "Cosine" }
        };

        var resposta = await _http.PutAsJsonAsync(
            $"{Url}/collections/{_colecao}", corpo);
        resposta.EnsureSuccessStatusCode();
    }

    // Grava um trecho no Qdrant com vetor, texto e metadados de fonte, tipo e data.
    public async Task IndexarAsync(int id, float[] vetor, string texto, string fonte,
        string tipo = "geral", string data = "")
    {
        var corpo = new
        {
            points = new[]
            {
                new
                {
                    id,
                    vector = vetor,
                    payload = new { texto, fonte, tipo, data }
                }
            }
        };

        var resposta = await _http.PutAsJsonAsync(
            $"{Url}/collections/{_colecao}/points?wait=true", corpo);
        resposta.EnsureSuccessStatusCode();
    }

    // Apaga todos os trechos de uma fonte, para reindexar a versao nova.
    public async Task ApagarPorFonteAsync(string fonte)
    {
        var corpo = new
        {
            filter = new
            {
                must = new[]
                {
                    new { key = "fonte", match = new { value = fonte } }
                }
            }
        };

        var resposta = await _http.PostAsJsonAsync(
            $"{Url}/collections/{_colecao}/points/delete?wait=true", corpo);
        resposta.EnsureSuccessStatusCode();
    }

    // Busca os trechos mais parecidos, opcionalmente filtrando pelo tipo do documento.
    public async Task<List<(double Pontuacao, string Texto, string Fonte)>> BuscarAsync(
        float[] vetor, int limite, string? tipo = null)
    {
        object corpo = tipo == null
            ? new { vector = vetor, limit = limite, with_payload = true }
            : new
            {
                vector = vetor,
                limit = limite,
                with_payload = true,
                filter = new
                {
                    must = new[]
                    {
                        new { key = "tipo", match = new { value = tipo } }
                    }
                }
            };

        var resposta = await _http.PostAsJsonAsync(
            $"{Url}/collections/{_colecao}/points/search", corpo);
        resposta.EnsureSuccessStatusCode();

        var json = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        var resultado = new List<(double, string, string)>();

        foreach (var item in json.GetProperty("result").EnumerateArray())
        {
            var payload = item.GetProperty("payload");
            resultado.Add((
                item.GetProperty("score").GetDouble(),
                payload.GetProperty("texto").GetString() ?? "",
                payload.GetProperty("fonte").GetString() ?? ""));
        }

        return resultado;
    }
}