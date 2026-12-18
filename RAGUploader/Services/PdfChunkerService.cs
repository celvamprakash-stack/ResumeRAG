using UglyToad.PdfPig;

namespace ResumeRagApi.Services;

public class PdfChunkerService
{
    public List<(int PageNumber, string Text)> ExtractAndChunk(Stream pdfStream, int chunkSize = 800, int overlap = 150)
    {
        var results = new List<(int PageNumber, string Text)>();
        using var document = PdfDocument.Open(pdfStream);

        foreach (var page in document.GetPages())
        {
            var text = page.Text?.Trim();
            if (string.IsNullOrWhiteSpace(text)) continue;

            for (int i = 0; i < text.Length; i += (chunkSize - overlap))
            {
                var length = Math.Min(chunkSize, text.Length - i);
                var chunk = text.Substring(i, length).Trim();
                if (chunk.Length > 40)
                {
                    results.Add((page.Number, chunk));
                }
                if (i + length >= text.Length) break;
            }
        }
        return results;
    }
}
