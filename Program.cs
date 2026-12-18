using RagEstudo;

using var http = new HttpClient();
var embeddings = new OllamaEmbeddings(http);
var banco = new BancoVetorial(http);
var chat = new OllamaChat(http);

await Passo1Rag.ExecutarAsync(embeddings, banco, chat);

await Passo2Pdf.ExecutarAsync(embeddings, banco, chat);

await Passo3Web.ExecutarAsync(http, embeddings, banco, chat);

await Passo4Metadados.ExecutarAsync(embeddings, banco, chat);

var bancoJob = new BancoVetorial(http, "rag-job");
await Passo5JobIngestao.ExecutarAsync(embeddings, bancoJob, chat);