using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Data.Sqlite;

namespace CollegeIS
{
    //Главное окно, где вкладки справочников, расписания, успеваемости, отчётов
    public class MainForm : Form
    {
        private readonly User _user;
        private bool _loadingFilters;

        private readonly DataGridView _groupsGrid = CreateGrid();
        private readonly DataGridView _studentsGrid = CreateGrid();
        private readonly DataGridView _teachersGrid = CreateGrid();
        private readonly DataGridView _disciplinesGrid = CreateGrid();
        private readonly DataGridView _scheduleGrid = CreateGrid();
        private readonly DataGridView _gradesGrid = CreateGrid();
        private readonly DataGridView _loadGrid = CreateGrid();
        private readonly DataGridView _ratingGrid = CreateGrid();
        private readonly ComboBox _gradeGroupFilter = new ComboBox();
        private readonly ComboBox _reportGroup = new ComboBox();

        public MainForm(User user)
        {
            _user = user;

            Text = $"ИС «Организация учебного процесса ФЭК» — пользователь: {user.Login} " +
                   $"(роль: {user.Role})";
            WindowState = FormWindowState.Maximized;
            MinimumSize = new Size(1024, 640);
            Font = new Font("Segoe UI", 10F);

            var tabs = new TabControl { Dock = DockStyle.Fill };

            tabs.TabPages.Add(BuildCrudTab("Группы", _groupsGrid,
                ("Добавить", AddGroup), ("Изменить", EditGroup),
                ("Удалить", DeleteGroup), ("Обновить", LoadAll)));

            tabs.TabPages.Add(BuildCrudTab("Студенты", _studentsGrid,
                ("Добавить", AddStudent), ("Изменить", EditStudent),
                ("Удалить", DeleteStudent), ("Обновить", LoadAll)));

            tabs.TabPages.Add(BuildCrudTab("Преподаватели", _teachersGrid,
                ("Добавить", AddTeacher), ("Изменить", EditTeacher),
                ("Удалить", DeleteTeacher), ("Обновить", LoadAll)));

            tabs.TabPages.Add(BuildCrudTab("Дисциплины", _disciplinesGrid,
                ("Добавить", AddDiscipline), ("Изменить", EditDiscipline),
                ("Удалить", DeleteDiscipline), ("Обновить", LoadAll)));

            tabs.TabPages.Add(BuildCrudTab("Расписание", _scheduleGrid,
                ("Добавить занятие", AddSchedule), ("Изменить", EditSchedule),
                ("Удалить", DeleteSchedule), ("Обновить", LoadAll)));

            tabs.TabPages.Add(BuildGradesTab());
            tabs.TabPages.Add(BuildReportsTab());

            Controls.Add(tabs);

            InitFilterCombos();
            LoadAll();

            if (!user.IsAdmin)
                DisableReferenceTabs(tabs);
        }

        // Построение интерфейса 

        private static DataGridView CreateGrid()
        {
            return new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                RowHeadersVisible = false,
                BackgroundColor = SystemColors.Window,
                BorderStyle = BorderStyle.FixedSingle
            };
        }

        private static Button MakeButton(string text, Action handler)
        {
            var button = new Button
            {
                Text = text,
                Width = 140,
                Height = 32,
                Margin = new Padding(3)
            };
            button.Click += (sender, e) => handler();
            return button;
        }

        private TabPage BuildCrudTab(string title, DataGridView grid,
            params (string Text, Action Handler)[] actions)
        {
            var page = new TabPage(title) { Padding = new Padding(4) };
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2
            };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var toolbar = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
            foreach (var action in actions)
                toolbar.Controls.Add(MakeButton(action.Text, action.Handler));

            layout.Controls.Add(toolbar, 0, 0);
            layout.Controls.Add(grid, 0, 1);
            page.Controls.Add(layout);
            return page;
        }

        private TabPage BuildGradesTab()
        {
            var page = new TabPage("Успеваемость") { Padding = new Padding(4) };
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2
            };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var toolbar = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
            toolbar.Controls.Add(MakeButton("Добавить", AddGrade));
            toolbar.Controls.Add(MakeButton("Изменить", EditGrade));
            toolbar.Controls.Add(MakeButton("Удалить", DeleteGrade));
            toolbar.Controls.Add(new Label
            {
                Text = "Фильтр по группе:",
                AutoSize = true,
                Margin = new Padding(18, 10, 3, 3)
            });
            toolbar.Controls.Add(_gradeGroupFilter);

            layout.Controls.Add(toolbar, 0, 0);
            layout.Controls.Add(_gradesGrid, 0, 1);
            page.Controls.Add(layout);
            return page;
        }

        private TabPage BuildReportsTab()
        {
            var page = new TabPage("Отчёты") { Padding = new Padding(4) };
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 4,
                RowCount = 5
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 240));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 190));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 45));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 55));

            layout.Controls.Add(new Label
            {
                Text = "Группа:",
                TextAlign = ContentAlignment.MiddleLeft,
                Dock = DockStyle.Fill
            }, 0, 0);
            layout.Controls.Add(_reportGroup, 1, 0);

            var buildButton = new Button { Text = "Сформировать отчёты", Dock = DockStyle.Fill };
            buildButton.Click += (sender, e) => LoadReports();
            layout.Controls.Add(buildButton, 2, 0);

            var loadTitle = new Label
            {
                Text = "Нагрузка преподавателей",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            };
            layout.Controls.Add(loadTitle, 0, 1);
            layout.SetColumnSpan(loadTitle, 4);

            layout.Controls.Add(_loadGrid, 0, 2);
            layout.SetColumnSpan(_loadGrid, 4);

            var ratingTitle = new Label
            {
                Text = "Средний балл студентов выбранной группы",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            };
            layout.Controls.Add(ratingTitle, 0, 3);
            layout.SetColumnSpan(ratingTitle, 4);

            layout.Controls.Add(_ratingGrid, 0, 4);
            layout.SetColumnSpan(_ratingGrid, 4);

            page.Controls.Add(layout);
            return page;
        }

        private void InitFilterCombos()
        {
            _loadingFilters = true;

            _gradeGroupFilter.DropDownStyle = ComboBoxStyle.DropDownList;
            _gradeGroupFilter.Width = 220;
            _gradeGroupFilter.Margin = new Padding(4, 6, 3, 3);
            _gradeGroupFilter.DisplayMember = "name";
            _gradeGroupFilter.ValueMember = "id";
            _gradeGroupFilter.DataSource = GroupsLookup(withAllOption: true);
            _gradeGroupFilter.SelectedIndexChanged += GradeFilterChanged;

            _reportGroup.DropDownStyle = ComboBoxStyle.DropDownList;
            _reportGroup.Dock = DockStyle.Fill;
            _reportGroup.DisplayMember = "name";
            _reportGroup.ValueMember = "id";
            _reportGroup.DataSource = GroupsLookup();

            _loadingFilters = false;
        }

        private void GradeFilterChanged(object sender, EventArgs e)
        {
            if (_loadingFilters) return;
            LoadGrades();
        }

        private static void DisableReferenceTabs(TabControl tabs)
        {
            foreach (TabPage page in tabs.TabPages)
            {
                if (page.Text == "Группы" || page.Text == "Студенты" ||
                    page.Text == "Преподаватели" || page.Text == "Дисциплины")
                {
                    page.Enabled = false;   // преподавателю доступны только расписание,
                }                           // успеваемость и отчёты
            }
        }

        // Загрузка данных в таблицы

        private void LoadAll()
        {
            LoadGroups();
            LoadStudents();
            LoadTeachers();
            LoadDisciplines();
            LoadSchedule();
            LoadGrades();
            LoadReports();
        }

        private static void Bind(DataGridView grid, string sql,
            params (string Name, object Value)[] args)
        {
            grid.DataSource = Db.Query(sql, args);
            if (grid.Columns.Contains("id"))
                grid.Columns["id"].Visible = false;
        }

        private void LoadGroups()
        {
            Bind(_groupsGrid,
                @"SELECT id, name AS ""Группа"", specialty AS ""Специальность"", course AS ""Курс""
                  FROM groups
                  ORDER BY name");
        }

        private void LoadStudents()
        {
            Bind(_studentsGrid,
                @"SELECT st.id, st.fio AS ""ФИО"", g.name AS ""Группа"",
                         st.birth_date AS ""Дата рождения"", st.phone AS ""Телефон""
                  FROM students st
                  JOIN groups g ON g.id = st.group_id
                  ORDER BY g.name, st.fio");
        }

        private void LoadTeachers()
        {
            Bind(_teachersGrid,
                @"SELECT id, fio AS ""ФИО"", position AS ""Должность""
                  FROM teachers
                  ORDER BY fio");
        }

        private void LoadDisciplines()
        {
            Bind(_disciplinesGrid,
                @"SELECT d.id, g.name AS ""Группа"", d.name AS ""Дисциплина"",
                         d.total_hours AS ""Всего часов""
                  FROM disciplines d
                  JOIN groups g ON g.id = d.group_id
                  ORDER BY g.name, d.name");
        }

        private void LoadSchedule()
        {
            Bind(_scheduleGrid,
                @"SELECT s.id,
                         CASE s.day_of_week
                              WHEN 1 THEN 'Понедельник' WHEN 2 THEN 'Вторник'
                              WHEN 3 THEN 'Среда'       WHEN 4 THEN 'Четверг'
                              WHEN 5 THEN 'Пятница'     WHEN 6 THEN 'Суббота'
                         END AS ""День недели"",
                         s.pair_number AS ""Пара"",
                         g.name AS ""Группа"",
                         d.name AS ""Дисциплина"",
                         t.fio  AS ""Преподаватель"",
                         s.room AS ""Аудитория""
                  FROM schedule s
                  JOIN groups      g ON g.id = s.group_id
                  JOIN disciplines d ON d.id = s.discipline_id
                  JOIN teachers    t ON t.id = s.teacher_id
                  ORDER BY s.day_of_week, s.pair_number, g.name");
        }

        private void LoadGrades()
        {
            int groupId = 0;
            object selected = _gradeGroupFilter.SelectedValue;
            if (selected != null && selected != DBNull.Value)
                groupId = Convert.ToInt32(selected);

            Bind(_gradesGrid,
                @"SELECT gr.id, st.fio AS ""Студент"", g.name AS ""Группа"",
                         d.name AS ""Дисциплина"", gr.value AS ""Оценка"",
                         gr.grade_date AS ""Дата"", t.fio AS ""Преподаватель""
                  FROM grades gr
                  JOIN students    st ON st.id = gr.student_id
                  JOIN groups      g  ON g.id = st.group_id
                  JOIN disciplines d  ON d.id = gr.discipline_id
                  JOIN teachers    t  ON t.id = gr.teacher_id
                  WHERE (@group = 0 OR g.id = @group)
                  ORDER BY g.name, st.fio, gr.grade_date",
                ("@group", groupId));
        }

        private void LoadReports()
        {
            _loadGrid.DataSource = ReportService.TeacherLoad();

            object selected = _reportGroup.SelectedValue;
            if (selected == null || selected == DBNull.Value)
                return;

            int groupId = Convert.ToInt32(selected);
            if (groupId > 0)
                _ratingGrid.DataSource = ReportService.GroupRating(groupId);
        }

        // Выпадающие списки

        private static DataTable Lookup(string sql, bool withAllOption = false)
        {
            DataTable table = Db.Query(sql);
            if (withAllOption)
            {
                DataRow row = table.NewRow();
                row["id"] = 0L;
                row["name"] = "Все группы";
                table.Rows.InsertAt(row, 0);
            }
            return table;
        }

        private static DataTable GroupsLookup(bool withAllOption = false) =>
            Lookup("SELECT id, name FROM groups ORDER BY name", withAllOption);

        private static DataTable TeachersLookup() =>
            Lookup("SELECT id, fio AS name FROM teachers ORDER BY fio");

        /// <summary>Дисциплины указанной учебной группы.</summary>
        private static DataTable DisciplinesLookup(long groupId) =>
            Db.Query("SELECT id, name FROM disciplines WHERE group_id = @group ORDER BY name",
                ("@group", groupId));

        /// <summary>Дисциплины группы, в которой учится указанный студент.</summary>
        private static DataTable DisciplinesLookupForStudent(long studentId) =>
            Db.Query(@"SELECT d.id, d.name
                       FROM disciplines d
                       JOIN students st ON st.group_id = d.group_id
                       WHERE st.id = @student
                       ORDER BY d.name",
                ("@student", studentId));

        private static long ToDbId(object value)
        {
            if (value == null || value == DBNull.Value) return 0;
            return Convert.ToInt64(value);
        }

        private static DataTable StudentsLookup() =>
            Lookup("SELECT id, fio AS name FROM students ORDER BY fio");

        private static DataTable DaysOfWeek()
        {
            var table = new DataTable();
            table.Columns.Add("id", typeof(long));
            table.Columns.Add("name", typeof(string));
            table.Rows.Add(1L, "Понедельник");
            table.Rows.Add(2L, "Вторник");
            table.Rows.Add(3L, "Среда");
            table.Rows.Add(4L, "Четверг");
            table.Rows.Add(5L, "Пятница");
            table.Rows.Add(6L, "Суббота");
            return table;
        }

        // Вспомогательные методы

        private static int SelectedId(DataGridView grid)
        {
            if (grid.CurrentRow == null) return 0;
            object value = grid.CurrentRow.Cells["id"].Value;
            if (value == null || value == DBNull.Value) return 0;
            return Convert.ToInt32(value);
        }

        private bool TryGetSelectedId(DataGridView grid, out int id)
        {
            id = SelectedId(grid);
            if (id == 0)
            {
                MessageBox.Show(this, "Сначала выберите строку в таблице.",
                    "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }
            return true;
        }

        private bool ConfirmDelete(string message)
        {
            return MessageBox.Show(this, message, "Подтверждение удаления",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
        }

        private void ShowDatabaseError(SqliteException ex)
        {
            MessageBox.Show(this, "Операция не выполнена: " + ex.Message,
                "Ошибка базы данных", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        // Группы

        private void AddGroup()
        {
            using var dialog = new EditDialog("Новая учебная группа");
            dialog.AddText("Наименование", "name");
            dialog.AddText("Специальность", "specialty");
            dialog.AddNumber("Курс", "course", 1, 4, 1);
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            SaveGroup(0, dialog.Values);
        }

        private void EditGroup()
        {
            if (!TryGetSelectedId(_groupsGrid, out int id)) return;
            DataRow row = Db.Query("SELECT * FROM groups WHERE id = @id", ("@id", id)).Rows[0];

            using var dialog = new EditDialog("Изменение учебной группы");
            dialog.AddText("Наименование", "name", row["name"].ToString());
            dialog.AddText("Специальность", "specialty", row["specialty"].ToString());
            dialog.AddNumber("Курс", "course", 1, 4, Convert.ToInt32(row["course"]));
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            SaveGroup(id, dialog.Values);
        }

        private void SaveGroup(int id, Dictionary<string, object> v)
        {
            try
            {
                if (id == 0)
                {
                    Db.Execute(
                        "INSERT INTO groups(name, specialty, course) " +
                        "VALUES (@name, @specialty, @course)",
                        ("@name", v["name"]), ("@specialty", v["specialty"]),
                        ("@course", v["course"]));
                }
                else
                {
                    Db.Execute(
                        "UPDATE groups SET name = @name, specialty = @specialty, " +
                        "course = @course WHERE id = @id",
                        ("@name", v["name"]), ("@specialty", v["specialty"]),
                        ("@course", v["course"]), ("@id", id));
                }
                LoadAll();
            }
            catch (SqliteException ex)
            {
                ShowDatabaseError(ex);
            }
        }

        private void DeleteGroup()
        {
            if (!TryGetSelectedId(_groupsGrid, out int id)) return;
            if (!ConfirmDelete("Удалить выбранную группу? Будут удалены также её студенты, " +
                               "дисциплины группы, записи расписания и оценки студентов.")) return;
            try
            {
                Db.Execute("DELETE FROM schedule WHERE group_id = @id", ("@id", id));
                Db.Execute("DELETE FROM grades WHERE student_id IN " +
                           "(SELECT id FROM students WHERE group_id = @id)", ("@id", id));
                Db.Execute("DELETE FROM groups WHERE id = @id", ("@id", id));
                LoadAll();
            }
            catch (SqliteException ex) { ShowDatabaseError(ex); }
        }

        // Студенты

        private void AddStudent()
        {
            using var dialog = new EditDialog("Новый студент");
            dialog.AddText("ФИО", "fio");
            dialog.AddCombo("Группа", "group_id", GroupsLookup(), "id", "name");
            dialog.AddDate("Дата рождения", "birth_date", DateTime.Today.AddYears(-16));
            dialog.AddText("Телефон", "phone", required: false);
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            SaveStudent(0, dialog.Values);
        }

        private void EditStudent()
        {
            if (!TryGetSelectedId(_studentsGrid, out int id)) return;
            DataRow row = Db.Query("SELECT * FROM students WHERE id = @id", ("@id", id)).Rows[0];

            using var dialog = new EditDialog("Изменение данных студента");
            dialog.AddText("ФИО", "fio", row["fio"].ToString());
            dialog.AddCombo("Группа", "group_id", GroupsLookup(), "id", "name", row["group_id"]);
            DateTime birthDate = DateTime.TryParse(
                row["birth_date"].ToString(), out DateTime parsed)
                ? parsed : DateTime.Today.AddYears(-16);
            dialog.AddDate("Дата рождения", "birth_date", birthDate);
            dialog.AddText("Телефон", "phone", row["phone"].ToString(), required: false);
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            SaveStudent(id, dialog.Values);
        }

        private void SaveStudent(int id, Dictionary<string, object> v)
        {
            try
            {
                if (id == 0)
                {
                    Db.Execute(
                        @"INSERT INTO students(fio, group_id, birth_date, phone)
                          VALUES (@fio, @group, @birth, @phone)",
                        ("@fio", v["fio"]), ("@group", v["group_id"]),
                        ("@birth", v["birth_date"]), ("@phone", v["phone"]));
                }
                else
                {
                    Db.Execute(
                        @"UPDATE students
                          SET fio = @fio, group_id = @group, birth_date = @birth, phone = @phone
                          WHERE id = @id",
                        ("@fio", v["fio"]), ("@group", v["group_id"]),
                        ("@birth", v["birth_date"]), ("@phone", v["phone"]), ("@id", id));
                }
                LoadAll();
            }
            catch (SqliteException ex) { ShowDatabaseError(ex); }
        }

        private void DeleteStudent()
        {
            if (!TryGetSelectedId(_studentsGrid, out int id)) return;
            if (!ConfirmDelete("Удалить выбранного студента? " +
                               "Вместе с ним будут удалены его оценки.")) return;
            try
            {
                Db.Execute("DELETE FROM students WHERE id = @id", ("@id", id));
                LoadAll();
            }
            catch (SqliteException ex) { ShowDatabaseError(ex); }
        }

        // Преподаватели

        private void AddTeacher()
        {
            using var dialog = new EditDialog("Новый преподаватель");
            dialog.AddText("ФИО", "fio");
            dialog.AddText("Должность", "position");
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            SaveTeacher(0, dialog.Values);
        }

        private void EditTeacher()
        {
            if (!TryGetSelectedId(_teachersGrid, out int id)) return;
            DataRow row = Db.Query("SELECT * FROM teachers WHERE id = @id", ("@id", id)).Rows[0];

            using var dialog = new EditDialog("Изменение данных преподавателя");
            dialog.AddText("ФИО", "fio", row["fio"].ToString());
            dialog.AddText("Должность", "position", row["position"].ToString());
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            SaveTeacher(id, dialog.Values);
        }

        private void SaveTeacher(int id, Dictionary<string, object> v)
        {
            try
            {
                if (id == 0)
                {
                    Db.Execute("INSERT INTO teachers(fio, position) VALUES (@fio, @position)",
                        ("@fio", v["fio"]), ("@position", v["position"]));
                }
                else
                {
                    Db.Execute(
                        "UPDATE teachers SET fio = @fio, position = @position " +
                        "WHERE id = @id",
                        ("@fio", v["fio"]), ("@position", v["position"]), ("@id", id));
                }
                LoadAll();
            }
            catch (SqliteException ex) { ShowDatabaseError(ex); }
        }

        private void DeleteTeacher()
        {
            if (!TryGetSelectedId(_teachersGrid, out int id)) return;
            if (!ConfirmDelete("Удалить выбранного преподавателя?")) return;
            try
            {
                Db.Execute("DELETE FROM teachers WHERE id = @id", ("@id", id));
                LoadAll();
            }
            catch (SqliteException ex) { ShowDatabaseError(ex); }
        }

        // Дисциплины
        private void AddDiscipline()
        {
            using var dialog = new EditDialog("Новая дисциплина");
            dialog.AddText("Наименование", "name");
            dialog.AddCombo("Группа", "group_id", GroupsLookup(), "id", "name");
            dialog.AddNumber("Всего часов", "total_hours", 1, 500, 72);
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            SaveDiscipline(0, dialog.Values);
        }

        private void EditDiscipline()
        {
            if (!TryGetSelectedId(_disciplinesGrid, out int id)) return;
            DataRow row = Db.Query("SELECT * FROM disciplines WHERE id = @id", ("@id", id)).Rows[0];

            using var dialog = new EditDialog("Изменение дисциплины");
            dialog.AddText("Наименование", "name", row["name"].ToString());
            dialog.AddCombo("Группа", "group_id", GroupsLookup(), "id", "name",
                row["group_id"]);
            dialog.AddNumber("Всего часов", "total_hours", 1, 500,
                Convert.ToInt32(row["total_hours"]));
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            SaveDiscipline(id, dialog.Values);
        }

        private void SaveDiscipline(int id, Dictionary<string, object> v)
        {
            try
            {
                if (id == 0)
                {
                    Db.Execute("INSERT INTO disciplines(name, total_hours, group_id) " +
                               "VALUES (@name, @hours, @group)",
                        ("@name", v["name"]), ("@hours", v["total_hours"]),
                        ("@group", v["group_id"]));
                }
                else
                {
                    Db.Execute(
                        "UPDATE disciplines SET name = @name, total_hours = @hours, " +
                        "group_id = @group WHERE id = @id",
                        ("@name", v["name"]), ("@hours", v["total_hours"]),
                        ("@group", v["group_id"]), ("@id", id));
                }
                LoadAll();
            }
            catch (SqliteException ex) { ShowDatabaseError(ex); }
        }

        private void DeleteDiscipline()
        {
            if (!TryGetSelectedId(_disciplinesGrid, out int id)) return;
            if (!ConfirmDelete("Удалить выбранную дисциплину?")) return;
            try
            {
                Db.Execute("DELETE FROM disciplines WHERE id = @id", ("@id", id));
                LoadAll();
            }
            catch (SqliteException ex) { ShowDatabaseError(ex); }
        }

        // Расписание
        private void AddSchedule()
        {
            using var dialog = new EditDialog("Новое занятие в расписании");
            AddScheduleFields(dialog, null);
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            SaveSchedule(0, dialog.Values);
        }

        private void EditSchedule()
        {
            if (!TryGetSelectedId(_scheduleGrid, out int id)) return;
            DataRow row = Db.Query("SELECT * FROM schedule WHERE id = @id", ("@id", id)).Rows[0];

            using var dialog = new EditDialog("Изменение занятия");
            AddScheduleFields(dialog, row);
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            SaveSchedule(id, dialog.Values);
        }

        private void AddScheduleFields(EditDialog dialog, DataRow row)
        {
            dialog.AddCombo("День недели", "day_of_week", DaysOfWeek(), "id", "name",
                row?["day_of_week"]);
            dialog.AddNumber("Номер пары", "pair_number", 1, 6,
                row == null ? 1 : Convert.ToInt32(row["pair_number"]));
            dialog.AddCombo("Группа", "group_id", GroupsLookup(), "id", "name",
                row?["group_id"]);
            dialog.AddCombo("Дисциплина", "discipline_id",
                DisciplinesLookup(ToDbId(dialog.CurrentValue("group_id"))), "id", "name",
                row?["discipline_id"]);
            // В списке дисциплин — только дисциплины выбранной группы
            dialog.LinkCombo("group_id", "discipline_id",
                value => DisciplinesLookup(ToDbId(value)));
            dialog.AddCombo("Преподаватель", "teacher_id", TeachersLookup(), "id", "name",
                row?["teacher_id"]);
            dialog.AddText("Аудитория", "room", row == null ? "" : row["room"].ToString());
        }

        private void SaveSchedule(int id, Dictionary<string, object> v)
        {
            var item = new ScheduleItem
            {
                DayOfWeek = Convert.ToInt32(v["day_of_week"]),
                PairNumber = Convert.ToInt32(v["pair_number"]),
                GroupId = Convert.ToInt32(v["group_id"]),
                DisciplineId = Convert.ToInt32(v["discipline_id"]),
                TeacherId = Convert.ToInt32(v["teacher_id"]),
                Room = v["room"].ToString()
            };

            if (!DisciplineMatchesGroup(item.DisciplineId, item.GroupId))
            {
                MessageBox.Show(this,
                    "Выбранная дисциплина не относится к учебной группе занятия.",
                    "Проверка расписания", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            List<string> conflicts = ScheduleService.FindConflicts(item, id);
            if (conflicts.Count > 0)
            {
                MessageBox.Show(this,
                    "Занятие не может быть сохранено:" + Environment.NewLine + Environment.NewLine +
                    string.Join(Environment.NewLine, conflicts),
                    "Проверка расписания", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                if (id == 0)
                {
                    Db.Execute(
                        @"INSERT INTO schedule(day_of_week, pair_number, group_id,
                          discipline_id, teacher_id, room)
                          VALUES (@day, @pair, @group, @discipline, @teacher, @room)",
                        ("@day", item.DayOfWeek), ("@pair", item.PairNumber),
                        ("@group", item.GroupId), ("@discipline", item.DisciplineId),
                        ("@teacher", item.TeacherId), ("@room", item.Room));
                }
                else
                {
                    Db.Execute(
                        @"UPDATE schedule
                          SET day_of_week = @day, pair_number = @pair, group_id = @group,
                              discipline_id = @discipline, teacher_id = @teacher, room = @room
                          WHERE id = @id",
                        ("@day", item.DayOfWeek), ("@pair", item.PairNumber),
                        ("@group", item.GroupId), ("@discipline", item.DisciplineId),
                        ("@teacher", item.TeacherId), ("@room", item.Room), ("@id", id));
                }
                LoadAll();
            }
            catch (SqliteException ex) { ShowDatabaseError(ex); }
        }

        private void DeleteSchedule()
        {
            if (!TryGetSelectedId(_scheduleGrid, out int id)) return;
            if (!ConfirmDelete("Удалить выбранное занятие из расписания?")) return;
            try
            {
                Db.Execute("DELETE FROM schedule WHERE id = @id", ("@id", id));
                LoadAll();
            }
            catch (SqliteException ex) { ShowDatabaseError(ex); }
        }

        // Успеваемость

        private void AddGrade()
        {
            using var dialog = new EditDialog("Новая оценка");
            AddGradeFields(dialog, null);
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            SaveGrade(0, dialog.Values);
        }

        private void EditGrade()
        {
            if (!TryGetSelectedId(_gradesGrid, out int id)) return;
            DataRow row = Db.Query("SELECT * FROM grades WHERE id = @id", ("@id", id)).Rows[0];

            using var dialog = new EditDialog("Изменение оценки");
            AddGradeFields(dialog, row);
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            SaveGrade(id, dialog.Values);
        }

        private void AddGradeFields(EditDialog dialog, DataRow row)
        {
            dialog.AddCombo("Студент", "student_id", StudentsLookup(), "id", "name",
                row?["student_id"]);
            dialog.AddCombo("Дисциплина", "discipline_id",
                DisciplinesLookupForStudent(ToDbId(dialog.CurrentValue("student_id"))),
                "id", "name", row?["discipline_id"]);
            // В списке дисциплин — только дисциплины группы выбранного студента
            dialog.LinkCombo("student_id", "discipline_id",
                value => DisciplinesLookupForStudent(ToDbId(value)));

            object defaultTeacher = null;
            if (row != null)
                defaultTeacher = row["teacher_id"];
            else if (_user.TeacherId.HasValue)
                defaultTeacher = (long)_user.TeacherId.Value;
            dialog.AddCombo("Преподаватель", "teacher_id", TeachersLookup(), "id", "name",
                defaultTeacher);

            dialog.AddNumber("Оценка", "value", 2, 5,
                row == null ? 5 : Convert.ToInt32(row["value"]));
            dialog.AddDate("Дата", "grade_date",
                row == null ? DateTime.Today : DateTime.Parse(row["grade_date"].ToString()));
        }

        private static bool DisciplineMatchesGroup(long disciplineId, long groupId) =>
            Convert.ToInt32(Db.Scalar(
                "SELECT COUNT(*) FROM disciplines WHERE id = @discipline AND group_id = @group",
                ("@discipline", disciplineId), ("@group", groupId))) > 0;

        private static bool DisciplineMatchesStudent(long disciplineId, long studentId) =>
            Convert.ToInt32(Db.Scalar(
                @"SELECT COUNT(*) FROM disciplines d
                  JOIN students st ON st.group_id = d.group_id
                  WHERE d.id = @discipline AND st.id = @student",
                ("@discipline", disciplineId), ("@student", studentId))) > 0;

        private void SaveGrade(int id, Dictionary<string, object> v)
        {
            if (!DisciplineMatchesStudent(ToDbId(v["discipline_id"]), ToDbId(v["student_id"])))
            {
                MessageBox.Show(this,
                    "Выбранная дисциплина не относится к группе студента.",
                    "Проверка данных", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                if (id == 0)
                {
                    Db.Execute(
                        @"INSERT INTO grades(student_id, discipline_id, teacher_id,
                          grade_date, value)
                          VALUES (@student, @discipline, @teacher, @date, @value)",
                        ("@student", v["student_id"]), ("@discipline", v["discipline_id"]),
                        ("@teacher", v["teacher_id"]), ("@date", v["grade_date"]),
                        ("@value", v["value"]));
                }
                else
                {
                    Db.Execute(
                        @"UPDATE grades
                          SET student_id = @student, discipline_id = @discipline,
                              teacher_id = @teacher, grade_date = @date, value = @value
                          WHERE id = @id",
                        ("@student", v["student_id"]), ("@discipline", v["discipline_id"]),
                        ("@teacher", v["teacher_id"]), ("@date", v["grade_date"]),
                        ("@value", v["value"]), ("@id", id));
                }
                LoadAll();
            }
            catch (SqliteException ex) { ShowDatabaseError(ex); }
        }

        private void DeleteGrade()
        {
            if (!TryGetSelectedId(_gradesGrid, out int id)) return;
            if (!ConfirmDelete("Удалить выбранную оценку?")) return;
            try
            {
                Db.Execute("DELETE FROM grades WHERE id = @id", ("@id", id));
                LoadAll();
            }
            catch (SqliteException ex) { ShowDatabaseError(ex); }
        }
    }
}
