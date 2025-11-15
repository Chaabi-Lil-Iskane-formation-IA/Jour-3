# BGE‑M3 (.NET + ONNX) — Quick Start Guide

End‑to‑end steps to run **BGE‑M3 embeddings** in a **.NET** console app using **ONNX Runtime** and a **real tokenizer**.

> Works offline once files are downloaded. The guide includes fixes for errors you already hit (CS0246, CS8917, 0xC0000005).

---

## 0) Prerequisites

- **.NET 8 SDK** (or .NET 7) — verify with:
  ```bash
  dotnet --info
  ```
- **Windows x64** (instructions below also list Linux x64 variants)
- **Microsoft Visual C++ Redistributable 2015–2022 (x64)** *(Windows only; required by ONNX Runtime native DLLs)*

> On Linux: ensure `libstdc++` and `glibc` are up to date for ONNX Runtime.

---

## 1) Create a clean project

```bash
dotnet new console -n BgeM3Demo
cd BgeM3Demo
```

### Add NuGets

**CPU only (recommended first):**
```bash
dotnet add package Microsoft.ML.OnnxRuntime --version 1.17.3
```

**Tokenizer (Hugging Face format via Tokenizers.DotNet):**
- Windows x64:
  ```bash
  dotnet add package Tokenizers.DotNet
  dotnet add package Tokenizers.DotNet.runtime.win-x64
  ```
- Linux x64 (if you deploy on Linux):
  ```bash
  dotnet add package Tokenizers.DotNet
  dotnet add package Tokenizers.DotNet.runtime.linux-x64
  ```

> Do **not** install multiple ONNX packages at the same time (e.g., `Gpu` + `DirectML`) while testing CPU; keep it simple first.

---

## 2) Download model + tokenizer files

From the ONNX‑converted BGE‑M3 model page, download **these five files**:

- `model_optimized.onnx`
- `model_optimized.onnx.data` (big weights file; must sit next to the .onnx)
- `tokenizer.json`
- `sentencepiece.bpe.model`
- `tokenizer_config.json`

Create a folder `onnx/` in your project and place them there:

```
BgeM3Demo/
 ├─ onnx/
 │   ├─ model_optimized.onnx
 │   ├─ model_optimized.onnx.data
 │   ├─ tokenizer.json
 │   ├─ tokenizer_config.json
 │   └─ sentencepiece.bpe.model
 ├─ Program.cs
 └─ BgeM3Demo.csproj
```

---

## 3) Add the code

Create **`BgeTokenizer.cs`** (real tokenizer using Tokenizers.DotNet):

```csharp
using System.IO;
using System.Linq;
using Tokenizers.DotNet; // from Tokenizers.DotNet NuGet

public class BgeTokenizer
{
    private readonly Tokenizer _tokenizer;

    public BgeTokenizer(string modelDir)
    {
        var tokPath = Path.Combine(modelDir, "tokenizer.json");
        _tokenizer = new Tokenizer(tokPath);
        // Optional (later):
        // _tokenizer.EnableTruncation(512);
        // _tokenizer.EnablePadding();
    }

    public long[] Encode(string text)
    {
        var ids = _tokenizer.Encode(text);
        return ids.Select(i => (long)i).ToArray();
    }

    public long[] AttentionMask(string text)
    {
        // No padding => mask is all 1's
        var length = _tokenizer.Encode(text).Count;
        var mask = new long[length];
        for (int i = 0; i < length; i++) mask[i] = 1L;
        return mask;
    }
}
```

Create **`EmbeddingGenerator.cs`** (wrap ONNX Runtime):

```csharp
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
        so.AppendExecutionProvider_CPU(0); // force CPU EP
        _session = new InferenceSession(modelPath, so);

        _tokenizer = new BgeTokenizer(tokenizerDir);
    }

    public float[] GenerateDenseEmbedding(string text)
    {
        // 1) tokenize
        var inputIds = _tokenizer.Encode(text);
        var attention = _tokenizer.AttentionMask(text);

        // 2) [1, seq_len] tensors
        var idsTensor  = new DenseTensor<long>(new[] { 1, inputIds.Length });
        var attnTensor = new DenseTensor<long>(new[] { 1, inputIds.Length });
        for (int i = 0; i < inputIds.Length; i++)
        {
            idsTensor[0, i]  = inputIds[i];
            attnTensor[0, i] = attention[i];
        }

        var inputs = new List<NamedOnnxValue>
        {
            NamedOnnxValue.CreateFromTensor("input_ids", idsTensor),
            NamedOnnxValue.CreateFromTensor("attention_mask", attnTensor)
        };

        using var results = _session.Run(inputs);

        // For debugging once: list output names and shapes
        // foreach (var kv in _session.OutputMetadata)
        //   Console.WriteLine($"Output: {kv.Key} Shape: [{string.Join(", ", kv.Value.Dimensions)}]");

        // Many BGE-M3 ONNX exports expose multiple outputs.
        // Start with the first output; later pick the 1024-d "dense" by name if available.
        var vec = results.First().AsEnumerable<float>().ToArray();
        return vec;
    }

    public void Dispose() => _session.Dispose();
}
```

Replace **`Program.cs`** with:

```csharp
using System;
using System.Linq;

class Program
{
    static void Main()
    {
        var modelPath    = "onnx/model_optimized.onnx"; // or "onnx/model.onnx"
        var tokenizerDir = "onnx";

        using var embedder = new EmbeddingGenerator(modelPath, tokenizerDir);
        var vec = embedder.GenerateDenseEmbedding("Bonjour du Maroc!");

        Console.WriteLine($"Embedding length: {vec.Length}");
        Console.WriteLine("First 10 values:");
        Console.WriteLine(string.Join(", ", vec.Take(10)));
    }
}
```

> **Tip:** If the first output is 3072‑dim, it likely concatenates multiple heads. Print output names once and switch to the **1024‑dim dense** by name (e.g., `results.First(r => r.Name == "dense_emb")`). Names vary by export.

---

## 4) Build & run

```bash
dotnet clean
dotnet build
dotnet run
```

Expected output (example):
```
Embedding length: 3072
First 10 values:
-0.3730769, 0.8255302, 0.3952562, 0.8654332, -0.24008486, ...
```

Those numbers are the **embedding values** of your input text.

---

## 5) (Optional) Normalize for cosine similarity

```csharp
static float[] L2Normalize(float[] v)
{
    double s = 0;
    for (int i = 0; i < v.Length; i++) s += (double)v[i] * v[i];
    var inv = (float)(1.0 / Math.Sqrt(s + 1e-12));
    for (int i = 0; i < v.Length; i++) v[i] *= inv;
    return v;
}
```

---

## 6) Common errors & fixes

### ❌ `Fatal error. 0xC0000005` (Segmentation fault)
- Cause: native ONNX DLL mismatch / missing VC++ runtime / AnyCPU build.
- Fixes:
  - Use only `Microsoft.ML.OnnxRuntime` (CPU) at first.
  - Ensure **x64** build: set `<PlatformTarget>x64</PlatformTarget>` in `.csproj`.
  - Install VC++ Redistributable (Windows).
  - Delete `bin/` + `obj/` after switching packages.

### ❌ `CS0246: namespace 'Tokenizers' not found`
- Install the correct packages:
  - `Tokenizers.DotNet` + platform runtime (`Tokenizers.DotNet.runtime.win-x64` or `...linux-x64`).
  - Use `using Tokenizers.DotNet;` at the top of `BgeTokenizer.cs`.

### ❌ `CS8917: The delegate type could not be inferred`
- Comes from using lambda overloads for tokenizer padding/truncation.
- Fix: use no‑lambda overloads (`EnablePadding()`, `EnableTruncation(512)`) or omit initially.

### ❌ Model file not found / weights mismatch
- Ensure `model_optimized.onnx` and `model_optimized.onnx.data` sit side‑by‑side under `onnx/`.

---

## 7) Selecting the 1024‑dim dense output (if available)

After you run once, print output names:
```csharp
foreach (var kv in session.OutputMetadata)
    Console.WriteLine($"Output: {kv.Key}");
```
Then change:
```csharp
var vec = results.First().AsEnumerable<float>().ToArray();
```
to:
```csharp
var vec = results.First(r => r.Name == "dense_emb") // <-- use your model's real name
                  .AsEnumerable<float>().ToArray();
```

---

## 8) (Optional) Web API wrapper

Convert this to a .NET 8 Web API (`POST /embed`) returning the vector as JSON. Reuse `EmbeddingGenerator` as a singleton.

---

## ✅ TL;DR

1. New console app + install `OnnxRuntime` + `Tokenizers.DotNet (+runtime)`  
2. Download 5 files into `onnx/` (model + tokenizer)  
3. Add `BgeTokenizer.cs`, `EmbeddingGenerator.cs`, update `Program.cs`  
4. `dotnet run` → embedding floats printed

You now have **real BGE‑M3 embeddings in .NET**.
