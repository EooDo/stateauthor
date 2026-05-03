namespace ScientificArticlesDBAdmin;

public static class AppData
{
    // БД лежит в папке проекта Data, а не в bin/Debug.
    public static readonly string DatabasePath = Path.GetFullPath(
        Path.Combine(AppContext.BaseDirectory, @"..\..\..\Data\articles.db"));
}
