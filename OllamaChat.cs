using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace RagEstudo;

// ============================================================
// PASSO 1 - RAG BASICO
// Chama o LLM local phi3:mini com system prompt e pergunta.
// Temperatura baixa: resposta ancorada no contexto, direta
// e repetivel, nao criativa.
// ============================================================
public class OllamaChat
{
    private readonly HttpClient _http;

    // Guarda o HttpClient que vem de fora, para reutilizar nas chamadas.
    public OllamaChat(HttpClient http) => _http = http;

    // Manda system prompt e pergunta para o LLM local e devolve a resposta.
    public async Task<string> PerguntarAsync(string sistema, string pergunta)
    {
        var pedido = new
        {
            model = "phi3:mini",
            stream = false,
            options = new { temperature = 0.2 },
            messages = new[]
            {
                new { role = "system", content = sistema },
                new { role = "user", content = pergunta }
            }
        };

        var resposta = await _http.PostAsJsonAsync(
            "http://localhost:11434/api/chat", pedido);
        resposta.EnsureSuccessStatusCode();

        var dados = await resposta.Content.ReadFromJsonAsync<RespostaChat>();
        return dados!.Message.Content.Trim();
    }

    private record RespostaChat(
        [property: JsonPropertyName("message")] Mensagem Message);

    private record Mensagem(
        [property: JsonPropertyName("content")] string Content);
}