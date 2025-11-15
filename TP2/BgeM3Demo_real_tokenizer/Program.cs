// ============================================================================
// PROGRAM.CS - Point d'entrée principal de l'application
// ============================================================================
using System;
using System.Linq;

class Program
{
    static void Main()
    {
        // Chemin vers le modèle ONNX exporté depuis Python
        // Ce fichier contient le modèle BGE-M3 converti au format ONNX
        var modelPath = "onnx/model_optimized.onnx";
        
        // Dossier contenant le fichier tokenizer.json
        // Le tokenizer transforme le texte en nombres (tokens) que le modèle comprend
        var tokenizerDir = "onnx";

        // Création du générateur d'embeddings
        // 'using' garantit que les ressources seront libérées automatiquement
        // C'est important pour éviter les fuites mémoire avec les modèles ML
        using var embedder = new EmbeddingGenerator(modelPath, tokenizerDir);
        
        // Génération de l'embedding (vecteur) pour le texte "Bonjour du Maroc!"
        // Le résultat est un tableau de nombres (float[]) représentant le sens du texte
        // var vec = embedder.GenerateDenseEmbedding("I. LOGEMENTS ÉCONOMIQUES Al Hoceima – Beni Bouayach & ImzourenLes projets économiques de Beni Bouayach et Imzouren sont situés à une vingtaine dekilomètres d’Al Hoceima et se distinguent par une architecture moderne R+3 qui allieesthétique et fonctionnalité. Les appartements, conçus pour offrir ");

        // Affichage de la longueur du vecteur (devrait être 1024 pour BGE-M3)
        // Console.WriteLine($"Embedding length: {vec.Length}");
        
        // Affichage des 10 premières valeurs du vecteur pour vérification
        // Console.WriteLine("First 10 values:");
        // Console.WriteLine(string.Join(", ", vec.Take(10)));

        var vecs = embedder.GenerateBatchEmbeddings(
            new[] { "I. LOGEMENTS ÉCONOMIQUES Al Hoceima – Beni Bouayach & ImzourenLes projets économiques de Beni Bouayach et Imzouren sont situés à une vingtaine dekilomètres d’Al Hoceima et se distinguent par une architecture moderne R+3 qui allieesthétique et fonctionnalité. Les appartements, conçus pour offrir ", "Bonjour du monde!" });

        // Affichage de la longueur du vecteur pour chaque texte
        foreach (var vec in vecs)
        {
            Console.WriteLine($"Embedding length: {vec.Length}");
            Console.WriteLine("First 10 values:");
            Console.WriteLine(string.Join(", ", vec.Take(10)));
        }
    }
}