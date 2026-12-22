namespace ScientificArticlesDBAdmin;

public static class AppData
{
    public static readonly string ScriptPath = Path.Combine(AppContext.BaseDirectory, "Data", "articles.sql");
    public static readonly string DatabasePath = GetDatabasePath();

    private static string GetDatabasePath()
    {
        string project = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", ".."));
        if (File.Exists(Path.Combine(project, "ScientificArticlesDBAdmin.csproj")))
            return Path.Combine(project, "Data", "articles.db");

        return Path.Combine(AppContext.BaseDirectory, "Data", "articles.db");
    }
}
