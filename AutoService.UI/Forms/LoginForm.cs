using AutoService.BusinessLogic.Models;
using AutoService.BusinessLogic.Services;

namespace AutoService.UI.Forms
{
    /// <summary>Форма входа (LoginForm).</summary>
    public class LoginForm : Form
    {
        private readonly TextBox txtLogin;
        private readonly TextBox txtPassword;
        private readonly Label lblError;
        private int _failedAttempts;

        public LoginForm()
        {
            UiHelper.ApplyFormStyle(this, "Автосервис — вход в систему", 400, 345);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;

            var title = new Label
            {
                Text = "Автосервис",
                Font = new Font("Segoe UI Semibold", 18F),
                ForeColor = UiHelper.Accent,
                AutoSize = true,
                Location = new Point(30, 22)
            };
            var subtitle = new Label
            {
                Text = "Учёт заказов-нарядов",
                ForeColor = Color.DimGray,
                AutoSize = true,
                Location = new Point(33, 62)
            };

            var lblLogin = new Label { Text = "Логин", AutoSize = true, Location = new Point(33, 100) };
            txtLogin = new TextBox { Location = new Point(33, 122), Width = 330 };

            var lblPassword = new Label { Text = "Пароль", AutoSize = true, Location = new Point(33, 158) };
            txtPassword = new TextBox { Location = new Point(33, 180), Width = 330, UseSystemPasswordChar = true };

            lblError = new Label
            {
                ForeColor = Color.Firebrick,
                AutoSize = false,
                Location = new Point(33, 212),
                Size = new Size(330, 24)
            };

            var btnLogin = UiHelper.CreateButton("Войти", BtnLogin_Click, 160, primary: true);
            btnLogin.Location = new Point(33, 244);
            var btnExit = UiHelper.CreateButton("Выход", (s, e) => DialogResult = DialogResult.Cancel, 160);
            btnExit.Location = new Point(203, 244);

            var hint = new Label
            {
                Text = "Демо-входы: admin / admin123,  manager / manager123,\nmechanic / mechanic123",
                ForeColor = Color.Gray,
                Font = new Font("Segoe UI", 8F),
                AutoSize = true,
                Location = new Point(33, 292)
            };

            Controls.AddRange(new Control[] { title, subtitle, lblLogin, txtLogin, lblPassword, txtPassword,
                                              lblError, btnLogin, btnExit, hint });
            AcceptButton = btnLogin;
            CancelButton = btnExit;
        }

        private void BtnLogin_Click(object sender, EventArgs e)
        {
            try
            {
                var auth = new AuthService(Program.ConnectionString);
                var user = auth.Login(txtLogin.Text, txtPassword.Text, out string error);
                if (user == null)
                {
                    _failedAttempts++;
                    lblError.Text = error;
                    txtPassword.Clear();
                    txtPassword.Focus();
                    if (_failedAttempts >= 5)
                    {
                        MessageBox.Show(this, "Слишком много неудачных попыток входа. Приложение будет закрыто.",
                            "Вход", MessageBoxButtons.OK, MessageBoxIcon.Stop);
                        DialogResult = DialogResult.Cancel;
                    }
                    return;
                }

                Session.Start(user);
                DialogResult = DialogResult.OK;
            }
            catch (Exception ex)
            {
                UiHelper.ShowError(this, "Ошибка подключения к базе данных: " + ex.Message);
            }
        }
    }
}
