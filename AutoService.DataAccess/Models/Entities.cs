namespace AutoService.DataAccess.Models
{
    /// <summary>Роль пользователя (Admin / Manager / Mechanic).</summary>
    public class Role
    {
        public int RoleId { get; set; }
        public string RoleName { get; set; }
    }

    /// <summary>Учётная запись сотрудника.</summary>
    public class User
    {
        public int UserId { get; set; }
        public string Login { get; set; }
        public string PasswordHash { get; set; }
        public string Salt { get; set; }
        public string FullName { get; set; }
        public int RoleId { get; set; }
        public string RoleName { get; set; }
        public bool IsActive { get; set; } = true;

        public override string ToString() => $"{FullName} ({Login})";
    }

    /// <summary>Клиент автосервиса.</summary>
    public class Client
    {
        public int ClientId { get; set; }
        public string FullName { get; set; }
        public string Phone { get; set; }
        public string Email { get; set; }

        public override string ToString() => $"{FullName}, {Phone}";
    }

    /// <summary>Автомобиль клиента.</summary>
    public class Car
    {
        public int CarId { get; set; }
        public int ClientId { get; set; }
        public string Brand { get; set; }
        public string Model { get; set; }
        public string LicensePlate { get; set; }
        public string VIN { get; set; }

        public override string ToString() => $"{Brand} {Model} [{LicensePlate}]";
    }

    /// <summary>Услуга (работа) из справочника.</summary>
    public class ServiceItem
    {
        public int ServiceId { get; set; }
        public string Name { get; set; }
        public decimal Price { get; set; }
        public int DurationMinutes { get; set; } = 60;

        public override string ToString() => $"{Name} — {Price:N2} ₽";
    }

    /// <summary>Запчасть на складе.</summary>
    public class Part
    {
        public int PartId { get; set; }
        public string Name { get; set; }
        public string Article { get; set; }
        public decimal Price { get; set; }
        public int StockQuantity { get; set; }

        public override string ToString() => $"{Name} (арт. {Article}) — {Price:N2} ₽, остаток {StockQuantity}";
    }

    /// <summary>Статусы заказа-наряда (совпадают с CHECK-ограничением в БД).</summary>
    public static class OrderStatus
    {
        public const string New = "New";
        public const string InProgress = "InProgress";
        public const string Done = "Done";
        public const string Cancelled = "Cancelled";

        public static readonly string[] All = { New, InProgress, Done, Cancelled };

        public static string ToRussian(string status) => status switch
        {
            New => "Новый",
            InProgress => "В работе",
            Done => "Выполнен",
            Cancelled => "Отменён",
            _ => status
        };
    }

    /// <summary>Заказ-наряд.</summary>
    public class WorkOrder
    {
        public int OrderId { get; set; }
        public int ClientId { get; set; }
        public int CarId { get; set; }
        public int? MasterId { get; set; }
        public string Status { get; set; } = OrderStatus.New;
        public DateTime CreatedAt { get; set; }
        public DateTime? ClosedAt { get; set; }
        public decimal TotalAmount { get; set; }

        // поля для отображения (заполняются JOIN-ом)
        public string ClientName { get; set; }
        public string CarTitle { get; set; }
        public string MasterName { get; set; }
    }

    /// <summary>Строка заказа (услуга или запчасть).</summary>
    public class OrderItem
    {
        public int ItemId { get; set; }
        public int OrderId { get; set; }
        public string ItemType { get; set; } // 'Service' | 'Part'
        public int? ServiceId { get; set; }
        public int? PartId { get; set; }
        public int Quantity { get; set; } = 1;
        public decimal UnitPrice { get; set; }

        public string ItemName { get; set; }
        public decimal Sum => Quantity * UnitPrice;
    }
}
