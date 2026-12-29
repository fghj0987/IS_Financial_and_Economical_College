using System;

namespace CollegeIS
{
    //Учётная запись пользователя системы
    public class User
    {
        public int Id { get; set; }
        public string Login { get; set; }
        public string Role { get; set; }          // "admin" или "teacher"
        public int? TeacherId { get; set; }       // для роли teacher связь с преподавателем

        public bool IsAdmin => Role == "admin";
    }

    //Учебная группа
    public class Group
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Specialty { get; set; }
        public int Course { get; set; }
    }

    //Студент
    public class Student
    {
        public int Id { get; set; }
        public string Fio { get; set; }
        public int GroupId { get; set; }
        public string BirthDate { get; set; }
        public string Phone { get; set; }
    }

    //Преподаватель
    public class Teacher
    {
        public int Id { get; set; }
        public string Fio { get; set; }
        public string Position { get; set; }
    }

    //Учебная дисциплина
    public class Discipline
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public int TotalHours { get; set; }
    }

    //Занятие в расписании
    public class ScheduleItem
    {
        public int Id { get; set; }
        public int DayOfWeek { get; set; }        // 1 — понедельник ... 6 — суббота
        public int PairNumber { get; set; }       // 1 ... 6
        public int GroupId { get; set; }
        public int DisciplineId { get; set; }
        public int TeacherId { get; set; }
        public string Room { get; set; }
    }

    //Оценка студента по дисциплине
    public class Grade
    {
        public int Id { get; set; }
        public int StudentId { get; set; }
        public int DisciplineId { get; set; }
        public int TeacherId { get; set; }
        public string GradeDate { get; set; }
        public int Value { get; set; }
    }
}
