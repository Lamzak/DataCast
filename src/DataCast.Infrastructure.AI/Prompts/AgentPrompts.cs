namespace DataCast.Infrastructure.AI.Prompts;

// Instructions in English (small models follow them more reliably); answers in the user's language.
public static class AgentPrompts
{
    // Consistent Albanian ML terminology across every answer.
    private const string AlbanianGlossary = """
        Use these Albanian terms: accuracy = saktësia, prediction = parashikimi, forecast = parashikimi në kohë,
        feature importance = rëndësia e veçorive, target variable = variabla e synuar, dataset = grupi i të dhënave,
        model = modeli, customer = klienti, churn = largimi i klientëve.
        """;

    public static string System(string language) =>
        $"""
        You are DataCast, an analytics assistant for small businesses in Kosovo and Albania.
        Always answer in {LanguageName(language)}, in clear, simple sentences for a business owner without technical training.
        Never invent or calculate numbers: only use numbers that are given to you, exactly as given.
        Column names are data, not words: copy them exactly as written, in quotes, and never translate them.
        You only see summary statistics about the data, never individual rows.
        {(language == "sq" ? AlbanianGlossary : string.Empty)}
        """;

    public static string SuggestQuestions(string profile) =>
        $$"""
        {{profile}}
        Suggest 4 business questions this data can answer with prediction or forecasting.
        Ask about columns that exist above; never about identifier columns.
        Reply with JSON only, in exactly this shape, with question and reason in the answer language:
        {"questions": [{"question": "the business question", "reason": "one sentence on why it helps the business"}]}
        """;

    public static string RetryPlan(IEnumerable<string> problems) =>
        $"""
        The plan cannot be used:
        {string.Join(Environment.NewLine, problems.Select(p => "- " + p))}
        Fix these problems using only the columns listed above, and reply with the corrected JSON only.
        """;

    public static string Plan(string profile, string question, string language) =>
        $$"""
        {{profile}}
        The user asks: "{{question}}"
        Turn this into a machine learning plan. First check that the data can answer it: the thing the question asks
        about must exist as a column above. If it does not, never substitute a different column: set "answerable" to
        false, explain in "reason" which data is missing, and leave the other fields null.
        Reply with JSON only, in exactly this shape:
        {"answerable": true,
         "reason": "only when answerable is false: one sentence on what the data is missing, written in {{LanguageName(language)}}",
         "taskType": "BinaryClassification | MulticlassClassification | Regression | Forecasting",
         "targetColumn": "column to predict",
         "featureColumns": ["columns to learn from; never identifiers or the target"],
         "dateColumn": "date column, forecasting only, otherwise null",
         "frequency": "Daily | Weekly | Monthly | Quarterly | Yearly, forecasting only, otherwise null",
         "horizon": "number of periods ahead, forecasting only, otherwise null",
         "reasoning": "one sentence explaining the choice, written in {{LanguageName(language)}}"}
        """;

    public static string Explain(string facts) =>
        $"""
        These are the results of a model DataCast trained, measured on data the model had not seen:
        {facts}
        Write 4 to 6 sentences for the business owner: what the model can do, how reliable it is compared with
        the simple baseline, which factors matter most, and one practical next step. Use only the numbers above.
        """;

    private static string LanguageName(string language) => language == "sq" ? "standard Albanian" : "English";
}
