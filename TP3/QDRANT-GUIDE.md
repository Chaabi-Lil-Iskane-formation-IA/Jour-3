# 🗄️ Qdrant - Guide Complet
## Base de Données Vectorielle pour la Recherche Sémantique

---

## 📋 Table des Matières

1. [Qu'est-ce que Qdrant?](#quest-ce-que-qdrant)
2. [Pourquoi une Base de Données Vectorielle?](#pourquoi-une-base-de-données-vectorielle)
3. [Concepts Clés](#concepts-clés)
4. [Installation](#installation)
5. [Opérations CRUD](#opérations-crud)
   - [Create (Créer une Collection)](#1-create---créer-une-collection)
   - [Add (Ajouter des Vecteurs)](#2-add---ajouter-des-vecteurs)
   - [Search (Rechercher)](#3-search---rechercher)
   - [Update (Mettre à Jour)](#4-update---mettre-à-jour)
   - [Delete (Supprimer)](#5-delete---supprimer)
6. [Opérations Avancées](#opérations-avancées)
7. [Exemples Pratiques](#exemples-pratiques)
8. [Performance et Optimisation](#performance-et-optimisation)
9. [Bonnes Pratiques](#bonnes-pratiques)
10. [Ressources](#ressources)

---

## 🤔 Qu'est-ce que Qdrant?

### Définition

**Qdrant** (prononcé "quadrant") est une **base de données vectorielle open-source** conçue pour stocker et rechercher des vecteurs d'embeddings avec une haute performance.

### Caractéristiques

- 🚀 **Ultra-rapide** - Recherche en millisecondes
- 🎯 **Précis** - Algorithme HNSW (Hierarchical Navigable Small World)
- 💾 **Scalable** - Millions/milliards de vecteurs
- 🔍 **Riche** - Filtrage par métadonnées
- 🐳 **Simple** - Docker en une commande
- 🦀 **Performant** - Écrit en Rust

### Site Officiel

- 🌐 **Site:** [qdrant.tech](https://qdrant.tech)
- 📖 **Documentation:** [qdrant.tech/documentation](https://qdrant.tech/documentation)
- 💻 **GitHub:** [github.com/qdrant/qdrant](https://github.com/qdrant/qdrant)

---

## 💡 Pourquoi une Base de Données Vectorielle?

### Le Problème avec les Bases Traditionnelles

#### Base SQL/NoSQL Classique
```sql
-- Comment chercher des documents "similaires"?
SELECT * FROM documents 
WHERE text LIKE '%Maroc%';  ❌ Cherche seulement le mot exact!
```

**Problèmes:**
- ❌ Recherche par **mots-clés** seulement
- ❌ Pas de **compréhension sémantique**
- ❌ Ne trouve pas les **synonymes** ou **concepts similaires**

#### Exemple
```
Requête: "Voyage au Maroc"

Base SQL trouve:
✅ "Guide de voyage au Maroc"
❌ "Visiter le royaume chérifien" (même sens, mais mots différents!)
❌ "Découvrir Casablanca et Marrakech" (parle du Maroc, mais pas le mot "Maroc")
```

### La Solution Vectorielle

#### Avec Qdrant (Base Vectorielle)
```
Requête: "Voyage au Maroc"
    ↓
Embedding: [0.23, -0.45, 0.67, ..., 0.12]  (1024 dimensions)
    ↓
Recherche par similarité cosinus
    ↓
Résultats:
✅ "Guide de voyage au Maroc" (similarité: 0.95)
✅ "Visiter le royaume chérifien" (similarité: 0.88)
✅ "Découvrir Casablanca et Marrakech" (similarité: 0.82)
```

**Avantages:**
- ✅ **Compréhension sémantique** - Trouve le sens, pas juste les mots
- ✅ **Multilingue** - "Morocco" = "Maroc" = "المغرب"
- ✅ **Synonymes** - "Voyage" = "Visite" = "Découverte"
- ✅ **Concepts** - Trouve des contenus liés même sans mots communs

---

## 🔑 Concepts Clés

### 1. Vecteur (Vector)

Un **tableau de nombres** représentant le sens d'un texte.
```
Texte: "Bonjour du Maroc!"
    ↓ BGE-M3
Vecteur: [0.234, -0.456, 0.678, ..., 0.345]  (1024 dimensions)
```

### 2. Point

Un **objet** dans Qdrant contenant:
- **ID** - Identifiant unique
- **Vecteur** - L'embedding
- **Payload** - Métadonnées (texte original, date, etc.)
```json
{
  "id": 1,
  "vector": [0.23, -0.45, 0.67, ...],
  "payload": {
    "text": "Bonjour du Maroc!",
    "date": "2024-11-15",
    "langue": "fr"
  }
}
```

### 3. Collection

Un **conteneur** de points (comme une table SQL).
```
Collection "mes_documents"
├─ Point 1: "Guide du Maroc"
├─ Point 2: "Cuisine marocaine"
├─ Point 3: "Histoire de Casablanca"
└─ ... (millions de points)
```

### 4. Similarité

Une **mesure de proximité** entre deux vecteurs.

**Types de distance:**

| Métrique | Plage | Usage |
|----------|-------|-------|
| **Cosine** | -1 à 1 (1 = identique) | Texte (recommandé) |
| **Euclidean** | 0 à ∞ (0 = identique) | Images |
| **Dot Product** | -∞ à +∞ | Embeddings normalisés |

**Exemple:**
```
Vecteur A: "Voyage au Maroc"        [0.2, 0.8, 0.3, ...]
Vecteur B: "Visite du Maroc"        [0.21, 0.79, 0.31, ...]
Vecteur C: "Recette de pizza"       [0.9, -0.5, 0.1, ...]

Similarité cosinus:
A ↔ B = 0.98 ✅ Très similaires!
A ↔ C = 0.12 ❌ Très différents
```

---

## 💻 Installation

### Option 1: Docker (Recommandé)
```bash
# Démarrer Qdrant
docker run -p 6333:6333 -p 6334:6334 \
    -v $(pwd)/qdrant_storage:/qdrant/storage:z \
    qdrant/qdrant
```

**Ports:**
- `6333` - HTTP API (REST)
- `6334` - gRPC API (plus rapide, utilisé par le client C#)

### Option 2: Installation Locale
```bash
# Linux/Mac avec Homebrew
brew install qdrant

# Ou télécharger le binaire
wget https://github.com/qdrant/qdrant/releases/download/v1.7.0/qdrant
chmod +x qdrant
./qdrant
```

### Vérification
```bash
# Tester que Qdrant fonctionne
curl http://localhost:6333/
```

**Réponse attendue:**
```json
{
  "title": "qdrant - vector search engine",
  "version": "1.7.0"
}
```

### Installation du Client C#
```bash
# Dans votre projet .NET
dotnet add package Qdrant.Client
```

---

## 🔧 Opérations CRUD

### 1. CREATE - Créer une Collection

#### Qu'est-ce qu'une Collection?

Une collection est comme une **table** en SQL. Elle définit:
- La **dimension** des vecteurs (ex: 1024 pour BGE-M3)
- La **métrique** de distance (ex: Cosine)
- Les **paramètres** d'indexation

#### Code C#
```csharp
using Qdrant.Client;
using Qdrant.Client.Grpc;

// Se connecter à Qdrant
var client = new QdrantClient("localhost", 6334);

// Créer une collection
await client.CreateCollectionAsync(
    collectionName: "mes_documents",
    vectorsConfig: new VectorParams
    {
        Size = 1024,              // Dimension des vecteurs (BGE-M3)
        Distance = Distance.Cosine // Métrique de similarité
    }
);

Console.WriteLine("✅ Collection créée!");
```

#### Paramètres Importants

| Paramètre | Description | Valeurs |
|-----------|-------------|---------|
| `Size` | Dimension des vecteurs | 384, 768, 1024, etc. |
| `Distance` | Métrique de similarité | `Cosine`, `Euclid`, `Dot` |
| `OnDisk` | Stocker sur disque | `true` / `false` |

#### Vérifier si une Collection Existe
```csharp
// Lister toutes les collections
var collections = await client.ListCollectionsAsync();

if (collections.Contains("mes_documents"))
{
    Console.WriteLine("La collection existe déjà");
}
else
{
    // Créer la collection
    await client.CreateCollectionAsync(...);
}
```

#### Supprimer une Collection
```csharp
// ⚠️ ATTENTION: Supprime TOUS les points de la collection!
await client.DeleteCollectionAsync("mes_documents");
```

---

### 2. ADD - Ajouter des Vecteurs

#### Ajouter un Seul Point
```csharp
using Qdrant.Client.Grpc;

// 1. Générer l'embedding
var texte = "Le Maroc est un pays magnifique";
var embedding = embedder.GenerateDenseEmbedding(texte);
// embedding = float[1024]

// 2. Créer le point
var point = new PointStruct
{
    Id = 1,  // ID unique
    Vectors = embedding,  // Le vecteur (float[1024])
    Payload =  // Métadonnées
    {
        ["texte"] = texte,
        ["date"] = DateTime.UtcNow.ToString("o"),
        ["langue"] = "fr",
        ["categorie"] = "tourisme"
    }
};

// 3. Insérer dans Qdrant
await client.UpsertAsync(
    collectionName: "mes_documents",
    points: new[] { point }
);

Console.WriteLine("✅ Point ajouté!");
```

#### Ajouter Plusieurs Points (Batch)
```csharp
// 1. Préparer les textes
var textes = new[]
{
    "Le Maroc est magnifique",
    "Casablanca est une grande ville",
    "La cuisine marocaine est délicieuse"
};

// 2. Générer les embeddings (batch)
var embeddings = embedder.GenerateBatchEmbeddings(textes);

// 3. Créer les points
var points = new List<PointStruct>();
for (int i = 0; i < textes.Length; i++)
{
    points.Add(new PointStruct
    {
        Id = (ulong)i,
        Vectors = embeddings[i],
        Payload =
        {
            ["texte"] = textes[i],
            ["date"] = DateTime.UtcNow.ToString("o")
        }
    });
}

// 4. Insérer tous les points en une fois
await client.UpsertAsync(
    collectionName: "mes_documents",
    points: points
);

Console.WriteLine($"✅ {points.Count} points ajoutés!");
```

#### Générer des IDs Uniques
```csharp
// Option 1: ID séquentiel
ulong id = (ulong)i;

// Option 2: GUID converti
var guid = Guid.NewGuid();
ulong id = (ulong)guid.GetHashCode();

// Option 3: Hash du texte
ulong id = (ulong)texte.GetHashCode();
```

---

### 3. SEARCH - Rechercher

#### Recherche Simple
```csharp
// 1. Créer l'embedding de la requête
var requete = "Informations sur Casablanca";
var embeddingRequete = embedder.GenerateDenseEmbedding(requete);

// 2. Rechercher dans Qdrant
var resultats = await client.SearchAsync(
    collectionName: "mes_documents",
    vector: embeddingRequete,
    limit: 5  // Top 5 résultats
);

// 3. Afficher les résultats
Console.WriteLine($"🔍 {resultats.Count} résultats trouvés:\n");

foreach (var resultat in resultats)
{
    var score = resultat.Score;  // Similarité (0-1)
    var texte = resultat.Payload["texte"].StringValue;
    
    Console.WriteLine($"Score: {score:F4}");
    Console.WriteLine($"Texte: {texte}");
    Console.WriteLine();
}
```

**Exemple de Sortie:**
```
🔍 3 résultats trouvés:

Score: 0.9521
Texte: Casablanca est une grande ville

Score: 0.8734
Texte: Le Maroc est magnifique

Score: 0.7892
Texte: La cuisine marocaine est délicieuse
```

#### Recherche avec Filtres
```csharp
// Rechercher uniquement dans la catégorie "tourisme"
var resultats = await client.SearchAsync(
    collectionName: "mes_documents",
    vector: embeddingRequete,
    filter: new Filter
    {
        Must = new[]
        {
            new Condition
            {
                Field = new FieldCondition
                {
                    Key = "categorie",
                    Match = new Match { Keyword = "tourisme" }
                }
            }
        }
    },
    limit: 5
);
```

#### Recherche avec Seuil de Score
```csharp
// Uniquement les résultats avec score > 0.8
var resultats = await client.SearchAsync(
    collectionName: "mes_documents",
    vector: embeddingRequete,
    limit: 10,
    scoreThreshold: 0.8f  // Seuil minimum
);
```

#### Recherche avec Sélection de Champs
```csharp
// Retourner uniquement certains champs du payload
var resultats = await client.SearchAsync(
    collectionName: "mes_documents",
    vector: embeddingRequete,
    limit: 5,
    payloadSelector: new WithPayloadSelector
    {
        Include = new PayloadIncludeSelector
        {
            Fields = { "texte", "date" }  // Uniquement ces champs
        }
    }
);
```

---

### 4. UPDATE - Mettre à Jour

#### Mettre à Jour le Payload (Métadonnées)
```csharp
// Mettre à jour les métadonnées d'un point
await client.SetPayloadAsync(
    collectionName: "mes_documents",
    payload: new Dictionary<string, Value>
    {
        ["categorie"] = "voyage",
        ["mise_a_jour"] = DateTime.UtcNow.ToString("o")
    },
    pointsSelector: new PointsSelector
    {
        Points = { 1 }  // ID du point à mettre à jour
    }
);

Console.WriteLine("✅ Payload mis à jour!");
```

#### Mettre à Jour le Vecteur (Embedding)
```csharp
// Remplacer complètement un point (vecteur + payload)
var nouveauTexte = "Le Maroc est un magnifique pays d'Afrique du Nord";
var nouvelEmbedding = embedder.GenerateDenseEmbedding(nouveauTexte);

var pointMisAJour = new PointStruct
{
    Id = 1,
    Vectors = nouvelEmbedding,
    Payload =
    {
        ["texte"] = nouveauTexte,
        ["date"] = DateTime.UtcNow.ToString("o")
    }
};

await client.UpsertAsync(
    collectionName: "mes_documents",
    points: new[] { pointMisAJour }
);

Console.WriteLine("✅ Point complètement mis à jour!");
```

#### Ajouter un Champ au Payload
```csharp
// Ajouter un nouveau champ sans supprimer les anciens
await client.SetPayloadAsync(
    collectionName: "mes_documents",
    payload: new Dictionary<string, Value>
    {
        ["auteur"] = "Ahmed",
        ["note"] = 5
    },
    pointsSelector: new PointsSelector
    {
        Points = { 1 }
    }
);
```

#### Supprimer un Champ du Payload
```csharp
// Supprimer un champ spécifique
await client.DeletePayloadAsync(
    collectionName: "mes_documents",
    keys: new[] { "auteur", "note" },
    pointsSelector: new PointsSelector
    {
        Points = { 1 }
    }
);
```

---

### 5. DELETE - Supprimer

#### Supprimer un Point par ID
```csharp
// Supprimer un seul point
await client.DeleteAsync(
    collectionName: "mes_documents",
    ids: new[] { (ulong)1 }
);

Console.WriteLine("✅ Point supprimé!");
```

#### Supprimer Plusieurs Points
```csharp
// Supprimer plusieurs points
await client.DeleteAsync(
    collectionName: "mes_documents",
    ids: new[] { (ulong)1, (ulong)2, (ulong)3 }
);
```

#### Supprimer avec un Filtre
```csharp
// Supprimer tous les points d'une catégorie
await client.DeleteAsync(
    collectionName: "mes_documents",
    filter: new Filter
    {
        Must = new[]
        {
            new Condition
            {
                Field = new FieldCondition
                {
                    Key = "categorie",
                    Match = new Match { Keyword = "obsolete" }
                }
            }
        }
    }
);

Console.WriteLine("✅ Points filtrés supprimés!");
```

#### Vider Toute la Collection
```csharp
// ⚠️ ATTENTION: Supprime TOUS les points!
await client.DeleteAsync(
    collectionName: "mes_documents",
    filter: new Filter()  // Filtre vide = tous les points
);

// Ou supprimer la collection entière
await client.DeleteCollectionAsync("mes_documents");
```

---

## 🚀 Opérations Avancées

### 1. Compter les Points
```csharp
// Compter tous les points
var info = await client.GetCollectionInfoAsync("mes_documents");
var count = info.PointsCount;

Console.WriteLine($"📊 Nombre de points: {count}");
```

### 2. Récupérer un Point par ID
```csharp
// Récupérer un point spécifique
var points = await client.RetrieveAsync(
    collectionName: "mes_documents",
    ids: new[] { (ulong)1 },
    withPayload: true,
    withVectors: false  // Ne pas retourner le vecteur (économie de bande passante)
);

if (points.Any())
{
    var point = points.First();
    Console.WriteLine($"Texte: {point.Payload["texte"].StringValue}");
}
```

### 3. Scroll (Parcourir Tous les Points)
```csharp
// Parcourir tous les points par batch de 100
var offset = (PointId)null;
var allPoints = new List<RetrievedPoint>();

do
{
    var batch = await client.ScrollAsync(
        collectionName: "mes_documents",
        limit: 100,
        offset: offset,
        withPayload: true,
        withVectors: false
    );
    
    allPoints.AddRange(batch.Result);
    offset = batch.NextPageOffset;
    
} while (offset != null);

Console.WriteLine($"📄 Total: {allPoints.Count} points");
```

### 4. Recommandations
```csharp
// Trouver des documents similaires à un ensemble de documents
var resultats = await client.RecommendAsync(
    collectionName: "mes_documents",
    positive: new[] { (ulong)1, (ulong)2 },  // IDs des docs qu'on aime
    negative: new[] { (ulong)5 },            // IDs des docs qu'on n'aime pas
    limit: 5
);

Console.WriteLine("💡 Recommandations:");
foreach (var r in resultats)
{
    Console.WriteLine($"  - {r.Payload["texte"].StringValue}");
}
```

### 5. Recherche Batch
```csharp
// Rechercher plusieurs requêtes en parallèle
var requetes = new[]
{
    "Informations sur Casablanca",
    "Cuisine marocaine",
    "Histoire du Maroc"
};

var embeddings = embedder.GenerateBatchEmbeddings(requetes);

var searchRequests = embeddings.Select(emb => new SearchPoints
{
    CollectionName = "mes_documents",
    Vector = emb,
    Limit = 3
}).ToList();

// Exécuter toutes les recherches en parallèle
var allResults = await client.SearchBatchAsync(
    collectionName: "mes_documents",
    searchPoints: searchRequests
);

for (int i = 0; i < requetes.Length; i++)
{
    Console.WriteLine($"\n🔍 Requête: {requetes[i]}");
    foreach (var result in allResults[i])
    {
        Console.WriteLine($"  - {result.Payload["texte"].StringValue}");
    }
}
```

---

## 💼 Exemples Pratiques

### Exemple Complet: Système RAG
```csharp
using System;
using System.Linq;
using System.Threading.Tasks;
using Qdrant.Client;
using Qdrant.Client.Grpc;

public class RagSystem
{
    private readonly QdrantClient _qdrant;
    private readonly EmbeddingGenerator _embedder;
    private const string CollectionName = "knowledge_base";

    public RagSystem(string qdrantHost, int qdrantPort, string modelPath)
    {
        _qdrant = new QdrantClient(qdrantHost, qdrantPort);
        _embedder = new EmbeddingGenerator(modelPath, "onnx");
    }

    // Initialiser la collection
    public async Task InitializeAsync()
    {
        var collections = await _qdrant.ListCollectionsAsync();
        
        if (!collections.Contains(CollectionName))
        {
            await _qdrant.CreateCollectionAsync(
                collectionName: CollectionName,
                vectorsConfig: new VectorParams
                {
                    Size = 1024,
                    Distance = Distance.Cosine
                }
            );
            Console.WriteLine("✅ Collection créée");
        }
    }

    // Indexer un document (avec chunking)
    public async Task IndexDocumentAsync(string documentId, string content)
    {
        // 1. Découper en chunks
        var chunks = SplitIntoChunks(content, maxWords: 200);
        
        // 2. Générer les embeddings
        var embeddings = _embedder.GenerateBatchEmbeddings(chunks);
        
        // 3. Créer les points
        var points = new List<PointStruct>();
        for (int i = 0; i < chunks.Length; i++)
        {
            var pointId = $"{documentId}_chunk_{i}".GetHashCode();
            
            points.Add(new PointStruct
            {
                Id = (ulong)pointId,
                Vectors = embeddings[i],
                Payload =
                {
                    ["document_id"] = documentId,
                    ["chunk_index"] = i,
                    ["text"] = chunks[i],
                    ["timestamp"] = DateTime.UtcNow.ToString("o")
                }
            });
        }
        
        // 4. Indexer dans Qdrant
        await _qdrant.UpsertAsync(CollectionName, points);
        
        Console.WriteLine($"✅ Document indexé: {chunks.Length} chunks");
    }

    // Rechercher des informations
    public async Task<string[]> SearchAsync(string query, int topK = 5)
    {
        // 1. Générer l'embedding de la requête
        var queryEmbedding = _embedder.GenerateDenseEmbedding(query);
        
        // 2. Rechercher dans Qdrant
        var results = await _qdrant.SearchAsync(
            collectionName: CollectionName,
            vector: queryEmbedding,
            limit: (ulong)topK,
            scoreThreshold: 0.7f
        );
        
        // 3. Extraire les textes
        return results
            .Select(r => r.Payload["text"].StringValue)
            .ToArray();
    }

    // Supprimer un document
    public async Task DeleteDocumentAsync(string documentId)
    {
        await _qdrant.DeleteAsync(
            collectionName: CollectionName,
            filter: new Filter
            {
                Must = new[]
                {
                    new Condition
                    {
                        Field = new FieldCondition
                        {
                            Key = "document_id",
                            Match = new Match { Keyword = documentId }
                        }
                    }
                }
            }
        );
        
        Console.WriteLine($"✅ Document supprimé: {documentId}");
    }

    // Utilitaire: Découper en chunks
    private string[] SplitIntoChunks(string text, int maxWords)
    {
        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var chunks = new List<string>();
        
        for (int i = 0; i < words.Length; i += maxWords)
        {
            var chunk = string.Join(" ", words.Skip(i).Take(maxWords));
            chunks.Add(chunk);
        }
        
        return chunks.ToArray();
    }
}

// Utilisation
class Program
{
    static async Task Main()
    {
        var rag = new RagSystem("localhost", 6334, "onnx/model.onnx");
        await rag.InitializeAsync();
        
        // Indexer des documents
        await rag.IndexDocumentAsync(
            "doc1",
            "Le Maroc est un pays d'Afrique du Nord. Casablanca est sa plus grande ville..."
        );
        
        // Rechercher
        var results = await rag.SearchAsync("Où se trouve Casablanca?");
        
        Console.WriteLine("🔍 Résultats:");
        foreach (var result in results)
        {
            Console.WriteLine($"  - {result}");
        }
        
        // Supprimer
        await rag.DeleteDocumentAsync("doc1");
    }
}
```

---

## ⚡ Performance et Optimisation

### 1. Indexation HNSW

Qdrant utilise **HNSW** (Hierarchical Navigable Small World) - un algorithme très rapide pour la recherche approximative.

**Paramètres de Performance:**
```csharp
await client.CreateCollectionAsync(
    collectionName: "mes_documents",
    vectorsConfig: new VectorParams
    {
        Size = 1024,
        Distance = Distance.Cosine,
        HnswConfig = new HnswConfigDiff
        {
            M = 16,              // Nombre de connexions (défaut: 16)
                                 // Plus élevé = plus précis mais plus lent
            
            EfConstruct = 100    // Taille de la liste dynamique (défaut: 100)
                                 // Plus élevé = meilleure qualité d'indexation
        }
    }
);
```

| Paramètre | Valeur Basse | Valeur Haute | Impact |
|-----------|--------------|--------------|--------|
| `M` | 8-16 | 32-64 | Plus précis mais plus de mémoire |
| `EfConstruct` | 50-100 | 200-500 | Meilleure indexation mais plus lent |

### 2. Batch Operations

**❌ Mauvais (Lent):**
```csharp
// Insérer un par un (1000 appels réseau!)
for (int i = 0; i < 1000; i++)
{
    await client.UpsertAsync(collectionName, new[] { points[i] });
}
```

**✅ Bon (Rapide):**
```csharp
// Insérer par batch de 100 (10 appels réseau)
for (int i = 0; i < points.Count; i += 100)
{
    var batch = points.Skip(i).Take(100).ToList();
    await client.UpsertAsync(collectionName, batch);
}
```

### 3. Optimisation Mémoire
```csharp
// Stocker les vecteurs sur disque (économie RAM)
await client.CreateCollectionAsync(
    collectionName: "mes_documents",
    vectorsConfig: new VectorParams
    {
        Size = 1024,
        Distance = Distance.Cosine,
        OnDisk = true  // Vecteurs sur disque
    }
);
```

**Compromis:**
- ✅ Moins de RAM utilisée
- ❌ Recherche légèrement plus lente

### 4. Quantization (Compression)
```csharp
// Compresser les vecteurs (FP32 → INT8)
await client.UpdateCollectionAsync(
    collectionName: "mes_documents",
    quantizationConfig: new QuantizationConfig
    {
        Scalar = new ScalarQuantization
        {
            Type = QuantizationType.Int8,
            Quantile = 0.99f
        }
    }
);
```

**Avantages:**
- ✅ 4× moins d'espace disque
- ✅ 2-4× plus rapide
- ⚠️ Perte de précision minime (< 1%)

---

## ✅ Bonnes Pratiques

### 1. Nommage des Collections
```csharp
// ❌ Mauvais
"docs"
"collection1"

// ✅ Bon
"knowledge_base_fr"
"product_embeddings_v2"
"user_documents_2024"
```

### 2. Structure du Payload
```csharp
// ✅ Bien structuré
Payload =
{
    // Données essentielles
    ["text"] = content,
    ["document_id"] = docId,
    
    // Métadonnées pour filtrage
    ["category"] = "tourisme",
    ["language"] = "fr",
    ["date"] = "2024-11-15",
    
    // Métadonnées pour affichage
    ["title"] = "Guide du Maroc",
    ["author"] = "Ahmed",
    ["source_url"] = "https://..."
}
```

### 3. Gestion des Erreurs
```csharp
try
{
    await client.UpsertAsync(collectionName, points);
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
{
    Console.WriteLine("Collection n'existe pas, création...");
    await client.CreateCollectionAsync(...);
    await client.UpsertAsync(collectionName, points);
}
catch (RpcException ex)
{
    Console.WriteLine($"Erreur Qdrant: {ex.Status.Detail}");
}
```

### 4. Monitoring
```csharp
// Obtenir des statistiques
var info = await client.GetCollectionInfoAsync("mes_documents");

Console.WriteLine($"Points: {info.PointsCount}");
Console.WriteLine($"Indexed: {info.IndexedVectorsCount}");
Console.WriteLine($"Segments: {info.SegmentsCount}");
Console.WriteLine($"Status: {info.Status}");
```

### 5. Backup
```bash
# Sauvegarder les données Qdrant
docker run -v qdrant_storage:/qdrant/storage \
    -v $(pwd)/backup:/backup \
    qdrant/qdrant \
    ./qdrant --storage-snapshot /backup/snapshot.tar

# Restaurer
docker run -v $(pwd)/backup:/backup \
    -v qdrant_storage:/qdrant/storage \
    qdrant/qdrant \
    ./qdrant --storage-snapshot /backup/snapshot.tar
```

---

## 📚 Ressources

### Documentation Officielle

- 🌐 **Site:** [qdrant.tech](https://qdrant.tech)
- 📖 **Documentation:** [qdrant.tech/documentation](https://qdrant.tech/documentation)
- 💻 **GitHub:** [github.com/qdrant/qdrant](https://github.com/qdrant/qdrant)
- 🐦 **Twitter:** [@qdrant_engine](https://twitter.com/qdrant_engine)

### Client C#

- 📦 **NuGet:** [Qdrant.Client](https://www.nuget.org/packages/Qdrant.Client)
- 💻 **GitHub:** [github.com/qdrant/qdrant-dotnet](https://github.com/qdrant/qdrant-dotnet)
- 📖 **Exemples:** [github.com/qdrant/qdrant-dotnet/tree/master/examples](https://github.com/qdrant/qdrant-dotnet/tree/master/examples)

### Tutoriels

- 🎓 **Quick Start:** [qdrant.tech/documentation/quick-start](https://qdrant.tech/documentation/quick-start/)
- 📘 **Tutorials:** [qdrant.tech/documentation/tutorials](https://qdrant.tech/documentation/tutorials/)
- 🎥 **YouTube:** [Qdrant Channel](https://www.youtube.com/@qdrant)

### Comparaisons

| Feature | Qdrant | Pinecone | Weaviate | Milvus |
|---------|--------|----------|----------|--------|
| **Open Source** | ✅ | ❌ | ✅ | ✅ |
| **Self-hosted** | ✅ | ❌ | ✅ | ✅ |
| **Performance** | ⭐⭐⭐⭐⭐ | ⭐⭐⭐⭐ | ⭐⭐⭐⭐ | ⭐⭐⭐⭐ |
| **Facilité** | ⭐⭐⭐⭐⭐ | ⭐⭐⭐⭐⭐ | ⭐⭐⭐ | ⭐⭐⭐ |
| **Filtres** | ✅ | ✅ | ✅ | ✅ |
| **Coût** | Gratuit | Payant | Gratuit | Gratuit |

---

## 📝 Résumé

### Qdrant en 5 Points

1. **Base Vectorielle** 🗄️
   - Stocke des embeddings (vecteurs)
   - Recherche par similarité sémantique

2. **Ultra-Rapide** ⚡
   - Algorithme HNSW
   - Recherche en millisecondes
   - Millions de vecteurs

3. **Flexible** 🎯
   - Filtres sur métadonnées
   - Plusieurs métriques de distance
   - API riche (REST + gRPC)

4. **Production-Ready** 🏭
   - Écrit en Rust (performant)
   - Open source
   - Docker facile

5. **Cas d'Usage** 💼
   - Recherche sémantique
   - Systèmes RAG
   - Recommandations
   - Détection de duplicatas

### Opérations Principales

| Opération | Méthode | Usage |
|-----------|---------|-------|
| **Create** | `CreateCollectionAsync()` | Créer une collection |
| **Add** | `UpsertAsync()` | Ajouter/Mettre à jour |
| **Search** | `SearchAsync()` | Rechercher par similarité |
| **Update** | `SetPayloadAsync()` | Modifier métadonnées |
| **Delete** | `DeleteAsync()` | Supprimer des points |
| **Count** | `GetCollectionInfoAsync()` | Statistiques |
| **Retrieve** | `RetrieveAsync()` | Récupérer par ID |

---

## 🎯 Conclusion

**Qdrant est la solution idéale pour stocker et rechercher des embeddings.**

Avec Qdrant, vous pouvez:
- ✅ Stocker millions de vecteurs
- ✅ Recherche sémantique ultra-rapide
- ✅ Filtres riches sur métadonnées
- ✅ Facile à déployer (Docker)
- ✅ Performance en production

**Qdrant + BGE-M3 = Stack parfait pour RAG! 🚀**
