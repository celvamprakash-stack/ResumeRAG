using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.VectorData;
using Microsoft.SemanticKernel.ChatCompletion;
using RAGUploader.Models;
using ResumeRagApi.Services;

namespace ResumeRagApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RagController : ControllerBase
{
    private readonly VectorStoreCollection<Guid, DocumentChunk> _collection;
    private readonly IEmbeddingGenerator<string, Embedding<float>> _embedder;
    private readonly IChatCompletionService _chatService;
    private readonly PdfChunkerService _chunker;

    public RagController(
        VectorStoreCollection<Guid, DocumentChunk> collection,
        IEmbeddingGenerator<string, Embedding<float>> embedder,
        IChatCompletionService chatService,
        PdfChunkerService chunker)
    {
        _collection = collection;
        _embedder = embedder;
        _chatService = chatService;
        _chunker = chunker;
    }

    [HttpPost("upload")]
    public async Task<IActionResult> UploadPdf(IFormFile file)
    {
        if (file == null || file.Length == 0)
            return BadRequest("Please upload a valid PDF file.");

        await _collection.EnsureCollectionExistsAsync();

        using var stream = file.OpenReadStream();
        var rawChunks = _chunker.ExtractAndChunk(stream);

        var records = new List<DocumentChunk>();
        foreach (var (pageNumber, text) in rawChunks)
        {
            var embedding = await _embedder.GenerateAsync(text);
            records.Add(new DocumentChunk
            {
                FileName = file.FileName,
                PageNumber = pageNumber,
                Content = text,
                Embedding = embedding.Vector
            });
        }

        await _collection.UpsertAsync(records);
        return Ok(new { Message = "PDF indexed successfully.", ChunksStored = records.Count });
    }

    [HttpPost("ask")]
    public async Task<IActionResult> Ask([FromBody] AskRequest request)
    {
        var queryEmbedding = await _embedder.GenerateAsync(request.Question);

        // Retrieve top 3 most relevant chunks from Qdrant
        var searchResults = new List<VectorSearchResult<DocumentChunk>>();
        await foreach (var result in _collection.SearchAsync(queryEmbedding.Vector, top: 10))
        {
            searchResults.Add(result);
        }

        if (searchResults.Count == 0)
            return Ok(new { Answer = "No relevant documents found in the knowledge base.", Citations = Array.Empty<object>() });

        var context = string.Join("\n---\n", searchResults.Select(r =>
            $"[Source: {r.Record.FileName}, Page {r.Record.PageNumber}]: {r.Record.Content}"));

        var chatHistory = new ChatHistory();
        chatHistory.AddSystemMessage(
            "You are a precise document assistant. Answer the question using ONLY the provided context. " +
            "Keep short answer. If the answer isn't in the context, say you don't know.");
        chatHistory.AddUserMessage($"Context:\n{context}\n\nQuestion: {request.Question}");

        var reply = await _chatService.GetChatMessageContentAsync(chatHistory);

        return Ok(new
        {
            Answer = reply.Content,
            //Citations = searchResults.Select(r => new
            //{
            //    r.Record.FileName,
            //    r.Record.PageNumber,
            //    SimilarityScore = r.Score,
            //    Snippet = r.Record.Content[..Math.Min(120, r.Record.Content.Length)] + "..."
            //})
        });
    }
    [HttpDelete("reset")]
    public async Task<IActionResult> ResetCollection()
    {
        // Deletes the Qdrant collection if it exists, then recreates an empty one
        await _collection.EnsureCollectionDeletedAsync();
        await _collection.EnsureCollectionExistsAsync();

        return Ok(new
        {
            Message = "Knowledge base cleared and ready for a new PDF upload."
        });
    }
}

public record AskRequest(string Question);

