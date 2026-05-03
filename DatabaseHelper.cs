using System.Data;
using System.Text;
using Microsoft.Data.Sqlite;

namespace ScientificArticlesDBAdmin;

public static class DatabaseHelper
{
    private static string ConnectionString => $"Data Source={AppData.DatabasePath}";

    public static void CreateDatabaseWithFakeData()
    {
        var directory = Path.GetDirectoryName(AppData.DatabasePath);
        if (!string.IsNullOrWhiteSpace(directory) && !Directory.Exists(directory))
            Directory.CreateDirectory(directory);

        if (File.Exists(AppData.DatabasePath))
            File.Delete(AppData.DatabasePath);

        using var connection = new SqliteConnection(ConnectionString);
        connection.Open();
        EnableForeignKeys(connection);

        using (var command = connection.CreateCommand())
        {
            command.CommandText = GetSchemaSql();
            command.ExecuteNonQuery();
        }

        using var transaction = connection.BeginTransaction();
        SeedMagazines(connection, transaction);
        SeedScientificFields(connection, transaction);
        SeedAuthors(connection, transaction);
        SeedStates(connection, transaction);
        transaction.Commit();
    }

    public static DataTable GetArticles(
        string? author = null,
        string? academicTitle = null,
        int? minRating = null,
        int? maxRating = null,
        string? magazine = null)
    {
        using var connection = new SqliteConnection(ConnectionString);
        connection.Open();

        var sql = new StringBuilder(@"
SELECT
    MIN(s.ArticleID) AS 'ID',
    s.Title AS 'Название статьи',
    s.PublicationDate AS 'Дата публикации',
    s.Rating AS 'Рейтинг',
    m.Name AS 'Журнал',
    sc.Name AS 'Научная область',
    COALESCE(GROUP_CONCAT(DISTINCT a.Surname || ' ' || a.Name), '') AS 'Авторы'
FROM State s
JOIN Magazine m ON m.JournalID = s.JournalID
JOIN Scientific sc ON sc.ScienceFieldID = s.ScienceFieldID
JOIN Author a ON a.AuthorID = s.AuthorID
WHERE 1 = 1
");

        using var command = connection.CreateCommand();

        if (!string.IsNullOrWhiteSpace(author))
        {
            sql.AppendLine(@"AND EXISTS (
    SELECT 1
    FROM State s_author
    JOIN Author a_author ON a_author.AuthorID = s_author.AuthorID
    WHERE s_author.Title = s.Title
      AND s_author.PublicationDate = s.PublicationDate
      AND s_author.Rating = s.Rating
      AND s_author.JournalID = s.JournalID
      AND s_author.ScienceFieldID = s.ScienceFieldID
      AND (a_author.Name || ' ' || a_author.Surname LIKE @author
           OR a_author.Surname || ' ' || a_author.Name LIKE @author)
)");
            command.Parameters.AddWithValue("@author", $"%{author.Trim()}%");
        }

        if (!string.IsNullOrWhiteSpace(academicTitle))
        {
            sql.AppendLine(@"AND EXISTS (
    SELECT 1
    FROM State s_title
    JOIN Author a_title ON a_title.AuthorID = s_title.AuthorID
    WHERE s_title.Title = s.Title
      AND s_title.PublicationDate = s.PublicationDate
      AND s_title.Rating = s.Rating
      AND s_title.JournalID = s.JournalID
      AND s_title.ScienceFieldID = s.ScienceFieldID
      AND a_title.AcademicTitle LIKE @academicTitle
)");
            command.Parameters.AddWithValue("@academicTitle", $"%{academicTitle.Trim()}%");
        }

        if (minRating.HasValue)
        {
            sql.AppendLine("AND s.Rating >= @minRating");
            command.Parameters.AddWithValue("@minRating", minRating.Value);
        }

        if (maxRating.HasValue)
        {
            sql.AppendLine("AND s.Rating <= @maxRating");
            command.Parameters.AddWithValue("@maxRating", maxRating.Value);
        }

        if (!string.IsNullOrWhiteSpace(magazine))
        {
            sql.AppendLine("AND m.Name LIKE @magazine");
            command.Parameters.AddWithValue("@magazine", $"%{magazine.Trim()}%");
        }

        sql.AppendLine(@"
GROUP BY s.Title, s.PublicationDate, s.Rating, m.Name, sc.Name
ORDER BY s.PublicationDate DESC, s.Rating DESC;");

        command.CommandText = sql.ToString();
        using var reader = command.ExecuteReader();
        return ReadReaderToDataTable(reader);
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
  AND EXISTS (
      SELECT 1
      FROM State s_author
      JOIN Author target ON target.AuthorID = s_author.AuthorID
      WHERE s_author.Title = s.Title
        AND s_author.PublicationDate = s.PublicationDate
        AND s_author.Rating = s.Rating
        AND s_author.JournalID = s.JournalID
        AND s_author.ScienceFieldID = s.ScienceFieldID
        AND (target.Name || ' ' || target.Surname LIKE @author
             OR target.Surname || ' ' || target.Name LIKE @author)
  )
GROUP BY s.Title, s.PublicationDate, s.Rating, m.Name, sc.Name
ORDER BY s.PublicationDate;",
            new SqliteParameter("@author", $"%{author.Trim()}%"),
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
WHERE (target.Name || ' ' || target.Surname LIKE @author
       OR target.Surname || ' ' || target.Name LIKE @author)
  AND date(s1.PublicationDate) BETWEEN date(@dateFrom) AND date(@dateTo)
ORDER BY co.Surname, co.Name, s2.PublicationDate;",
            new SqliteParameter("@author", $"%{author.Trim()}%"),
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
WHERE sc.Name LIKE @scienceField
GROUP BY s.Title, s.PublicationDate, s.Rating, m.Name, sc.Name
ORDER BY s.Rating DESC, s.PublicationDate DESC
LIMIT @topN;",
            new SqliteParameter("@scienceField", $"%{scienceField.Trim()}%"),
            new SqliteParameter("@topN", topN));
    }

    public static DataTable QueryArticleCountByFieldJournalPeriod(string scienceField, string magazine, DateTime dateFrom, DateTime dateTo)
    {
        return ExecuteDataTable(@"
SELECT
    sc.Name AS 'Научная область',
    m.Name AS 'Журнал',
    COUNT(DISTINCT s.Title || '|' || s.PublicationDate || '|' || s.Rating || '|' || s.JournalID || '|' || s.ScienceFieldID) AS 'Количество статей'
FROM State s
JOIN Magazine m ON m.JournalID = s.JournalID
JOIN Scientific sc ON sc.ScienceFieldID = s.ScienceFieldID
WHERE sc.Name LIKE @scienceField
  AND m.Name LIKE @magazine
  AND date(s.PublicationDate) BETWEEN date(@dateFrom) AND date(@dateTo)
GROUP BY sc.Name, m.Name;",
            new SqliteParameter("@scienceField", $"%{scienceField.Trim()}%"),
            new SqliteParameter("@magazine", $"%{magazine.Trim()}%"),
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
        using var connection = new SqliteConnection(ConnectionString);
        connection.Open();
        EnableForeignKeys(connection);
        using var transaction = connection.BeginTransaction();

        foreach (var authorId in authorIds.Distinct())
        {
            ExecuteNonQuery(connection, transaction, @"
INSERT INTO State(Title, PublicationDate, Rating, JournalID, ScienceFieldID, AuthorID)
VALUES (@title, @publicationDate, @rating, @journalId, @scienceFieldId, @authorId);",
                new SqliteParameter("@title", title.Trim()),
                new SqliteParameter("@publicationDate", publicationDate.ToString("yyyy-MM-dd")),
                new SqliteParameter("@rating", rating),
                new SqliteParameter("@journalId", magazineId),
                new SqliteParameter("@scienceFieldId", scienceFieldId),
                new SqliteParameter("@authorId", authorId));
        }

        transaction.Commit();
    }

    public static DataTable GetLookupTable(string tableName, string displayColumn)
    {
        var sql = tableName switch
        {
            "Magazine" => "SELECT JournalID AS id, Name AS name FROM Magazine ORDER BY Name;",
            "Scientific" => "SELECT ScienceFieldID AS id, Name AS name FROM Scientific ORDER BY Name;",
            "Author" => "SELECT AuthorID AS id, Surname || ' ' || Name AS name FROM Author ORDER BY Surname, Name;",
            _ => throw new ArgumentException("Неизвестная таблица для списка.")
        };

        return ExecuteDataTable(sql);
    }

    private static DataTable ExecuteDataTable(string sql, params SqliteParameter[] parameters)
    {
        using var connection = new SqliteConnection(ConnectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        foreach (var parameter in parameters)
            command.Parameters.Add(parameter);

        using var reader = command.ExecuteReader();
        return ReadReaderToDataTable(reader);
    }

    private static DataTable ReadReaderToDataTable(SqliteDataReader reader)
    {
        var table = new DataTable();

        for (int i = 0; i < reader.FieldCount; i++)
            table.Columns.Add(reader.GetName(i), typeof(string));

        while (reader.Read())
        {
            var row = table.NewRow();
            for (int i = 0; i < reader.FieldCount; i++)
                row[i] = reader.IsDBNull(i) ? string.Empty : Convert.ToString(reader.GetValue(i)) ?? string.Empty;
            table.Rows.Add(row);
        }

        return table;
    }

    private static void EnableForeignKeys(SqliteConnection connection)
    {
        using var pragma = connection.CreateCommand();
        pragma.CommandText = "PRAGMA foreign_keys = ON;";
        pragma.ExecuteNonQuery();
    }

    private static void ExecuteNonQuery(string sql, params SqliteParameter[] parameters)
    {
        using var connection = new SqliteConnection(ConnectionString);
        connection.Open();
        EnableForeignKeys(connection);
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        foreach (var parameter in parameters)
            command.Parameters.Add(parameter);
        command.ExecuteNonQuery();
    }

    private static void ExecuteNonQuery(SqliteConnection connection, SqliteTransaction transaction, string sql, params SqliteParameter[] parameters)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        foreach (var parameter in parameters)
            command.Parameters.Add(parameter);
        command.ExecuteNonQuery();
    }

    private static void SeedMagazines(SqliteConnection connection, SqliteTransaction transaction)
    {
        string[] magazines =
        {
            "Вестник университета",
            "Современная наука",
            "Физика и технологии",
            "Биомедицинские исследования",
            "Философский журнал"
        };

        foreach (var item in magazines)
        {
            ExecuteNonQuery(connection, transaction,
                "INSERT INTO Magazine(Name) VALUES (@name);",
                new SqliteParameter("@name", item));
        }
    }

    private static void SeedScientificFields(SqliteConnection connection, SqliteTransaction transaction)
    {
        string[] fields =
        {
            "Квантовая оптика",
            "Молекулярная физика",
            "Генная инженерия",
            "Философия науки",
            "Информационные технологии",
            "Математическое моделирование"
        };

        foreach (var item in fields)
        {
            ExecuteNonQuery(connection, transaction,
                "INSERT INTO Scientific(Name) VALUES (@name);",
                new SqliteParameter("@name", item));
        }
    }

    private static void SeedAuthors(SqliteConnection connection, SqliteTransaction transaction)
    {
        var authors = new (string Name, string Surname, string AcademicTitle, string Position)[]
        {
            ("Иван", "Петров", "Доцент", "Доцент кафедры"),
            ("Анна", "Соколова", "Профессор", "Профессор кафедры"),
            ("Дмитрий", "Кузнецов", "Кандидат наук", "Научный сотрудник"),
            ("Елена", "Иванова", "Доктор наук", "Заведующий лабораторией"),
            ("Сергей", "Орлов", "Старший научный сотрудник", "Научный сотрудник"),
            ("Мария", "Волкова", "Доцент", "Преподаватель"),
            ("Олег", "Смирнов", "Профессор", "Доцент кафедры"),
            ("Наталья", "Федорова", "Кандидат наук", "Преподаватель")
        };

        foreach (var author in authors)
        {
            ExecuteNonQuery(connection, transaction, @"
INSERT INTO Author(Name, Surname, AcademicTitle, Position)
VALUES (@name, @surname, @academicTitle, @position);",
                new SqliteParameter("@name", author.Name),
                new SqliteParameter("@surname", author.Surname),
                new SqliteParameter("@academicTitle", author.AcademicTitle),
                new SqliteParameter("@position", author.Position));
        }
    }

    private static void SeedStates(SqliteConnection connection, SqliteTransaction transaction)
    {
        var states = new[]
        {
            new { Title = "Квантовые эффекты в оптических системах", Date = "2022-03-15", Rating = 88, JournalId = 3, ScienceId = 1, Authors = new[] { 1, 2 } },
            new { Title = "Методы молекулярного анализа сложных структур", Date = "2022-09-21", Rating = 76, JournalId = 2, ScienceId = 2, Authors = new[] { 3, 5 } },
            new { Title = "Современные подходы к генной инженерии", Date = "2023-01-10", Rating = 95, JournalId = 4, ScienceId = 3, Authors = new[] { 4, 6 } },
            new { Title = "Философия науки в эпоху цифровизации", Date = "2023-04-18", Rating = 67, JournalId = 5, ScienceId = 4, Authors = new[] { 2, 8 } },
            new { Title = "Моделирование распределенных информационных систем", Date = "2023-06-09", Rating = 91, JournalId = 1, ScienceId = 5, Authors = new[] { 1, 7, 8 } },
            new { Title = "Новые методы численного моделирования", Date = "2024-02-12", Rating = 83, JournalId = 2, ScienceId = 6, Authors = new[] { 7, 3 } },
            new { Title = "Биофизические аспекты редактирования генома", Date = "2024-05-30", Rating = 98, JournalId = 4, ScienceId = 3, Authors = new[] { 4, 5, 6 } },
            new { Title = "Интеллектуальный анализ научных публикаций", Date = "2024-11-08", Rating = 89, JournalId = 1, ScienceId = 5, Authors = new[] { 1, 2, 7 } },
            new { Title = "Теоретические основания междисциплинарных исследований", Date = "2025-01-19", Rating = 73, JournalId = 5, ScienceId = 4, Authors = new[] { 8, 2 } },
            new { Title = "Алгоритмы обработки экспериментальных данных", Date = "2025-03-03", Rating = 86, JournalId = 1, ScienceId = 6, Authors = new[] { 3, 7 } }
        };

        foreach (var state in states)
        {
            foreach (var authorId in state.Authors.Distinct())
            {
                ExecuteNonQuery(connection, transaction, @"
INSERT INTO State(Title, PublicationDate, Rating, JournalID, ScienceFieldID, AuthorID)
VALUES (@title, @date, @rating, @journalId, @scienceId, @authorId);",
                    new SqliteParameter("@title", state.Title),
                    new SqliteParameter("@date", state.Date),
                    new SqliteParameter("@rating", state.Rating),
                    new SqliteParameter("@journalId", state.JournalId),
                    new SqliteParameter("@scienceId", state.ScienceId),
                    new SqliteParameter("@authorId", authorId));
            }
        }
    }

    private static string GetSchemaSql() => @"
CREATE TABLE Magazine(
    JournalID INTEGER PRIMARY KEY AUTOINCREMENT,
    Name TEXT NOT NULL UNIQUE
);

CREATE TABLE Scientific(
    ScienceFieldID INTEGER PRIMARY KEY AUTOINCREMENT,
    Name TEXT NOT NULL UNIQUE
);

CREATE TABLE Author(
    AuthorID INTEGER PRIMARY KEY AUTOINCREMENT,
    Name TEXT NOT NULL,
    Surname TEXT NOT NULL,
    AcademicTitle TEXT NOT NULL,
    Position TEXT NOT NULL
);

CREATE TABLE State(
    ArticleID INTEGER PRIMARY KEY AUTOINCREMENT,
    Title TEXT NOT NULL,
    PublicationDate TEXT NOT NULL,
    Rating INTEGER NOT NULL CHECK(Rating >= 0 AND Rating <= 100),
    JournalID INTEGER NOT NULL,
    ScienceFieldID INTEGER NOT NULL,
    AuthorID INTEGER NOT NULL,
    FOREIGN KEY (JournalID) REFERENCES Magazine(JournalID),
    FOREIGN KEY (ScienceFieldID) REFERENCES Scientific(ScienceFieldID),
    FOREIGN KEY (AuthorID) REFERENCES Author(AuthorID)
);
";
}
