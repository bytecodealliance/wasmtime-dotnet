#:package TextMateSharp.Grammars@3.0.2

// Highlights the C# in the site that DocFX built, using the grammar and the
// Light+ theme from VS Code. Run it after DocFX:
//
//     dotnet run docs/highlight.cs -- docs/_site
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using TextMateSharp.Grammars;
using TextMateSharp.Registry;

// The classes in main.css, by the color Light+ gives a token.
var classes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
{
    ["#0000FF"] = "keyword", ["#AF00DB"] = "control", ["#267F99"] = "type", ["#795E26"] = "function",
    ["#001080"] = "variable", ["#A31515"] = "string", ["#098658"] = "number", ["#008000"] = "comment",
    ["#000000"] = "",
};

var options = new RegistryOptions(ThemeName.LightPlus);
var registry = new Registry(options);
var grammar = registry.LoadGrammar(options.GetScopeByLanguageId("csharp"));
var theme = registry.GetTheme();

string Highlight(string source)
{
    var lines = source.Split('\n');
    // Leave a WebAssembly module in a raw string to Highlight.js, like the .wat files.
    var quotes = Enumerable.Range(0, lines.Length).Where(i => lines[i].Contains("\"\"\"")).ToArray();
    var module = quotes.Length == 2 && Regex.IsMatch(lines[quotes[0] + 1], @"^\s*\((module|component)\b");

    var html = new StringBuilder();
    IStateStack? state = null;
    for (var i = 0; i < lines.Length; i++)
    {
        var line = lines[i];
        var result = grammar.TokenizeLine(line, state, TimeSpan.MaxValue);
        state = result.RuleStack;
        if (module && i > quotes[0] && i < quotes[1])
        {
            if (i == quotes[0] + 1) html.Append("<span class=\"language-wasm\">");
            html.Append(WebUtility.HtmlEncode(line)).Append('\n');
            if (i == quotes[1] - 1) html.Append("</span>");
            continue;
        }

        var open = "";
        foreach (var token in result.Tokens)
        {
            var start = Math.Min(token.StartIndex, line.Length);
            var text = line[start..Math.Min(token.EndIndex, line.Length)];
            // VS Code has since renamed two scopes. Use the names this copy of the theme knows.
            var scopes = token.Scopes.Select(scope => scope switch
            {
                "keyword.other.directive.using.cs" => "keyword.other.using.cs",
                "meta.interpolation.cs" => "meta.embedded.cs",
                _ => scope,
            }).ToList();
            var color = theme.Match(scopes).Where(rule => rule.foreground > 0)
                .Select(rule => theme.GetColor(rule.foreground)).FirstOrDefault("#000000");
            if (!classes.TryGetValue(color, out var name))
                throw new InvalidOperationException($"No class for the color {color} of '{text}'");
            if (name != open)
            {
                if (open != "") html.Append("</span>");
                if (name != "") html.Append($"<span class=\"cs-{name}\">");
                open = name;
            }
            html.Append(WebUtility.HtmlEncode(text));
        }
        if (open != "") html.Append("</span>");
        if (i < lines.Length - 1) html.Append('\n');
    }
    return html.ToString();
}

var block = new Regex("(<pre><code class=\")lang-csharp([^\"]*\">)(.*?)(</code></pre>)", RegexOptions.Singleline);
foreach (var file in Directory.EnumerateFiles(args[0], "*.html", SearchOption.AllDirectories))
{
    var page = File.ReadAllText(file);
    // Highlight.js skips the blocks marked nohighlight.
    var highlighted = block.Replace(page, match => match.Groups[1].Value + "nohighlight" + match.Groups[2].Value
        + Highlight(WebUtility.HtmlDecode(match.Groups[3].Value)) + match.Groups[4].Value);
    if (highlighted != page) File.WriteAllText(file, highlighted);
}
