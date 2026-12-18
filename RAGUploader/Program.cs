#pragma warning disable SKEXP0070 // Suppress experimental warning for Google connector

using Microsoft.SemanticKernel;
using Qdrant.Client;
using RAGUploader.Models;
using ResumeRagApi.Services;
using Scalar.AspNetCore;



var builder = WebApplication.CreateBuilder(args);

// Add CORS policy for local Blazor frontend
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowBlazor", policy =>
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader());
});
var googleApiKey = builder.Configuration["GoogleAI:ApiKey"]!;

var kernelBuilder = builder.Services.AddKernel();

builder.Services.AddSingleton<PdfChunkerService>();

// 1. Register Qdrant Client & Vector Collection (gRPC runs on port 6334)
builder.Services.AddSingleton(new QdrantClient("localhost", 6334));
builder.Services.AddQdrantCollection<Guid, DocumentChunk>("resume_docs");
// Ensure HttpClient doesn't cut off at 10 seconds
builder.Services.ConfigureHttpClientDefaults(http =>
{
    http.AddStandardResilienceHandler(options =>
    {
        options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(60);
        options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(180);
        options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(120);
    });
});

// 1. Register the LLM for answering questions
kernelBuilder.AddGoogleAIGeminiChatCompletion(
    modelId: "gemini-3.5-flash-lite", // or "gemini-3.8-flash"
    apiKey: googleApiKey);

// 2. Register the Embedding model for Qdrant vector search
kernelBuilder.AddGoogleAIEmbeddingGenerator(
    modelId: "gemini-embedding-001",
    apiKey: googleApiKey);



// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();
app.UseCors("AllowBlazor"); // Add this before MapControllers()
app.MapControllers();
app.MapScalarApiReference();

app.Run();
