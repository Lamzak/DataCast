using DataCast.Application.Common.Models;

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

    // Describe asks about what the data already shows; Predict keeps the wording the evaluations used.
    public static string SuggestQuestions(string profile, AnalysisSection section) =>
        $$"""
        {{profile}}
        {{(section == AnalysisSection.Describe
            ? "Suggest 4 business questions about what this data already shows: totals, averages, the highest or lowest period or group, comparisons between groups. Nothing is predicted."
            : "Suggest 4 business questions this data can answer with prediction or forecasting.")}}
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
        Turn this into an analysis plan. First check that the data can answer it: the thing the question asks about
        must exist as a column above. If it does not, never substitute a different column: set "answerable" to false,
        explain in "reason" which data is missing, and leave the other fields null.
        Then choose the task type:
        - Description: the question asks what the existing data shows: which month or year was lowest or highest,
          a total, an average, the most common value, a comparison between groups. Usually past or present tense
          ("was", "is", "kishte", "është", "përdoret"). Nothing is predicted. Use "dateColumn" and "frequency" to break
          it down by period, or "groupBy" to compare across another category column.
        - Forecasting: what WILL happen to one numeric column over time (next months, next year).
        - BinaryClassification, MulticlassClassification, Regression: what a single or new case WILL be ("will",
          "do të", "a customer", "një klient"), learned from the other columns.
        Reply with JSON only, in exactly this shape:
        {"answerable": true,
         "reason": "only when answerable is false: one sentence on what the data is missing, written in {{LanguageName(language)}}",
         "taskType": "Description | Forecasting | BinaryClassification | MulticlassClassification | Regression",
         "targetColumn": "the column the question is about",
         "featureColumns": ["prediction only: columns to learn from; never identifiers, dates or the target"],
         "dateColumn": "Forecasting, or Description by period: the date column, otherwise null",
         "frequency": "Daily | Weekly | Monthly | Quarterly | Yearly, with dateColumn, otherwise null",
         "horizon": "Forecasting only: number of periods ahead, otherwise null",
         "groupBy": "Description only: the category column to compare across, otherwise null",
         "aggregation": "Description and Forecasting: Sum for totals (sales, quantities), Mean for averages (prices, rates)",
         "highlight": "Description by period or group, and Forecasting: Highest or Lowest when the question asks for the top or bottom one to three (which month was highest, the 3 lowest years), otherwise null",
         "highlightCount": "with highlight: how many the question asks for, 1 to 3, otherwise null",
         "highlightFrom": "with highlight: first day (YYYY-MM-DD) of the year or period the question limits the answer to (the 3 highest months of 2027: 2027-01-01), otherwise null",
         "highlightTo": "with highlight: last day (YYYY-MM-DD) of that period (2027-12-31), otherwise null",
         "reasoning": "one sentence explaining the choice, written in {{LanguageName(language)}}"}
        """;
    public static string Explain(string facts) =>
        $"""
        These are the results of a model DataCast trained, measured on data the model had not seen:
        {facts}
        Write 4 to 6 sentences for the business owner: what the model can do, how reliable it is compared with
        the simple baseline, which factors matter most, and one practical next step. Use only the numbers above.
        """;

    // For Description analyses: the facts are figures from the data itself, so the answer is direct, not about a model.
    public static string Describe(string facts) =>
        $"""
        These figures were computed directly from the user's data; nothing was predicted:
        {facts}
        Answer the user's question directly in 3 to 5 sentences for the business owner, using only the numbers above
        (rankings are already sorted for you), then add one practical observation. Do not mention models or accuracy.
        """;

    private static string LanguageName(string language) => language == "sq" ? "standard Albanian" : "English";
}
