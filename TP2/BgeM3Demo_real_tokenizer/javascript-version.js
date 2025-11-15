// ============================================================================
// EMBEDDINGGENERATOR.JS - VERSION JAVASCRIPT POUR COMPRENDRE
// ============================================================================

class EmbeddingGenerator {
    // ========================================================================
    // VARIABLES PRIVÉES
    // ========================================================================
    
    #session;      // Session ONNX (équivalent à _session en C#)
    #tokenizer;    // Tokenizer (équivalent à _tokenizer en C#)

    // ========================================================================
    // CONSTRUCTEUR: Initialise le modèle et le tokenizer
    // ========================================================================
    constructor(modelPath, tokenizerDir) {
        // En JavaScript, vous utiliseriez onnxruntime-node
        // const ort = require('onnxruntime-node');
        // this.#session = await ort.InferenceSession.create(modelPath);
        
        // Charger le tokenizer
        // const { AutoTokenizer } = require('@xenova/transformers');
        // this.#tokenizer = await AutoTokenizer.from_pretrained(tokenizerDir);
        
        console.log('\n=== Outputs du modèle ONNX ===');
        // Afficher les outputs disponibles
        console.log('===============================\n');
    }

    // ========================================================================
    // MÉTHODE 1: Générer l'embedding pour UN SEUL texte
    // ========================================================================
    async generateDenseEmbedding(text) {
        // Appelle la méthode batch avec un seul texte
        const embeddings = await this.generateBatchEmbeddings([text]);
        return embeddings[0];  // Retourne le premier embedding
    }

    // ========================================================================
    // MÉTHODE 2: Générer les embeddings pour PLUSIEURS textes (BATCH)
    // ========================================================================
    async generateBatchEmbeddings(texts) {
        // ====================================================================
        // ÉTAPE 1: TOKENIZATION
        // ====================================================================
        
        // En JavaScript, les arrays sont dynamiques (pas besoin de List<>)
        const allInputIds = [];           // Équivalent à List<long[]>
        const allAttentionMasks = [];     // Équivalent à List<long[]>
        let maxLength = 0;
        
        // Boucle sur chaque texte - IDENTIQUE à C#
        for (const text of texts) {
            // Tokenization - retourne un objet avec .input_ids
            const encoded = this.#tokenizer.encode(text);
            const inputIds = encoded.input_ids;           // Array de nombres
            const attentionMask = encoded.attention_mask; // Array de 1 et 0
            
            allInputIds.push(inputIds);
            allAttentionMasks.push(attentionMask);
            
            // Trouver la longueur maximale
            if (inputIds.length > maxLength) {
                maxLength = inputIds.length;
            }
        }
        
        console.log(`Batch size: ${texts.length}`);
        console.log(`Max sequence length: ${maxLength}`);
        
        // ====================================================================
        // ÉTAPE 2: PADDING
        // ====================================================================
        
        const paddedInputIds = [];
        const paddedAttentionMasks = [];
        
        // Padding des IDs
        for (const inputIds of allInputIds) {
            // Créer un array de la longueur max rempli de 0
            const padded = new Array(maxLength).fill(0);
            
            // Copier les vraies valeurs au début
            for (let i = 0; i < inputIds.length; i++) {
                padded[i] = inputIds[i];
            }
            
            paddedInputIds.push(padded);
        }
        
        // Padding des masques
        for (const attentionMask of allAttentionMasks) {
            const padded = new Array(maxLength).fill(0);
            
            for (let i = 0; i < attentionMask.length; i++) {
                padded[i] = attentionMask[i];
            }
            
            paddedAttentionMasks.push(padded);
        }
        
        // ====================================================================
        // ÉTAPE 3: CRÉATION DES TENSEURS 2D
        // ====================================================================
        
        // En JavaScript, un tenseur 2D est simplement un array d'arrays
        // Équivalent à new DenseTensor<long>(new[] { texts.length, maxLength })
        
        const idsTensor = [];      // Array 2D: [batch_size, seq_length]
        const attnTensor = [];     // Array 2D: [batch_size, seq_length]
        
        // Remplir les tenseurs
        for (let i = 0; i < texts.length; i++) {
            idsTensor[i] = [];
            attnTensor[i] = [];
            
            for (let j = 0; j < maxLength; j++) {
                idsTensor[i][j] = paddedInputIds[i][j];
                attnTensor[i][j] = paddedAttentionMasks[i][j];
            }
        }
        
        console.log(`Input Tensor Shape: [${idsTensor.length}, ${idsTensor[0].length}]`);
        
        // Visualisation:
        // idsTensor = [
        //   [101, 2524, 102, 0],     ← Texte 0
        //   [101, 3421, 8765, 102]   ← Texte 1
        // ]
        
        // ====================================================================
        // ÉTAPE 4: EXÉCUTION DU MODÈLE ONNX
        // ====================================================================
        
        // Préparer les inputs pour ONNX
        const feeds = {
            'input_ids': idsTensor,
            'attention_mask': attnTensor
        };
        
        // Exécuter le modèle
        // const results = await this.#session.run(feeds);
        
        // ====================================================================
        // ÉTAPE 5: EXTRACTION DES EMBEDDINGS
        // ====================================================================
        return this.extraireEmbeddings(results, texts.length, maxLength, paddedAttentionMasks);
    }
    
    // ========================================================================
    // MÉTHODE: Extraire les bons embeddings
    // ========================================================================
    extraireEmbeddings(results, batchSize, seqLength, attentionMasks) {
        // ====================================================================
        // STRATÉGIE 1: Chercher un output poolé
        // ====================================================================
        
        // En JavaScript, vérifier si une clé existe dans l'objet
        if (results.dense || results.sentence_embedding || results.pooler_output) {
            console.log('✓ Output poolé trouvé');
            
            // Récupérer l'output poolé
            const denseOutput = results.dense || results.sentence_embedding || results.pooler_output;
            
            // En JavaScript, c'est déjà un array (pas besoin de conversion)
            const allEmbeddings = Array.from(denseOutput.data);
            
            const embeddingDim = allEmbeddings.length / batchSize;
            console.log(`Embedding dimension: ${embeddingDim}`);
            
            // Séparer les embeddings de chaque texte
            const embeddings = [];
            for (let i = 0; i < batchSize; i++) {
                const start = i * embeddingDim;
                const end = start + embeddingDim;
                embeddings[i] = allEmbeddings.slice(start, end);
            }
            
            return embeddings;
        } else {
            // ====================================================================
            // STRATÉGIE 2: Mean pooling manuel
            // ====================================================================
            console.log('⚠️ Application du mean pooling...');
            
            // Prendre le premier output
            const firstOutput = Object.values(results)[0];
            const allValues = Array.from(firstOutput.data);
            
            console.log(`Output: ${allValues.length} valeurs`);
            
            const hiddenSize = 1024;
            const totalTokens = allValues.length / hiddenSize;
            
            if (totalTokens === batchSize * seqLength) {
                console.log(`Structure: [${batchSize}, ${seqLength}, ${hiddenSize}]`);
                return this.meanPoolingBatch(allValues, batchSize, seqLength, hiddenSize, attentionMasks);
            } else {
                throw new Error(`Structure non reconnue: ${allValues.length} valeurs`);
            }
        }
    }
    
    // ========================================================================
    // MÉTHODE: Mean Pooling
    // ========================================================================
    meanPoolingBatch(allValues, batchSize, seqLength, hiddenSize, attentionMasks) {
        // Array pour stocker les embeddings finaux
        const embeddings = [];
        
        // Traiter chaque texte
        for (let b = 0; b < batchSize; b++) {
            // Créer le vecteur final pour ce texte
            embeddings[b] = new Array(hiddenSize);
            
            // ================================================================
            // ÉTAPE 1: Compter les tokens réels
            // ================================================================
            let realTokenCount = 0;
            for (let s = 0; s < seqLength; s++) {
                if (attentionMasks[b][s] === 1) {
                    realTokenCount++;
                }
            }
            
            console.log(`Texte ${b}: ${realTokenCount} tokens réels sur ${seqLength}`);
            
            // ================================================================
            // ÉTAPE 2: Mean pooling sur chaque dimension
            // ================================================================
            for (let h = 0; h < hiddenSize; h++) {
                let sum = 0;
                
                // Additionner la dimension h de tous les tokens réels
                for (let s = 0; s < seqLength; s++) {
                    if (attentionMasks[b][s] === 1) {
                        // Calculer l'index dans le tableau aplati
                        const index = (b * seqLength * hiddenSize) + (s * hiddenSize) + h;
                        sum += allValues[index];
                    }
                }
                
                // Moyenne
                embeddings[b][h] = sum / realTokenCount;
            }
        }
        
        console.log(`✓ Mean pooling: ${embeddings.length} embeddings de ${hiddenSize} dims`);
        return embeddings;
    }
}

// ============================================================================
// EXEMPLE D'UTILISATION
// ============================================================================

async function main() {
    // Créer le générateur
    const embedder = new EmbeddingGenerator('onnx/model.onnx', 'onnx');
    
    // Exemple 1: Un seul texte
    const embedding = await embedder.generateDenseEmbedding('Bonjour du Maroc!');
    console.log(`Dimension: ${embedding.length}`);
    
    // Exemple 2: Batch de textes
    const texts = [
        'Le Maroc est magnifique',
        "J'adore Casablanca",
        'La cuisine marocaine'
    ];
    
    const embeddings = await embedder.generateBatchEmbeddings(texts);
    console.log(`${embeddings.length} embeddings générés`);
}