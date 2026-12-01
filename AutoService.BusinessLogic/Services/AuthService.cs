using AutoService.BusinessLogic.Models;
using AutoService.DataAccess.Models;
using AutoService.DataAccess.Repositories;

namespace AutoService.BusinessLogic.Services
{
    /// <summary>Аутентификация и управление пользователями.</summary>
    public class AuthService
    {
        private readonly UserRepository _users;
        public const int MinPasswordLength = 6;

        public AuthService(string connectionString)
        {
            _users = new UserRepository(connectionString);
        }

        /// <summary>
        /// Проверка логина и пароля. При успехе возвращает контекст пользователя, иначе null
        /// и текст ошибки в error.
        /// </summary>
        public UserContext Login(string login, string password, out string error)
        {
            error = null;
            if (string.IsNullOrWhiteSpace(login) || string.IsNullOrEmpty(password))
            {
                error = "Введите логин и пароль.";
                return null;
            }

            var user = _users.GetByLogin(login.Trim());
            // Одинаковое сообщение для «нет логина» и «неверный пароль» — не подсказываем злоумышленнику.
            if (user == null || !PasswordHasher.Verify(password, user.PasswordHash, user.Salt))
            {
                error = "Неверный логин или пароль.";
                return null;
            }
            if (!user.IsActive)
            {
                error = "Учётная запись заблокирована. Обратитесь к администратору.";
                return null;
            }
            return new UserContext(user.UserId, user.FullName, user.RoleName);
        }

        /// <summary>Создаёт демонстрационные учётные записи, если в базе нет ни одного пользователя.</summary>
        public void EnsureDefaultUsers()
        {
            if (_users.Count() > 0) return;
            CreateUserInternal("admin", "admin123", "Иванов Иван Иванович", Roles.Admin);
            CreateUserInternal("manager", "manager123", "Петрова Анна Сергеевна", Roles.Manager);
            CreateUserInternal("mechanic", "mechanic123", "Сидоров Пётр Алексеевич", Roles.Mechanic);
            CreateUserInternal("mechanic2", "mechanic123", "Кузнецов Олег Викторович", Roles.Mechanic);
        }

        // ---------- Управление пользователями (только администратор) ----------

        public List<User> GetUsers(UserContext actor)
        {
            AccessControl.Demand(actor, Permission.ManageUsers);
            return _users.GetAll();
        }

        public List<Role> GetRoles() => _users.GetRoles();

        /// <summary>Список активных механиков — для назначения на заказ.</summary>
        public List<User> GetMechanics() => _users.GetByRole(Roles.Mechanic);

        public OperationResult CreateUser(UserContext actor, string login, string password, string fullName, string roleName)
        {
            var denied = AccessControl.Check(actor, Permission.ManageUsers);
            if (denied != null) return OperationResult.Fail(denied);

            var error = ValidateUser(login, fullName, roleName, 0)
                        ?? ValidatePassword(password);
            if (error != null) return OperationResult.Fail(error);

            int id = CreateUserInternal(login.Trim(), password, fullName.Trim(), roleName);
            return OperationResult.Ok("Пользователь создан.", id);
        }

        public OperationResult UpdateUser(UserContext actor, int userId, string login, string fullName,
                                          string roleName, bool isActive)
        {
            var denied = AccessControl.Check(actor, Permission.ManageUsers);
            if (denied != null) return OperationResult.Fail(denied);

            var user = _users.GetById(userId);
            if (user == null) return OperationResult.Fail("Пользователь не найден.");

            var error = ValidateUser(login, fullName, roleName, userId);
            if (error != null) return OperationResult.Fail(error);

            if (userId == actor.UserId && (!isActive || roleName != Roles.Admin))
                return OperationResult.Fail("Нельзя заблокировать себя или снять с себя роль администратора.");

            user.Login = login.Trim();
            user.FullName = fullName.Trim();
            user.RoleId = _users.GetRoleId(roleName).Value;
            user.IsActive = isActive;
            _users.Update(user);
            return OperationResult.Ok("Данные пользователя сохранены.", userId);
        }

        public OperationResult ResetPassword(UserContext actor, int userId, string newPassword)
        {
            var denied = AccessControl.Check(actor, Permission.ManageUsers);
            if (denied != null) return OperationResult.Fail(denied);

            var error = ValidatePassword(newPassword);
            if (error != null) return OperationResult.Fail(error);
            if (_users.GetById(userId) == null) return OperationResult.Fail("Пользователь не найден.");

            var (hash, salt) = PasswordHasher.CreateHash(newPassword);
            _users.UpdatePassword(userId, hash, salt);
            return OperationResult.Ok("Пароль изменён.", userId);
        }

        private string ValidateUser(string login, string fullName, string roleName, int userId)
        {
            if (string.IsNullOrWhiteSpace(login)) return "Укажите логин.";
            if (login.Trim().Length < 3) return "Логин должен содержать не менее 3 символов.";
            if (string.IsNullOrWhiteSpace(fullName)) return "Укажите ФИО сотрудника.";
            if (_users.GetRoleId(roleName ?? "") == null) return "Выберите роль.";
            if (_users.LoginExists(login.Trim(), userId)) return "Пользователь с таким логином уже существует.";
            return null;
        }

        private static string ValidatePassword(string password)
        {
            if (string.IsNullOrEmpty(password) || password.Length < MinPasswordLength)
                return $"Пароль должен содержать не менее {MinPasswordLength} символов.";
            return null;
        }

        private int CreateUserInternal(string login, string password, string fullName, string roleName)
        {
            var (hash, salt) = PasswordHasher.CreateHash(password);
            return _users.Insert(new User
            {
                Login = login,
                PasswordHash = hash,
                Salt = salt,
                FullName = fullName,
                RoleId = _users.GetRoleId(roleName).Value,
                IsActive = true
            });
        }
    }
}
