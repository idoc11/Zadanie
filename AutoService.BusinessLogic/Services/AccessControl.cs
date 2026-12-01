using AutoService.BusinessLogic.Models;

namespace AutoService.BusinessLogic.Services
{
    /// <summary>Действия, доступ к которым разграничивается по ролям.</summary>
    public enum Permission
    {
        ManageUsers,       // управление пользователями
        ManageCatalogs,    // редактирование справочников услуг и запчастей
        ViewCatalogs,      // просмотр справочников (с ценами)
        ManageClients,     // CRUD клиентов и автомобилей
        EditOrders,        // создание/редактирование заказов, добавление работ и запчастей
        ViewAllOrders,     // просмотр всех заказов (не только назначенных)
        CompleteWork,      // отметка о выполнении работ
        ViewReports        // отчёты и финансы
    }

    /// <summary>
    /// Матрица прав (RBAC, п. 1.2 методички). Проверка выполняется в сервисах,
    /// а не только в интерфейсе — так права нельзя обойти, вызвав метод напрямую.
    /// </summary>
    public static class AccessControl
    {
        private static readonly Dictionary<string, HashSet<Permission>> Matrix = new()
        {
            [Roles.Admin] = new HashSet<Permission>((Permission[])Enum.GetValues(typeof(Permission))),
            [Roles.Manager] = new HashSet<Permission>
            {
                Permission.ViewCatalogs, Permission.ManageClients, Permission.EditOrders,
                Permission.ViewAllOrders, Permission.CompleteWork, Permission.ViewReports
            },
            [Roles.Mechanic] = new HashSet<Permission>
            {
                Permission.CompleteWork
            }
        };

        public static bool HasPermission(string roleName, Permission permission) =>
            roleName != null && Matrix.TryGetValue(roleName, out var set) && set.Contains(permission);

        public static bool HasPermission(UserContext user, Permission permission) =>
            user != null && HasPermission(user.RoleName, permission);

        /// <summary>Возвращает текст ошибки, если доступа нет, иначе null.</summary>
        public static string Check(UserContext user, Permission permission)
        {
            if (user == null)
                return "Доступ запрещён: пользователь не авторизован.";
            if (!HasPermission(user, permission))
                return $"Доступ запрещён: у роли «{Roles.ToRussian(user.RoleName)}» нет прав на эту операцию.";
            return null;
        }

        /// <summary>Бросает UnauthorizedAccessException, если доступа нет.</summary>
        public static void Demand(UserContext user, Permission permission)
        {
            var error = Check(user, permission);
            if (error != null) throw new UnauthorizedAccessException(error);
        }
    }
}
