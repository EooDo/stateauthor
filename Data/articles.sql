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

INSERT INTO Magazine(Name) VALUES ('Вестник университета');
INSERT INTO Magazine(Name) VALUES ('Современная наука');
INSERT INTO Magazine(Name) VALUES ('Физика и технологии');
INSERT INTO Magazine(Name) VALUES ('Биомедицинские исследования');
INSERT INTO Magazine(Name) VALUES ('Философский журнал');

INSERT INTO Scientific(Name) VALUES ('Квантовая оптика');
INSERT INTO Scientific(Name) VALUES ('Молекулярная физика');
INSERT INTO Scientific(Name) VALUES ('Генная инженерия');
INSERT INTO Scientific(Name) VALUES ('Философия науки');
INSERT INTO Scientific(Name) VALUES ('Информационные технологии');
INSERT INTO Scientific(Name) VALUES ('Математическое моделирование');

INSERT INTO Author(Name, Surname, AcademicTitle, Position) VALUES ('Иван', 'Петров', 'Доцент', 'Доцент кафедры');
INSERT INTO Author(Name, Surname, AcademicTitle, Position) VALUES ('Анна', 'Соколова', 'Профессор', 'Профессор кафедры');
INSERT INTO Author(Name, Surname, AcademicTitle, Position) VALUES ('Дмитрий', 'Кузнецов', 'Кандидат наук', 'Научный сотрудник');
INSERT INTO Author(Name, Surname, AcademicTitle, Position) VALUES ('Елена', 'Иванова', 'Доктор наук', 'Заведующий лабораторией');
INSERT INTO Author(Name, Surname, AcademicTitle, Position) VALUES ('Сергей', 'Орлов', 'Старший научный сотрудник', 'Научный сотрудник');
INSERT INTO Author(Name, Surname, AcademicTitle, Position) VALUES ('Мария', 'Волкова', 'Доцент', 'Преподаватель');
INSERT INTO Author(Name, Surname, AcademicTitle, Position) VALUES ('Олег', 'Смирнов', 'Профессор', 'Доцент кафедры');
INSERT INTO Author(Name, Surname, AcademicTitle, Position) VALUES ('Наталья', 'Федорова', 'Кандидат наук', 'Преподаватель');

INSERT INTO State(Title, PublicationDate, Rating, JournalID, ScienceFieldID, AuthorID) VALUES ('Квантовые эффекты в оптических системах', '2022-03-15', 88, 3, 1, 1);
INSERT INTO State(Title, PublicationDate, Rating, JournalID, ScienceFieldID, AuthorID) VALUES ('Квантовые эффекты в оптических системах', '2022-03-15', 88, 3, 1, 2);
INSERT INTO State(Title, PublicationDate, Rating, JournalID, ScienceFieldID, AuthorID) VALUES ('Методы молекулярного анализа сложных структур', '2022-09-21', 76, 2, 2, 3);
INSERT INTO State(Title, PublicationDate, Rating, JournalID, ScienceFieldID, AuthorID) VALUES ('Методы молекулярного анализа сложных структур', '2022-09-21', 76, 2, 2, 5);
INSERT INTO State(Title, PublicationDate, Rating, JournalID, ScienceFieldID, AuthorID) VALUES ('Современные подходы к генной инженерии', '2023-01-10', 95, 4, 3, 4);
INSERT INTO State(Title, PublicationDate, Rating, JournalID, ScienceFieldID, AuthorID) VALUES ('Современные подходы к генной инженерии', '2023-01-10', 95, 4, 3, 6);
INSERT INTO State(Title, PublicationDate, Rating, JournalID, ScienceFieldID, AuthorID) VALUES ('Философия науки в эпоху цифровизации', '2023-04-18', 67, 5, 4, 2);
INSERT INTO State(Title, PublicationDate, Rating, JournalID, ScienceFieldID, AuthorID) VALUES ('Философия науки в эпоху цифровизации', '2023-04-18', 67, 5, 4, 8);
INSERT INTO State(Title, PublicationDate, Rating, JournalID, ScienceFieldID, AuthorID) VALUES ('Моделирование распределенных информационных систем', '2023-06-09', 91, 1, 5, 1);
INSERT INTO State(Title, PublicationDate, Rating, JournalID, ScienceFieldID, AuthorID) VALUES ('Моделирование распределенных информационных систем', '2023-06-09', 91, 1, 5, 7);
INSERT INTO State(Title, PublicationDate, Rating, JournalID, ScienceFieldID, AuthorID) VALUES ('Моделирование распределенных информационных систем', '2023-06-09', 91, 1, 5, 8);
INSERT INTO State(Title, PublicationDate, Rating, JournalID, ScienceFieldID, AuthorID) VALUES ('Новые методы численного моделирования', '2024-02-12', 83, 2, 6, 3);
INSERT INTO State(Title, PublicationDate, Rating, JournalID, ScienceFieldID, AuthorID) VALUES ('Новые методы численного моделирования', '2024-02-12', 83, 2, 6, 7);
INSERT INTO State(Title, PublicationDate, Rating, JournalID, ScienceFieldID, AuthorID) VALUES ('Биофизические аспекты редактирования генома', '2024-05-30', 98, 4, 3, 4);
INSERT INTO State(Title, PublicationDate, Rating, JournalID, ScienceFieldID, AuthorID) VALUES ('Биофизические аспекты редактирования генома', '2024-05-30', 98, 4, 3, 5);
INSERT INTO State(Title, PublicationDate, Rating, JournalID, ScienceFieldID, AuthorID) VALUES ('Биофизические аспекты редактирования генома', '2024-05-30', 98, 4, 3, 6);
INSERT INTO State(Title, PublicationDate, Rating, JournalID, ScienceFieldID, AuthorID) VALUES ('Интеллектуальный анализ научных публикаций', '2024-11-08', 89, 1, 5, 1);
INSERT INTO State(Title, PublicationDate, Rating, JournalID, ScienceFieldID, AuthorID) VALUES ('Интеллектуальный анализ научных публикаций', '2024-11-08', 89, 1, 5, 2);
INSERT INTO State(Title, PublicationDate, Rating, JournalID, ScienceFieldID, AuthorID) VALUES ('Интеллектуальный анализ научных публикаций', '2024-11-08', 89, 1, 5, 7);
INSERT INTO State(Title, PublicationDate, Rating, JournalID, ScienceFieldID, AuthorID) VALUES ('Теоретические основания междисциплинарных исследований', '2025-01-19', 73, 5, 4, 2);
INSERT INTO State(Title, PublicationDate, Rating, JournalID, ScienceFieldID, AuthorID) VALUES ('Теоретические основания междисциплинарных исследований', '2025-01-19', 73, 5, 4, 8);
INSERT INTO State(Title, PublicationDate, Rating, JournalID, ScienceFieldID, AuthorID) VALUES ('Алгоритмы обработки экспериментальных данных', '2025-03-03', 86, 1, 6, 3);
INSERT INTO State(Title, PublicationDate, Rating, JournalID, ScienceFieldID, AuthorID) VALUES ('Алгоритмы обработки экспериментальных данных', '2025-03-03', 86, 1, 6, 7);
