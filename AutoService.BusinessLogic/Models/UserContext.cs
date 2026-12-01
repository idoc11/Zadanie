namespace AutoService.BusinessLogic.Models
{
    /// <summary>Названия ролей (совпадают со значениями в таблице Roles).</summary>
    public static class Roles
    {
        public const string Admin = "Admin";
        public const string Manager = "Manager";
        public const string Mechanic = "Mechanic";

        public static string ToRussian(string role) => role switch
        {
            Admin => "Администратор",
            Manager => "Мастер-приёмщик",
            Mechanic => "Автомеханик",
            _ => role
        };
    }

    /// <summary>Данные о вошедшем пользователе, которые передаются в сервисы для проверки прав.</summary>
    public class UserContext
    {
        public int UserId { get; }
        public string UserName { get; }
        public string RoleName { get; }

        public UserContext(int userId, string userName, string roleName)
        {
            UserId = userId;
            UserName = userName;
            RoleName = roleName;
        }

        public bool IsAdmin => RoleName == Roles.Admin;
        public bool IsManager => RoleName == Roles.Manager;
        public bool IsMechanic => RoleName == Roles.Mechanic;
    }

    /// <summary>
    /// Текущая сессия приложения (п. 5.5 методички).
    /// Заполняется после успешного входа в LoginForm.
    /// </summary>
    public static class Session
    {
        public static int UserId { get; set; }
        public static string UserName { get; set; }
        public static string RoleName { get; set; } // "Admin" | "Manager" | "Mechanic"

        public static bool IsAuthenticated => UserId > 0;

        public static UserContext Current =>
            IsAuthenticated ? new UserContext(UserId, UserName, RoleName) : null;

        public static void Start(UserContext user)
        {
            UserId = user.UserId;
            UserName = user.UserName;
            RoleName = user.RoleName;
        }

        public static void Clear()
        {
            UserId = 0;
            UserName = null;
            RoleName = null;
        }
    }
}
