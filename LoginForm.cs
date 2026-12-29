using System;
using System.Drawing;
using System.Windows.Forms;

namespace CollegeIS
{
    //Форма входа в систему (авторизация по логину и паролю)
    public class LoginForm : Form
    {
        private readonly TextBox _loginBox = new TextBox();
        private readonly TextBox _passwordBox = new TextBox();

        //Пользователь, прошедший проверку
        public User CurrentUser { get; private set; }

        public LoginForm()
        {
            Text = "Вход в систему";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(380, 252);
            Font = new Font("Segoe UI", 10F);

            var title = new Label
            {
                Text = "ИС «Организация учебного процесса ФЭК»",
                Location = new Point(20, 15),
                Size = new Size(340, 26),
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter
            };

            var loginLabel = new Label
            {
                Text = "Логин:",
                Location = new Point(45, 62),
                Size = new Size(80, 25),
                TextAlign = ContentAlignment.MiddleLeft
            };
            _loginBox.Location = new Point(135, 62);
            _loginBox.Size = new Size(190, 27);
            _loginBox.Text = "admin";

            var passwordLabel = new Label
            {
                Text = "Пароль:",
                Location = new Point(45, 102),
                Size = new Size(80, 25),
                TextAlign = ContentAlignment.MiddleLeft
            };
            _passwordBox.Location = new Point(135, 102);
            _passwordBox.Size = new Size(190, 27);
            _passwordBox.UseSystemPasswordChar = true;
            _passwordBox.Text = "admin123";

            var loginButton = new Button
            {
                Text = "Войти",
                Location = new Point(135, 145),
                Size = new Size(190, 32)
            };
            loginButton.Click += LoginButton_Click;
            AcceptButton = loginButton;

            // Подсказка с демонстрационными учётными записями 
            var hint = new Label
            {
                Text = "Демонстрационные учётные записи:" + Environment.NewLine +
                       "admin    admin123" + Environment.NewLine +
                       "ivanov    12345",
                Location = new Point(15, 186),
                Size = new Size(350, 54),
                Font = new Font("Segoe UI", 8F),
                ForeColor = Color.DimGray,
                TextAlign = ContentAlignment.MiddleCenter
            };

            Controls.AddRange(new Control[]
            {
                title, loginLabel, _loginBox, passwordLabel, _passwordBox,
                loginButton, hint
            });
        }

        private void LoginButton_Click(object sender, EventArgs e)
        {
            User user = AuthService.Authenticate(_loginBox.Text, _passwordBox.Text);

            if (user == null)
            {
                MessageBox.Show(this, "Неверный логин или пароль.", "Ошибка входа",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _passwordBox.SelectAll();
                _passwordBox.Focus();
                return;
            }

            CurrentUser = user;
            DialogResult = DialogResult.OK;
        }
    }
}
