namespace PdfParserApi.Models;

/// <summary>
/// Représente une section individuelle du document PDF
/// Une section peut être un paragraphe, un chapitre, ou toute partie logique du document
/// </summary>
public class PdfSection
{
    /// <summary>
    /// Le titre ou l'en-tête de la section (peut être null si c'est un simple paragraphe sans titre)
    /// Exemple : "Introduction", "Chapitre 1", null
    /// </summary>
    public string? Heading { get; set; }

    /// <summary>
    /// Le contenu textuel de la section
    /// Contient le texte extrait du PDF pour cette section
    /// </summary>
    public string Text { get; set; } = string.Empty;
}

/// <summary>
/// Métadonnées du document PDF
/// Informations supplémentaires sur le document
/// </summary>
public class PdfMetadata
{
    /// <summary>
    /// Nombre total de pages dans le document PDF
    /// </summary>
    public int Pages { get; set; }
}

/// <summary>
/// Réponse complète de l'API après le traitement d'un PDF
/// C'est l'objet JSON qui sera retourné au client
/// </summary>
public class PdfResponse
{
    /// <summary>
    /// Le titre du document (généralement le nom du fichier PDF)
    /// Exemple : "document.pdf"
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Liste de toutes les sections extraites du document
    /// Chaque élément représente une partie logique du document
    /// </summary>
    public List<PdfSection> Sections { get; set; } = new();

    /// <summary>
    /// Métadonnées du document (nombre de pages, etc.)
    /// </summary>
    public PdfMetadata Meta { get; set; } = new();
}