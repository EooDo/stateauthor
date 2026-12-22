using System.Data;
using Microsoft.Data.Sqlite;

namespace ScientificArticlesDBAdmin;

public static class DatabaseHelper
{
    private static string ConnectionString()
    {
        SqliteConnectionStringBuilder settings = new SqliteConnectionStringBuilder();
        settings.DataSource = AppData.DatabasePath;
        settings.ForeignKeys = true;
        return settings.ToString();
    }

    public static void CreateDatabase()
    {
        string script = File.ReadAllText(AppData.ScriptPath);
        Directory.CreateDirectory(Path.GetDirectoryName(AppData.DatabasePath) ?? AppContext.BaseDirectory);
        using SqliteConnection connection = new SqliteConnection(ConnectionString());
        connection.Open();

        // Если загрузка примеров прервётся, старые записи останутся на месте.
        using SqliteTransaction transaction = connection.BeginTransaction();
        using SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = @"
DROP TABLE IF EXISTS State;
DROP TABLE IF EXISTS Author;
DROP TABLE IF EXISTS Scientific;
DROP TABLE IF EXISTS Magazine;
" + script;
        command.ExecuteNonQuery();
        transaction.Commit();
    }

    public static DataTable GetArticles(string author, string academicTitle, int minRating, int maxRating, string journal)
    {
        // Фильтр после группировки сохраняет в строке всех соавторов.
        return ExecuteDataTable(@"
SELECT MIN(s.ArticleID) AS 'ID',
       s.Title AS 'Название статьи',
       s.PublicationDate AS 'Дата публикации',
       s.Rating AS 'Рейтинг',
       m.Name AS 'Журнал',
       sc.Name AS 'Научная область',
       GROUP_CONCAT(a.Surname || ' ' || a.Name, ', ') AS 'Авторы'
FROM State s
JOIN Magazine m ON m.JournalID = s.JournalID
JOIN Scientific sc ON sc.ScienceFieldID = s.ScienceFieldID
JOIN Author a ON a.AuthorID = s.AuthorID
WHERE s.Rating BETWEEN @minRating AND @maxRating
  AND contains_text(m.Name, @journal)
GROUP BY s.Title, s.PublicationDate, s.Rating, m.Name, sc.Name
HAVING MAX((contains_text(a.Surname || ' ' || a.Name, @author) OR contains_text(a.Name || ' ' || a.Surname, @author))
           AND contains_text(a.AcademicTitle, @academicTitle)) = 1
ORDER BY s.PublicationDate DESC, s.Rating DESC;",
            new SqliteParameter("@author", author),
            new SqliteParameter("@academicTitle", academicTitle),
            new SqliteParameter("@minRating", minRating),
            new SqliteParameter("@maxRating", maxRating),
            new SqliteParameter("@journal", journal));
    }

    public static DataTable QueryArticlesByAuthorPeriod(string author, DateTime dateFrom, DateTime dateTo)
    {
        return ExecuteDataTable(@"
SELECT
    s.Title AS 'Название статьи',
    s.PublicationDate AS 'Дата публикации',
    s.Rating AS 'Рейтинг',
    m.Name AS 'Журнал',
    sc.Name AS 'Научная область',
    COALESCE(GROUP_CONCAT(DISTINCT a.Surname || ' ' || a.Name), '') AS 'Авторы статьи'
FROM State s
JOIN Magazine m ON m.JournalID = s.JournalID
JOIN Scientific sc ON sc.ScienceFieldID = s.ScienceFieldID
JOIN Author a ON a.AuthorID = s.AuthorID
WHERE date(s.PublicationDate) BETWEEN date(@dateFrom) AND date(@dateTo)
GROUP BY s.Title, s.PublicationDate, s.Rating, m.Name, sc.Name
HAVING MAX(contains_text(a.Surname || ' ' || a.Name, @author) OR contains_text(a.Name || ' ' || a.Surname, @author)) = 1
ORDER BY s.PublicationDate;",
            new SqliteParameter("@author", author),
            new SqliteParameter("@dateFrom", dateFrom.ToString("yyyy-MM-dd")),
            new SqliteParameter("@dateTo", dateTo.ToString("yyyy-MM-dd")));
    }

    public static DataTable QueryCoauthorsByAuthorPeriod(string author, DateTime dateFrom, DateTime dateTo)
    {
        return ExecuteDataTable(@"
SELECT DISTINCT
    co.Surname || ' ' || co.Name AS 'Соавтор',
    co.AcademicTitle AS 'Ученое звание',
    co.Position AS 'Должность',
    s2.Title AS 'Общая статья',
    m.Name AS 'Журнал',
    sc.Name AS 'Научная область',
    s2.PublicationDate AS 'Дата публикации'
FROM State s1
JOIN Author target ON target.AuthorID = s1.AuthorID
JOIN State s2 ON s2.Title = s1.Title
             AND s2.PublicationDate = s1.PublicationDate
             AND s2.Rating = s1.Rating
             AND s2.JournalID = s1.JournalID
             AND s2.ScienceFieldID = s1.ScienceFieldID
             AND s2.AuthorID <> s1.AuthorID
JOIN Author co ON co.AuthorID = s2.AuthorID
JOIN Magazine m ON m.JournalID = s2.JournalID
JOIN Scientific sc ON sc.ScienceFieldID = s2.ScienceFieldID
WHERE (contains_text(target.Name || ' ' || target.Surname, @author)
       OR contains_text(target.Surname || ' ' || target.Name, @author))
  AND date(s1.PublicationDate) BETWEEN date(@dateFrom) AND date(@dateTo)
ORDER BY co.Surname, co.Name, s2.PublicationDate;",
            new SqliteParameter("@author", author),
            new SqliteParameter("@dateFrom", dateFrom.ToString("yyyy-MM-dd")),
            new SqliteParameter("@dateTo", dateTo.ToString("yyyy-MM-dd")));
    }

    public static DataTable QueryTopArticlesByField(string scienceField, int topN)
    {
        return ExecuteDataTable(@"
SELECT
    s.Title AS 'Название статьи',
    s.Rating AS 'Рейтинг',
    s.PublicationDate AS 'Дата публикации',
    m.Name AS 'Журнал',
    sc.Name AS 'Научная область',
    COALESCE(GROUP_CONCAT(DISTINCT a.Surname || ' ' || a.Name), '') AS 'Авторы'
FROM State s
JOIN Magazine m ON m.JournalID = s.JournalID
JOIN Scientific sc ON sc.ScienceFieldID = s.ScienceFieldID
JOIN Author a ON a.AuthorID = s.AuthorID
WHERE contains_text(sc.Name, @scienceField)
GROUP BY s.Title, s.PublicationDate, s.Rating, m.Name, sc.Name
ORDER BY s.Rating DESC, s.PublicationDate DESC
LIMIT @topN;",
            new SqliteParameter("@scienceField", scienceField),
            new SqliteParameter("@topN", topN));
    }

    public static DataTable QueryArticleCountByFieldJournalPeriod(string scienceField, string magazine, DateTime dateFrom, DateTime dateTo)
    {
        return ExecuteDataTable(@"
SELECT
    sc.Name AS 'Научная область',
    m.Name AS 'Журнал',
    COUNT(*) AS 'Количество статей'
FROM (SELECT DISTINCT Title, PublicationDate, Rating, JournalID, ScienceFieldID FROM State) s
JOIN Magazine m ON m.JournalID = s.JournalID
JOIN Scientific sc ON sc.ScienceFieldID = s.ScienceFieldID
WHERE contains_text(sc.Name, @scienceField)
  AND contains_text(m.Name, @magazine)
  AND date(s.PublicationDate) BETWEEN date(@dateFrom) AND date(@dateTo)
GROUP BY sc.Name, m.Name;",
            new SqliteParameter("@scienceField", scienceField),
            new SqliteParameter("@magazine", magazine),
            new SqliteParameter("@dateFrom", dateFrom.ToString("yyyy-MM-dd")),
            new SqliteParameter("@dateTo", dateTo.ToString("yyyy-MM-dd")));
    }

    public static void AddMagazine(string name)
    {
        ExecuteNonQuery("INSERT INTO Magazine(Name) VALUES (@name);", new SqliteParameter("@name", name.Trim()));
    }

    public static void AddScientificField(string name)
    {
        ExecuteNonQuery("INSERT INTO Scientific(Name) VALUES (@name);", new SqliteParameter("@name", name.Trim()));
    }

    public static void AddAuthor(string name, string surname, string academicTitle, string position)
    {
        ExecuteNonQuery(@"
INSERT INTO Author(Name, Surname, AcademicTitle, Position)
VALUES (@name, @surname, @academicTitle, @position);",
            new SqliteParameter("@name", name.Trim()),
            new SqliteParameter("@surname", surname.Trim()),
            new SqliteParameter("@academicTitle", academicTitle.Trim()),
            new SqliteParameter("@position", position.Trim()));
    }

    public static void AddArticle(string title, DateTime publicationDate, int rating, int magazineId, int scienceFieldId, List<int> authorIds)
    {
        using SqliteConnection connection = new SqliteConnection(ConnectionString());
        connection.Open();
        using SqliteTransaction transaction = connection.BeginTransaction();

        // По одной строке State на каждого отмеченного автора.
        foreach (int authorId in authorIds)
        {
            ExecuteNonQuery(connection, transaction, @"
INSERT INTO State(Title, PublicationDate, Rating, JournalID, ScienceFieldID, AuthorID)
SELECT @title, @publicationDate, @rating, @journalId, @scienceFieldId, @authorId
WHERE NOT EXISTS (
    SELECT 1 FROM State
    WHERE Title = @title AND PublicationDate = @publicationDate AND Rating = @rating
      AND JournalID = @journalId AND ScienceFieldID = @scienceFieldId AND AuthorID = @authorId
);",
                new SqliteParameter("@title", title.Trim()),
                new SqliteParameter("@publicationDate", publicationDate.ToString("yyyy-MM-dd")),
                new SqliteParameter("@rating", rating),
                new SqliteParameter("@journalId", magazineId),
                new SqliteParameter("@scienceFieldId", scienceFieldId),
                new SqliteParameter("@authorId", authorId));
        }

        transaction.Commit();
    }


    public static DataTable GetLookupTable(string tableName)
    {
        if (tableName == "Magazine")
            return ExecuteDataTable("SELECT JournalID AS id, Name AS name FROM Magazine ORDER BY name;");
        if (tableName == "Scientific")
            return ExecuteDataTable("SELECT ScienceFieldID AS id, Name AS name FROM Scientific ORDER BY name;");
        if (tableName == "Author")
            return ExecuteDataTable("SELECT AuthorID AS id, Surname || ' ' || Name AS name FROM Author ORDER BY name;");
        throw new ArgumentException("Неизвестный справочник.");
    }

    // Сравниваем русские буквы без учёта регистра.
    private static bool ContainsText(string value, string search)
    {
        return value.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static DataTable ExecuteDataTable(string sql, params SqliteParameter[] parameters)
    {
        using SqliteConnection connection = new SqliteConnection(ConnectionString());
        connection.Open();
        connection.CreateFunction<string, string, bool>("contains_text", ContainsText);
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        foreach (SqliteParameter parameter in parameters)
            command.Parameters.Add(parameter);

        using SqliteDataReader reader = command.ExecuteReader();
        return ReadReaderToDataTable(reader);
    }

    private static DataTable ReadReaderToDataTable(SqliteDataReader reader)
    {
        DataTable table = new DataTable();

        for (int i = 0; i < reader.FieldCount; i++)
        {
            string name = reader.GetName(i);
            if (name == "Рейтинг" || name == "Количество статей" || name == "id" || name == "ID")
                table.Columns.Add(name, typeof(int));
            else
                table.Columns.Add(name);
        }

        while (reader.Read())
        {
            DataRow row = table.NewRow();
            for (int i = 0; i < reader.FieldCount; i++)
                row[i] = reader.GetValue(i);
            table.Rows.Add(row);
        }

        return table;
    }

    private static void ExecuteNonQuery(string sql, params SqliteParameter[] parameters)
    {
        using SqliteConnection connection = new SqliteConnection(ConnectionString());
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        foreach (SqliteParameter parameter in parameters)
            command.Parameters.Add(parameter);
        command.ExecuteNonQuery();
    }

    private static void ExecuteNonQuery(SqliteConnection connection, SqliteTransaction transaction, string sql, params SqliteParameter[] parameters)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        foreach (SqliteParameter parameter in parameters)
            command.Parameters.Add(parameter);
        command.ExecuteNonQuery();
    }
}
