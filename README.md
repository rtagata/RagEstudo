# RagEstudo

Estudo de RAG (Retrieval-Augmented Generation) em C# e .NET 10, tudo gratuito e local:
Ollama para embeddings e chat, Qdrant em Docker como banco vetorial.

RAG em duas fases:

- **Ingestao**: documento vira trechos, cada trecho vira vetor e e guardado no
  banco vetorial junto com o texto e os metadados.
- **Consulta**: a pergunta vira vetor, o banco devolve os trechos mais parecidos
  e o LLM responde somente com base neles, citando a fonte.

## Tecnologias

- C# / .NET 10, console
- Ollama local: `bge-m3` para embeddings, `phi3:mini` para chat
- Qdrant em Docker, porta 6333
- PdfPig para extrair texto de PDF
- HtmlAgilityPack para extrair texto de pagina web

## Como rodar

Pre-requisitos: Ollama rodando com os modelos `bge-m3` e `phi3:mini`,
e o Qdrant no ar:

```powershell
docker run -d --name qdrant-estudo -p 6333:6333 -v qdrant-estudo-dados:/qdrant/storage qdrant/qdrant
dotnet run
```

## Passos

### Passo 1 - RAG basico de ponta a ponta

Documento de texto quebrado em trechos com sobreposicao por frase, indexado no
Qdrant e consultado por pergunta. O LLM responde so com os trechos recuperados,
cita a fonte e admite quando a resposta nao esta nos documentos. E o nucleo do
RAG: grounding, responder com base em documento e nao em memoria do modelo.

### Passo 2 - Ingestao de PDF

PDF nao e texto puro: o PdfPig extrai o texto pagina por pagina antes do
chunking. Cada trecho guarda arquivo e pagina como fonte, entao a resposta
cita `[manual-ajuda.pdf, pagina 1]`. Em empresa, manual e politica vivem em PDF.

### Passo 3 - Ingestao de pagina web

Pagina web e HTML com menu, rodape e script misturados ao conteudo. O coletor
baixa a pagina se identificando com User-Agent, remove o lixo de navegacao e
extrai so titulos e paragrafos. Indexar HTML cru encheria o banco de ruido.
Pagina com login ou JavaScript pesado pede API ou navegador automatizado.

### Passo 4 - Metadados e filtro

Cada trecho guarda tipo e data do documento. A busca filtra por tipo junto da
similaridade: so politica vigente, sem manual nem blog antigo misturados.
Metadado e tambem a base para vigencia e, depois, permissao de acesso.

### Passo 5 - Job automatico de ingestao

Ninguem indexa documento na mao em empresa. O job varre a pasta `documentos`,
indexa arquivo novo, reindexa o alterado apagando os trechos velhos e ignora o
que nao mudou, comparando o hash SHA256 do conteudo com o estado salvo em
`documentos-estado.json`. Colecao propria, `rag-job`, separada dos passos
anteriores. Suporta `.txt` e `.pdf`.

### Passo 6 - Fechamento

README explicando cada passo e publicacao do repositorio.

## Estrutura

- `Program.cs` - orquestra os passos em ordem
- `OllamaEmbeddings.cs` - texto vira vetor pelo Ollama
- `OllamaChat.cs` - pergunta ao LLM local
- `BancoVetorial.cs` - Qdrant: colecao, indexacao, busca com filtro, apagar por fonte
- `Chunking.cs` - quebra documento em trechos com sobreposicao por frase
- `ExtratorPdf.cs` - texto do PDF pagina por pagina
- `ExtratorWeb.cs` - baixa e limpa pagina web
- `Passo1Rag.cs` a `Passo5JobIngestao.cs` - um arquivo por passo
- `documentos/` - arquivos de exemplo do job de ingestao