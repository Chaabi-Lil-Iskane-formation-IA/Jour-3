using System.Text;
using System.Text.RegularExpressions;

namespace PdfParserApi.Services;

/// <summary>
/// Service SIMPLE pour découper du texte avec Regex (expressions régulières)
/// Découpe selon des patterns naturels: paragraphes, phrases, sections, etc.
/// </summary>
public class RegexChunkingService
{
    private readonly int _maxChunkSize;
    private readonly int _overlap;

    /// <summary>
    /// Constructeur
    /// </summary>
    /// <param name="maxChunkSize">Taille maximale d'un chunk (ex: 2000 caractères)</param>
    /// <param name="overlap">Chevauchement entre chunks (ex: 200 caractères)</param>
    public RegexChunkingService(int maxChunkSize = 2000, int overlap = 200)
    {
        _maxChunkSize = maxChunkSize;
        _overlap = overlap;
    }

    /// <summary>
    /// MÉTHODE 1: Découpe par PARAGRAPHES
    /// Pattern: \n\n (double saut de ligne)
    /// </summary>
    public List<string> ChunkByParagraphs(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return new List<string>();
        }

        Console.WriteLine($"📝 Chunking par PARAGRAPHES:");
        Console.WriteLine($"   - Max size: {_maxChunkSize} caractères");
        Console.WriteLine($"   - Overlap: {_overlap} caractères");

        // 1. Diviser le texte en paragraphes (double saut de ligne)
        var paragraphs = Regex.Split(text, @"\n\s*\n")
            .Where(p => !string.IsNullOrWhiteSpace(p))
            .Select(p => p.Trim())
            .ToList();

        Console.WriteLine($"   - Paragraphes trouvés: {paragraphs.Count}");

        // 2. Accumuler les paragraphes jusqu'à maxChunkSize
        var chunks = new List<string>();
        var currentChunk = new StringBuilder();
        var previousText = "";

        foreach (var paragraph in paragraphs)
        {
            // Si ajouter ce paragraphe dépasse la limite
            if (currentChunk.Length + paragraph.Length > _maxChunkSize)
            {
                // Sauvegarder le chunk actuel (s'il n'est pas vide)
                if (currentChunk.Length > 0)
                {
                    chunks.Add(currentChunk.ToString().Trim());
                    
                    // Préparer l'overlap pour le prochain chunk
                    previousText = GetLastNCharacters(currentChunk.ToString(), _overlap);
                    currentChunk.Clear();
                    currentChunk.Append(previousText);
                }

                // Si le paragraphe seul est trop grand, le couper en morceaux
                if (paragraph.Length > _maxChunkSize)
                {
                    var parts = SplitLongText(paragraph, _maxChunkSize, _overlap);
                    chunks.AddRange(parts);
                    previousText = GetLastNCharacters(parts.Last(), _overlap);
                }
                else
                {
                    currentChunk.Append(paragraph).Append("\n\n");
                }
            }
            else
            {
                currentChunk.Append(paragraph).Append("\n\n");
            }
        }

        // Ajouter le dernier chunk
        if (currentChunk.Length > 0)
        {
            chunks.Add(currentChunk.ToString().Trim());
        }

        Console.WriteLine($"   - Résultat: {chunks.Count} chunks\n");
        return chunks;
    }

    /// <summary>
    /// MÉTHODE 2: Découpe par PHRASES
    /// Pattern: [.!?] (point, exclamation, interrogation)
    /// </summary>
    public List<string> ChunkBySentences(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return new List<string>();
        }

        Console.WriteLine($"📝 Chunking par PHRASES:");
        Console.WriteLine($"   - Max size: {_maxChunkSize} caractères");
        Console.WriteLine($"   - Overlap: {_overlap} caractères");

        // 1. Diviser en phrases (. ! ?)
        var sentences = Regex.Split(text, @"(?<=[.!?])\s+")
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(s => s.Trim())
            .ToList();

        Console.WriteLine($"   - Phrases trouvées: {sentences.Count}");

        // 2. Accumuler les phrases jusqu'à maxChunkSize
        var chunks = new List<string>();
        var currentChunk = new StringBuilder();
        var previousText = "";

        foreach (var sentence in sentences)
        {
            if (currentChunk.Length + sentence.Length > _maxChunkSize)
            {
                if (currentChunk.Length > 0)
                {
                    chunks.Add(currentChunk.ToString().Trim());
                    previousText = GetLastNCharacters(currentChunk.ToString(), _overlap);
                    currentChunk.Clear();
                    currentChunk.Append(previousText).Append(" ");
                }

                // Si une phrase seule est trop grande
                if (sentence.Length > _maxChunkSize)
                {
                    var parts = SplitLongText(sentence, _maxChunkSize, _overlap);
                    chunks.AddRange(parts);
                }
                else
                {
                    currentChunk.Append(sentence).Append(" ");
                }
            }
            else
            {
                currentChunk.Append(sentence).Append(" ");
            }
        }

        if (currentChunk.Length > 0)
        {
            chunks.Add(currentChunk.ToString().Trim());
        }

        Console.WriteLine($"   - Résultat: {chunks.Count} chunks\n");
        return chunks;
    }

    /// <summary>
    /// MÉTHODE 3: Découpe par SECTIONS NUMÉROTÉES
    /// Pattern: ^\d+\. (lignes commençant par "1.", "2.", etc.)
    /// Exemple: "1. Introduction", "2. Méthode", etc.
    /// </summary>
    public List<string> ChunkByNumberedSections(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return new List<string>();
        }

        Console.WriteLine($"📝 Chunking par SECTIONS NUMÉROTÉES:");
        Console.WriteLine($"   - Max size: {_maxChunkSize} caractères");

        // 1. Diviser par sections numérotées (1., 2., 3., etc.)
        var sections = Regex.Split(text, @"(?=^\d+\.)", RegexOptions.Multiline)
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(s => s.Trim())
            .ToList();

        Console.WriteLine($"   - Sections trouvées: {sections.Count}");

        var chunks = new List<string>();

        foreach (var section in sections)
        {
            // Si la section est trop grande, la découper par paragraphes
            if (section.Length > _maxChunkSize)
            {
                var subChunks = ChunkByParagraphs(section);
                chunks.AddRange(subChunks);
            }
            else
            {
                chunks.Add(section);
            }
        }

        Console.WriteLine($"   - Résultat: {chunks.Count} chunks\n");
        return chunks;
    }

    /// <summary>
    /// MÉTHODE 4: Découpe par PATTERN PERSONNALISÉ
    /// Vous pouvez utiliser votre propre regex
    /// </summary>
    public List<string> ChunkByCustomPattern(string text, string regexPattern)
    {
        if (string.IsNullOrEmpty(text))
        {
            return new List<string>();
        }

        Console.WriteLine($"📝 Chunking par PATTERN PERSONNALISÉ:");
        Console.WriteLine($"   - Pattern: {regexPattern}");
        Console.WriteLine($"   - Max size: {_maxChunkSize} caractères");

        try
        {
            var parts = Regex.Split(text, regexPattern)
                .Where(p => !string.IsNullOrWhiteSpace(p))
                .Select(p => p.Trim())
                .ToList();

            Console.WriteLine($"   - Parties trouvées: {parts.Count}");

            var chunks = new List<string>();

            foreach (var part in parts)
            {
                if (part.Length > _maxChunkSize)
                {
                    var subChunks = SplitLongText(part, _maxChunkSize, _overlap);
                    chunks.AddRange(subChunks);
                }
                else
                {
                    chunks.Add(part);
                }
            }

            Console.WriteLine($"   - Résultat: {chunks.Count} chunks\n");
            return chunks;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Erreur regex: {ex.Message}\n");
            return new List<string> { text };
        }
    }

    // ============================================================
    // MÉTHODES UTILITAIRES (privées)
    // ============================================================

    /// <summary>
    /// Découpe un texte long en morceaux (fallback quand un élément est trop grand)
    /// </summary>
    private List<string> SplitLongText(string text, int maxSize, int overlap)
    {
        var chunks = new List<string>();
        int position = 0;
        int step = maxSize - overlap;

        while (position < text.Length)
        {
            int length = Math.Min(maxSize, text.Length - position);
            chunks.Add(text.Substring(position, length));
            position += step;
        }

        return chunks;
    }

    /// <summary>
    /// Récupère les N derniers caractères d'un texte (pour l'overlap)
    /// </summary>
    private string GetLastNCharacters(string text, int n)
    {
        if (string.IsNullOrEmpty(text) || n <= 0)
        {
            return string.Empty;
        }

        if (text.Length <= n)
        {
            return text;
        }

        return text.Substring(text.Length - n);
    }
}