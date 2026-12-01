using System.Data.SQLite;

namespace AutoService.DataAccess
{
    /// <summary>
    /// Создаёт структуру базы данных (п. 3.1 методички) и заполняет справочники.
    /// </summary>
    public static class DatabaseInitializer
    {
        public const string Schema = @"
-- Пользователи и роли
CREATE TABLE IF NOT EXISTS Roles (
    RoleId   INTEGER PRIMARY KEY AUTOINCREMENT,
    RoleName TEXT NOT NULL UNIQUE   -- 'Admin', 'Manager', 'Mechanic'
);

CREATE TABLE IF NOT EXISTS Users (
    UserId       INTEGER PRIMARY KEY AUTOINCREMENT,
    Login        TEXT NOT NULL UNIQUE,
    PasswordHash TEXT NOT NULL,
    Salt         TEXT NOT NULL,
    FullName     TEXT NOT NULL,
    RoleId       INTEGER NOT NULL,
    IsActive     INTEGER NOT NULL DEFAULT 1,
    FOREIGN KEY (RoleId) REFERENCES Roles(RoleId)
);

-- Клиенты и их автомобили
CREATE TABLE IF NOT EXISTS Clients (
    ClientId INTEGER PRIMARY KEY AUTOINCREMENT,
    FullName TEXT NOT NULL,
    Phone    TEXT NOT NULL,
    Email    TEXT
);

CREATE TABLE IF NOT EXISTS Cars (
    CarId        INTEGER PRIMARY KEY AUTOINCREMENT,
    ClientId     INTEGER NOT NULL,
    Brand        TEXT NOT NULL,
    Model        TEXT NOT NULL,
    LicensePlate TEXT NOT NULL,
    VIN          TEXT,
    FOREIGN KEY (ClientId) REFERENCES Clients(ClientId)
);

-- Справочники
CREATE TABLE IF NOT EXISTS Services (
    ServiceId       INTEGER PRIMARY KEY AUTOINCREMENT,
    Name            TEXT NOT NULL,
    Price           REAL NOT NULL,
    DurationMinutes INTEGER NOT NULL DEFAULT 60
);

CREATE TABLE IF NOT EXISTS Parts (
    PartId        INTEGER PRIMARY KEY AUTOINCREMENT,
    Name          TEXT NOT NULL,
    Article       TEXT NOT NULL,
    Price         REAL NOT NULL,
    StockQuantity INTEGER NOT NULL DEFAULT 0
);

-- Заказы и их строки
CREATE TABLE IF NOT EXISTS WorkOrders (
    OrderId     INTEGER PRIMARY KEY AUTOINCREMENT,
    ClientId    INTEGER NOT NULL,
    CarId       INTEGER NOT NULL,
    MasterId    INTEGER,                       -- назначенный механик
    Status      TEXT NOT NULL CHECK (Status IN ('New','InProgress','Done','Cancelled')),
    CreatedAt   TEXT NOT NULL,
    ClosedAt    TEXT,
    TotalAmount REAL NOT NULL DEFAULT 0,
    FOREIGN KEY (ClientId) REFERENCES Clients(ClientId),
    FOREIGN KEY (CarId)    REFERENCES Cars(CarId),
    FOREIGN KEY (MasterId) REFERENCES Users(UserId)
);

CREATE TABLE IF NOT EXISTS OrderItems (
    ItemId    INTEGER PRIMARY KEY AUTOINCREMENT,
    OrderId   INTEGER NOT NULL,
    ItemType  TEXT NOT NULL CHECK (ItemType IN ('Service','Part')),
    ServiceId INTEGER,
    PartId    INTEGER,
    Quantity  INTEGER NOT NULL DEFAULT 1 CHECK (Quantity > 0),
    UnitPrice REAL NOT NULL,                   -- фиксируется на момент добавления
    FOREIGN KEY (OrderId)   REFERENCES WorkOrders(OrderId),
    FOREIGN KEY (ServiceId) REFERENCES Services(ServiceId),
    FOREIGN KEY (PartId)    REFERENCES Parts(PartId)
);";

        /// <summary>
        /// Создаёт таблицы (если их нет) и роли. Если seedCatalogs = true и справочники пусты —
        /// заполняет их демонстрационными услугами и запчастями.
        /// </summary>
        public static void Initialize(string connectionString, bool seedCatalogs = true)
        {
            using var conn = Db.Open(connectionString);
            using var tx = conn.BeginTransaction();

            using (var cmd = new SQLiteCommand(Schema, conn, tx))
                cmd.ExecuteNonQuery();

            foreach (var role in new[] { "Admin", "Manager", "Mechanic" })
            {
                using var cmd = new SQLiteCommand(
                    "INSERT OR IGNORE INTO Roles (RoleName) VALUES (@name)", conn, tx);
                cmd.Parameters.AddWithValue("@name", role);
                cmd.ExecuteNonQuery();
            }

            if (seedCatalogs && IsEmpty(conn, tx, "Services"))
            {
                Exec(conn, tx, @"INSERT INTO Services (Name, Price, DurationMinutes) VALUES
                    ('Замена моторного масла', 1200, 30),
                    ('Компьютерная диагностика', 1500, 45),
                    ('Замена тормозных колодок (ось)', 2000, 60),
                    ('Шиномонтаж (4 колеса)', 2400, 60),
                    ('Развал-схождение', 2500, 60),
                    ('Замена ремня ГРМ', 6500, 180);");
            }

            if (seedCatalogs && IsEmpty(conn, tx, "Parts"))
            {
                Exec(conn, tx, @"INSERT INTO Parts (Name, Article, Price, StockQuantity) VALUES
                    ('Масло моторное 5W-40, 4 л', 'OIL-5W40-4', 3200, 25),
                    ('Фильтр масляный', 'FLT-OIL-01', 450, 40),
                    ('Фильтр воздушный', 'FLT-AIR-02', 650, 12),
                    ('Колодки тормозные передние', 'BRK-PAD-F', 2800, 4),
                    ('Ремень ГРМ (комплект)', 'TMB-KIT-11', 7400, 2),
                    ('Свеча зажигания', 'SPK-NGK-7', 390, 60);");
            }

            tx.Commit();
        }

        private static bool IsEmpty(SQLiteConnection conn, SQLiteTransaction tx, string table)
        {
            using var cmd = new SQLiteCommand($"SELECT COUNT(*) FROM {table}", conn, tx);
            return Convert.ToInt32(cmd.ExecuteScalar()) == 0;
        }

        private static void Exec(SQLiteConnection conn, SQLiteTransaction tx, string sql)
        {
            using var cmd = new SQLiteCommand(sql, conn, tx);
            cmd.ExecuteNonQuery();
        }
    }
}
