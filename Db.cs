using System;
using System.Data;
using Microsoft.Data.Sqlite;

namespace CollegeIS
{
    
    // Универсальные операции доступа к данным.
    //  Все SQL-запросы параметризованы, что исключает SQL-инъекции
    
    public static class Db
    {
        //Выполняет SELECT-запрос и возвращает результат в виде DataTable.
        // Таблица заполняется построчно вручную, а не методом DataTable.Load,
        // провайдер SQLite сообщает в схеме результата признак UNIQUE для столбцов
        // справочников (например, groups.name), и Load навешивает на такой столбец
        // UniqueConstraint. В запросах с соединением таблиц одно значение группы
        // повторяется у нескольких студентов, и загрузка падает с ConstraintException
        public static DataTable Query(string sql, params (string Name, object Value)[] parameters)
        {
            using var connection = Database.GetConnection();
            using var command = CreateCommand(connection, sql, parameters);
            using var reader = command.ExecuteReader();

            var table = new DataTable();
            for (int i = 0; i < reader.FieldCount; i++)
            {
                string name = reader.GetName(i);
                if (table.Columns.Contains(name))
                    name = name + "_" + i;
                table.Columns.Add(name, reader.GetFieldType(i));
            }

            while (reader.Read())
            {
                DataRow row = table.NewRow();
                for (int i = 0; i < reader.FieldCount; i++)
                    row[i] = reader.IsDBNull(i) ? (object)DBNull.Value : reader.GetValue(i);
                table.Rows.Add(row);
            }
            return table;
        }

        //Выполняет INSERT/UPDATE/DELETE и возвращает число строк
        public static int Execute(string sql, params (string Name, object Value)[] parameters)
        {
            using var connection = Database.GetConnection();
            using var command = CreateCommand(connection, sql, parameters);
            return command.ExecuteNonQuery();
        }

        //Возвращает первое значение первой строки запроса
        public static object Scalar(string sql, params (string Name, object Value)[] parameters)
        {
            using var connection = Database.GetConnection();
            using var command = CreateCommand(connection, sql, parameters);
            return command.ExecuteScalar();
        }

        private static SqliteCommand CreateCommand(SqliteConnection connection,
            string sql, (string Name, object Value)[] parameters)
        {
            var command = connection.CreateCommand();
            command.CommandText = sql;
            foreach (var parameter in parameters)
            {
                command.Parameters.AddWithValue(parameter.Name,
                    parameter.Value ?? DBNull.Value);
            }
            return command;
        }
    }
}
