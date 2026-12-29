using System;
using System.IO;
using Microsoft.Data.Sqlite;

namespace CollegeIS
{
    // Инициализация БД SQLite, создание схемы и первичное
    // заполнение демонстрационными данными
    public static class Database
    {
        // Файл БД создаётся рядом с исполняемым файлом программы
        private static readonly string DbPath =
            Path.Combine(AppContext.BaseDirectory, "college.db");

        public static string ConnectionString =>
            $"Data Source={DbPath};Foreign Keys=True";

        // Открывает новое соединение с БД
        public static SqliteConnection GetConnection()
        {
            var connection = new SqliteConnection(ConnectionString);
            connection.Open();
            return connection;
        }

        // Создаёт структуру БД, если её ещё нет, и один раз заполняет
        // таблицы демонстрационными данными
        public static void Initialize()
        {
            bool isNewDatabase = !File.Exists(DbPath);

            using (var connection = GetConnection())
            using (var command = connection.CreateCommand())
            {
                command.CommandText = SchemaSql;
                command.ExecuteNonQuery();
            }

            if (isNewDatabase)
            {
                using var connection = GetConnection();
                Seed(connection);
            }
        }

        // DDL-скрипт
        // идемпотентен, повторный запуск не изменяет существующие таблицы
        private const string SchemaSql = @"
PRAGMA foreign_keys = ON;

CREATE TABLE IF NOT EXISTS groups (
    id          INTEGER PRIMARY KEY AUTOINCREMENT,
    name        TEXT NOT NULL UNIQUE,
    specialty   TEXT NOT NULL,
    course      INTEGER NOT NULL CHECK (course BETWEEN 1 AND 4)
);

CREATE TABLE IF NOT EXISTS students (
    id          INTEGER PRIMARY KEY AUTOINCREMENT,
    fio         TEXT NOT NULL,
    group_id    INTEGER NOT NULL REFERENCES groups(id) ON DELETE CASCADE,
    birth_date  TEXT,
    phone       TEXT
);

CREATE TABLE IF NOT EXISTS teachers (
    id          INTEGER PRIMARY KEY AUTOINCREMENT,
    fio         TEXT NOT NULL,
    position    TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS disciplines (
    id          INTEGER PRIMARY KEY AUTOINCREMENT,
    name        TEXT NOT NULL UNIQUE,
    total_hours INTEGER NOT NULL DEFAULT 0 CHECK (total_hours >= 0),
    group_id    INTEGER REFERENCES groups(id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS schedule (
    id            INTEGER PRIMARY KEY AUTOINCREMENT,
    day_of_week   INTEGER NOT NULL CHECK (day_of_week BETWEEN 1 AND 6),
    pair_number   INTEGER NOT NULL CHECK (pair_number BETWEEN 1 AND 6),
    group_id      INTEGER NOT NULL REFERENCES groups(id) ON DELETE CASCADE,
    discipline_id INTEGER NOT NULL REFERENCES disciplines(id),
    teacher_id    INTEGER NOT NULL REFERENCES teachers(id),
    room          TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS grades (
    id            INTEGER PRIMARY KEY AUTOINCREMENT,
    student_id    INTEGER NOT NULL REFERENCES students(id) ON DELETE CASCADE,
    discipline_id INTEGER NOT NULL REFERENCES disciplines(id),
    teacher_id    INTEGER NOT NULL REFERENCES teachers(id),
    grade_date    TEXT NOT NULL,
    value         INTEGER NOT NULL CHECK (value BETWEEN 2 AND 5)
);

CREATE TABLE IF NOT EXISTS users (
    id         INTEGER PRIMARY KEY AUTOINCREMENT,
    login      TEXT NOT NULL UNIQUE,
    password   TEXT NOT NULL,
    role       TEXT NOT NULL CHECK (role IN ('admin', 'teacher')),
    teacher_id INTEGER REFERENCES teachers(id)
);

CREATE INDEX IF NOT EXISTS idx_students_group ON students(group_id);
CREATE INDEX IF NOT EXISTS idx_schedule_group ON schedule(group_id);
CREATE INDEX IF NOT EXISTS idx_schedule_teacher ON schedule(teacher_id);
CREATE INDEX IF NOT EXISTS idx_grades_student ON grades(student_id);
CREATE INDEX IF NOT EXISTS idx_grades_discipline ON grades(discipline_id);
";

        // Заполнение таблиц демонстрационными данными при создании новой БД
        private static void Seed(SqliteConnection connection)
        {
            void Exec(string sql, params (string Name, object Value)[] parameters)
            {
                using var command = connection.CreateCommand();
                command.CommandText = sql;
                foreach (var p in parameters)
                    command.Parameters.AddWithValue(p.Name, p.Value ?? DBNull.Value);
                command.ExecuteNonQuery();
            }

            // Справочник групп
            Exec("INSERT INTO groups(name, specialty, course) VALUES " +
                 "('36ф9', 'Банковское дело', 3), " +
                 "('114Ф11', 'Разработка и управление программным обеспечением', 2), " +
                 "('мс1ф9', 'Сестринское дело', 2)");

            // Справочник преподавателей
            Exec("INSERT INTO teachers(fio, position) VALUES " +
                 "('Иванов Иван Иванович', 'Преподаватель информационных дисциплин'), " +
                 "('Петрова Анна Сергеевна', 'Преподаватель математики'), " +
                 "('Сидоров Павел Петрович', 'Преподаватель общепрофессиональных дисциплин')");

            // Справочник дисциплин, каждая из которых закреплена за своей группой
            // 1 — 36ф9, Банковское дело; 2 — 114Ф11, Разработка и управление
            // программным обеспечением; 3 — мс1ф9, Сестринское дело
            Exec("INSERT INTO disciplines(name, total_hours, group_id) VALUES " +
                 "('Основы алгоритмизации и программирования', 108, 2), " +
                 "('Базы данных', 72, 2), " +
                 "('Математика', 96, 2), " +
                 "('Информационные технологии', 72, 2), " +
                 "('Основы экономической теории', 72, 1), " +
                 "('Анализ финансово-хозяйственной деятельности', 96, 1), " +
                 "('Организация бухгалтерского учета в банках', 108, 1), " +
                 "('Анатомия и физиология человека', 108, 3), " +
                 "('Сестринский уход и реабилитация пациентов терапевтического профиля различных возрастных групп', 144, 3), " +
                 "('Проведение мероприятий по профилактике неинфекционных и инфекционных заболеваний', 108, 3)");

            // Студенты
            Exec("INSERT INTO students(fio, group_id, birth_date, phone) VALUES " +
                 "('Алексеев Дмитрий Сергеевич', 1, '2006-03-14', '+7978 123-45-67'), " +
                 "('Борисова Екатерина Андреевна', 1, '2006-07-02', '+7978 234-56-78'), " +
                 "('Волков Никита Олегович', 1, '2005-11-21', '+7978 345-67-89'), " +
                 "('Громова Полина Ивановна', 2, '2006-01-30', '+7978 456-78-90'), " +
                 "('Денисов Артём Русланович', 2, '2006-05-19', '+7978 567-89-01'), " +
                 "('Егорова Мария Дмитриевна', 2, '2006-09-08', '+7978 678-90-12'), " +
                 "('Захаров Илья Витальевич', 3, '2007-02-11', '+7978 789-01-23'), " +
                 "('Кузнецова Ольга Михайловна', 3, '2007-04-25', '+7978 890-12-34')");

            // Расписание занятий (день, пара, группа, дисциплина, преподаватель, аудитория)
            // в каждой группе преподаются только её дисциплины
            // 36ф9: 5 — Основы экономической теории, 6 — Анализ ФХД,
            //       7 — Организация бухгалтерского учета в банках
            // 114Ф11: 1 — Основы алгоритмизации и программирования, 2 — Базы данных,
            //         3 — Математика, 4 — Информационные технологии
            // мс1ф9: 8 — Анатомия и физиология человека,
            //        9 — Сестринский уход и реабилитация пациентов…,
            //        10 — Проведение мероприятий по профилактике…
            Exec("INSERT INTO schedule(day_of_week, pair_number, group_id, " +
                 "discipline_id, teacher_id, room) VALUES " +
                 "(1, 1, 1, 5, 1, '201'), " +
                 "(1, 2, 1, 7, 2, '105'), " +
                 "(2, 1, 1, 6, 1, '203'), " +
                 "(3, 1, 1, 5, 3, '210'), " +
                 "(1, 1, 2, 3, 2, '105'), " +
                 "(1, 2, 2, 4, 3, '210'), " +
                 "(2, 2, 2, 2, 1, '203'), " +
                 "(2, 1, 3, 10, 2, '107'), " +
                 "(4, 1, 3, 8, 3, '301'), " +
                 "(3, 2, 1, 5, 1, '202')");

            // Оценки
            //  студенты 1–3 — группа 36ф9 (дисциплины 5–7),
            //  студенты 4–6 — группа 114Ф11 (дисциплины 1–4),
            //  студенты 7–8 — группа мс1ф9 (дисциплины 8, 10)
            Exec("INSERT INTO grades(student_id, discipline_id, teacher_id, " +
                 "grade_date, value) VALUES " +
                 "(1, 5, 1, '2025-10-14', 5), (1, 7, 2, '2025-10-21', 4), " +
                 "(1, 6, 1, '2025-11-11', 5), (2, 5, 1, '2025-10-14', 4), " +
                 "(2, 7, 2, '2025-10-21', 4), (2, 6, 1, '2025-11-11', 3), " +
                 "(3, 5, 1, '2025-10-14', 3), (3, 7, 2, '2025-10-21', 4), " +
                 "(4, 3, 2, '2025-10-21', 5), (4, 4, 3, '2025-10-28', 5), " +
                 "(4, 2, 1, '2025-11-11', 4), (5, 3, 2, '2025-10-21', 3), " +
                 "(5, 4, 3, '2025-10-28', 4), (6, 3, 2, '2025-10-21', 5), " +
                 "(6, 4, 3, '2025-10-28', 4), (6, 2, 1, '2025-11-11', 5), " +
                 "(7, 8, 3, '2025-10-28', 3), (7, 10, 2, '2025-10-21', 3), " +
                 "(8, 8, 3, '2025-10-28', 4), (8, 10, 2, '2025-10-21', 5)");

            // Учётные записи 
            // пароли хранятся в виде хэша SHA-256
            Exec("INSERT INTO users(login, password, role, teacher_id) " +
                 "VALUES (@login, @pwd, 'admin', NULL)",
                 ("@login", "admin"), ("@pwd", AuthService.HashPassword("admin123")));
            Exec("INSERT INTO users(login, password, role, teacher_id) " +
                 "VALUES (@login, @pwd, 'teacher', 1)",
                 ("@login", "ivanov"), ("@pwd", AuthService.HashPassword("12345")));
        }
    }
}
