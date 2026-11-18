namespace DataCast.Web.Common;

public static class LocalUrls
{
    // Only paths on this site, so a crafted link cannot send someone elsewhere after a redirect.
    public static bool IsLocalPath(string? path) =>
        !string.IsNullOrEmpty(path) && path[0] == '/' && !path.StartsWith("//") && !path.StartsWith("/\\");
}
