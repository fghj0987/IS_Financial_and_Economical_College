using System;
using System.Collections.Generic;
using System.Data;
using System.Security.Cryptography;
using System.Text;

namespace CollegeIS
{
    //Аутентификация пользователей
    public static class AuthService
    {
        //Вычисляет хэш пароля (SHA-256) в шестнадцатеричном виде
        public static string HashPassword(string password)
        {
            using var sha256 = SHA256.Create();
            byte[] hash = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
            return Convert.ToHexString(hash).ToLowerInvariant();
        }

        //Проверяет логин и пароль; возвращает пользователя или null
        public static User Authenticate(string login, string password)
        {
            DataTable table = Db.Query(
                @"SELECT id, login, role, teacher_id
                  FROM users
                  WHERE login = @login AND password = @password",
                ("@login", login.Trim()),
                ("@password", HashPassword(password)));

            if (table.Rows.Count == 0)
                return null;

            DataRow row = table.Rows[0];
            return new User
            {
                Id = Convert.ToInt32(row["id"]),
                Login = row["login"].ToString(),
                Role = row["role"].ToString(),
                TeacherId = row["teacher_id"] == DBNull.Value
                    ? (int?)null
                    : Convert.ToInt32(row["teacher_id"])
            };
        }
    }

    //Бизнес-правила формирования расписания
    public static class ScheduleService
    {
        // Проверяет, не возникают ли конфликты при сохранении занятия
        // Возвращает список текстовых описаний конфликтов 
        // Пустой список означает, что конфликтов нет
        public static List<string> FindConflicts(ScheduleItem item, int excludeId = 0)
        {
            var conflicts = new List<string>();

            DataTable busy = Db.Query(
                @"SELECT s.group_id, s.teacher_id, s.room,
                         g.name AS group_name,
                         t.fio  AS teacher_name,
                         d.name AS discipline_name
                  FROM schedule s
                  JOIN groups      g ON g.id = s.group_id
                  JOIN teachers    t ON t.id = s.teacher_id
                  JOIN disciplines d ON d.id = s.discipline_id
                  WHERE s.day_of_week = @day
                    AND s.pair_number = @pair
                    AND s.id <> @excludeId",
                ("@day", item.DayOfWeek),
                ("@pair", item.PairNumber),
                ("@excludeId", excludeId));

            foreach (DataRow row in busy.Rows)
            {
                int groupId = Convert.ToInt32(row["group_id"]);
                int teacherId = Convert.ToInt32(row["teacher_id"]);
                string room = row["room"].ToString();

                if (groupId == item.GroupId)
                {
                    conflicts.Add($"Группа «{row["group_name"]}» уже занимается " +
                                  $"({row["discipline_name"]}, ауд. {room}).");
                }

                if (teacherId == item.TeacherId)
                {
                    conflicts.Add($"Преподаватель {row["teacher_name"]} уже проводит " +
                                  $"занятие у группы «{row["group_name"]}».");
                }

                if (string.Equals(room, item.Room, StringComparison.OrdinalIgnoreCase))
                {
                    conflicts.Add($"Аудитория {room} занята группой «{row["group_name"]}».");
                }
            }

            return conflicts;
        }
    }

    //Аналитические отчёты
    public static class ReportService
    {
        //Нагрузка преподавателей, количество пар и часов в неделю
        public static DataTable TeacherLoad()
        {
            return Db.Query(
                @"SELECT t.fio AS ""Преподаватель"",
                         COUNT(s.id) AS ""Пар в неделю"",
                         COUNT(s.id) * 2 AS ""Часов в неделю""
                  FROM teachers t
                  LEFT JOIN schedule s ON s.teacher_id = t.id
                  GROUP BY t.id, t.fio
                  ORDER BY t.fio");
        }

        //Средний балл студентов выбранной группы
        public static DataTable GroupRating(int groupId)
        {
            return Db.Query(
                @"SELECT st.fio AS ""Студент"",
                         COUNT(gr.id) AS ""Оценок"",
                         ROUND(AVG(gr.value), 2) AS ""Средний балл""
                  FROM students st
                  LEFT JOIN grades gr ON gr.student_id = st.id
                  WHERE st.group_id = @group
                  GROUP BY st.id, st.fio
                  ORDER BY AVG(gr.value) DESC, st.fio",
                ("@group", groupId));
        }
    }
}
