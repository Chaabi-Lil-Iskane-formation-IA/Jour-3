// Pour utiliser la méthode avec tokens, installer le package:
// dotnet add package Microsoft.SemanticKernel.Text

#pragma warning disable SKEXP0050 // Ignorer l'avertissement API expérimentale

namespace PdfParserApi.Services;

/// <summary>
/// Service SIMPLE pour découper du texte en morceaux (chunks)
/// Supporte 2 méthodes:
/// 1. Par caractères (simple, sans bibliothèque)
/// 2. Par tokens (avec Microsoft.SemanticKernel.Text)
/// </summary>
public class SimpleChunkingService
{
    private readonly int _chunkSize;
    private readonly int _overlap;

    /// <summary>
    /// Constructeur
    /// </summary>
    /// <param name="chunkSize">Taille d'un chunk (ex: 2000 caractères)</param>
    /// <param name="overlap">Chevauchement entre chunks (ex: 200 caractères)</param>
    public SimpleChunkingService(int chunkSize = 2000, int overlap = 200)
    {
        _chunkSize = chunkSize;
        _overlap = overlap;
    }

    /// <summary>
    /// MÉTHODE 1: Découpe par CARACTÈRES (simple, sans bibliothèque)
    /// Exemple: ChunkSize = 2000 caractères
    /// </summary>
    public List<string> ChunkByCharacters(string text)
    {
        var chunks = new List<string>();

        if (string.IsNullOrEmpty(text))
        {
            return chunks;
        }

        Console.WriteLine($"📝 Chunking par CARACTÈRES:");
        Console.WriteLine($"   - Chunk size: {_chunkSize} caractères");
        Console.WriteLine($"   - Overlap: {_overlap} caractères");

        int position = 0;
        int step = _chunkSize - _overlap;

        while (position < text.Length)
        {
            // Prendre un morceau de texte
            int length = Math.Min(_chunkSize, text.Length - position);
            string chunk = text.Substring(position, length);
            
            chunks.Add(chunk);

            // Avancer
            position += step;
        }

        Console.WriteLine($"   - Résultat: {chunks.Count} chunks\n");
        return chunks;
    }
}