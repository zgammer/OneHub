using System.Text;

namespace GameLauncher.Services.Scanning;

/// <summary>Узел текстового формата Valve (libraryfolders.vdf, appmanifest_*.acf).</summary>
public sealed class VdfNode
{
    public Dictionary<string, string> Values { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, VdfNode> Children { get; } = new(StringComparer.OrdinalIgnoreCase);

    public string? Value(string key) => Values.GetValueOrDefault(key);
    public VdfNode? Child(string key) => Children.GetValueOrDefault(key);
}

public static class VdfParser
{
    private readonly record struct Token(string Text, bool Quoted);

    public static VdfNode Parse(string text)
    {
        using var tokens = Tokenize(text).GetEnumerator();
        return ParseBody(tokens);
    }

    private static VdfNode ParseBody(IEnumerator<Token> tokens)
    {
        var node = new VdfNode();
        while (tokens.MoveNext())
        {
            var key = tokens.Current;
            if (!key.Quoted && key.Text == "}") break;
            if (!tokens.MoveNext()) break;
            var value = tokens.Current;
            if (!value.Quoted && value.Text == "{")
                node.Children[key.Text] = ParseBody(tokens);
            else
                node.Values[key.Text] = value.Text;
        }
        return node;
    }

    private static IEnumerable<Token> Tokenize(string text)
    {
        int i = 0;
        while (i < text.Length)
        {
            char c = text[i];
            if (c == '"')
            {
                var sb = new StringBuilder();
                for (i++; i < text.Length && text[i] != '"'; i++)
                {
                    if (text[i] == '\\' && i + 1 < text.Length) i++;
                    sb.Append(text[i]);
                }
                i++;
                yield return new Token(sb.ToString(), true);
            }
            else if (c is '{' or '}')
            {
                i++;
                yield return new Token(c.ToString(), false);
            }
            else if (c == '/' && i + 1 < text.Length && text[i + 1] == '/')
            {
                while (i < text.Length && text[i] != '\n') i++;
            }
            else
            {
                i++;
            }
        }
    }
}
