using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace CollegeIS
{
    
    // Универсальная диалоговая форма ввода и редактирования записи
    // Состав полей задаётся вызывающим кодом методами AddText, AddNumber,
    // AddDate и AddCombo, поэтому один класс обслуживает все справочники
  
    public class EditDialog : Form
    {
        private readonly TableLayoutPanel _layout = new TableLayoutPanel();
        private readonly List<(string Column, Control Input, bool Required)> _fields =
            new List<(string Column, Control Input, bool Required)>();
        private readonly List<(ComboBox Combo, object Value)> _pendingSelections =
            new List<(ComboBox Combo, object Value)>();
        private readonly List<Action> _linkedReloads = new List<Action>();
        private int _rowCount;

        private readonly Button _okButton =
            new Button { Text = "Сохранить", Size = new Size(120, 32) };
        private readonly Button _cancelButton =
            new Button { Text = "Отмена", Size = new Size(120, 32),
                         DialogResult = DialogResult.Cancel };

        //Значения полей после нажатия кнопки «Сохранить»
        public Dictionary<string, object> Values { get; } = new Dictionary<string, object>();

        public EditDialog(string title)
        {
            Text = title;
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            Font = new Font("Segoe UI", 10F);
            ClientSize = new Size(480, 150);

            _layout.Location = new Point(12, 12);
            _layout.ColumnCount = 2;
            _layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 165));
            _layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            Controls.Add(_layout);

            _okButton.Click += OkButton_Click;
        }

        //Добавляет текстовое поле
        public void AddText(string label, string column, string value = "", bool required = true)
        {
            AddField(label, column, new TextBox { Text = value ?? "" }, required);
        }

        //Добавляет числовое поле с ограничением диапазона
        public void AddNumber(string label, string column, int min, int max, int value)
        {
            var input = new NumericUpDown
            {
                Minimum = min,
                Maximum = max,
                Value = Math.Min(Math.Max(value, min), max)
            };
            AddField(label, column, input, true);
        }

        //Добавляет поле выбора даты
        public void AddDate(string label, string column, DateTime value)
        {
            var input = new DateTimePicker
            {
                Format = DateTimePickerFormat.Custom,
                CustomFormat = "yyyy-MM-dd",
                Value = value
            };
            AddField(label, column, input, true);
        }

        //Добавляет выпадающий список, заполненный из DataTable
        public void AddCombo(string label, string column, DataTable source,
            string valueMember, string displayMember, object selectedValue = null)
        {
            var input = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            input.DisplayMember = displayMember;
            input.ValueMember = valueMember;
            input.DataSource = source;
            if (selectedValue != null)
            {
                // Пока список не привязан к данным, т.е. до создания дескриптора окна,
                // SelectedValue не применяется, поэтому запоминаем значение и
                // выставляем его в OnLoad, когда привязка уже установлена
                input.SelectedValue = selectedValue;
                _pendingSelections.Add((input, selectedValue));
            }
            AddField(label, column, input, true);
        }
        // Связывает два выпадающих списка, при смене значения в поле sourceColumn
        // список поля targetColumn перестраивается функцией source, а ранее
        // выбранное значение сохраняется, если оно есть в новом списке
        public void LinkCombo(string sourceColumn, string targetColumn,
            Func<object, DataTable> source)
        {
            ComboBox parent = FindCombo(sourceColumn);
            ComboBox child = FindCombo(targetColumn);
            if (parent == null || child == null) return;

            string displayMember = child.DisplayMember;
            string valueMember = child.ValueMember;
            bool reloading = false;

            void Reload()
            {
                if (reloading) return;

                // До привязки к данным значение родительского списка ещё не известно
                // В этом случае список не перестраиваем, а дождёмся OnLoad/OnShown
                object parentValue = ComboValue(parent);
                if (parentValue == null && parent.Items.Count > 0)
                {
                    parent.SelectedIndex = 0;
                    parentValue = ComboValue(parent);
                }
                if (parentValue == null || parentValue == DBNull.Value)
                    return;

                reloading = true;
                try
                {
                    object previous = ComboValue(child);
                    DataTable table = source(parentValue) ?? new DataTable();

                    child.DisplayMember = displayMember;
                    child.ValueMember = valueMember;
                    child.DataSource = table;

                    if (table.Rows.Count == 0)
                        return;

                    if (previous != null && previous != DBNull.Value)
                    {
                        foreach (DataRow row in table.Rows)
                        {
                            if (Convert.ToInt64(row[valueMember]) == Convert.ToInt64(previous))
                            {
                                child.SelectedValue = previous;
                                break;
                            }
                        }
                    }

                    if (child.SelectedIndex < 0)
                        child.SelectedIndex = 0;
                }
                finally
                {
                    reloading = false;
                }
            }

            parent.SelectedValueChanged += (sender, e) => Reload();
            parent.SelectedIndexChanged += (sender, e) => Reload();
            _linkedReloads.Add(Reload);
        }
        // Выбранное значение выпадающего списка. Если список ещё не привязан к
        /// данным, т.е. SelectedValue пуст, то значение берётся у выбранной строки напрямую
        private static object ComboValue(ComboBox combo)
        {
            object value = combo.SelectedValue;
            if (value != null && value != DBNull.Value)
                return value;

            if (combo.SelectedItem is DataRowView row &&
                !string.IsNullOrEmpty(combo.ValueMember) &&
                row.Row.Table.Columns.Contains(combo.ValueMember))
                return row[combo.ValueMember];

            return null;
        }

        //Перестраивает все связанные списки по текущим значениям полей
        private void ReloadLinkedCombos()
        {
            foreach (Action reload in _linkedReloads)
                reload();
        }

        //Применяет значения, сохранённые в AddCombo до привязки списков к данным
        private void ApplyPendingSelections()
        {
            foreach (var item in _pendingSelections)
            {
                if (item.Value == null || item.Value == DBNull.Value) continue;
                try { item.Combo.SelectedValue = item.Value; }
                catch (ArgumentException) { }
            }
        }

        //Текущее значение поля, используется для связанных списков
        public object CurrentValue(string column)
        {
            foreach (var field in _fields)
                if (field.Column == column)
                    return GetValue(field.Input);
            return null;
        }

        private ComboBox FindCombo(string column)
        {
            foreach (var field in _fields)
                if (field.Column == column)
                    return field.Input as ComboBox;
            return null;
        }

        private void AddField(string label, string column, Control input, bool required)
        {
            _layout.RowCount = _rowCount + 1;
            _layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));

            var caption = new Label
            {
                Text = label + ":",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            };
            input.Tag = label;
            input.Dock = DockStyle.Fill;
            input.Margin = new Padding(3, 5, 3, 5);

            _layout.Controls.Add(caption, 0, _rowCount);
            _layout.Controls.Add(input, 1, _rowCount);
            _fields.Add((column, input, required));
            _rowCount++;
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            int layoutHeight = _rowCount * 36;
            _layout.Size = new Size(456, layoutHeight);
            ClientSize = new Size(480, layoutHeight + 64);

            _okButton.Location = new Point(ClientSize.Width - 264, layoutHeight + 22);
            _cancelButton.Location = new Point(ClientSize.Width - 136, layoutHeight + 22);
            Controls.Add(_okButton);
            Controls.Add(_cancelButton);
            AcceptButton = _okButton;
            CancelButton = _cancelButton;

            // Списки к этому моменту уже привязаны к данным, поэтому восстанавливаем
            // сохранённые значения и строим связанные списки по фактическому
            // значению родительского поля
            ApplyPendingSelections();
            ReloadLinkedCombos();
            ApplyPendingSelections();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);

            // Привязка к данным может завершиться уже после загрузки формы,
            // поэтому повторяем построение связанных списков после показа
            BeginInvoke((Action)(() =>
            {
                ApplyPendingSelections();
                ReloadLinkedCombos();
                ApplyPendingSelections();
            }));
        }

        private void OkButton_Click(object sender, EventArgs e)
        {
            Values.Clear();

            foreach (var field in _fields)
            {
                object value = GetValue(field.Input);
                bool isEmpty = value == null ||
                               (value is string text && text.Trim().Length == 0);

                if (field.Required && isEmpty)
                {
                    MessageBox.Show(this,
                        $"Не заполнено обязательное поле «{field.Input.Tag}».",
                        "Проверка данных", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    field.Input.Focus();
                    return;
                }

                Values[field.Column] = value;
            }

            DialogResult = DialogResult.OK;
        }

        private static object GetValue(Control input)
        {
            switch (input)
            {
                case TextBox textBox:
                    return textBox.Text.Trim();
                case NumericUpDown number:
                    return (int)number.Value;
                case DateTimePicker date:
                    return date.Value.ToString("yyyy-MM-dd");
                case ComboBox combo:
                    return combo.SelectedValue;
                default:
                    return null;
            }
        }
    }
}
