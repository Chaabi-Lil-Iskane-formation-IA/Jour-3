// ============================================================================
// BGETOKENIZER.CS - INCHANGÉ
// ============================================================================
using System.IO;
using System.Linq;
using Tokenizers.DotNet;

public class BgeTokenizer
{
    private readonly Tokenizer _tokenizer;

    public BgeTokenizer(string modelDir)
    {
        var tokPath = Path.Combine(modelDir, "tokenizer.json");
        _tokenizer = new Tokenizer(tokPath);
    }

    public long[] Encode(string text)
    {
        var ids = _tokenizer.Encode(text);
        return ids.Select(i => (long)i).ToArray();
    }

    public long[] AttentionMask(string text)
    {
        var ids = _tokenizer.Encode(text);
        return Enumerable.Repeat(1L, ids.Length).ToArray();
    }
}