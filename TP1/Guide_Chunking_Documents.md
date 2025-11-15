# Guide Complet du Chunking de Documents

**Document pédagogique - Traitement de documents et IA**

---

## Table des matières

1. Introduction au Chunking
2. Les 4 Stratégies de Chunking
3. Comment Choisir la Taille des Chunks
4. Comparaison et Cas d'Usage

---

## 1. Introduction au Chunking

### Qu'est-ce que le chunking?

Le **chunking** (découpage) est le processus de division d'un document long en morceaux plus petits et gérables appelés **chunks**.

### Pourquoi faire du chunking?

**Raisons techniques:**
- Les modèles d'IA (LLMs) ont des **limites de tokens** (ex: GPT-3.5 = 4,096 tokens)
- Les bases de données vectorielles fonctionnent mieux avec des segments courts
- Optimiser les coûts des API (on paie par token)

**Raisons pratiques:**
- Améliorer la **recherche** dans les documents (retrouver info précise)
- Faciliter le **Question-Answering** (RAG - Retrieval Augmented Generation)
- Permettre le **traitement parallèle** de grands documents

### Exemple simple:

```
Document original (5,000 mots):
"Chapitre 1: Introduction à Python. Python est un langage...
 Chapitre 2: Variables et Types. Les variables en Python...
 Chapitre 3: Fonctions. Une fonction se définit avec def..."

Après chunking (3 chunks):
Chunk 1: "Chapitre 1: Introduction à Python. Python est..."
Chunk 2: "Chapitre 2: Variables et Types. Les variables..."
Chunk 3: "Chapitre 3: Fonctions. Une fonction se définit..."
```

---

## 2. Les 4 Stratégies de Chunking

### 2.1 Length-Based Chunking (Par longueur)

**Principe:** Découper le texte tous les N caractères ou tokens.

**Comment ça marche:**
```
Texte: "Ceci est un document très long avec beaucoup de contenu..."

Paramètres:
- chunk_size = 100 caractères
- overlap = 20 caractères

Résultat:
Chunk 1: [0-100]   "Ceci est un document très long avec..."
Chunk 2: [80-180]  "...avec beaucoup de contenu qui parle..."
Chunk 3: [160-260] "...qui parle de plusieurs sujets..."
```

**Caractéristiques:**

| Avantages | Inconvénients |
|-----------|---------------|
| ✅ Très simple à implémenter | ❌ Coupe au milieu des phrases |
| ✅ Taille prévisible | ❌ Perd le contexte sémantique |
| ✅ Rapide (performance) | ❌ Peut séparer des infos liées |
| ✅ Idéal pour limites strictes | ❌ Résultats de mauvaise qualité |

**Cas d'usage:**
- Quand vous avez une **limite stricte** de tokens (API)
- Documents **sans structure** claire
- Besoin de **performance maximale**

**Exemple de code:**
```csharp
public List<string> ChunkByLength(string text, int chunkSize, int overlap)
{
    var chunks = new List<string>();
    var position = 0;
    
    while (position < text.Length)
    {
        var length = Math.Min(chunkSize, text.Length - position);
        chunks.Add(text.Substring(position, length));
        position += chunkSize - overlap;
    }
    
    return chunks;
}
```

---

### 2.2 Regex-Based Chunking (Par expressions régulières)

**Principe:** Utiliser des patterns regex pour découper intelligemment selon des séparateurs naturels.

**Comment ça marche:**
```
Texte original:
"Introduction au projet.

Ce projet vise à améliorer les performances. Il utilise des technologies modernes.

Conclusion: Les résultats sont prometteurs."

Pattern regex: \n\n (double saut de ligne)

Résultat:
Chunk 1: "Introduction au projet."
Chunk 2: "Ce projet vise à améliorer les performances..."
Chunk 3: "Conclusion: Les résultats sont prometteurs."
```

**Patterns regex courants:**

| Pattern | Description | Exemple |
|---------|-------------|---------|
| `\n\n+` | Paragraphes | Double saut de ligne |
| `[.!?]\s+` | Phrases | Point + espace |
| `^\d+\.` | Sections numérotées | "1.", "2.", etc. |
| `^#{1,6}\s` | Titres Markdown | "# Titre", "## Sous-titre" |

**Caractéristiques:**

| Avantages | Inconvénients |
|-----------|---------------|
| ✅ Respecte la structure du texte | ❌ Taille variable des chunks |
| ✅ Chunks sémantiquement cohérents | ❌ Peut créer chunks trop grands/petits |
| ✅ Flexible (personnalisable) | ❌ Nécessite de connaître la structure |
| ✅ Meilleure qualité que length-based | ❌ Plus lent que length-based |

**Cas d'usage:**
- Documents **bien structurés** (articles, rapports)
- Quand vous voulez **garder les paragraphes intacts**
- Texte littéraire, documentation

**Exemple de code:**
```csharp
public List<string> ChunkByRegex(string text, string pattern)
{
    var regex = new Regex(pattern);
    var parts = regex.Split(text);
    
    return parts
        .Where(p => !string.IsNullOrWhiteSpace(p))
        .Select(p => p.Trim())
        .ToList();
}

// Utilisation:
var chunks = ChunkByRegex(text, @"\n\n+"); // Par paragraphe
var chunks = ChunkByRegex(text, @"[.!?]\s+"); // Par phrase
```

---

### 2.3 HTML/Markdown-Based Chunking (Par structure)

**Principe:** Parser la structure hiérarchique du document (balises, titres) et découper selon cette logique.

**Comment ça marche:**

**Exemple Markdown:**
```markdown
# Introduction
Ceci est l'introduction de notre projet.

## Objectifs
- Objectif 1
- Objectif 2

## Méthodologie
Nous utilisons une approche agile.

# Conclusion
Les résultats sont positifs.
```

**Résultat du chunking:**
```json
Chunk 1: {
  "heading": "Introduction",
  "level": 1,
  "content": "Ceci est l'introduction de notre projet."
}

Chunk 2: {
  "heading": "Objectifs",
  "level": 2,
  "parent": "Introduction",
  "content": "- Objectif 1\n- Objectif 2"
}

Chunk 3: {
  "heading": "Méthodologie",
  "level": 2,
  "parent": "Introduction",
  "content": "Nous utilisons une approche agile."
}

Chunk 4: {
  "heading": "Conclusion",
  "level": 1,
  "content": "Les résultats sont positifs."
}
```

**Exemple HTML:**
```html
<article>
  <h1>Titre principal</h1>
  <p>Paragraphe 1</p>
  
  <section>
    <h2>Sous-titre</h2>
    <p>Paragraphe 2</p>
  </section>
</article>
```

**Découpage:**
- Chunk 1: `<h1>` + paragraphe associé
- Chunk 2: `<section>` complète avec `<h2>` + paragraphe

**Caractéristiques:**

| Avantages | Inconvénients |
|-----------|---------------|
| ✅ Contexte sémantique préservé | ❌ Plus complexe à implémenter |
| ✅ Garde la hiérarchie (H1→H2→H3) | ❌ Nécessite un parser |
| ✅ Chunks logiques et cohérents | ❌ Taille très variable |
| ✅ Métadonnées riches (parent, level) | ❌ Fonctionne que sur docs structurés |

**Cas d'usage:**
- **Documentation technique**
- Pages web (HTML)
- Fichiers Markdown (README, wikis)
- Quand la **hiérarchie est importante** (RAG)

**Exemple de code:**
```csharp
public class StructuredChunk
{
    public string Heading { get; set; }
    public int Level { get; set; }
    public string Content { get; set; }
    public string? ParentHeading { get; set; }
}

public List<StructuredChunk> ChunkByMarkdown(string markdown)
{
    var chunks = new List<StructuredChunk>();
    var lines = markdown.Split('\n');
    
    string? currentHeading = null;
    int currentLevel = 0;
    var content = new StringBuilder();
    
    foreach (var line in lines)
    {
        // Détecter les titres Markdown (# ou ##)
        if (line.StartsWith("#"))
        {
            // Sauvegarder le chunk précédent
            if (content.Length > 0)
            {
                chunks.Add(new StructuredChunk
                {
                    Heading = currentHeading,
                    Level = currentLevel,
                    Content = content.ToString().Trim()
                });
                content.Clear();
            }
            
            // Nouveau titre
            currentLevel = line.TakeWhile(c => c == '#').Count();
            currentHeading = line.TrimStart('#').Trim();
        }
        else
        {
            content.AppendLine(line);
        }
    }
    
    return chunks;
}
```

---

### 2.4 Semantic Chunking (Par similarité sémantique)

**Principe:** Utiliser l'IA pour comprendre le **sens** du texte et découper selon la similarité sémantique entre phrases.

**Comment ça marche:**

**Étape 1: Générer les embeddings**
```
Phrase 1: "Les chats sont des animaux domestiques"
  → Embedding: [0.2, 0.8, 0.1, 0.3, ...]

Phrase 2: "Ils aiment dormir toute la journée"
  → Embedding: [0.3, 0.7, 0.2, 0.4, ...]

Phrase 3: "Les voitures roulent sur la route"
  → Embedding: [0.9, 0.1, 0.3, 0.2, ...]
```

**Étape 2: Calculer la similarité**
```
Similarité(Phrase 1, Phrase 2) = 95% → Même sujet (chats)
Similarité(Phrase 2, Phrase 3) = 15% → Sujet différent!
```

**Étape 3: Découper quand similarité chute**
```
Chunk 1: "Les chats sont des animaux domestiques. Ils aiment dormir..."
         (Similarité haute: 95%)
         
Chunk 2: "Les voitures roulent sur la route..."
         (Nouvelle section: similarité a chuté à 15%)
```

**Algorithme détaillé:**
```
1. Diviser le texte en phrases
2. Générer un embedding pour chaque phrase (via API IA)
3. Calculer similarité cosine entre phrases consécutives
4. Si similarité < threshold (ex: 70%) → Nouveau chunk
5. Fusionner les petits chunks adjacents si nécessaire
```

**Exemple concret:**
```
Texte:
"Python est un langage de programmation. Il est facile à apprendre.
JavaScript est utilisé pour le web. React est un framework JS.
La cuisine française est réputée. Les croissants sont délicieux."

Semantic Chunking:

Chunk 1 (Topic: Python):
  "Python est un langage de programmation. Il est facile à apprendre."
  Similarité interne: 92%

Chunk 2 (Topic: JavaScript):
  "JavaScript est utilisé pour le web. React est un framework JS."
  Similarité interne: 88%
  Similarité avec Chunk 1: 65% (nouveau chunk!)

Chunk 3 (Topic: Cuisine):
  "La cuisine française est réputée. Les croissants sont délicieux."
  Similarité avec Chunk 2: 12% (nouveau chunk!)
```

**Caractéristiques:**

| Avantages | Inconvénients |
|-----------|---------------|
| ✅✅ Meilleure qualité possible | ❌ Très coûteux (API embeddings) |
| ✅ Chunks cohérents par sujet | ❌ Lent (calcul des embeddings) |
| ✅ Indépendant de la structure | ❌ Complexe à implémenter |
| ✅ Idéal pour RAG/Search | ❌ Pas déterministe |

**Cas d'usage:**
- **RAG de haute qualité** (Question-Answering)
- Recherche sémantique avancée
- Quand le budget le permet
- Documents sans structure claire

**Bibliothèques .NET:**
- `Microsoft.SemanticKernel` (Embeddings API)
- `ONNX Runtime` + SentenceTransformers (local, gratuit)
- `Ollama .NET` (embeddings locaux)

**Exemple de code conceptuel:**
```csharp
public async Task<List<string>> ChunkBySemantic(
    string text, 
    IEmbeddingService embeddingService,
    double threshold = 0.7)
{
    // 1. Diviser en phrases
    var sentences = text.Split(new[] { '.', '!', '?' });
    
    // 2. Générer embeddings
    var embeddings = new List<float[]>();
    foreach (var sentence in sentences)
    {
        var embedding = await embeddingService.GenerateEmbedding(sentence);
        embeddings.Add(embedding);
    }
    
    // 3. Calculer similarités et chunker
    var chunks = new List<string>();
    var currentChunk = new StringBuilder();
    
    for (int i = 0; i < sentences.Length - 1; i++)
    {
        currentChunk.Append(sentences[i] + ". ");
        
        var similarity = CosineSimilarity(embeddings[i], embeddings[i + 1]);
        
        if (similarity < threshold)
        {
            // Nouvelle section détectée
            chunks.Add(currentChunk.ToString().Trim());
            currentChunk.Clear();
        }
    }
    
    return chunks;
}

private double CosineSimilarity(float[] a, float[] b)
{
    var dot = a.Zip(b, (x, y) => x * y).Sum();
    var magA = Math.Sqrt(a.Sum(x => x * x));
    var magB = Math.Sqrt(b.Sum(x => x * x));
    return dot / (magA * magB);
}
```

---

## 3. Comment Choisir la Taille des Chunks

### 3.1 Facteurs à considérer

**A. Limites techniques**

| Modèle LLM | Context Window | Chunk Recommandé |
|------------|----------------|------------------|
| GPT-3.5 | 4,096 tokens | 500-1,000 tokens |
| GPT-4 | 8,192 tokens | 1,000-2,000 tokens |
| GPT-4 Turbo | 128,000 tokens | 2,000-4,000 tokens |
| Claude 2 | 100,000 tokens | 2,000-5,000 tokens |
| Llama 2 | 4,096 tokens | 500-1,000 tokens |
| Mistral 7B | 8,192 tokens | 1,000-2,000 tokens |

**Formule de base:**
```
Chunk size = (Context Window / 4) - (Prompt + Response)

Exemple pour GPT-3.5:
= (4,096 / 4) - (200 + 500)
= 1,024 - 700
= 324 tokens recommandés
```

**B. Type de contenu**

| Type de Document | Taille Recommandée | Raison |
|------------------|-------------------|--------|
| Documentation technique | 300-500 tokens | Besoin de contexte complet |
| Articles de blog | 200-400 tokens | Paragraphes autonomes |
| Code source | 100-300 tokens | Garder fonctions entières |
| JSON/CSV | 50-200 tokens | Structures répétitives |
| Transcriptions | 400-800 tokens | Conversations longues |
| Documents légaux | 600-1,000 tokens | Clauses complexes |

**C. Use case**

| Use Case | Taille Optimale | Top_k | Contexte Total |
|----------|----------------|-------|----------------|
| Question-Answering (RAG) | 300 tokens | 5 | 1,500 tokens |
| Summarization | 1,000 tokens | 3 | 3,000 tokens |
| Search / Discovery | 200 tokens | 10 | 2,000 tokens |
| Fine-tuning | 500-2,000 tokens | N/A | Variable |

---

### 3.2 Conversions utiles

**Tokens ↔ Caractères:**
```
Anglais:  1 token ≈ 4 caractères
Français: 1 token ≈ 4-5 caractères
Code:     1 token ≈ 3-4 caractères

Exemple:
400 tokens en français = 1,600-2,000 caractères
```

**Tokens ↔ Mots:**
```
Anglais:  1 token ≈ 0.75 mots
Français: 1 token ≈ 0.65 mots

Exemple:
400 tokens ≈ 300 mots (anglais)
400 tokens ≈ 260 mots (français)
```

---

### 3.3 Règles empiriques (Best Practices)

**Règle #1: La règle d'or**
```
Chunk size = Taille moyenne d'un paragraphe × 2-3

Si paragraphes = 150 tokens en moyenne
→ Chunks de 300-450 tokens
```

**Règle #2: Test de cohérence**
```
Question: "Ce chunk peut-il répondre à une question seul?"

✅ OUI → Bonne taille
❌ NON → Trop petit, augmenter la taille
```

**Règle #3: Ratio de récupération**
```
Pour RAG avec top_k = 5:

Si chunk = 200 tokens:
  5 chunks × 200 = 1,000 tokens de contexte
  → Bon pour GPT-3.5

Si chunk = 1,000 tokens:
  5 chunks × 1,000 = 5,000 tokens
  → Trop pour GPT-3.5, OK pour GPT-4
```

**Règle #4: Overlap (chevauchement)**
```
Overlap = 10-20% de la taille du chunk

Chunk = 500 tokens → Overlap = 50-100 tokens

Pourquoi l'overlap?
✅ Évite de couper au milieu d'une idée
✅ Garde le contexte entre chunks
✅ Améliore la recherche vectorielle
```

---

### 3.4 Tableau de décision rapide

| Use Case | Tokens | Caractères | Overlap | Stratégie |
|----------|--------|-----------|---------|-----------|
| RAG général | 300-500 | 1,500-2,500 | 50-100 | Regex ou Semantic |
| Code docs | 400-600 | 2,000-3,000 | 80-120 | Structure (Markdown) |
| Articles | 200-400 | 1,000-2,000 | 40-80 | Regex (paragraphes) |
| Transcriptions | 500-800 | 2,500-4,000 | 100-160 | Length + Overlap |
| FAQ / Q&A | 150-300 | 750-1,500 | 30-60 | Regex (questions) |
| Juridique | 600-1,000 | 3,000-5,000 | 120-200 | Structure |
| Search | 100-200 | 500-1,000 | 20-40 | Semantic |

---

## 4. Comparaison et Cas d'Usage

### 4.1 Tableau comparatif global

| Critère | Length | Regex | Markdown/HTML | Semantic |
|---------|--------|-------|---------------|----------|
| **Complexité** | ⭐ Simple | ⭐⭐ Moyen | ⭐⭐⭐ Complexe | ⭐⭐⭐⭐ Très complexe |
| **Performance** | ✅✅ Rapide | ✅ Moyen | ✅ Moyen | ❌ Lent |
| **Qualité** | ⭐⭐ Faible | ⭐⭐⭐ Bonne | ⭐⭐⭐⭐ Excellente | ⭐⭐⭐⭐⭐ Optimale |
| **Taille prévisible** | ✅ Oui | ❌ Non | ❌ Non | ❌ Non |
| **Contexte préservé** | ❌ Non | ✅ Partiel | ✅✅ Excellent | ✅✅ Excellent |
| **Coût** | 💰 Gratuit | 💰 Gratuit | 💰 Gratuit | 💰💰💰 Élevé |
| **Dépendances** | Aucune | Aucune | Parser nécessaire | API embeddings |

---

### 4.2 Exemple visuel complet

**Document de test:**
```
# Chapitre 1: Introduction

Ce projet est important. Il vise à résoudre un problème complexe
qui affecte de nombreuses personnes.

## Section 1.1: Objectifs

Nos objectifs sont clairs. Nous voulons améliorer la situation.
```

**Résultats selon chaque stratégie:**

#### **Length-Based (60 chars):**
```
Chunk 1: "# Chapitre 1: Introduction\n\nCe projet est important. I"
Chunk 2: "Il vise à résoudre un problème complexe qui affecte de "
Chunk 3: "nombreuses personnes.\n\n## Section 1.1: Objectifs\n\nNos"
Chunk 4: " objectifs sont clairs. Nous voulons améliorer la situ"

❌ Problèmes:
- Coupe les mots ("I" / "Il", "Nos" / " objectifs")
- Perd la structure (titres coupés)
- Impossible à comprendre seul
```

#### **Regex-Based (pattern: \n\n):**
```
Chunk 1: "# Chapitre 1: Introduction"
Chunk 2: "Ce projet est important. Il vise à résoudre un problème 
         complexe qui affecte de nombreuses personnes."
Chunk 3: "## Section 1.1: Objectifs"
Chunk 4: "Nos objectifs sont clairs. Nous voulons améliorer la situation."

✅ Avantages:
- Respecte les paragraphes
- Lisible et cohérent

⚠️ Problème:
- Titres séparés du contenu
- Perd la hiérarchie
```

#### **Markdown-Based:**
```
Chunk 1:
  heading: "Chapitre 1: Introduction"
  level: 1
  content: "Ce projet est important. Il vise à résoudre un problème 
           complexe qui affecte de nombreuses personnes."

Chunk 2:
  heading: "Section 1.1: Objectifs"
  level: 2
  parent: "Chapitre 1: Introduction"
  content: "Nos objectifs sont clairs. Nous voulons améliorer la situation."

✅✅ Avantages:
- Structure préservée
- Hiérarchie maintenue
- Métadonnées riches
- Contexte complet
```

#### **Semantic:**
```
Chunk 1 (Topic: Projet/Problème):
  "Ce projet est important. Il vise à résoudre un problème complexe 
   qui affecte de nombreuses personnes."
  Cohésion interne: 89%

Chunk 2 (Topic: Objectifs/Amélioration):
  "Nos objectifs sont clairs. Nous voulons améliorer la situation."
  Cohésion interne: 91%
  Similarité avec Chunk 1: 68% (nouveau chunk créé)

✅✅ Avantages:
- Chunks par sujet
- Qualité maximale
- Idéal pour RAG

❌ Inconvénient:
- Coûteux (API embeddings)
```

---

### 4.3 Quand utiliser quelle stratégie?

#### **Utilisez Length-Based si:**
- ✅ Vous avez une **limite stricte** de tokens
- ✅ Performance maximale requise
- ✅ Document sans structure
- ✅ Proof of concept / prototype rapide

**Exemple:** Traitement de millions de documents par jour

---

#### **Utilisez Regex-Based si:**
- ✅ Documents **bien formatés** (paragraphes clairs)
- ✅ Besoin de **rapidité** avec meilleure qualité que length-based
- ✅ Pas de budget pour embeddings
- ✅ Structure simple et répétitive

**Exemple:** Articles de blog, livres, rapports simples

---

#### **Utilisez Markdown/HTML-Based si:**
- ✅ Documentation **structurée** (titres, sections)
- ✅ La **hiérarchie** est importante
- ✅ Besoin de **métadonnées** (niveau, parent)
- ✅ RAG avec contexte structurel

**Exemple:** Documentation technique, wikis, sites web

---

#### **Utilisez Semantic si:**
- ✅ **Budget disponible** pour API embeddings
- ✅ **Qualité maximale** requise
- ✅ RAG avancé (Question-Answering)
- ✅ Documents sans structure claire
- ✅ Recherche sémantique

**Exemple:** Chatbot enterprise, moteur de recherche intelligent

---

## Conclusion

### Points clés à retenir

**Les 4 stratégies:**
1. **Length-Based**: Simple et rapide, mais qualité faible
2. **Regex-Based**: Bon compromis qualité/performance
3. **Markdown/HTML**: Excellent pour documents structurés
4. **Semantic**: Qualité maximale, mais coûteux

**Choix de la taille:**
- Dépend du **modèle LLM** utilisé
- Dépend du **type de document**
- Dépend du **use case** (RAG, search, etc.)
- Règle d'or: **300-500 tokens** pour RAG général

**Best practice:**
- Toujours ajouter un **overlap** (10-20%)
- **Tester** plusieurs tailles et mesurer la qualité
- Adapter selon vos besoins spécifiques

---

### Ressources complémentaires

**Bibliothèques .NET:**
- `Microsoft.SemanticKernel.Text` - Chunking simple
- `Microsoft.ML.Tokenizers` - Gestion des tokens
- `Markdig` - Parser Markdown
- `HtmlAgilityPack` - Parser HTML

**Documentation:**
- OpenAI Tokenizer: https://platform.openai.com/tokenizer
- Anthropic Prompt Engineering: https://docs.anthropic.com
- LangChain Chunking: https://python.langchain.com/docs/modules/data_connection/document_transformers/

**Pour aller plus loin:**
- Expérimentez avec différentes stratégies
- Mesurez les performances sur vos propres données
- Combinez plusieurs stratégies (hybrid chunking)

---

**Document créé par:** [Votre nom]  
**Date:** Novembre 2025  
**Version:** 1.0

---

**Bon apprentissage! 🚀**
