// Installation requise:
// dotnet add package Microsoft.SemanticKernel.Text

#pragma warning disable SKEXP0050 // Ignorer l'avertissement API expérimentale

using Microsoft.SemanticKernel.Text;

namespace PdfParserApi.Services;

/// <summary>
/// Service SIMPLE de chunking utilisant Microsoft.SemanticKernel.Text
/// Regroupe les 3 stratégies: Length-Based, Regex-Based, et Markdown-Based
/// </summary>
public class LibraryChunkingService
{
    private readonly int _maxTokens;
    private readonly int _overlapTokens;

    /// <summary>
    /// Constructeur
    /// </summary>
    /// <param name="maxTokens">Taille maximale en tokens (ex: 500 tokens)</param>
    /// <param name="overlapTokens">Chevauchement en tokens (ex: 50 tokens)</param>
    public LibraryChunkingService(int maxTokens = 500, int overlapTokens = 50)
    {
        _maxTokens = maxTokens;
        _overlapTokens = overlapTokens;
    }

    /// <summary>
    /// MÉTHODE 1: Chunking par LIGNES (Length-Based)
    /// Découpe le texte ligne par ligne avec comptage de tokens
    /// </summary>
    public List<string> ChunkByLines(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return new List<string>();
        }

        Console.WriteLine($"📝 Chunking par LIGNES (Library):");
        Console.WriteLine($"   - Max tokens: {_maxTokens}");

        try
        {
            var chunks = TextChunker.SplitPlainTextLines(
                text: text,
                maxTokensPerLine: _maxTokens
            );

            var chunkList = chunks.ToList();
            Console.WriteLine($"   - Résultat: {chunkList.Count} chunks\n");
            
            return chunkList;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Erreur: {ex.Message}\n");
            return new List<string>();
        }
    }

    /// <summary>
    /// MÉTHODE 2: Chunking par PARAGRAPHES (Regex-Based)
    /// Découpe par paragraphes avec comptage de tokens et overlap
    /// ⭐ MÉTHODE RECOMMANDÉE
    /// </summary>
    public List<string> ChunkByParagraphs(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return new List<string>();
        }

        Console.WriteLine($"📝 Chunking par PARAGRAPHES (Library):");
        Console.WriteLine($"   - Max tokens: {_maxTokens}");
        Console.WriteLine($"   - Overlap tokens: {_overlapTokens}");

        try
        {
            // Diviser le texte en paragraphes d'abord
            var paragraphs = text.Split(new[] { "\n\n" }, StringSplitOptions.RemoveEmptyEntries)
                .Select(p => p.Trim())
                .Where(p => !string.IsNullOrWhiteSpace(p))
                .ToList();

            Console.WriteLine($"   - Paragraphes détectés: {paragraphs.Count}");

            // Utiliser la bibliothèque pour chunker les paragraphes
            var chunks = TextChunker.SplitPlainTextParagraphs(
                lines: paragraphs,
                maxTokensPerParagraph: _maxTokens,
                overlapTokens: _overlapTokens
            );

            var chunkList = chunks.ToList();
            Console.WriteLine($"   - Résultat: {chunkList.Count} chunks\n");
            
            return chunkList;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Erreur: {ex.Message}\n");
            return new List<string>();
        }
    }

    /// <summary>
    /// MÉTHODE 3: Chunking MARKDOWN (Markdown-Based basique)
    /// Découpe avec détection basique de syntaxe Markdown
    /// </summary>
    public List<string> ChunkMarkdown(string markdown)
    {
        if (string.IsNullOrEmpty(markdown))
        {
            return new List<string>();
        }

        Console.WriteLine($"📝 Chunking MARKDOWN (Library):");
        Console.WriteLine($"   - Max tokens: {_maxTokens}");
        Console.WriteLine($"   - Overlap tokens: {_overlapTokens}");

        try
        {
            // Diviser en lignes pour la bibliothèque
            var lines = markdown.Split('\n').ToList();

            // Utiliser la méthode Markdown de la bibliothèque
            var chunks = TextChunker.SplitMarkdownParagraphs(
                lines: lines,
                maxTokensPerParagraph: _maxTokens,
                overlapTokens: _overlapTokens
            );

            var chunkList = chunks.ToList();
            Console.WriteLine($"   - Résultat: {chunkList.Count} chunks\n");
            
            return chunkList;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Erreur: {ex.Message}\n");
            return new List<string>();
        }
    }

    /// <summary>
    /// MÉTHODE UTILITAIRE: Chunking AUTOMATIQUE
    /// Détecte automatiquement le meilleur type de chunking selon le contenu
    /// </summary>
    public List<string> ChunkAuto(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return new List<string>();
        }

        Console.WriteLine($"🤖 Chunking AUTOMATIQUE (Library):");

        // Détecter si c'est du Markdown
        bool isMarkdown = text.Contains("# ") || text.Contains("## ") || text.Contains("### ");

        // Détecter si le texte contient des paragraphes
        bool hasParagraphs = text.Contains("\n\n");

        if (isMarkdown)
        {
            Console.WriteLine($"   → Markdown détecté");
            return ChunkMarkdown(text);
        }
        else if (hasParagraphs)
        {
            Console.WriteLine($"   → Paragraphes détectés");
            return ChunkByParagraphs(text);
        }
        else
        {
            Console.WriteLine($"   → Texte simple détecté");
            return ChunkByLines(text);
        }
    }

    /// <summary>
    /// MÉTHODE UTILITAIRE: Afficher un résumé des chunks
    /// </summary>
    public void PrintSummary(List<string> chunks)
    {
        if (chunks == null || chunks.Count == 0)
        {
            Console.WriteLine("⚠️ Aucun chunk à afficher\n");
            return;
        }

        Console.WriteLine("═══════════════════════════════════════════");
        Console.WriteLine($"📊 RÉSUMÉ DES CHUNKS");
        Console.WriteLine("═══════════════════════════════════════════");
        Console.WriteLine($"Nombre de chunks: {chunks.Count}");
        Console.WriteLine($"Taille min: {chunks.Min(c => c.Length)} caractères");
        Console.WriteLine($"Taille max: {chunks.Max(c => c.Length)} caractères");
        Console.WriteLine($"Taille moyenne: {chunks.Average(c => c.Length):F0} caractères");
        Console.WriteLine("═══════════════════════════════════════════\n");
    }

    /// <summary>
    /// MÉTHODE UTILITAIRE: Afficher le contenu des chunks
    /// </summary>
    public void PrintChunks(List<string> chunks, int maxPreview = 100)
    {
        if (chunks == null || chunks.Count == 0)
        {
            Console.WriteLine("⚠️ Aucun chunk à afficher\n");
            return;
        }

        Console.WriteLine("═══════════════════════════════════════════");
        Console.WriteLine($"📄 CONTENU DES CHUNKS");
        Console.WriteLine("═══════════════════════════════════════════\n");

        for (int i = 0; i < chunks.Count; i++)
        {
            var chunk = chunks[i];
            var preview = chunk.Length > maxPreview 
                ? chunk.Substring(0, maxPreview) + "..." 
                : chunk;

            Console.WriteLine($"--- Chunk {i + 1} ({chunk.Length} chars) ---");
            Console.WriteLine(preview);
            Console.WriteLine();
        }

        Console.WriteLine("═══════════════════════════════════════════\n");
    }
}