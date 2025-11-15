// ============================================================================
// EMBEDDINGGENERATOR.CS - Version Corrigée
// ============================================================================
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using System;
using System.Collections.Generic;
using System.Linq;

public class EmbeddingGenerator : IDisposable
{
    private readonly InferenceSession _session;
    private readonly BgeTokenizer _tokenizer;

    public EmbeddingGenerator(string modelPath, string tokenizerDir)
    {
        var so = new SessionOptions();
        so.AppendExecutionProvider_CPU(0);
        _session = new InferenceSession(modelPath, so);
        _tokenizer = new BgeTokenizer(tokenizerDir);
        
        // DIAGNOSTIC: Afficher les outputs disponibles du modèle
        Console.WriteLine("\n=== Outputs du modèle ONNX ===");
        foreach (var output in _session.OutputMetadata)
        {
            var dims = string.Join(", ", output.Value.Dimensions.Select(d => d.ToString()));
            Console.WriteLine($"  Nom: '{output.Key}' - Dimensions: [{dims}]");
        }
        Console.WriteLine("===============================\n");
    }

    public float[] GenerateDenseEmbedding(string text)
    {
        // ===== ÉTAPE 1 : TOKENIZATION =====
        var inputIds = _tokenizer.Encode(text);
        var attention = _tokenizer.AttentionMask(text);

        // ===== ÉTAPE 2 : CRÉATION DES TENSEURS =====
        var idsTensor = new DenseTensor<long>(new[] { 1, inputIds.Length });
        var attnTensor = new DenseTensor<long>(new[] { 1, inputIds.Length });
        
        for (int i = 0; i < inputIds.Length; i++)
        {
            idsTensor[0, i] = inputIds[i];
            attnTensor[0, i] = attention[i];
        }

        // ===== ÉTAPE 3 : PRÉPARATION DES ENTRÉES ONNX =====
        var inputs = new List<NamedOnnxValue>
        {
            NamedOnnxValue.CreateFromTensor("input_ids", idsTensor),
            NamedOnnxValue.CreateFromTensor("attention_mask", attnTensor)
        };

        // ===== ÉTAPE 4 : EXÉCUTION DU MODÈLE =====
        using var results = _session.Run(inputs);

        // ===== ÉTAPE 5 : EXTRACTION DU BON OUTPUT =====
        
        // BGE-M3 a plusieurs sorties possibles:
        // - "dense" ou "sentence_embedding" : embedding poolé de 1024 dimensions
        // - "last_hidden_state" : tous les tokens (7168 = 7 tokens × 1024)
        // - "colbert" : embeddings ColBERT
        // - "sparse" : embeddings sparse
        
        float[] vec = null;
        
        // Essayer de trouver l'output "dense" ou "sentence_embedding"
        var denseOutput = results.FirstOrDefault(r => 
            r.Name == "dense" || 
            r.Name == "sentence_embedding" ||
            r.Name == "pooler_output");
        
        if (denseOutput != null)
        {
            vec = denseOutput.AsEnumerable<float>().ToArray();
            Console.WriteLine($"✓ Utilisation de l'output '{denseOutput.Name}': {vec.Length} dimensions");
        }
        else
        {
            // Si pas d'output spécifique trouvé, prendre le premier et faire un mean pooling manuel
            Console.WriteLine("⚠️ Output 'dense' non trouvé, utilisation du first output avec mean pooling");
            
            var firstOutput = results.First();
            var allValues = firstOutput.AsEnumerable<float>().ToArray();
            
            Console.WriteLine($"  Output '{firstOutput.Name}': {allValues.Length} valeurs totales");
            
            // Si c'est [batch, seq_len, hidden_size], on fait un mean pooling
            // 7168 = 7 tokens × 1024 dimensions
            int hiddenSize = 1024;
            int seqLen = allValues.Length / hiddenSize;
            
            vec = new float[hiddenSize];
            
            // Mean pooling: moyenne sur tous les tokens
            for (int i = 0; i < hiddenSize; i++)
            {
                float sum = 0;
                for (int j = 0; j < seqLen; j++)
                {
                    sum += allValues[j * hiddenSize + i];
                }
                vec[i] = sum / seqLen;
            }
            
            Console.WriteLine($"✓ Mean pooling appliqué: {vec.Length} dimensions");
        }
        
        return vec;
    }

    public void Dispose() => _session.Dispose();
}