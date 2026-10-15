namespace DataCast.Infrastructure.AI.Agent;

// Models sometimes wrap JSON in a markdown code fence even in JSON mode (gemma4 on Ollama Cloud does).
internal static class JsonReply
{
    public static string Unwrap(string text)
    {
        var trimmed = text.Trim();
        if (!trimmed.StartsWith("```"))
            return trimmed;

        var start = trimmed.IndexOf('{');
        var end = trimmed.LastIndexOf('}');
        return start >= 0 && end > start ? trimmed[start..(end + 1)] : trimmed;
    }
}
