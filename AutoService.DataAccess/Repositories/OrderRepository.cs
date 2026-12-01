using System.Data;
using System.Data.SQLite;
using AutoService.DataAccess.Models;

namespace AutoService.DataAccess.Repositories
{
    /// <summary>Доступ к заказам-нарядам (WorkOrders) и их строкам (OrderItems).</summary>
    public class OrderRepository
    {
        private readonly string _connectionString;
        public OrderRepository(string connectionString) => _connectionString = connectionString;

        private const string SelectSql = @"
            SELECT o.OrderId, o.ClientId, o.CarId, o.MasterId, o.Status, o.CreatedAt, o.ClosedAt, o.TotalAmount,
                   c.FullName AS ClientName,
                   car.Brand || ' ' || car.Model || ' [' || car.LicensePlate || ']' AS CarTitle,
                   u.FullName AS MasterName
            FROM WorkOrders o
            JOIN Clients c  ON c.ClientId = o.ClientId
            JOIN Cars car   ON car.CarId = o.CarId
            LEFT JOIN Users u ON u.UserId = o.MasterId";

        public int Insert(WorkOrder order)
        {
            using var conn = Db.Open(_connectionString);
            using var cmd = new SQLiteCommand(@"
                INSERT INTO WorkOrders (ClientId, CarId, MasterId, Status, CreatedAt, TotalAmount)
                VALUES (@client, @car, @master, @status, @created, 0);
                SELECT last_insert_rowid();", conn);
            cmd.Parameters.AddWithValue("@client", order.ClientId);
            cmd.Parameters.AddWithValue("@car", order.CarId);
            cmd.Parameters.AddWithValue("@master", Db.ToDb(order.MasterId));
            cmd.Parameters.AddWithValue("@status", order.Status);
            cmd.Parameters.AddWithValue("@created", Db.FormatDate(order.CreatedAt));
            return Convert.ToInt32(cmd.ExecuteScalar());
        }

        public WorkOrder GetById(int orderId)
        {
            using var conn = Db.Open(_connectionString);
            using var cmd = new SQLiteCommand(SelectSql + " WHERE o.OrderId = @id", conn);
            cmd.Parameters.AddWithValue("@id", orderId);
            using var r = cmd.ExecuteReader();
            return r.Read() ? Map(r) : null;
        }

        /// <summary>Список заказов с необязательными фильтрами.</summary>
        public List<WorkOrder> GetAll(string status = null, int? masterId = null,
                                      DateTime? from = null, DateTime? to = null)
        {
            using var conn = Db.Open(_connectionString);
            var where = new List<string>();
            using var cmd = new SQLiteCommand { Connection = conn };
            if (!string.IsNullOrEmpty(status)) { where.Add("o.Status = @status"); cmd.Parameters.AddWithValue("@status", status); }
            if (masterId.HasValue) { where.Add("o.MasterId = @master"); cmd.Parameters.AddWithValue("@master", masterId.Value); }
            if (from.HasValue) { where.Add("o.CreatedAt >= @from"); cmd.Parameters.AddWithValue("@from", Db.FormatDate(from.Value.Date)); }
            if (to.HasValue) { where.Add("o.CreatedAt < @to"); cmd.Parameters.AddWithValue("@to", Db.FormatDate(to.Value.Date.AddDays(1))); }

            cmd.CommandText = SelectSql
                + (where.Count > 0 ? " WHERE " + string.Join(" AND ", where) : "")
                + " ORDER BY o.CreatedAt DESC, o.OrderId DESC";

            using var r = cmd.ExecuteReader();
            var list = new List<WorkOrder>();
            while (r.Read()) list.Add(Map(r));
            return list;
        }

        public List<OrderItem> GetItems(int orderId)
        {
            using var conn = Db.Open(_connectionString);
            using var cmd = new SQLiteCommand(@"
                SELECT i.ItemId, i.OrderId, i.ItemType, i.ServiceId, i.PartId, i.Quantity, i.UnitPrice,
                       COALESCE(s.Name, p.Name) AS ItemName
                FROM OrderItems i
                LEFT JOIN Services s ON s.ServiceId = i.ServiceId
                LEFT JOIN Parts p    ON p.PartId = i.PartId
                WHERE i.OrderId = @id
                ORDER BY i.ItemId", conn);
            cmd.Parameters.AddWithValue("@id", orderId);
            using var r = cmd.ExecuteReader();
            var list = new List<OrderItem>();
            while (r.Read())
            {
                list.Add(new OrderItem
                {
                    ItemId = Convert.ToInt32(r["ItemId"]),
                    OrderId = Convert.ToInt32(r["OrderId"]),
                    ItemType = r["ItemType"].ToString(),
                    ServiceId = Db.ToNullableInt(r["ServiceId"]),
                    PartId = Db.ToNullableInt(r["PartId"]),
                    Quantity = Convert.ToInt32(r["Quantity"]),
                    UnitPrice = Convert.ToDecimal(r["UnitPrice"]),
                    ItemName = Db.ToStr(r["ItemName"])
                });
            }
            return list;
        }

        public void UpdateStatus(int orderId, string status, DateTime? closedAt)
        {
            using var conn = Db.Open(_connectionString);
            using var cmd = new SQLiteCommand(
                "UPDATE WorkOrders SET Status = @s, ClosedAt = @c WHERE OrderId = @id", conn);
            cmd.Parameters.AddWithValue("@s", status);
            cmd.Parameters.AddWithValue("@c", closedAt.HasValue ? Db.FormatDate(closedAt.Value) : DBNull.Value);
            cmd.Parameters.AddWithValue("@id", orderId);
            cmd.ExecuteNonQuery();
        }

        public void UpdateMaster(int orderId, int? masterId)
        {
            using var conn = Db.Open(_connectionString);
            using var cmd = new SQLiteCommand("UPDATE WorkOrders SET MasterId = @m WHERE OrderId = @id", conn);
            cmd.Parameters.AddWithValue("@m", Db.ToDb(masterId));
            cmd.Parameters.AddWithValue("@id", orderId);
            cmd.ExecuteNonQuery();
        }

        /// <summary>Сводка по заказам за период — источник данных для отчёта и экспорта в Excel.</summary>
        public DataTable GetOrdersReport(DateTime from, DateTime to)
        {
            using var conn = Db.Open(_connectionString);
            using var cmd = new SQLiteCommand(@"
                SELECT o.OrderId      AS [№ заказа],
                       strftime('%d.%m.%Y %H:%M', o.CreatedAt) AS [Дата создания],
                       c.FullName     AS [Клиент],
                       car.Brand || ' ' || car.Model || ' (' || car.LicensePlate || ')' AS [Автомобиль],
                       COALESCE(u.FullName, '—') AS [Мастер],
                       CASE o.Status WHEN 'New' THEN 'Новый' WHEN 'InProgress' THEN 'В работе'
                                     WHEN 'Done' THEN 'Выполнен' ELSE 'Отменён' END AS [Статус],
                       COALESCE(strftime('%d.%m.%Y %H:%M', o.ClosedAt), '') AS [Дата закрытия],
                       o.TotalAmount  AS [Сумма, руб.]
                FROM WorkOrders o
                JOIN Clients c ON c.ClientId = o.ClientId
                JOIN Cars car  ON car.CarId = o.CarId
                LEFT JOIN Users u ON u.UserId = o.MasterId
                WHERE o.CreatedAt >= @from AND o.CreatedAt < @to
                ORDER BY o.CreatedAt", conn);
            cmd.Parameters.AddWithValue("@from", Db.FormatDate(from.Date));
            cmd.Parameters.AddWithValue("@to", Db.FormatDate(to.Date.AddDays(1)));
            var table = new DataTable("Заказы");
            using var adapter = new SQLiteDataAdapter(cmd);
            adapter.Fill(table);
            return table;
        }

        /// <summary>Загрузка мастеров: количество активных и выполненных заказов.</summary>
        public DataTable GetMechanicsWorkload(DateTime from, DateTime to)
        {
            using var conn = Db.Open(_connectionString);
            using var cmd = new SQLiteCommand(@"
                SELECT u.FullName AS [Мастер],
                       SUM(CASE WHEN o.Status IN ('New','InProgress') THEN 1 ELSE 0 END) AS [В работе],
                       SUM(CASE WHEN o.Status = 'Done' THEN 1 ELSE 0 END) AS [Выполнено],
                       COALESCE(SUM(CASE WHEN o.Status = 'Done' THEN o.TotalAmount END), 0) AS [Выручка, руб.]
                FROM Users u
                JOIN Roles r ON r.RoleId = u.RoleId AND r.RoleName = 'Mechanic'
                LEFT JOIN WorkOrders o ON o.MasterId = u.UserId
                     AND o.CreatedAt >= @from AND o.CreatedAt < @to
                GROUP BY u.UserId, u.FullName
                ORDER BY u.FullName", conn);
            cmd.Parameters.AddWithValue("@from", Db.FormatDate(from.Date));
            cmd.Parameters.AddWithValue("@to", Db.FormatDate(to.Date.AddDays(1)));
            var table = new DataTable("Загрузка мастеров");
            using var adapter = new SQLiteDataAdapter(cmd);
            adapter.Fill(table);
            return table;
        }

        private static WorkOrder Map(SQLiteDataReader r) => new WorkOrder
        {
            OrderId = Convert.ToInt32(r["OrderId"]),
            ClientId = Convert.ToInt32(r["ClientId"]),
            CarId = Convert.ToInt32(r["CarId"]),
            MasterId = Db.ToNullableInt(r["MasterId"]),
            Status = r["Status"].ToString(),
            CreatedAt = Db.ParseDate(r["CreatedAt"]),
            ClosedAt = Db.ParseNullableDate(r["ClosedAt"]),
            TotalAmount = Convert.ToDecimal(r["TotalAmount"]),
            ClientName = Db.ToStr(r["ClientName"]),
            CarTitle = Db.ToStr(r["CarTitle"]),
            MasterName = Db.ToStr(r["MasterName"])
        };
    }
}
