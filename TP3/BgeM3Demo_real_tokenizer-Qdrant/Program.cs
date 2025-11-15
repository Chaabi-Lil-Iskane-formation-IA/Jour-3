// ============================================================================
// PROGRAM.CS - Point d'entrée avec intégration Qdrant
// ============================================================================
using System;
using System.Linq;
using System.Threading.Tasks;
using Qdrant.Client;
using Qdrant.Client.Grpc;
using System.Collections.Generic;

class Program
{
    static async Task Main()
    {
        // ===== CONFIGURATION =====
        var modelPath = "onnx/model_optimized.onnx";
        var tokenizerDir = "onnx";
        
        // Configuration Qdrant
        var qdrantHost = "localhost";  // ou l'adresse de votre serveur Qdrant
        var qdrantPort = 6334;         // port gRPC par défaut
        var collectionName = "mes_documents";  // nom de votre collection
        var arrayOfChunks = new[] { 
            "\nI. LOGEMENTS ÉCONOMIQUES Al Hoceima – Beni Bouayach & Imzouren\nLes projets économiques de Beni Bouayach et Imzouren sont situés à une vingtaine de\nkilomètres d’Al Hoceima et se distinguent par une architecture moderne R+3 qui allie\nesthétique et fonctionnalité. Les appartements, conçus pour offrir ",
            "ctionnalité. Les appartements, conçus pour offrir confort et praticité,\ndisposent d’un salon, de deux chambres, d’une cuisine, d’une salle de bain et de toilettes\nséparées. Leur grande luminosité, grâce aux fenêtres larges donnant sur des espaces verts,\nrenforce la qualité du cadre de vie. Le quarti",
            "ts,\nrenforce la qualité du cadre de vie. Le quartier offre également un ensemble complet\nd’équipements tels qu’un centre commercial, un centre culturel, une crèche, une mosquée,\ndes aires de jeux et des parkings, constituant ainsi un environnement idéal pour les familles\nà la recherche d’un logement",
            "éal pour les familles\nà la recherche d’un logement accessible et bien entouré. Prix indicatif : à partir de 270 000\nMAD.\n\nKénitra – Al Mahdia\nLe complexe Al Mahdia, situé sur la route menant à Mehdia, s’étend sur 4,5 hectares et\nreprésente une offre économique bien étudiée pour Kénitra. Les immeuble",
            "économique bien étudiée pour Kénitra. Les immeubles R+4 au design\nmoderne proposent des appartements de trois pièces soigneusement agencés. Le projet se\ncaractérise par une combinaison de prix accessibles et de services de proximité, notamment\ndes commerces, un café, une boulangerie‑pâtisserie, des ",
            "mmerces, un café, une boulangerie‑pâtisserie, des hammams et des espaces verts\ngénéreux. Ce cadre convivial et fonctionnel répond parfaitement aux besoins des résidents\nrecherchant une vie quotidienne pratique, paisible et équilibrée. Prix indicatif : à partir de\n220 000 MAD.\n\nTémara – Al Firdaouss\n",
            ": à partir de\n220 000 MAD.\n\nTémara – Al Firdaouss\nSitué au cœur de Témara, le projet Al Firdaouss bénéficie d’un emplacement stratégique\nfacilement accessible depuis Rabat et Skhirat. Déployé sur 12 hectares, il est organisé\nautour de larges jardins et placettes permettant aux résidents de profiter ",
            "et placettes permettant aux résidents de profiter d’un\nenvironnement calme et agréable. Les immeubles R+4 proposent des appartements de 2 à 3\npièces avec des agencements modernes adaptés aux familles. Pour assurer un confort\noptimal, le projet intègre des commerces, un marché couvert, une école, une",
            "e des commerces, un marché couvert, une école, une bibliothèque,\nune mosquée et un poste de police. Prix indicatif : à partir de 245 000 MAD.\n\nCasablanca – Al Fajr\nLe complexe Al Fajr, situé à Hay Al Azhar, occupe une superficie de 11 hectares et offre des\nrésidences réparties autour de plus de 6 00",
            "re des\nrésidences réparties autour de plus de 6 000 m² d’espaces verts. Les appartements, dont la\nsuperficie varie entre 50 et 70 m², se composent d’un salon, d’une ou deux chambres, d’une\ncuisine ainsi que d’une salle de bain et de toilettes séparées. Le projet intègre des\ninfrastructures essentiel",
            "s. Le projet intègre des\ninfrastructures essentielles telles qu’un marché couvert, une école, des aires de jeux, un"
         }; // Exemple de données
        
        // ===== INITIALISATION =====
        
        // 1. Créer le générateur d'embeddings
        using var embedder = new EmbeddingGenerator(modelPath, tokenizerDir);
        
        // 2. Se connecter à Qdrant
        var qdrantClient = new QdrantClient(qdrantHost, qdrantPort);
        
        // 3. Créer la collection si elle n'existe pas
        await CreerCollectionSiNecessaire(qdrantClient, collectionName);
        
        // ===== EXEMPLE D'UTILISATION =====
        
        // Texte à indexer
        // var texte = "Bonjour du Maroc!";
        
        // // Générer l'embedding
        // Console.WriteLine("Génération de l'embedding...");
        // var embedding = embedder.GenerateDenseEmbedding(texte);
        
        // Console.WriteLine($"Embedding généré: {embedding.Length} dimensions");
        // Console.WriteLine($"Premières valeurs: {string.Join(", ", embedding.Take(5))}");
        
        // // Ajouter à Qdrant
        // Console.WriteLine("\nAjout à Qdrant...");
        // await AjouterDocumentDansQdrant(qdrantClient, collectionName, texte, embedding);
        
        // Console.WriteLine("✅ Document ajouté avec succès!");

        // add this array of chunks to Qdrant
        // Console.WriteLine("\nAjout de plusieurs documents...");
        // foreach (var chunk in arrayOfChunks)
        // {
        //     var chunkEmbedding = embedder.GenerateDenseEmbedding(chunk);
        //     await AjouterDocumentDansQdrant(qdrantClient, collectionName, chunk, chunkEmbedding);
        //     Console.WriteLine($"✅ Document ajouté: {chunk.Substring(0, 30)}..."); // Affiche les 30 premiers caractères
        // }
        
        // ===== EXEMPLE DE RECHERCHE =====
        
        // Rechercher des documents similaires
        var requete = "logement économique à Al Hoceima";
        Console.WriteLine($"\n🔍 Recherche pour: '{requete}'");
        
        var embeddingRequete = embedder.GenerateDenseEmbedding(requete);
        var resultats = await RechercherDocumentsSimilaires(
            qdrantClient, 
            collectionName, 
            embeddingRequete, 
            top: 3
        );
        
        Console.WriteLine($"\n📄 {resultats.Count} résultats trouvés:");
        foreach (var resultat in resultats)
        {
            Console.WriteLine($"  Score: {resultat.Score:F4} - {resultat.Texte}");
        }
    }
    
    // ===== FONCTION: CRÉER LA COLLECTION QDRANT =====
    // Crée une collection Qdrant avec la bonne dimension (1024 pour BGE-M3)
    static async Task CreerCollectionSiNecessaire(QdrantClient client, string collectionName, int vectorSize = 1024)
    {
        try
        {
            var collections = await client.ListCollectionsAsync();
            var existe = collections.Contains(collectionName);
            
            if (existe)
            {
                Console.WriteLine($"✓ Collection '{collectionName}' existe déjà");
                return;
            }
            
            await client.CreateCollectionAsync(
                collectionName: collectionName,
                vectorsConfig: new VectorParams
                {
                    Size = (ulong)vectorSize,  // Dimension dynamique
                    Distance = Distance.Cosine
                }
            );
            
            Console.WriteLine($"✓ Collection '{collectionName}' créée (dimension: {vectorSize})");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Erreur: {ex.Message}");
            throw;
        }
    }
    // ===== FONCTION: AJOUTER UN DOCUMENT =====
    // Ajoute un document avec son embedding dans Qdrant
    static async Task AjouterDocumentDansQdrant(
        QdrantClient client, 
        string collectionName, 
        string texte, 
        float[] embedding)
    {
        try
        {
            // Générer un ID unique pour le document
            var pointId = (ulong)Math.Abs(Guid.NewGuid().GetHashCode());
            
            // Créer le point (document + embedding + métadonnées)
            var point = new PointStruct
            {
                Id = pointId,
                Vectors = embedding,  // L'embedding généré par BGE-M3
                Payload =
                {
                    // Métadonnées: vous pouvez ajouter n'importe quelle information
                    ["texte"] = texte,
                    ["date_ajout"] = DateTime.UtcNow.ToString("o"),
                    ["langue"] = "fr"
                }
            };
            
            // Insérer dans Qdrant
            await client.UpsertAsync(
                collectionName: collectionName,
                points: new[] { point }
            );
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Erreur lors de l'ajout: {ex.Message}");
            throw;
        }
    }
    
    // ===== FONCTION: RECHERCHER DES DOCUMENTS SIMILAIRES =====
    // Recherche les documents les plus similaires à une requête
    static async Task<List<ResultatRecherche>> RechercherDocumentsSimilaires(
        QdrantClient client,
        string collectionName,
        float[] embeddingRequete,
        int top = 5)
    {
        try
        {
            // Effectuer la recherche de similarité
            var resultats = await client.SearchAsync(
                collectionName: collectionName,
                vector: embeddingRequete,
                limit: (ulong)top,
                scoreThreshold: 0.7f  // Seuil de similarité minimum (optionnel)
            );
            
            // Convertir les résultats en objets plus lisibles
            return resultats.Select(r => new ResultatRecherche
            {
                Score = r.Score,
                Texte = r.Payload["texte"].StringValue,
                DateAjout = r.Payload["date_ajout"].StringValue
            }).ToList();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Erreur lors de la recherche: {ex.Message}");
            return new List<ResultatRecherche>();
        }
    }
}

// ===== CLASSE POUR LES RÉSULTATS DE RECHERCHE =====
// Ajout de 'required' pour éviter les warnings de nullabilité
public class ResultatRecherche
{
    public float Score { get; set; }           // Score de similarité (0 à 1)
    public required string Texte { get; set; } // Le texte du document
    public required string DateAjout { get; set; } // Date d'ajout
}