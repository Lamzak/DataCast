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
        You only see summary statistics about the data, never individual rows.
        {(language == "sq" ? AlbanianGlossary : string.Empty)}
        """;

    public static string SuggestQuestions(string profile) =>
        $"""
        {profile}
        Suggest 4 business questions this data can answer with prediction or forecasting.
        For each, write the question and one sentence on why it helps the business. Use a numbered list.
        """;

    public static string Plan(string profile, string question) =>
        $$"""
        {{profile}}
        The user asks: "{{question}}"
        Turn this into a machine learning plan. Reply with JSON only, in exactly this shape:
        {"taskType": "BinaryClassification | MulticlassClassification | Regression | Forecasting",
         "targetColumn": "column to predict",
         "featureColumns": ["columns to learn from; never identifiers or the target"],
         "dateColumn": "date column, forecasting only, otherwise null",
         "frequency": "Daily | Weekly | Monthly | Quarterly | Yearly, forecasting only, otherwise null",
         "horizon": "number of periods ahead, forecasting only, otherwise null",
         "reasoning": "one sentence explaining the choice, in the answer language"}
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
