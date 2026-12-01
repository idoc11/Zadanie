using AutoService.BusinessLogic.Models;
using AutoService.BusinessLogic.Services;
using AutoService.DataAccess.Models;

namespace AutoService.UI.Forms
{
    /// <summary>Управление пользователями (UserForm) — только для администратора.</summary>
    public class UserForm : Form
    {
        private readonly AuthService _auth;
        private readonly DataGridView grid;

        public UserForm()
        {
            _auth = new AuthService(Program.ConnectionString);
            UiHelper.ApplyFormStyle(this, "Пользователи системы", 860, 480);

            var bar = UiHelper.CreateToolbar();
            bar.Controls.Add(UiHelper.CreateButton("Добавить", (s, e) => AddUser(), 120, primary: true));
            bar.Controls.Add(UiHelper.CreateButton("Изменить", (s, e) => EditUser(), 120));
            bar.Controls.Add(UiHelper.CreateButton("Сбросить пароль", (s, e) => ResetPassword(), 160));

            grid = UiHelper.CreateGrid();
            grid.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) EditUser(); };
            var panel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10, 0, 10, 10) };
            panel.Controls.Add(grid);
            Controls.Add(panel);
            Controls.Add(bar);

            Load += (s, e) => LoadUsers();
        }

        private UserContext Actor => Session.Current;

        private void LoadUsers()
        {
            try
            {
                grid.DataSource = _auth.GetUsers(Actor);
                UiHelper.HideColumns(grid, "UserId", "PasswordHash", "Salt", "RoleId");
                UiHelper.SetHeaders(grid, ("Login", "Логин"), ("FullName", "ФИО"), ("RoleName", "Роль"), ("IsActive", "Активен"));
            }
            catch (UnauthorizedAccessException ex)
            {
                UiHelper.ShowError(this, ex.Message);
                Close();
            }
        }

        private object[] RoleItems => new object[] { Roles.Admin, Roles.Manager, Roles.Mechanic };

        private void AddUser()
        {
            using var dlg = new FieldsDialog("Новый пользователь")
                .AddText("login", "Логин *")
                .AddText("name", "ФИО *")
                .AddCombo("role", "Роль *", RoleItems, Roles.Mechanic)
                .AddText("pass", "Пароль *", "", password: true)
                .AddText("pass2", "Повтор пароля *", "", password: true);
            dlg.Validator = d => d.Str("pass") != d.Str("pass2") ? "Пароли не совпадают." : null;
            if (dlg.ShowDialog(this) != DialogResult.OK) return;

            UiHelper.ShowResult(this, _auth.CreateUser(Actor, dlg.Str("login"), dlg.Str("pass"),
                                                      dlg.Str("name"), (string)dlg.Combo("role")));
            LoadUsers();
        }

        private void EditUser()
        {
            var u = UiHelper.Selected<User>(grid);
            if (u == null) return;
            using var dlg = new FieldsDialog("Редактирование пользователя")
                .AddText("login", "Логин *", u.Login)
                .AddText("name", "ФИО *", u.FullName)
                .AddCombo("role", "Роль *", RoleItems, u.RoleName)
                .AddCheck("active", "Активен", u.IsActive);
            if (dlg.ShowDialog(this) != DialogResult.OK) return;

            UiHelper.ShowResult(this, _auth.UpdateUser(Actor, u.UserId, dlg.Str("login"), dlg.Str("name"),
                                                      (string)dlg.Combo("role"), dlg.Check("active")));
            LoadUsers();
        }

        private void ResetPassword()
        {
            var u = UiHelper.Selected<User>(grid);
            if (u == null) return;
            using var dlg = new FieldsDialog($"Новый пароль для {u.Login}")
                .AddText("pass", "Пароль *", "", password: true)
                .AddText("pass2", "Повтор пароля *", "", password: true);
            dlg.Validator = d => d.Str("pass") != d.Str("pass2") ? "Пароли не совпадают." : null;
            if (dlg.ShowDialog(this) != DialogResult.OK) return;

            UiHelper.ShowResult(this, _auth.ResetPassword(Actor, u.UserId, dlg.Str("pass")));
        }
    }
}
