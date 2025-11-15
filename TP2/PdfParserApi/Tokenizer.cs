using System;
using System.IO;
using System.Text.Json;
using System.Collections.Generic;
using System.Linq;

// Simple tokenizer loader using the SentencePiece model
// (You’ll need to install a .NET sentencepiece lib if you want full parity)
public class SimpleTokenizer
{
    public string ModelDir { get; }
    public SimpleTokenizer(string modelDir)
    {
        ModelDir = modelDir;
    }

    // For now, simulate: each word → token id (stub for demo)
    public long[] Encode(string text)
    {
        var tokens = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return tokens.Select((w, i) => (long)(i + 100)).ToArray();
    }
}
