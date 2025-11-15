# 📚 Système d'Embeddings BGE-M3 avec .NET

## 🎯 Vue d'Ensemble

Ce projet implémente un système de génération d'embeddings textuels en utilisant le modèle BGE-M3 (ONNX) en C#/.NET. Il permet de convertir du texte en vecteurs numériques pour des applications de recherche sémantique et RAG (Retrieval-Augmented Generation).

---

## 📖 Table des Matières

1. [Concepts Fondamentaux](#concepts-fondamentaux)
   - [Tokenization](#1-tokenization)
   - [Embedding](#2-embedding)
   - [Différence: Tokenization vs Embedding](#3-différence-tokenization-vs-embedding)
   - [Tenseur](#4-tenseur)
   - [Masque d'Attention](#5-masque-dattention)
   - [Mean Pooling](#6-mean-pooling)
   - [Batch Processing](#7-batch-processing)
2. [Le Fichier tokenizer.json](#-pourquoi-tokenizerjs)
3. [Architecture du Système](#-architecture-du-système)
4. [Installation](#-installation)
5. [Utilisation](#-utilisation)
6. [Flux de Données](#-flux-de-données-complet)

---

## 📖 Concepts Fondamentaux

### 1. 🔤 Tokenization

#### Qu'est-ce que c'est?
Le processus de **découper un texte en morceaux** (tokens) et de leur **assigner des numéros d'identification**.

#### Exemple Simple:
```
Texte original: "Bonjour du Maroc!"

↓ Découpage en morceaux ↓

Tokens: ["Bon", "jour", "du", "Maroc", "!"]

↓ Conversion en IDs ↓

Token IDs: [101, 2524, 1543, 8903, 102]
          ↑    ↑     ↑     ↑     ↑
       [CLS] "Bon" "jour" "du"  [SEP]
```

#### Pourquoi?
- **Les ordinateurs ne comprennent que les nombres**, pas le texte
- Chaque token a un ID unique dans le vocabulaire
- C'est la **première étape** avant que le modèle puisse traiter le texte

#### Code:
```csharp
var tokenizer = new BgeTokenizer("onnx");
var ids = tokenizer.Encode("Bonjour du Maroc!");
// Résultat: [101, 2524, 1543, 8903, 102]
```

---

### 2. 🧮 Embedding

#### Qu'est-ce que c'est?
La transformation des tokens en **vecteurs de nombres** qui capturent le **sens sémantique** du texte.

#### Exemple Simple:
```
Texte: "Bonjour du Maroc!"

↓ Après Tokenization ↓

Token IDs: [101, 2524, 1543, 8903, 102]

↓ Modèle IA (BGE-M3) ↓

Embedding (vecteur de 1024 dimensions):
[0.234, -0.456, 0.678, 0.123, -0.890, ..., 0.345]
 ↑      ↑       ↑      ↑      ↑           ↑
Représente différents aspects du sens:
- Politesse
- Géographie
- Langue
- Sentiment
- Contexte
- etc.
```

#### Pourquoi?
- Capture le **sens réel** du texte, pas juste les mots
- Permet de **comparer la similarité** entre textes
- Textes avec sens similaire = vecteurs proches

#### Exemple de Similarité:
```
"Bonjour du Maroc!"    → [0.23, 0.56, 0.78, ...]
"Hello from Morocco!"  → [0.21, 0.54, 0.76, ...]  ← Très similaire!

"J'aime les pommes"    → [0.89, 0.12, -0.34, ...] ← Très différent!
```

---

### 3. 🔄 Différence: Tokenization vs Embedding

| Aspect | Tokenization | Embedding |
|--------|--------------|-----------|
| **Quoi?** | Découpage + Numérotation | Compréhension du sens |
| **Input** | Texte brut | Token IDs |
| **Output** | IDs (petits nombres) | Vecteur (1024 nombres) |
| **Taille** | Petit (3-100 IDs) | Grand (1024 dimensions) |
| **Sens?** | ❌ Non | ✅ Oui |
| **Exemple** | `[101, 2524, 102]` | `[0.23, -0.45, ..., 0.67]` |
| **Utilisation** | Préparation des données | Recherche, comparaison |

#### Analogie Simple:

**Tokenization** = Décomposer une voiture en pièces et leur donner des numéros
```
Voiture: "BMW X5"
Pièces: [Moteur#12, Roues#45, Châssis#78]
```

**Embedding** = Comprendre les caractéristiques de la voiture
```
Voiture: "BMW X5"
Caractéristiques: [Luxe: 0.9, Vitesse: 0.8, Taille: 0.7, Prix: 0.85, ...]
```

---

### 4. 📦 Tenseur (Tensor)

#### Qu'est-ce que c'est?
Un **tableau multidimensionnel**, comme une matrice ou un cube de nombres.

#### Visualisation:
```
Array 1D (liste simple):
[101, 2524, 8903, 102]

Tenseur 2D (tableau/matrice):
[
  [101, 2524, 8903, 102]  ← Ligne 0 = Phrase 1
]

Tenseur 3D (cube):
[
  [                        ← Batch 0
    [101, 2524, 8903],     ← Phrase 1
    [105, 3421, 9876]      ← Phrase 2
  ]
]
```

#### Pourquoi 2D?
Les modèles ML traitent des **batches** (lots):
- **Lignes** = nombre de phrases
- **Colonnes** = nombre de tokens
```
Format: [batch_size, sequence_length]
Exemple: [2, 4] = 2 phrases de 4 tokens chacune
```

---

### 5. 🎭 Masque d'Attention (Attention Mask)

#### Qu'est-ce que c'est?
Un tableau de **1 et 0** qui dit au modèle: **"Écoute ça (1), ignore ça (0)"**.

#### Le Problème du Padding:
```
Phrase 1: "Bonjour"        → 3 tokens
Phrase 2: "Hello Morocco"  → 4 tokens

❌ Impossible de faire une matrice avec des longueurs différentes!
```

#### La Solution: Padding + Masque
```
Après Padding (égaliser à 4 tokens):
Phrase 1: [101, 2524, 102,   0  ]  ← 1 zéro ajouté (padding)
Phrase 2: [101, 3421, 8765, 102]  ← Déjà 4 tokens

Masque d'Attention:
Phrase 1: [ 1,   1,    1,   0]  ← "Écoute les 3 premiers, ignore le dernier"
Phrase 2: [ 1,   1,    1,   1]  ← "Écoute tout"
```

#### Pourquoi Important?
Sans masque, le modèle traiterait le padding (0) comme un vrai mot!
```
Sans masque:
Modèle pense: "Bonjour du Maroc [token_inconnu]"  ❌

Avec masque:
Modèle sait: "Bonjour du Maroc (et ignore le padding)"  ✅
```

#### Analogie:
```
🧑 🧑 🧑 💺 💺  ← Classe avec 3 élèves et 2 chaises vides

Masque: [1, 1, 1, 0, 0]  ← "Pose des questions aux 3 premiers"
```

---

### 6. 🔄 Mean Pooling

#### Qu'est-ce que c'est?
Faire la **moyenne** des embeddings de tous les tokens pour obtenir UN SEUL vecteur représentant le texte entier.

#### Le Problème:
```
Texte: "Bonjour du Maroc!" (4 tokens)

Le modèle retourne: 4 tokens × 1024 dimensions = 4096 valeurs ❌
On veut: 1 embedding × 1024 dimensions = 1024 valeurs ✅
```

#### La Solution: Mean Pooling
```
Token 0: [0.1, 0.2, 0.3, ..., 0.9]  (1024 valeurs)
Token 1: [0.4, 0.5, 0.6, ..., 0.8]  (1024 valeurs)
Token 2: [0.7, 0.3, 0.2, ..., 0.5]  (1024 valeurs)
Token 3: [0.2, 0.9, 0.4, ..., 0.7]  (1024 valeurs)

↓ MEAN POOLING (faire la moyenne) ↓

Dimension 0: (0.1 + 0.4 + 0.7 + 0.2) / 4 = 0.35
Dimension 1: (0.2 + 0.5 + 0.3 + 0.9) / 4 = 0.475
Dimension 2: (0.3 + 0.6 + 0.2 + 0.4) / 4 = 0.375
...

Résultat: [0.35, 0.475, 0.375, ..., 0.725]  (1024 valeurs) ✅
```

#### Pourquoi?
- **Réduit** la taille (4096 → 1024)
- **Capture** le sens global du texte
- **Méthode standard** utilisée par BERT, BGE, etc.

---

### 7. 📊 Batch Processing

#### Qu'est-ce que c'est?
Traiter **plusieurs textes en même temps** au lieu d'un par un.

#### Comparaison:

**❌ Un par Un (Lent):**
```
Chunk 1 → Modèle → Embedding 1  (100ms)
Chunk 2 → Modèle → Embedding 2  (100ms)
Chunk 3 → Modèle → Embedding 3  (100ms)

Total: 300ms
```

**✅ Batch (Rapide):**
```
[Chunk 1, Chunk 2, Chunk 3] → Modèle → [Emb1, Emb2, Emb3]  (150ms)

Total: 150ms (2× plus rapide!)
```

#### Avantages:
- ⚡ **Plus rapide** (2-4× selon taille du batch)
- 💪 **Meilleure utilisation** du CPU/GPU
- 🚀 **Essentiel** pour la production

---

## 🗂️ Pourquoi tokenizer.json?

### Le Rôle du Fichier `tokenizer.json`
```csharp
var tokPath = Path.Combine(modelDir, "tokenizer.json");
_tokenizer = new Tokenizer(tokPath);
```

#### Qu'est-ce que c'est?

Le fichier `tokenizer.json` est un **dictionnaire complet** qui contient:

1. **Le Vocabulaire** - Tous les tokens connus par le modèle
2. **Les Règles** - Comment découper le texte
3. **Les Tokens Spéciaux** - `[CLS]`, `[SEP]`, `[PAD]`, etc.
4. **La Configuration** - Paramètres de tokenization

#### Structure Simplifiée:
```json
{
  "version": "1.0",
  "model": {
    "vocab": {
      "Bon": 2524,
      "jour": 1543,
      "du": 8903,
      "Maroc": 15678,
      "[CLS]": 101,
      "[SEP]": 102,
      "[PAD]": 0,
      ...
    }
  },
  "normalizer": {
    "type": "BertNormalizer",
    "lowercase": true
  },
  "pre_tokenizer": {
    "type": "BertPreTokenizer"
  }
}
```

#### Pourquoi On en a Besoin?

**1. Vocabulaire Massif**
```
BGE-M3 connaît ~250,000 tokens différents!
Impossible de coder ça dans le programme.
```

**2. Règles Complexes**
```
Comment découper "l'anticonstitutionnellement"?
→ ["l", "'", "anti", "constitution", "nelle", "ment"]

Le fichier tokenizer.json contient toutes ces règles!
```

**3. Cohérence avec le Modèle**
```
Le modèle ONNX a été entraîné avec CE tokenizer spécifique.
Si on utilise un autre tokenizer → Résultats incorrects!

C'est comme utiliser un décodeur différent:
Message codé: "Xgpwrfs" 
Mauvais décodeur: "Kzqmtel" ❌
Bon décodeur: "Bonjour" ✅
```

#### Analogie Simple:

Imaginez un **traducteur humain** avec son **dictionnaire**:
```
Sans dictionnaire (tokenizer.json):
Traducteur: "Je ne connais que 100 mots basiques"
Résultat: Traduction approximative ❌

Avec dictionnaire (tokenizer.json):
Traducteur: "J'ai accès à 250,000 mots + règles de grammaire"
Résultat: Traduction précise ✅
```

#### Exemple Concret:

**Sans tokenizer.json:**
```csharp
// Impossible de savoir comment découper:
"Bonjour" → ??? 
"مرحبا" → ???
"anticonstitutionnellement" → ???
```

**Avec tokenizer.json:**
```csharp
var tokenizer = new Tokenizer("onnx/tokenizer.json");

tokenizer.Encode("Bonjour");
// → [101, 2524, 102] ✅

tokenizer.Encode("مرحبا");
// → [101, 45678, 102] ✅

tokenizer.Encode("anticonstitutionnellement");
// → [101, 1234, 5678, 9012, 3456, 102] ✅
```

#### Points Importants:

1. **Un tokenizer par modèle**
   - Chaque modèle (BERT, GPT, BGE) a son propre tokenizer
   - On ne peut PAS mélanger les tokenizers

2. **Doit correspondre au modèle ONNX**
   - Le tokenizer.json doit venir du MÊME modèle
   - Sinon: garbage in → garbage out

3. **Multilingue**
   - BGE-M3 supporte 100+ langues
   - Tout ça est dans le tokenizer.json

---

## 🏗️ Architecture du Système
```
┌─────────────────────────────────────────────────────────┐
│                    SYSTÈME COMPLET                      │
└─────────────────────────────────────────────────────────┘

1. TEXTE BRUT
   "Bonjour du Maroc!"
         ↓
2. TOKENIZATION (BgeTokenizer + tokenizer.json)
   [101, 2524, 1543, 8903, 102]
         ↓
3. MASQUE D'ATTENTION
   [1, 1, 1, 1, 1]
         ↓
4. TRANSFORMATION EN TENSEURS 2D
   idsTensor:   [[101, 2524, 1543, 8903, 102]]
   attnTensor:  [[1, 1, 1, 1, 1]]
         ↓
5. MODÈLE ONNX (BGE-M3)
   Analyse le sens du texte
         ↓
6. OUTPUT: Embeddings de tous les tokens
   [5 tokens × 1024 dims] = 5120 valeurs
         ↓
7. MEAN POOLING
   Moyenne → 1024 dimensions
         ↓
8. EMBEDDING FINAL
   [0.234, -0.456, ..., 0.345] (1024 valeurs)
         ↓
9. STOCKAGE QDRANT
   Base de données vectorielle
```

---

## 💻 Installation

### Prérequis

- .NET 6.0 ou supérieur
- Docker (pour Qdrant)

### Packages NuGet
```bash
dotnet add package Microsoft.ML.OnnxRuntime
dotnet add package Tokenizers.DotNet
dotnet add package Qdrant.Client
```

### Démarrer Qdrant
```bash
docker run -p 6333:6333 -p 6334:6334 qdrant/qdrant
```

### Structure des Fichiers
```
Projet/
│
├── Program.cs
├── EmbeddingGenerator.cs
├── BgeTokenizer.cs
│
└── onnx/
    ├── model_optimized.onnx    ← Modèle BGE-M3
    └── tokenizer.json           ← Vocabulaire et règles
```

---

## 🚀 Utilisation

### Exemple 1: Un Seul Texte
```csharp
using var embedder = new EmbeddingGenerator("onnx/model_optimized.onnx", "onnx");

var embedding = embedder.GenerateDenseEmbedding("Bonjour du Maroc!");
// Résultat: float[1024]

Console.WriteLine($"Dimension: {embedding.Length}");
// Output: Dimension: 1024
```

### Exemple 2: Batch de Textes
```csharp
var texts = new[]
{
    "Le Maroc est un pays magnifique",
    "J'adore la cuisine marocaine",
    "Casablanca est une grande ville"
};

var embeddings = embedder.GenerateBatchEmbeddings(texts);
// Résultat: float[3][1024]

foreach (var emb in embeddings)
{
    Console.WriteLine($"Embedding: {emb.Length} dimensions");
}
```

### Exemple 3: Indexation dans Qdrant
```csharp
var qdrantClient = new QdrantClient("localhost", 6334);

// Créer la collection
await qdrantClient.CreateCollectionAsync(
    collectionName: "mes_documents",
    vectorsConfig: new VectorParams
    {
        Size = 1024,
        Distance = Distance.Cosine
    }
);

// Indexer des documents
var chunks = ["Chunk 1...", "Chunk 2...", "Chunk 3..."];
var embeddings = embedder.GenerateBatchEmbeddings(chunks);

for (int i = 0; i < chunks.Length; i++)
{
    await qdrantClient.UpsertAsync(
        collectionName: "mes_documents",
        points: new[]
        {
            new PointStruct
            {
                Id = (ulong)i,
                Vectors = embeddings[i],
                Payload = { ["texte"] = chunks[i] }
            }
        }
    );
}
```

### Exemple 4: Recherche Sémantique
```csharp
// Générer l'embedding de la requête
var requete = "Informations sur le Maroc";
var embeddingRequete = embedder.GenerateDenseEmbedding(requete);

// Rechercher dans Qdrant
var resultats = await qdrantClient.SearchAsync(
    collectionName: "mes_documents",
    vector: embeddingRequete,
    limit: 5
);

foreach (var resultat in resultats)
{
    Console.WriteLine($"Score: {resultat.Score} - {resultat.Payload["texte"]}");
}
```

---

## 🔄 Flux de Données Complet

### Scénario: Indexer un Document PDF
```
1. DOCUMENT PDF
   "Guide du Maroc - 100 pages"
         ↓
2. EXTRACTION DU TEXTE
   "Le Maroc est situé... Casablanca est..."
         ↓
3. CHUNKING (Découpage)
   Chunk 1: "Le Maroc est situé en Afrique du Nord..."
   Chunk 2: "Casablanca est la plus grande ville..."
   Chunk 3: "La cuisine marocaine est réputée..."
   ... (100 chunks)
         ↓
4. BATCH PROCESSING
   Lots de 16 chunks à la fois
         ↓
5. TOKENIZATION
   Chunk 1 → [101, 2524, 1543, ...]
   Chunk 2 → [101, 3421, 8765, ...]
   ...
         ↓
6. PADDING
   Égaliser toutes les longueurs
   + Créer les masques d'attention
         ↓
7. TENSEURS 2D
   Shape: [16, max_length]
         ↓
8. MODÈLE ONNX
   Traite les 16 chunks en parallèle
         ↓
9. MEAN POOLING
   16 × 1024 embeddings
         ↓
10. STOCKAGE QDRANT
    100 embeddings indexés
         ↓
11. RECHERCHE DISPONIBLE
    "Où se trouve Casablanca?" → Trouve Chunk 2
```

---

## 📊 Performance

### Batch Size Recommandés

| Hardware | Batch Size | Vitesse |
|----------|-----------|---------|
| CPU | 8-16 | ~2× plus rapide |
| GPU (CUDA) | 32-64 | ~4× plus rapide |

### Exemple de Gains
```
1000 chunks à traiter:

❌ Un par un: 1000 appels × 100ms = 100 secondes

✅ Batch de 16: 63 appels × 150ms = 9.5 secondes

🚀 Gain: 10× plus rapide!
```

---

## ❓ FAQ

### Q: Pourquoi 1024 dimensions?
**R:** C'est la taille fixée par le modèle BGE-M3. C'est un bon compromis entre qualité et performance.

### Q: Puis-je utiliser un autre tokenizer.json?
**R:** Non! Le tokenizer.json doit correspondre EXACTEMENT au modèle ONNX. Sinon, les résultats seront incorrects.

### Q: Que faire si j'obtiens 89088 dimensions au lieu de 1024?
**R:** Le mean pooling n'a pas été appliqué. Le code corrigé dans ce projet gère automatiquement ce cas.

### Q: Quelle est la différence entre tokenization et embedding?
**R:** 
- **Tokenization** = Découper et numéroter (pas de sens)
- **Embedding** = Comprendre le sens (vecteur sémantique)

### Q: Pourquoi le masque d'attention est-il important?
**R:** Il empêche le modèle de traiter le padding comme de vrais mots, ce qui fausserait les résultats.

---

## 📚 Ressources

- [Documentation BGE-M3](https://huggingface.co/BAAI/bge-m3)
- [ONNX Runtime](https://onnxruntime.ai/)
- [Qdrant Documentation](https://qdrant.tech/documentation/)
- [Tokenizers.NET](https://github.com/NiklasGustafsson/Tokenizers.NET)

---

## 📝 Licence

Ce projet est fourni à des fins éducatives.

---

## 🙏 Remerciements

Merci pour votre attention et votre patience dans l'apprentissage de ces concepts! 🎓✨

---

**Créé avec ❤️ pour l'enseignement des systèmes d'embeddings**