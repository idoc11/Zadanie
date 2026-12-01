using System.Data.SQLite;
using AutoService.BusinessLogic.Models;
using AutoService.DataAccess;
using AutoService.DataAccess.Models;
using AutoService.DataAccess.Repositories;

namespace AutoService.BusinessLogic.Services
{
    /// <summary>
    /// Оформление заказов-нарядов: создание, добавление/удаление работ и запчастей,
    /// списание со склада, пересчёт суммы, смена статуса и закрытие (п. 5.2 методички).
    /// </summary>
    public class OrderService
    {
        private readonly string _connectionString;
        private readonly UserContext _user;
        private readonly OrderRepository _orders;
        private readonly ClientRepository _clients;
        private readonly UserRepository _users;

        public OrderService(string connectionString, UserContext user)
        {
            _connectionString = connectionString;
            _user = user;
            _orders = new OrderRepository(connectionString);
            _clients = new ClientRepository(connectionString);
            _users = new UserRepository(connectionString);
        }

        /// <summary>Конструктор из методички: пользователь берётся из текущей сессии.</summary>
        public OrderService(string cs) : this(cs, Session.Current) { }

        // =====================================================================
        //  Создание заказа и назначение мастера
        // =====================================================================

        public OperationResult CreateOrder(int clientId, int carId, int? masterId = null)
        {
            var denied = AccessControl.Check(_user, Permission.EditOrders);
            if (denied != null) return OperationResult.Fail(denied);

            if (_clients.GetById(clientId) == null) return OperationResult.Fail("Выберите клиента.");
            var car = _clients.GetCarById(carId);
            if (car == null) return OperationResult.Fail("Выберите автомобиль.");
            if (car.ClientId != clientId) return OperationResult.Fail("Автомобиль не принадлежит выбранному клиенту.");

            var masterError = ValidateMaster(masterId);
            if (masterError != null) return OperationResult.Fail(masterError);

            int id = _orders.Insert(new WorkOrder
            {
                ClientId = clientId,
                CarId = carId,
                MasterId = masterId,
                Status = OrderStatus.New,
                CreatedAt = DateTime.Now
            });
            return OperationResult.Ok($"Заказ № {id} создан.", id);
        }

        public OperationResult AssignMaster(int orderId, int? masterId)
        {
            var denied = AccessControl.Check(_user, Permission.EditOrders);
            if (denied != null) return OperationResult.Fail(denied);

            var order = _orders.GetById(orderId);
            if (order == null) return OperationResult.Fail("Заказ не найден.");
            if (IsClosed(order.Status)) return OperationResult.Fail("Заказ закрыт — изменение невозможно.");

            var masterError = ValidateMaster(masterId);
            if (masterError != null) return OperationResult.Fail(masterError);

            _orders.UpdateMaster(orderId, masterId);
            return OperationResult.Ok("Мастер назначен.", orderId);
        }

        private string ValidateMaster(int? masterId)
        {
            if (!masterId.HasValue) return null;
            var master = _users.GetById(masterId.Value);
            if (master == null || master.RoleName != Roles.Mechanic || !master.IsActive)
                return "Ответственным можно назначить только активного автомеханика.";
            return null;
        }

        // =====================================================================
        //  Добавление позиции в заказ (п. 5.2 методички)
        // =====================================================================

        /// <summary>
        /// Вариант из методички: возвращает текст сообщения для пользователя.
        /// </summary>
        public string AddItemToOrder(int orderId, string itemType, int itemId, int quantity)
            => AddItem(orderId, itemType, itemId, quantity).Message;

        /// <summary>
        /// Добавляет услугу или запчасть в заказ. Всё выполняется в одной транзакции:
        /// проверка остатка → списание со склада → вставка строки с зафиксированной ценой → пересчёт суммы.
        /// </summary>
        public OperationResult AddItem(int orderId, string itemType, int itemId, int quantity)
        {
            if (quantity <= 0)
                return OperationResult.Fail("Количество должно быть больше нуля.");

            var denied = AccessControl.Check(_user, Permission.EditOrders);
            if (denied != null) return OperationResult.Fail(denied);

            using var conn = Db.Open(_connectionString);
            using var transaction = conn.BeginTransaction();

            try
            {
                string status = GetStatus(conn, transaction, orderId);
                if (status == null) return OperationResult.Fail("Заказ не найден.");
                if (IsClosed(status)) return OperationResult.Fail("Заказ закрыт — добавление позиций невозможно.");

                decimal unitPrice;

                if (itemType == "Part")
                {
                    using (var check = new SQLiteCommand(
                        "SELECT Price, StockQuantity FROM Parts WHERE PartId = @id",
                        conn, transaction))
                    {
                        check.Parameters.AddWithValue("@id", itemId);
                        using var reader = check.ExecuteReader();
                        if (!reader.Read())
                            return OperationResult.Fail("Запчасть не найдена.");

                        int stock = Convert.ToInt32(reader["StockQuantity"]);
                        if (stock < quantity)
                            return OperationResult.Fail($"Недостаточно запчастей на складе (в наличии {stock} шт.).");
                        unitPrice = Convert.ToDecimal(reader["Price"]);
                    }

                    using var upd = new SQLiteCommand(
                        "UPDATE Parts SET StockQuantity = StockQuantity - @q WHERE PartId = @id",
                        conn, transaction);
                    upd.Parameters.AddWithValue("@q", quantity);
                    upd.Parameters.AddWithValue("@id", itemId);
                    upd.ExecuteNonQuery();
                }
                else if (itemType == "Service")
                {
                    using var check = new SQLiteCommand(
                        "SELECT Price FROM Services WHERE ServiceId = @id",
                        conn, transaction);
                    check.Parameters.AddWithValue("@id", itemId);
                    var res = check.ExecuteScalar();
                    if (res == null) return OperationResult.Fail("Услуга не найдена.");
                    unitPrice = Convert.ToDecimal(res);
                }
                else return OperationResult.Fail("Неизвестный тип позиции.");

                int newItemId;
                using (var ins = new SQLiteCommand(
                    @"INSERT INTO OrderItems (OrderId, ItemType, ServiceId, PartId, Quantity, UnitPrice)
                      VALUES (@oid, @type, @sid, @pid, @q, @price);
                      SELECT last_insert_rowid();", conn, transaction))
                {
                    ins.Parameters.AddWithValue("@oid", orderId);
                    ins.Parameters.AddWithValue("@type", itemType);
                    ins.Parameters.AddWithValue("@sid", itemType == "Service" ? itemId : (object)DBNull.Value);
                    ins.Parameters.AddWithValue("@pid", itemType == "Part" ? itemId : (object)DBNull.Value);
                    ins.Parameters.AddWithValue("@q", quantity);
                    ins.Parameters.AddWithValue("@price", unitPrice);
                    newItemId = Convert.ToInt32(ins.ExecuteScalar());
                }

                RecalculateTotal(conn, transaction, orderId);

                transaction.Commit();
                return OperationResult.Ok("Позиция добавлена в заказ.", newItemId);
            }
            catch (Exception ex)
            {
                transaction.Rollback();
                return OperationResult.Fail($"Ошибка: {ex.Message}");
            }
        }

        // =====================================================================
        //  Удаление позиции из заказа
        // =====================================================================

        /// <summary>Удаляет строку заказа, возвращает запчасти на склад и пересчитывает сумму.</summary>
        public OperationResult RemoveItem(int itemId)
        {
            var denied = AccessControl.Check(_user, Permission.EditOrders);
            if (denied != null) return OperationResult.Fail(denied);

            using var conn = Db.Open(_connectionString);
            using var transaction = conn.BeginTransaction();
            try
            {
                int orderId, quantity;
                string itemType;
                int? partId;
                using (var get = new SQLiteCommand(
                    "SELECT OrderId, ItemType, PartId, Quantity FROM OrderItems WHERE ItemId = @id",
                    conn, transaction))
                {
                    get.Parameters.AddWithValue("@id", itemId);
                    using var r = get.ExecuteReader();
                    if (!r.Read()) return OperationResult.Fail("Позиция не найдена.");
                    orderId = Convert.ToInt32(r["OrderId"]);
                    itemType = r["ItemType"].ToString();
                    partId = Db.ToNullableInt(r["PartId"]);
                    quantity = Convert.ToInt32(r["Quantity"]);
                }

                if (IsClosed(GetStatus(conn, transaction, orderId)))
                    return OperationResult.Fail("Заказ закрыт — удаление позиций невозможно.");

                if (itemType == "Part" && partId.HasValue)
                {
                    using var ret = new SQLiteCommand(
                        "UPDATE Parts SET StockQuantity = StockQuantity + @q WHERE PartId = @id",
                        conn, transaction);
                    ret.Parameters.AddWithValue("@q", quantity);
                    ret.Parameters.AddWithValue("@id", partId.Value);
                    ret.ExecuteNonQuery();
                }

                using (var del = new SQLiteCommand("DELETE FROM OrderItems WHERE ItemId = @id", conn, transaction))
                {
                    del.Parameters.AddWithValue("@id", itemId);
                    del.ExecuteNonQuery();
                }

                RecalculateTotal(conn, transaction, orderId);
                transaction.Commit();
                return OperationResult.Ok("Позиция удалена из заказа.", orderId);
            }
            catch (Exception ex)
            {
                transaction.Rollback();
                return OperationResult.Fail($"Ошибка: {ex.Message}");
            }
        }

        // =====================================================================
        //  Смена статуса, закрытие, отмена
        // =====================================================================

        /// <summary>
        /// Переводит заказ в новый статус. Допустимые переходы:
        /// New → InProgress → Done; New/InProgress → Cancelled.
        /// Автомеханик может менять статус только своих заказов и только на «В работе» / «Выполнен».
        /// </summary>
        public OperationResult ChangeStatus(int orderId, string newStatus)
        {
            if (_user == null) return OperationResult.Fail("Доступ запрещён: пользователь не авторизован.");
            if (!OrderStatus.All.Contains(newStatus)) return OperationResult.Fail("Неизвестный статус.");

            var order = _orders.GetById(orderId);
            if (order == null) return OperationResult.Fail("Заказ не найден.");

            // --- проверка прав ---
            bool canEdit = AccessControl.HasPermission(_user, Permission.EditOrders);
            if (!canEdit)
            {
                if (!AccessControl.HasPermission(_user, Permission.CompleteWork))
                    return OperationResult.Fail(AccessControl.Check(_user, Permission.CompleteWork));
                if (order.MasterId != _user.UserId)
                    return OperationResult.Fail("Доступ запрещён: заказ назначен другому мастеру.");
                if (newStatus == OrderStatus.Cancelled || newStatus == OrderStatus.New)
                    return OperationResult.Fail("Доступ запрещён: автомеханик не может отменять заказы.");
            }

            // --- проверка перехода ---
            if (order.Status == newStatus) return OperationResult.Fail("Заказ уже находится в этом статусе.");
            if (IsClosed(order.Status)) return OperationResult.Fail("Заказ закрыт — изменение статуса невозможно.");
            if (newStatus == OrderStatus.New) return OperationResult.Fail("Нельзя вернуть заказ в статус «Новый».");

            var items = _orders.GetItems(orderId);
            if (newStatus == OrderStatus.Done && items.Count == 0)
                return OperationResult.Fail("Нельзя закрыть пустой заказ — добавьте работы или запчасти.");

            if (newStatus == OrderStatus.Cancelled)
                return CancelOrderInternal(orderId);

            DateTime? closedAt = newStatus == OrderStatus.Done ? DateTime.Now : null;
            _orders.UpdateStatus(orderId, newStatus, closedAt);
            return OperationResult.Ok($"Статус заказа № {orderId}: «{OrderStatus.ToRussian(newStatus)}».", orderId);
        }

        /// <summary>Закрытие заказа (статус «Выполнен»).</summary>
        public OperationResult CloseOrder(int orderId) => ChangeStatus(orderId, OrderStatus.Done);

        /// <summary>Отмена заказа: запчасти возвращаются на склад.</summary>
        public OperationResult CancelOrder(int orderId) => ChangeStatus(orderId, OrderStatus.Cancelled);

        private OperationResult CancelOrderInternal(int orderId)
        {
            using var conn = Db.Open(_connectionString);
            using var transaction = conn.BeginTransaction();
            try
            {
                using (var ret = new SQLiteCommand(@"
                    UPDATE Parts SET StockQuantity = StockQuantity +
                        (SELECT COALESCE(SUM(i.Quantity), 0) FROM OrderItems i
                         WHERE i.OrderId = @oid AND i.PartId = Parts.PartId)
                    WHERE PartId IN (SELECT PartId FROM OrderItems WHERE OrderId = @oid AND PartId IS NOT NULL)",
                    conn, transaction))
                {
                    ret.Parameters.AddWithValue("@oid", orderId);
                    ret.ExecuteNonQuery();
                }
                using (var upd = new SQLiteCommand(
                    "UPDATE WorkOrders SET Status = 'Cancelled', ClosedAt = @c WHERE OrderId = @oid",
                    conn, transaction))
                {
                    upd.Parameters.AddWithValue("@c", Db.FormatDate(DateTime.Now));
                    upd.Parameters.AddWithValue("@oid", orderId);
                    upd.ExecuteNonQuery();
                }
                transaction.Commit();
                return OperationResult.Ok($"Заказ № {orderId} отменён, запчасти возвращены на склад.", orderId);
            }
            catch (Exception ex)
            {
                transaction.Rollback();
                return OperationResult.Fail($"Ошибка: {ex.Message}");
            }
        }

        // =====================================================================
        //  Чтение
        // =====================================================================

        /// <summary>
        /// Список заказов. Автомеханик видит только назначенные ему заказы и без сумм.
        /// </summary>
        public List<WorkOrder> GetOrders(string status = null)
        {
            if (_user == null) throw new UnauthorizedAccessException("Пользователь не авторизован.");

            List<WorkOrder> list;
            if (AccessControl.HasPermission(_user, Permission.ViewAllOrders))
                list = _orders.GetAll(status);
            else if (AccessControl.HasPermission(_user, Permission.CompleteWork))
                list = _orders.GetAll(status, masterId: _user.UserId);
            else
                throw new UnauthorizedAccessException("Доступ запрещён.");

            if (!AccessControl.HasPermission(_user, Permission.ViewReports))
                list.ForEach(o => o.TotalAmount = 0); // механик не видит финансы
            return list;
        }

        public WorkOrder GetOrder(int orderId)
        {
            var order = _orders.GetById(orderId);
            if (order == null) return null;
            EnsureCanView(order);
            if (!AccessControl.HasPermission(_user, Permission.ViewReports))
                order.TotalAmount = 0;
            return order;
        }

        public List<OrderItem> GetOrderItems(int orderId)
        {
            var order = _orders.GetById(orderId);
            if (order == null) return new List<OrderItem>();
            EnsureCanView(order);
            var items = _orders.GetItems(orderId);
            if (!AccessControl.HasPermission(_user, Permission.ViewReports))
                items.ForEach(i => i.UnitPrice = 0);
            return items;
        }

        private void EnsureCanView(WorkOrder order)
        {
            if (_user == null) throw new UnauthorizedAccessException("Пользователь не авторизован.");
            if (AccessControl.HasPermission(_user, Permission.ViewAllOrders)) return;
            if (AccessControl.HasPermission(_user, Permission.CompleteWork) && order.MasterId == _user.UserId) return;
            throw new UnauthorizedAccessException("Доступ запрещён: заказ назначен другому мастеру.");
        }

        // =====================================================================
        //  Вспомогательные методы
        // =====================================================================

        public static bool IsClosed(string status) =>
            status == OrderStatus.Done || status == OrderStatus.Cancelled;

        private static string GetStatus(SQLiteConnection conn, SQLiteTransaction tx, int orderId)
        {
            using var cmd = new SQLiteCommand("SELECT Status FROM WorkOrders WHERE OrderId = @id", conn, tx);
            cmd.Parameters.AddWithValue("@id", orderId);
            return cmd.ExecuteScalar() as string;
        }

        private static void RecalculateTotal(SQLiteConnection conn, SQLiteTransaction tx, int orderId)
        {
            using var recalc = new SQLiteCommand(
                @"UPDATE WorkOrders SET TotalAmount =
                    (SELECT COALESCE(SUM(Quantity * UnitPrice), 0)
                     FROM OrderItems WHERE OrderId = @oid)
                  WHERE OrderId = @oid", conn, tx);
            recalc.Parameters.AddWithValue("@oid", orderId);
            recalc.ExecuteNonQuery();
        }
    }
}
