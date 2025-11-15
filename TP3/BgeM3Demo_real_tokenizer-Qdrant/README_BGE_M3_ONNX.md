# 🧠 BGE-M3 Embedding Pipeline (.NET + ONNX Runtime)

This project demonstrates how to use the **BGE-M3 embedding model** (converted to ONNX)
directly inside a **.NET application** using **Microsoft.ML.OnnxRuntime**.

---

## 🚀 Overview

The goal is to take a normal text sentence like:

```
"Bonjour du Maroc!"
```

and transform it into a **semantic vector embedding** —  
a list of numbers that represent the *meaning* of that text.

These embeddings can then be used for:
- **Semantic search**
- **Retrieval-Augmented Generation (RAG)**
- **Clustering / Similarity**
- **Recommendation systems**

---

## 🧩 Pipeline Summary

Here’s the step-by-step flow:

```
┌───────────────────────────────────────────────┐
│ 1️⃣  Text Input                               │
│     "Bonjour du Maroc!"                       │
└───────────────────────────────────────────────┘
                     │
                     ▼
┌───────────────────────────────────────────────┐
│ 2️⃣  Tokenizer (SentencePiece + XLM-RoBERTa)  │
│  - Converts text → tokens → integer IDs        │
│  - Example: [2104, 43, 829, 372, 2]           │
│  - Builds attention_mask = [1, 1, 1, 1, 1]    │
│  - Outputs → tensors: input_ids, attention_mask │
└───────────────────────────────────────────────┘
                     │
                     ▼
┌───────────────────────────────────────────────┐
│ 3️⃣  ONNX Runtime Inference                   │
│  - Loads `model_optimized.onnx`               │
│  - Runs transformer layers on token IDs       │
│  - Produces contextual token embeddings       │
└───────────────────────────────────────────────┘
                     │
                     ▼
┌───────────────────────────────────────────────┐
│ 4️⃣  Embedding Head (Pooling)                 │
│  - Aggregates all token embeddings → one vector │
│  - Usually 1024 floats (for dense embeddings)  │
└───────────────────────────────────────────────┘
                     │
                     ▼
┌───────────────────────────────────────────────┐
│ 5️⃣  Post-processing                          │
│  - Optional L2 normalization                  │
│  - Optional prefixes: "query:" / "passage:"   │
│  - Store or use in Vector DB (Qdrant, Chroma) │
└───────────────────────────────────────────────┘
                     │
                     ▼
┌───────────────────────────────────────────────┐
│ ✅  Final Embedding Result                    │
│  Example: [-0.37, 0.82, 0.39, 0.86, …]       │
└───────────────────────────────────────────────┘
```

---

## ⚙️ What Each Step Does

| Step | Component | Description |
|------|------------|-------------|
| **1. Input** | User or API | Normal text in any supported language |
| **2. Tokenizer** | `tokenizer.json` + `sentencepiece.bpe.model` | Converts text to numeric IDs (`input_ids`, `attention_mask`) |
| **3. Model Inference** | `Microsoft.ML.OnnxRuntime` | Runs ONNX model layers to compute contextual meaning |
| **4. Pooling** | Inside model | Merges all token vectors into one 1024-dimensional embedding |
| **5. Post-processing** | Application logic | Normalize, store, or compare embeddings |
| **6. Output** | Console / API | A dense vector printed to console or returned via API |

---

## 🧠 Key Concept — The Tokenizer

> The model **does not understand raw text**.  
> It only accepts **numbers (token IDs)**.

That’s why we need a tokenizer — it transforms the string into the exact integer sequence
expected by the model.

Example:
```text
"Bonjour du Maroc!" 
→ ["Bonjour", "du", "Mar", "oc", "!"] 
→ [2104, 43, 829, 372, 2]
```

Without this step, the model would output meaningless vectors.

---

## 🧮 Example Console Output

When you run the project:

```
$ dotnet run
Embedding length: 3072
First 10 values:
-0.3730769, 0.8255302, 0.3952562, 0.8654332, -0.24008486, ...
```

✅ These floating-point numbers **are your embedding values** —
the numerical representation of the text’s meaning.

---

## 🧭 Typical Usage

1. **Input text** → `"query: renewable energy in Morocco"`
2. **Generate embedding**
3. **Normalize vector**
4. **Store in Vector DB** (e.g., Qdrant)
5. **Compare using cosine similarity**

---

## 🔧 Next Steps

- Replace the `SimpleTokenizer` with a real **SentencePiece / XLM-RoBERTa** tokenizer  
  (using [`Microsoft.ML.Tokenizers`](https://www.nuget.org/packages/Microsoft.ML.Tokenizers))
- Use the **dense 1024-dimensional output** for your embeddings.
- Optionally wrap this into a **.NET Web API** endpoint `/embed` to serve embeddings.

---

## 🪄 TL;DR

> Text → Tokenizer → ONNX Model → Embedding Vector → Console Output

Those printed numbers are the **semantic embedding** of your input text.

---

**Author:** Achraf Laakissi  
**Model:** [BAAI/bge-m3 (ONNX Optimized)](https://huggingface.co/hooman650/bge-m3-onnx-o4)  
**Runtime:** Microsoft.ML.OnnxRuntime (.NET 8)
