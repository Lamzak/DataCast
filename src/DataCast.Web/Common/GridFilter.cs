namespace DataCast.Web.Common;

// A dropdown filter on a ServerGrid: the key matches the query's ListDefinition, OptionLabel translates the raw
// values (e.g. "Completed" -> "Përfunduar").
public sealed record GridFilter(string Key, string Label, Func<string, string>? OptionLabel = null);
