using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace RagEstudo;

// ============================================================
// PASSO 1 - RAG BASICO
// Texto vira vetor pelo Ollama, modelo bge-m3 multilingue,
// escolhido e provado no estudo de embeddings.
// ============================================================
public class OllamaEmbeddings
{
    private readonly HttpClient _http;

    // Guarda o HttpClient que vem de fora, para reutilizar nas chamadas.
    public OllamaEmbeddings(HttpClient http) => _http = http;

    // Transforma um texto em vetor de numeros chamando o Ollama.
    public async Task<float[]> GerarAsync(string texto)
    {
        var pedido = new { model = "bge-m3", prompt = texto };

        var resposta = await _http.PostAsJsonAsync(
            "http://localhost:11434/api/embeddings", pedido);
        resposta.EnsureSuccessStatusCode();

        var dados = await resposta.Content.ReadFromJsonAsync<RespostaEmbedding>();
        return dados!.Embedding;
    }

    private record RespostaEmbedding(
        [property: JsonPropertyName("embedding")] float[] Embedding);
}