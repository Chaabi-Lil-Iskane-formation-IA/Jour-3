using System.Text;
using System.Text.RegularExpressions;

namespace PdfParserApi.Services;

/// <summary>
/// Service SIMPLE pour découper des documents Markdown avec compréhension de la structure
/// Comprend la hiérarchie des titres (H1, H2, H3, etc.)
/// </summary>
public class MarkdownChunkingService
{
    private readonly int _maxChunkSize;

    /// <summary>
    /// Constructeur
    /// </summary>
    /// <param name="maxChunkSize">Taille maximale d'un chunk (ex: 2000 caractères)</param>
    public MarkdownChunkingService(int maxChunkSize = 2000)
    {
        _maxChunkSize = maxChunkSize;
    }

    /// <summary>
    /// Représente un chunk Markdown avec sa structure
    /// </summary>
    public class MarkdownChunk
    {
        /// <summary>
        /// Le titre de la section (ex: "Introduction", "Chapitre 1")
        /// </summary>
        public string? Heading { get; set; }

        /// <summary>
        /// Le niveau du titre (1 = H1, 2 = H2, 3 = H3, etc.)
        /// </summary>
        public int Level { get; set; }

        /// <summary>
        /// Le titre parent (ex: "Chapitre 1" est parent de "Section 1.1")
        /// </summary>
        public string? ParentHeading { get; set; }

        /// <summary>
        /// Le contenu textuel du chunk (sans le titre)
        /// </summary>
        public string Content { get; set; } = string.Empty;

        /// <summary>
        /// Le contenu complet (titre + contenu)
        /// </summary>
        public string FullText
        {
            get
            {
                if (string.IsNullOrEmpty(Heading))
                    return Content;

                string prefix = new string('#', Level);
                return $"{prefix} {Heading}\n\n{Content}";
            }
        }

        /// <summary>
        /// Taille du chunk en caractères
        /// </summary>
        public int Size => FullText.Length;
    }

    /// <summary>
    /// MÉTHODE PRINCIPALE: Découpe un document Markdown par sections
    /// Comprend la hiérarchie des titres (H1 → H2 → H3)
    /// </summary>
    public List<MarkdownChunk> ChunkMarkdown(string markdown)
    {
        var chunks = new List<MarkdownChunk>();

        if (string.IsNullOrEmpty(markdown))
        {
            return chunks;
        }

        Console.WriteLine($"📝 Chunking Markdown:");
        Console.WriteLine($"   - Max size: {_maxChunkSize} caractères");

        // 1. Diviser le texte en lignes
        var lines = markdown.Split('\n');

        // 2. Variables pour tracker la structure
        MarkdownChunk? currentChunk = null;
        var contentBuilder = new StringBuilder();
        var headingStack = new Stack<(string heading, int level)>(); // Pour tracker la hiérarchie

        foreach (var line in lines)
        {
            // Détecter si c'est un titre Markdown (# ## ### etc.)
            var headingMatch = Regex.Match(line, @"^(#{1,6})\s+(.+)$");

            if (headingMatch.Success)
            {
                // C'est un titre!
                int level = headingMatch.Groups[1].Value.Length; // Nombre de #
                string heading = headingMatch.Groups[2].Value.Trim();

                Console.WriteLine($"   → Titre détecté: {heading} (niveau {level})");

                // Sauvegarder le chunk précédent si existe
                if (currentChunk != null && contentBuilder.Length > 0)
                {
                    currentChunk.Content = contentBuilder.ToString().Trim();
                    
                    // Si le chunk est trop grand, le diviser
                    if (currentChunk.Size > _maxChunkSize)
                    {
                        var subChunks = SplitLargeChunk(currentChunk);
                        chunks.AddRange(subChunks);
                    }
                    else
                    {
                        chunks.Add(currentChunk);
                    }

                    contentBuilder.Clear();
                }

                // Gérer la hiérarchie (parent)
                // Retirer les titres de niveau égal ou inférieur
                while (headingStack.Count > 0 && headingStack.Peek().level >= level)
                {
                    headingStack.Pop();
                }

                // Le parent est le titre au-dessus dans la hiérarchie
                string? parentHeading = headingStack.Count > 0 ? headingStack.Peek().heading : null;

                // Ajouter ce titre à la pile
                headingStack.Push((heading, level));

                // Créer un nouveau chunk
                currentChunk = new MarkdownChunk
                {
                    Heading = heading,
                    Level = level,
                    ParentHeading = parentHeading
                };
            }
            else
            {
                // C'est du contenu normal, l'ajouter au chunk actuel
                if (!string.IsNullOrWhiteSpace(line) || contentBuilder.Length > 0)
                {
                    contentBuilder.AppendLine(line);
                }
            }
        }

        // Sauvegarder le dernier chunk
        if (currentChunk != null)
        {
            currentChunk.Content = contentBuilder.ToString().Trim();
            
            if (currentChunk.Size > _maxChunkSize)
            {
                var subChunks = SplitLargeChunk(currentChunk);
                chunks.AddRange(subChunks);
            }
            else
            {
                chunks.Add(currentChunk);
            }
        }

        Console.WriteLine($"   - Résultat: {chunks.Count} chunks\n");
        return chunks;
    }

    /// <summary>
    /// MÉTHODE 2: Découpe simple par titres (sans hiérarchie)
    /// Plus simple si vous n'avez pas besoin de la relation parent/enfant
    /// </summary>
    public List<MarkdownChunk> ChunkMarkdownSimple(string markdown)
    {
        var chunks = new List<MarkdownChunk>();

        if (string.IsNullOrEmpty(markdown))
        {
            return chunks;
        }

        Console.WriteLine($"📝 Chunking Markdown Simple:");
        Console.WriteLine($"   - Max size: {_maxChunkSize} caractères");

        // Diviser par titres (# ou ##)
        var sections = Regex.Split(markdown, @"(?=^#{1,6}\s+)", RegexOptions.Multiline)
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .ToList();

        Console.WriteLine($"   - Sections trouvées: {sections.Count}");

        foreach (var section in sections)
        {
            var lines = section.Split('\n');
            var firstLine = lines[0];

            // Extraire le titre si présent
            var headingMatch = Regex.Match(firstLine, @"^(#{1,6})\s+(.+)$");

            string? heading = null;
            int level = 0;
            string content = section;

            if (headingMatch.Success)
            {
                level = headingMatch.Groups[1].Value.Length;
                heading = headingMatch.Groups[2].Value.Trim();
                content = string.Join("\n", lines.Skip(1)).Trim();
            }

            var chunk = new MarkdownChunk
            {
                Heading = heading,
                Level = level,
                Content = content
            };

            // Si trop grand, diviser
            if (chunk.Size > _maxChunkSize)
            {
                var subChunks = SplitLargeChunk(chunk);
                chunks.AddRange(subChunks);
            }
            else
            {
                chunks.Add(chunk);
            }
        }

        Console.WriteLine($"   - Résultat: {chunks.Count} chunks\n");
        return chunks;
    }

    // ============================================================
    // MÉTHODES UTILITAIRES (privées)
    // ============================================================

    /// <summary>
    /// Divise un chunk trop grand en plusieurs morceaux
    /// Essaie de couper par paragraphes si possible
    /// </summary>
    private List<MarkdownChunk> SplitLargeChunk(MarkdownChunk chunk)
    {
        var subChunks = new List<MarkdownChunk>();

        Console.WriteLine($"   ⚠️ Chunk trop grand ({chunk.Size} chars), division...");

        // Diviser le contenu en paragraphes
        var paragraphs = chunk.Content.Split(new[] { "\n\n" }, StringSplitOptions.RemoveEmptyEntries);

        var currentContent = new StringBuilder();

        foreach (var paragraph in paragraphs)
        {
            // Si ajouter ce paragraphe dépasse la limite
            if (currentContent.Length + paragraph.Length > _maxChunkSize)
            {
                // Sauvegarder le chunk actuel
                if (currentContent.Length > 0)
                {
                    subChunks.Add(new MarkdownChunk
                    {
                        Heading = chunk.Heading,
                        Level = chunk.Level,
                        ParentHeading = chunk.ParentHeading,
                        Content = currentContent.ToString().Trim()
                    });
                    currentContent.Clear();
                }

                // Si le paragraphe seul est trop grand, le couper brutalement
                if (paragraph.Length > _maxChunkSize)
                {
                    int position = 0;
                    while (position < paragraph.Length)
                    {
                        int length = Math.Min(_maxChunkSize, paragraph.Length - position);
                        subChunks.Add(new MarkdownChunk
                        {
                            Heading = chunk.Heading,
                            Level = chunk.Level,
                            ParentHeading = chunk.ParentHeading,
                            Content = paragraph.Substring(position, length)
                        });
                        position += _maxChunkSize;
                    }
                }
                else
                {
                    currentContent.Append(paragraph).Append("\n\n");
                }
            }
            else
            {
                currentContent.Append(paragraph).Append("\n\n");
            }
        }

        // Ajouter le dernier morceau
        if (currentContent.Length > 0)
        {
            subChunks.Add(new MarkdownChunk
            {
                Heading = chunk.Heading,
                Level = chunk.Level,
                ParentHeading = chunk.ParentHeading,
                Content = currentContent.ToString().Trim()
            });
        }

        Console.WriteLine($"   → Divisé en {subChunks.Count} sous-chunks");
        return subChunks;
    }

    /// <summary>
    /// Affiche un résumé des chunks avec leur hiérarchie
    /// </summary>
    public void PrintChunksHierarchy(List<MarkdownChunk> chunks)
    {
        Console.WriteLine("═══════════════════════════════════════════");
        Console.WriteLine($"📊 HIÉRARCHIE DES CHUNKS");
        Console.WriteLine("═══════════════════════════════════════════");

        foreach (var chunk in chunks)
        {
            // Indentation selon le niveau
            string indent = new string(' ', (chunk.Level - 1) * 2);
            string prefix = new string('#', chunk.Level);

            if (!string.IsNullOrEmpty(chunk.Heading))
            {
                Console.WriteLine($"{indent}{prefix} {chunk.Heading}");
                
                if (!string.IsNullOrEmpty(chunk.ParentHeading))
                {
                    Console.WriteLine($"{indent}   (Parent: {chunk.ParentHeading})");
                }
                
                Console.WriteLine($"{indent}   Taille: {chunk.Size} caractères");
                
                // Aperçu du contenu
                var preview = chunk.Content.Length > 60 
                    ? chunk.Content.Substring(0, 60) + "..." 
                    : chunk.Content;
                Console.WriteLine($"{indent}   Contenu: {preview.Replace("\n", " ")}");
                Console.WriteLine();
            }
        }

        Console.WriteLine("═══════════════════════════════════════════\n");
    }

    /// <summary>
    /// Affiche le contenu détaillé de chaque chunk
    /// </summary>
    public void PrintChunksContent(List<MarkdownChunk> chunks)
    {
        Console.WriteLine("═══════════════════════════════════════════");
        Console.WriteLine($"📄 CONTENU DES CHUNKS");
        Console.WriteLine("═══════════════════════════════════════════\n");

        for (int i = 0; i < chunks.Count; i++)
        {
            var chunk = chunks[i];
            
            Console.WriteLine($"--- Chunk {i + 1} ---");
            Console.WriteLine($"Heading: {chunk.Heading ?? "(aucun)"}");
            Console.WriteLine($"Level: {chunk.Level}");
            Console.WriteLine($"Parent: {chunk.ParentHeading ?? "(aucun)"}");
            Console.WriteLine($"Taille: {chunk.Size} caractères");
            Console.WriteLine($"\nContenu:");
            Console.WriteLine(chunk.FullText);
            Console.WriteLine("\n" + new string('─', 50) + "\n");
        }

        Console.WriteLine("═══════════════════════════════════════════\n");
    }
}