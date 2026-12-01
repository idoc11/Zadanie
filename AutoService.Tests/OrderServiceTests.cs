using AutoService.BusinessLogic.Models;
using AutoService.BusinessLogic.Services;
using AutoService.DataAccess.Models;
using NUnit.Framework;

namespace AutoService.Tests
{
    /// <summary>
    /// Тесты OrderService (раздел 6 методички): добавление позиций, списание со склада,
    /// пересчёт итоговой суммы, удаление позиций, закрытие и отмена заказа.
    /// </summary>
    [TestFixture]
    public class OrderServiceTests
    {
        private TestDatabase _db;
        private OrderService _service;

        [SetUp]
        public void Setup()
        {
            // Схема + тестовые данные: Part с остатком 3, Service с ценой 1000, пустой заказ № 1
            _db = new TestDatabase();
            _service = new OrderService(_db.ConnectionString, _db.Manager);
        }

        [TearDown]
        public void TearDown() => _db.Dispose();

        // ---------- Тесты из методички ----------

        [Test]
        public void AddItem_ZeroQuantity_ReturnsError()
        {
            string result = _service.AddItemToOrder(1, "Part", 1, 0);
            Assert.That(result, Does.Contain("больше нуля"));
        }

        [Test]
        public void AddItem_PartOutOfStock_ReturnsInsufficientError()
        {
            // в наличии 3, запрашиваем 10
            string result = _service.AddItemToOrder(1, "Part", 1, 10);

            Assert.That(result, Does.Contain("Недостаточно"));
            Assert.That(_db.PartStockOf(TestDatabase.PartId), Is.EqualTo(3), "остаток не должен измениться");
            Assert.That(_db.OrderItemsCount(TestDatabase.OrderId), Is.EqualTo(0), "строка не должна добавиться");
        }

        [Test]
        public void AddItem_ValidService_RecalculatesTotal()
        {
            // Arrange: пустой заказ
            Assert.That(_db.OrderTotal(TestDatabase.OrderId), Is.EqualTo(0m));

            // Act
            string result = _service.AddItemToOrder(1, "Service", 1, 2);

            // Assert: TotalAmount = 2000
            Assert.That(result, Is.EqualTo("Позиция добавлена в заказ."));
            Assert.That(_db.OrderTotal(TestDatabase.OrderId), Is.EqualTo(2000m));
        }

        // ---------- Дополнительные тесты ----------

        [Test]
        public void AddItem_NegativeQuantity_ReturnsError()
        {
            var result = _service.AddItem(1, "Service", 1, -5);
            Assert.That(result.Success, Is.False);
            Assert.That(result.Message, Does.Contain("больше нуля"));
        }

        [Test]
        public void AddItem_Part_DecreasesStock()
        {
            var result = _service.AddItem(1, "Part", TestDatabase.PartId, 2);

            Assert.That(result.Success, Is.True, result.Message);
            Assert.That(_db.PartStockOf(TestDatabase.PartId), Is.EqualTo(1)); // 3 - 2
            Assert.That(_db.OrderTotal(1), Is.EqualTo(2 * TestDatabase.PartPrice));
        }

        [Test]
        public void AddItem_SeveralPositions_StockAndTotalAreCorrect()
        {
            // корректность списания запчастей при добавлении нескольких позиций
            _service.AddItem(1, "Part", TestDatabase.PartId, 1);   // 2500, остаток 3 → 2
            _service.AddItem(1, "Part", TestDatabase.PartId, 2);   // 5000, остаток 2 → 0
            _service.AddItem(1, "Part", TestDatabase.Part2Id, 4);  // 2000, остаток 10 → 6
            _service.AddItem(1, "Service", TestDatabase.ServiceId, 1); // 1000

            Assert.That(_db.PartStockOf(TestDatabase.PartId), Is.EqualTo(0));
            Assert.That(_db.PartStockOf(TestDatabase.Part2Id), Is.EqualTo(6));
            Assert.That(_db.OrderItemsCount(1), Is.EqualTo(4));
            Assert.That(_db.OrderTotal(1), Is.EqualTo(10500m));

            // склад пуст — следующая попытка списания отклоняется
            var fail = _service.AddItem(1, "Part", TestDatabase.PartId, 1);
            Assert.That(fail.Success, Is.False);
            Assert.That(fail.Message, Does.Contain("Недостаточно"));
            Assert.That(_db.PartStockOf(TestDatabase.PartId), Is.EqualTo(0));
        }

        [Test]
        public void AddItem_UnknownItemType_ReturnsError()
        {
            string result = _service.AddItemToOrder(1, "Wheel", 1, 1);
            Assert.That(result, Does.Contain("Неизвестный тип"));
        }

        [Test]
        public void AddItem_NonExistingPart_ReturnsNotFound()
        {
            string result = _service.AddItemToOrder(1, "Part", 999, 1);
            Assert.That(result, Does.Contain("не найдена"));
        }

        [Test]
        public void AddItem_PriceIsFixedAtMomentOfAdding()
        {
            _service.AddItem(1, "Service", TestDatabase.ServiceId, 1);

            // цена в справочнике выросла — в заказе должна остаться старая
            _db.Exec("UPDATE Services SET Price = 5000 WHERE ServiceId = 1");
            _service.AddItem(1, "Service", TestDatabase.Service2Id, 1);

            var items = _service.GetOrderItems(1);
            Assert.That(items[0].UnitPrice, Is.EqualTo(1000m));
            Assert.That(_db.OrderTotal(1), Is.EqualTo(2500m));
        }

        [Test]
        public void RemoveItem_RecalculatesTotal_AndReturnsPartToStock()
        {
            // пересчёт итоговой суммы при удалении позиции из заказа
            int serviceItem = _service.AddItem(1, "Service", TestDatabase.ServiceId, 1).Id; // 1000
            int partItem = _service.AddItem(1, "Part", TestDatabase.PartId, 2).Id;          // 5000
            Assert.That(_db.OrderTotal(1), Is.EqualTo(6000m));
            Assert.That(_db.PartStockOf(TestDatabase.PartId), Is.EqualTo(1));

            var result = _service.RemoveItem(partItem);

            Assert.That(result.Success, Is.True, result.Message);
            Assert.That(_db.OrderTotal(1), Is.EqualTo(1000m));
            Assert.That(_db.PartStockOf(TestDatabase.PartId), Is.EqualTo(3), "запчасти вернулись на склад");

            _service.RemoveItem(serviceItem);
            Assert.That(_db.OrderTotal(1), Is.EqualTo(0m));
        }

        [Test]
        public void CloseOrder_EmptyOrder_IsRejected()
        {
            var result = _service.CloseOrder(1);
            Assert.That(result.Success, Is.False);
            Assert.That(_db.OrderStatusOf(1), Is.EqualTo(OrderStatus.New));
        }

        [Test]
        public void CloseOrder_SetsDoneStatus_AndBlocksFurtherChanges()
        {
            _service.AddItem(1, "Service", TestDatabase.ServiceId, 1);

            var close = _service.CloseOrder(1);

            Assert.That(close.Success, Is.True, close.Message);
            Assert.That(_db.OrderStatusOf(1), Is.EqualTo(OrderStatus.Done));
            Assert.That(_db.Scalar("SELECT ClosedAt FROM WorkOrders WHERE OrderId = 1"), Is.Not.EqualTo(DBNull.Value));

            var add = _service.AddItem(1, "Service", TestDatabase.ServiceId, 1);
            Assert.That(add.Success, Is.False);
            Assert.That(add.Message, Does.Contain("закрыт"));
        }

        [Test]
        public void CancelOrder_ReturnsAllPartsToStock()
        {
            _service.AddItem(1, "Part", TestDatabase.PartId, 3);
            _service.AddItem(1, "Part", TestDatabase.Part2Id, 5);
            Assert.That(_db.PartStockOf(TestDatabase.PartId), Is.EqualTo(0));
            Assert.That(_db.PartStockOf(TestDatabase.Part2Id), Is.EqualTo(5));

            var result = _service.CancelOrder(1);

            Assert.That(result.Success, Is.True, result.Message);
            Assert.That(_db.OrderStatusOf(1), Is.EqualTo(OrderStatus.Cancelled));
            Assert.That(_db.PartStockOf(TestDatabase.PartId), Is.EqualTo(3));
            Assert.That(_db.PartStockOf(TestDatabase.Part2Id), Is.EqualTo(10));
        }

        [Test]
        public void CreateOrder_CarOfAnotherClient_IsRejected()
        {
            _db.Exec("INSERT INTO Clients (ClientId, FullName, Phone) VALUES (2, 'Другой Клиент', '89005554433')");

            var result = _service.CreateOrder(clientId: 2, carId: TestDatabase.CarId);

            Assert.That(result.Success, Is.False);
            Assert.That(result.Message, Does.Contain("не принадлежит"));
        }

        [Test]
        public void CreateOrder_Valid_CreatesNewOrderWithZeroTotal()
        {
            var result = _service.CreateOrder(TestDatabase.ClientId, TestDatabase.CarId, _db.Mechanic.UserId);

            Assert.That(result.Success, Is.True, result.Message);
            Assert.That(_db.OrderStatusOf(result.Id), Is.EqualTo(OrderStatus.New));
            Assert.That(_db.OrderTotal(result.Id), Is.EqualTo(0m));
        }
    }
}
