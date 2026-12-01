using System.Data.SQLite;
using AutoService.BusinessLogic.Models;
using AutoService.BusinessLogic.Services;
using AutoService.DataAccess;

namespace AutoService.Tests
{
    /// <summary>
    /// Тестовая база данных: отдельный временный файл SQLite на каждый тест.
    /// (In-memory база ":memory:" не подходит — сервисы открывают новое соединение
    /// на каждую операцию, а у каждого соединения была бы своя пустая база.)
    ///
    /// Тестовые данные (как в методичке):
    ///   Part    #1 — «Колодки», цена 2500, остаток 3
    ///   Part    #2 — «Фильтр масляный», цена 500, остаток 10
    ///   Service #1 — «Диагностика», цена 1000
    ///   Service #2 — «Замена масла», цена 1500
    ///   Client  #1 + Car #1, заказ #1 — пустой, статус New, назначен механику
    /// </summary>
    public sealed class TestDatabase : IDisposable
    {
        public string FilePath { get; }
        public string ConnectionString { get; }

        public UserContext Admin { get; private set; }
        public UserContext Manager { get; private set; }
        public UserContext Mechanic { get; private set; }
        public UserContext OtherMechanic { get; private set; }

        public const int PartId = 1;          // остаток 3
        public const int PartStock = 3;
        public const decimal PartPrice = 2500m;
        public const int Part2Id = 2;         // остаток 10
        public const decimal Part2Price = 500m;
        public const int ServiceId = 1;       // цена 1000
        public const decimal ServicePrice = 1000m;
        public const int Service2Id = 2;      // цена 1500
        public const int ClientId = 1;
        public const int CarId = 1;
        public const int OrderId = 1;

        public TestDatabase()
        {
            FilePath = Path.Combine(Path.GetTempPath(), $"autoservice_test_{Guid.NewGuid():N}.db");
            ConnectionString = Db.BuildConnectionString(FilePath);

            DatabaseInitializer.Initialize(ConnectionString, seedCatalogs: false);
            new AuthService(ConnectionString).EnsureDefaultUsers();

            var auth = new AuthService(ConnectionString);
            Admin = auth.Login("admin", "admin123", out _);
            Manager = auth.Login("manager", "manager123", out _);
            Mechanic = auth.Login("mechanic", "mechanic123", out _);
            OtherMechanic = auth.Login("mechanic2", "mechanic123", out _);

            Exec(@"
                INSERT INTO Parts (PartId, Name, Article, Price, StockQuantity) VALUES
                    (1, 'Колодки тормозные', 'BRK-01', 2500, 3),
                    (2, 'Фильтр масляный',   'FLT-01', 500, 10);
                INSERT INTO Services (ServiceId, Name, Price, DurationMinutes) VALUES
                    (1, 'Диагностика',  1000, 45),
                    (2, 'Замена масла', 1500, 30);
                INSERT INTO Clients (ClientId, FullName, Phone, Email) VALUES
                    (1, 'Тестов Тест Тестович', '+79001234567', 'test@test.ru');
                INSERT INTO Cars (CarId, ClientId, Brand, Model, LicensePlate, VIN) VALUES
                    (1, 1, 'Lada', 'Granta', 'А001АА77', NULL);");
            Exec($@"
                INSERT INTO WorkOrders (OrderId, ClientId, CarId, MasterId, Status, CreatedAt, TotalAmount)
                VALUES (1, 1, 1, {Mechanic.UserId}, 'New', '{Db.FormatDate(DateTime.Now)}', 0);");
        }

        public void Exec(string sql)
        {
            using var conn = Db.Open(ConnectionString);
            using var cmd = new SQLiteCommand(sql, conn);
            cmd.ExecuteNonQuery();
        }

        public object Scalar(string sql)
        {
            using var conn = Db.Open(ConnectionString);
            using var cmd = new SQLiteCommand(sql, conn);
            return cmd.ExecuteScalar();
        }

        public int PartStockOf(int partId) =>
            Convert.ToInt32(Scalar($"SELECT StockQuantity FROM Parts WHERE PartId = {partId}"));

        public decimal OrderTotal(int orderId) =>
            Convert.ToDecimal(Scalar($"SELECT TotalAmount FROM WorkOrders WHERE OrderId = {orderId}"));

        public string OrderStatusOf(int orderId) =>
            Convert.ToString(Scalar($"SELECT Status FROM WorkOrders WHERE OrderId = {orderId}"));

        public int OrderItemsCount(int orderId) =>
            Convert.ToInt32(Scalar($"SELECT COUNT(*) FROM OrderItems WHERE OrderId = {orderId}"));

        public void Dispose()
        {
            SQLiteConnection.ClearAllPools();
            GC.Collect();
            GC.WaitForPendingFinalizers();
            try { File.Delete(FilePath); } catch { /* файл во временной папке — не критично */ }
        }
    }
}
