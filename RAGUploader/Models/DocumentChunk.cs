namespace RAGUploader.Models;
using Microsoft.Extensions.VectorData;



public sealed class DocumentChunk
{
    [VectorStoreKey]
    public Guid Id { get; set; } = Guid.NewGuid();

    [VectorStoreData(IsIndexed = true)]
    public string FileName { get; set; } = string.Empty;

    [VectorStoreData]
    public int PageNumber { get; set; }

    [VectorStoreData(IsFullTextIndexed = true)]
    public string Content { get; set; } = string.Empty;

    [VectorStoreVector(dimensions: 3072, DistanceFunction = DistanceFunction.CosineSimilarity)]
    public ReadOnlyMemory<float> Embedding { get; set; }
}
