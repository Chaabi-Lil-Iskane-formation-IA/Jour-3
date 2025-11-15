// ============================================================================
// BGETOKENIZER.CS - Classe qui gère la tokenization du texte
// ============================================================================
using System.IO;
using System.Linq;
using Tokenizers.DotNet; // Bibliothèque pour charger les tokenizers Hugging Face

public class BgeTokenizer
{
    // Instance du tokenizer chargé depuis tokenizer.json
    private readonly Tokenizer _tokenizer;

    // Constructeur : charge le tokenizer depuis le dossier spécifié
    public BgeTokenizer(string modelDir)
    {
        // Construit le chemin complet vers tokenizer.json
        // Path.Combine gère automatiquement les séparateurs de dossiers (/ ou \)
        var tokPath = Path.Combine(modelDir, "tokenizer.json");
        
        // Charge le tokenizer Hugging Face depuis le fichier JSON
        // Ce fichier contient tout : vocabulaire, règles de tokenization, etc.
        _tokenizer = new Tokenizer(tokPath);
        
        // NOTE : Pas besoin de configurer le padding/truncation ici
        // Le fichier tokenizer.json contient déjà toute la configuration nécessaire
    }

    // Encode un texte en tableau d'IDs de tokens (nombres entiers)
    // Exemple: "Bonjour" → [101, 2524, 102]
    public long[] Encode(string text)
    {
        // La méthode Encode() du tokenizer retourne un tableau de uint[]
        // (uint = unsigned integer, entier non-signé de 32 bits)
        var ids = _tokenizer.Encode(text);
        
        // Conversion de uint[] vers long[] car ONNX Runtime attend des long
        // Select() applique une transformation à chaque élément
        // (long)i convertit chaque uint en long
        return ids.Select(i => (long)i).ToArray();
    }

    // Crée le masque d'attention pour le texte
    // Le masque indique quels tokens sont réels (1) vs padding (0)
    public long[] AttentionMask(string text)
    {
        // Obtient d'abord les IDs des tokens pour connaître la longueur
        var ids = _tokenizer.Encode(text);
        
        // Crée un masque d'attention : un tableau de 1 de même longueur
        // Enumerable.Repeat(1L, count) crée une séquence de 'count' fois le nombre 1
        // 1L signifie : le nombre 1 de type 'long' (64 bits)
        // ToArray() convertit cette séquence en tableau
        // 
        // POURQUOI TOUS DES 1 ?
        // Parce que notre texte n'a PAS de padding (remplissage)
        // Tous les tokens sont réels, donc tous méritent l'attention du modèle
        //
        // Exemple : si le texte a 5 tokens → [1, 1, 1, 1, 1]
        // Ce masque dit: "Fais attention à TOUS les 5 tokens"
        //
        // Si on avait du padding, ça ressemblerait à:
        // Tokens: [101, 2524, 102,   0,    0]  ← 3 réels + 2 padding
        // Masque: [ 1,   1,    1,   0,    0]  ← Attention aux 3 premiers seulement
        
        return Enumerable.Repeat(1L, ids.Length).ToArray();
    }
}
// ```

// ## 📚 Résumé Visuel du Flux Complet
// ```
// 1. TEXTE BRUT
//    "Bonjour du Maroc!"
//          ↓
// 2. TOKENIZATION (BgeTokenizer.Encode)
//    [101, 2524, 8903, 102]  ← Array 1D
//          ↓
// 3. TRANSFORMATION EN TENSEUR 2D (idsTensor)
//    [[101, 2524, 8903, 102]]  ← Matrice [1, 4]
   
// 4. CRÉATION DU MASQUE (BgeTokenizer.AttentionMask)
//    [1, 1, 1, 1]  ← Array 1D (tous réels)
//          ↓
// 5. TRANSFORMATION EN TENSEUR 2D (attnTensor)
//    [[1, 1, 1, 1]]  ← Matrice [1, 4]
//          ↓
// 6. ENVOI AU MODÈLE ONNX
//    input_ids:      [[101, 2524, 8903, 102]]
//    attention_mask: [[1, 1, 1, 1]]
//          ↓
// 7. RÉSULTAT
//    Vecteur de 1024 dimensions représentant le sens du texte