// ============================================================================
// EMBEDDINGGENERATOR.CS - VERSION COMPLÈTE COMMENTÉE EN DÉTAIL
// ============================================================================
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using System;
using System.Collections.Generic;
using System.Linq;

// IDisposable: Interface permettant de libérer proprement les ressources
// (mémoire, fichiers) quand l'objet n'est plus utilisé
public class EmbeddingGenerator : IDisposable
{
    // ========================================================================
    // VARIABLES PRIVÉES
    // ========================================================================
    
    // Session ONNX Runtime: Charge et exécute le modèle BGE-M3
    // 'readonly' = peut seulement être assignée dans le constructeur
    private readonly InferenceSession _session;
    
    // Tokenizer: Convertit le texte en nombres (tokens) que le modèle comprend
    private readonly BgeTokenizer _tokenizer;

    // ========================================================================
    // CONSTRUCTEUR: Initialise le modèle et le tokenizer
    // ========================================================================
    public EmbeddingGenerator(string modelPath, string tokenizerDir)
    {
        // Configuration de la session ONNX
        var so = new Microsoft.ML.OnnxRuntime.SessionOptions();
        
        // Utilise le CPU pour les calculs (pas besoin de GPU)
        // Le paramètre '0' = identifiant du premier CPU disponible
        so.AppendExecutionProvider_CPU(0);
        
        // Charge le modèle ONNX depuis le fichier
        // Cette ligne lit le fichier .onnx et prépare le modèle en mémoire
        _session = new InferenceSession(modelPath, so);
        
        // Initialise le tokenizer qui va découper les textes en tokens
        _tokenizer = new BgeTokenizer(tokenizerDir);
        
        // ===== DIAGNOSTIC: Afficher les outputs disponibles =====
        // Ceci nous permet de voir quelles sorties le modèle ONNX produit
        // Important pour savoir si on a un output "poolé" ou pas
        Console.WriteLine("\n=== Outputs du modèle ONNX ===");
        foreach (var output in _session.OutputMetadata)
        {
            var dims = string.Join(", ", output.Value.Dimensions.Select(d => d.ToString()));
            Console.WriteLine($"  Nom: '{output.Key}' - Dimensions: [{dims}]");
        }
        Console.WriteLine("===============================\n");
    }

    // ========================================================================
    // MÉTHODE 1: Générer l'embedding pour UN SEUL texte
    // ========================================================================
    // Cette méthode est un raccourci pratique quand on a qu'un seul texte
    public float[] GenerateDenseEmbedding(string text)
    {
        // Appelle la méthode batch avec un tableau d'un seul élément
        // Puis retourne uniquement le premier (et seul) embedding
        var embeddings = GenerateBatchEmbeddings(new[] { text });
        return embeddings[0];
    }

    // ========================================================================
    // MÉTHODE 2: Générer les embeddings pour PLUSIEURS textes (BATCH)
    // ========================================================================
    // AVANTAGE: Traiter plusieurs textes en même temps = Plus rapide!
    // Au lieu de faire 10 appels au modèle, on en fait 1 seul
    public float[][] GenerateBatchEmbeddings(string[] texts)
    {
        // ====================================================================
        // ÉTAPE 1: TOKENIZATION - Découper tous les textes en tokens
        // ====================================================================
        
        // QU'EST-CE QUE LA TOKENIZATION?
        // C'est le processus de découper un texte en "morceaux" (tokens)
        // et de leur assigner des numéros d'identification
        //
        // Exemple:
        // Texte: "Bonjour du Maroc!"
        // Tokens: ["Bon", "jour", "du", "Maroc", "!"]
        // IDs: [101, 2524, 1543, 8903, 102]
        //
        // POURQUOI? Le modèle ML ne comprend que les nombres, pas le texte!
        
        var allInputIds = new List<long[]>();        // Stocke les IDs de tous les textes
        var allAttentionMasks = new List<long[]>();  // Stocke les masques de tous les textes
        int maxLength = 0;                           // Longueur du texte le plus long
        
        // Boucle sur chaque texte pour le tokenizer
        foreach (var text in texts)
        {
            // Encode: Convertit le texte en IDs de tokens
            // Ex: "Bonjour" → [101, 2524, 102]
            var inputIds = _tokenizer.Encode(text);
            
            // Crée le masque d'attention (tous des 1 car pas encore de padding)
            // Ex: [1, 1, 1] pour 3 tokens réels
            var attention = _tokenizer.AttentionMask(text);
            
            // Ajoute à nos listes
            allInputIds.Add(inputIds);
            allAttentionMasks.Add(attention);
            
            // Garde trace de la longueur maximale
            // On en aura besoin pour le padding
            if (inputIds.Length > maxLength)
                maxLength = inputIds.Length;
        }
        
        Console.WriteLine($"Batch size: {texts.Length}");
        Console.WriteLine($"Max sequence length: {maxLength}");
        
        // ====================================================================
        // ÉTAPE 2: PADDING - Égaliser les longueurs de tous les textes
        // ====================================================================
        
        // PROBLÈME À RÉSOUDRE:
        // Les modèles ML ont besoin que toutes les entrées aient la MÊME longueur
        // pour pouvoir les traiter en parallèle (batch)
        //
        // Exemple du problème:
        // Texte 1: "Bonjour"        → 3 tokens  [101, 2524, 102]
        // Texte 2: "Hello Morocco"  → 4 tokens  [101, 3421, 8765, 102]
        //
        // IMPOSSIBLE de mettre ça dans une matrice rectangulaire!
        //
        // SOLUTION: PADDING
        // On ajoute des zéros (0) à la fin des textes courts
        // pour qu'ils aient tous la longueur du plus long
        //
        // Après padding (supposons max = 4):
        // Texte 1: [101, 2524, 102,   0  ]  ← 1 zéro ajouté
        // Texte 2: [101, 3421, 8765, 102]  ← Déjà la bonne longueur
        //
        // Maintenant on peut faire une matrice!
        
        var paddedInputIds = new List<long[]>();
        var paddedAttentionMasks = new List<long[]>();
        
        // Padding des IDs
        foreach (var inputIds in allInputIds)
        {
            // Créer un nouveau tableau de la longueur maximale
            var padded = new long[maxLength];
            
            // Copier les vraies valeurs au début
            Array.Copy(inputIds, padded, inputIds.Length);
            // Le reste est automatiquement rempli de 0 (padding)
            
            paddedInputIds.Add(padded);
        }
        
        // Padding des masques d'attention
        // C'EST ICI QUE LE MASQUE DEVIENT IMPORTANT!
        foreach (var attention in allAttentionMasks)
        {
            var padded = new long[maxLength];
            Array.Copy(attention, padded, attention.Length);
            // Les positions paddées restent à 0 (valeur par défaut)
            
            paddedAttentionMasks.Add(padded);
        }
        
        // Résultat après padding:
        // paddedInputIds[0] = [101, 2524, 102, 0]     ← IDs avec padding
        // paddedAttentionMasks[0] = [1, 1, 1, 0]     ← Masque correspondant
        //                                              ↑ Ce 0 dit: "Ignore ce token!"
        
        // ====================================================================
        // ÉTAPE 3: CRÉATION DES TENSEURS 2D
        // ====================================================================
        
        // QU'EST-CE QU'UN TENSEUR?
        // Un tenseur est un tableau multidimensionnel (comme une matrice Excel)
        //
        // POURQUOI 2D ET PAS 1D?
        // Les modèles ML ont été conçus pour traiter des "batches" (lots)
        // Même si on n'a qu'UN texte, le modèle exige le format 2D
        //
        // Visualisation:
        // 1D (liste simple): [101, 2524, 102, 0]
        // 2D (matrice):
        // [
        //   [101, 2524, 102, 0]  ← Texte 1 (ligne 0)
        //   [101, 3421, 8765, 102]  ← Texte 2 (ligne 1)
        // ]
        //
        // Dimensions: [nombre_de_textes, longueur_max]
        // Aussi appelé: [batch_size, sequence_length]
        
        // Créer le tenseur pour les IDs
        // Shape: [texts.Length, maxLength] = [nombre de textes, longueur max]
        var idsTensor = new DenseTensor<long>(new[] { texts.Length, maxLength });
        
        // Créer le tenseur pour le masque d'attention
        // DOIT avoir exactement la même forme que idsTensor!
        // Pourquoi? Parce qu'on doit dire pour CHAQUE token s'il est réel ou padding
        var attnTensor = new DenseTensor<long>(new[] { texts.Length, maxLength });
        
        // Remplir les tenseurs avec nos données paddées
        for (int i = 0; i < texts.Length; i++)  // Pour chaque texte
        {
            for (int j = 0; j < maxLength; j++)  // Pour chaque position
            {
                // idsTensor[i, j] signifie: ligne i (texte i), colonne j (position j)
                idsTensor[i, j] = paddedInputIds[i][j];
                
                // attnTensor[i, j]: même position, valeur du masque
                attnTensor[i, j] = paddedAttentionMasks[i][j];
            }
        }
        
        Console.WriteLine($"Input Tensor Shape: [{idsTensor.Dimensions[0]}, {idsTensor.Dimensions[1]}]");
        
        // Visualisation du résultat:
        //
        // idsTensor (les tokens):
        // [
        //   [101, 2524, 102, 0],      ← Texte 0
        //   [101, 3421, 8765, 102]    ← Texte 1
        // ]
        //
        // attnTensor (le masque):
        // [
        //   [1, 1, 1, 0],             ← "3 réels, 1 padding"
        //   [1, 1, 1, 1]              ← "4 réels, 0 padding"
        // ]
        
        // ====================================================================
        // ÉTAPE 4: EXÉCUTION DU MODÈLE ONNX
        // ====================================================================
        
        // Préparer les entrées nommées pour le modèle
        // Les noms "input_ids" et "attention_mask" doivent correspondre
        // EXACTEMENT aux noms définis dans le modèle ONNX
        var inputs = new List<NamedOnnxValue>
        {
            NamedOnnxValue.CreateFromTensor("input_ids", idsTensor),
            NamedOnnxValue.CreateFromTensor("attention_mask", attnTensor)
        };
        
        // EXÉCUTION: C'est ici que la "magie" opère!
        // Le modèle BGE-M3 analyse les tokens et génère les embeddings
        // 'using' garantit que la mémoire sera libérée après utilisation
        using var results = _session.Run(inputs);
        
        // ====================================================================
        // ÉTAPE 5: EXTRACTION DES EMBEDDINGS
        // ====================================================================
        // Cette méthode gère l'extraction intelligente des embeddings
        // Elle cherche d'abord un output poolé, sinon fait le pooling manuel
        return ExtraireEmbeddings(results, texts.Length, maxLength, paddedAttentionMasks);
    }
    
    // ========================================================================
    // MÉTHODE: Extraire les bons embeddings des résultats ONNX
    // ========================================================================
    // RÔLE: Identifier le bon output et le convertir en embeddings de 1024 dims
    private float[][] ExtraireEmbeddings(
        IDisposableReadOnlyCollection<DisposableNamedOnnxValue> results,
        int batchSize,
        int seqLength,
        List<long[]> attentionMasks)
    {
        // ====================================================================
        // STRATÉGIE 1: Chercher un output déjà poolé
        // ====================================================================
        
        // Le modèle ONNX peut avoir plusieurs outputs:
        // - "last_hidden_state": Embeddings de TOUS les tokens [batch, seq, 1024]
        // - "pooler_output": Embedding POOLÉ du texte [batch, 1024] ← Ce qu'on veut!
        // - "dense": Autre nom possible pour l'embedding poolé
        //
        // On cherche un output qui est déjà "résumé" (poolé)
        
        var denseOutput = results.FirstOrDefault(r => 
            r.Name == "dense" ||              // Nom possible 1
            r.Name == "sentence_embedding" || // Nom possible 2
            r.Name == "pooler_output");       // Nom possible 3
        
        if (denseOutput != null)
        {
            // ✅ SUCCÈS! On a trouvé un output déjà poolé
            Console.WriteLine($"✓ Output '{denseOutput.Name}' trouvé");
            
            // Récupérer toutes les valeurs
            var allEmbeddings = denseOutput.AsEnumerable<float>().ToArray();
            
            // Calculer la dimension d'un embedding
            // Si on a 2 textes et 2048 valeurs totales → 2048/2 = 1024 par texte
            int embeddingDim = allEmbeddings.Length / batchSize;
            
            Console.WriteLine($"Embedding dimension: {embeddingDim}");
            
            // Séparer les embeddings de chaque texte
            var embeddings = new float[batchSize][];
            for (int i = 0; i < batchSize; i++)
            {
                embeddings[i] = new float[embeddingDim];
                // Copier embeddingDim valeurs pour le texte i
                Array.Copy(allEmbeddings, i * embeddingDim, embeddings[i], 0, embeddingDim);
            }
            
            return embeddings;
        }
        else
        {
            // ====================================================================
            // STRATÉGIE 2: Faire le mean pooling manuellement
            // ====================================================================
            
            // Si aucun output poolé n'existe, on doit le calculer nous-mêmes
            Console.WriteLine("⚠️ Aucun output poolé trouvé, application du mean pooling...");
            
            // Prendre le premier (et généralement seul) output
            var firstOutput = results.First();
            var allValues = firstOutput.AsEnumerable<float>().ToArray();
            
            Console.WriteLine($"Output '{firstOutput.Name}': {allValues.Length} valeurs");
            
            // Détecter la structure du output
            // BGE-M3 a une dimension cachée (hidden size) de 1024
            int hiddenSize = 1024;
            int totalTokens = allValues.Length / hiddenSize;
            
            // Vérifier si la structure correspond à [batch, seq, hidden]
            // Exemple: 2 textes, 87 tokens max, 1024 dims → 2×87×1024 = 178176
            if (totalTokens == batchSize * seqLength)
            {
                // Structure confirmée: [batch, seq, hidden]
                Console.WriteLine($"Structure détectée: [{batchSize}, {seqLength}, {hiddenSize}]");
                
                // Appeler la méthode de mean pooling
                return MeanPoolingBatch(allValues, batchSize, seqLength, hiddenSize, attentionMasks);
            }
            else
            {
                // Structure inconnue, impossible de continuer
                throw new Exception($"Structure d'output non reconnue: {allValues.Length} valeurs");
            }
        }
    }
    
    // ========================================================================
    // MÉTHODE: Mean Pooling pour un batch de textes
    // ========================================================================
    // RÔLE: Réduire les embeddings de tous les tokens en UN SEUL embedding par texte
    //
    // QU'EST-CE QUE LE MEAN POOLING?
    // C'est faire la MOYENNE des embeddings de tous les tokens
    // pour obtenir un seul vecteur représentant le texte entier
    //
    // Exemple visuel:
    // Token 0: [0.1, 0.2, 0.3, ..., 0.9]  (1024 valeurs)
    // Token 1: [0.4, 0.5, 0.6, ..., 0.8]  (1024 valeurs)
    // Token 2: [0.7, 0.3, 0.2, ..., 0.5]  (1024 valeurs)
    // ↓ MEAN POOLING ↓
    // Résultat: [0.4, 0.33, 0.37, ..., 0.73]  (1024 valeurs)
    //            ↑     ↑      ↑          ↑
    //       moyenne moyenne moyenne  moyenne
    //       de 0.1, de 0.2,  de 0.3, de 0.9,
    //          0.4,    0.5,     0.6,    0.8,
    //          0.7     0.3      0.2     0.5
    //
    // POURQUOI C'EST IMPORTANT?
    // - Réduit 87×1024 = 89088 valeurs → 1024 valeurs
    // - Capture l'essence GLOBALE du texte, pas juste chaque mot séparément
    // - C'est la méthode standard utilisée par BERT, BGE et la plupart des modèles
    //
    private float[][] MeanPoolingBatch(
        float[] allValues,      // Tous les embeddings: [batch*seq*hidden]
        int batchSize,          // Nombre de textes
        int seqLength,          // Longueur maximale (après padding)
        int hiddenSize,         // Dimension par token (1024 pour BGE-M3)
        List<long[]> attentionMasks)  // Masques pour savoir quels tokens sont réels
    {
        // Tableau pour stocker les embeddings finaux
        var embeddings = new float[batchSize][];
        
        // Traiter chaque texte séparément
        for (int b = 0; b < batchSize; b++)
        {
            // Créer le vecteur final pour ce texte
            embeddings[b] = new float[hiddenSize];
            
            // ================================================================
            // ÉTAPE 1: Compter les tokens RÉELS (ignorer le padding)
            // ================================================================
            
            // POURQUOI? On ne veut PAS inclure les tokens paddés dans la moyenne!
            // 
            // Exemple:
            // Texte: "Bonjour" (3 tokens) paddé à 10
            // Tokens: [101, 2524, 102, 0, 0, 0, 0, 0, 0, 0]
            // Masque: [  1,    1,   1, 0, 0, 0, 0, 0, 0, 0]
            //
            // On compte seulement les positions où masque = 1
            // Ici: realTokenCount = 3 (pas 10!)
            
            int realTokenCount = 0;
            for (int s = 0; s < seqLength; s++)
            {
                if (attentionMasks[b][s] == 1)
                    realTokenCount++;
            }
            
            Console.WriteLine($"Texte {b}: {realTokenCount} tokens réels sur {seqLength}");
            
            // ================================================================
            // ÉTAPE 2: Mean pooling sur chaque dimension
            // ================================================================
            
            // Pour chaque dimension (0 à 1023)
            for (int h = 0; h < hiddenSize; h++)
            {
                float sum = 0;
                
                // Additionner la dimension h de tous les tokens RÉELS
                for (int s = 0; s < seqLength; s++)
                {
                    // Vérifier si ce token est réel (pas du padding)
                    if (attentionMasks[b][s] == 1)
                    {
                        // Calculer l'index dans le tableau aplati
                        // Formule: (texte × seq × hidden) + (token × hidden) + dimension
                        int index = (b * seqLength * hiddenSize) + (s * hiddenSize) + h;
                        
                        // Exemple de calcul d'index:
                        // Texte 0, Token 0, Dim 0 → (0×10×1024) + (0×1024) + 0 = 0
                        // Texte 0, Token 0, Dim 1 → (0×10×1024) + (0×1024) + 1 = 1
                        // Texte 0, Token 1, Dim 0 → (0×10×1024) + (1×1024) + 0 = 1024
                        // Texte 1, Token 0, Dim 0 → (1×10×1024) + (0×1024) + 0 = 10240
                        
                        sum += allValues[index];
                    }
                }
                
                // Calculer la moyenne: somme / nombre de tokens réels
                // IMPORTANT: On divise par realTokenCount, PAS par seqLength!
                // Sinon on inclurait les tokens paddés dans la moyenne
                embeddings[b][h] = sum / realTokenCount;
            }
        }
        
        Console.WriteLine($"✓ Mean pooling appliqué: {embeddings.Length} embeddings de {hiddenSize} dims");
        
        return embeddings;
        
        // Résultat final:
        // embeddings[0] = [0.23, -0.45, 0.67, ..., 0.12]  (1024 valeurs) ← Texte 0
        // embeddings[1] = [0.34, -0.56, 0.78, ..., 0.23]  (1024 valeurs) ← Texte 1
        //
        // Chaque texte a maintenant un SEUL vecteur de 1024 dimensions
        // représentant son sens global ✅
    }

    // ========================================================================
    // MÉTHODE: Libérer les ressources
    // ========================================================================
    // Appelée automatiquement grâce au 'using' dans Program.cs
    public void Dispose() => _session.Dispose();
}