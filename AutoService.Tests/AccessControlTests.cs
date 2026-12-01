using AutoService.BusinessLogic.Models;
using AutoService.BusinessLogic.Services;
using AutoService.DataAccess.Models;
using NUnit.Framework;

namespace AutoService.Tests
{
    /// <summary>
    /// Проверка прав доступа в сервисах (а не только в UI) — RBAC: Admin / Manager / Mechanic.
    /// </summary>
    [TestFixture]
    public class AccessControlTests
    {
        private TestDatabase _db;

        [SetUp]
        public void Setup() => _db = new TestDatabase();

        [TearDown]
        public void TearDown() => _db.Dispose();

        [TestCase(Roles.Admin, Permission.ManageUsers, true)]
        [TestCase(Roles.Admin, Permission.ManageCatalogs, true)]
        [TestCase(Roles.Manager, Permission.EditOrders, true)]
        [TestCase(Roles.Manager, Permission.ViewReports, true)]
        [TestCase(Roles.Manager, Permission.ManageUsers, false)]
        [TestCase(Roles.Manager, Permission.ManageCatalogs, false)]
        [TestCase(Roles.Mechanic, Permission.CompleteWork, true)]
        [TestCase(Roles.Mechanic, Permission.EditOrders, false)]
        [TestCase(Roles.Mechanic, Permission.ViewReports, false)]
        [TestCase(Roles.Mechanic, Permission.ViewCatalogs, false)]
        public void PermissionMatrix_MatchesRoles(string role, Permission permission, bool expected)
        {
            Assert.That(AccessControl.HasPermission(role, permission), Is.EqualTo(expected));
        }

        [Test]
        public void Mechanic_CannotAddItemsToOrder()
        {
            var service = new OrderService(_db.ConnectionString, _db.Mechanic);

            string result = service.AddItemToOrder(1, "Service", 1, 1);

            Assert.That(result, Does.Contain("Доступ запрещён"));
            Assert.That(_db.OrderItemsCount(1), Is.EqualTo(0));
        }

        [Test]
        public void NotAuthenticatedUser_CannotAddItems()
        {
            Session.Clear();
            var service = new OrderService(_db.ConnectionString); // конструктор из методички → берёт Session

            string result = service.AddItemToOrder(1, "Service", 1, 1);

            Assert.That(result, Does.Contain("не авторизован"));
        }

        [Test]
        public void Mechanic_CannotOpenReports()
        {
            var reports = new ReportService(_db.ConnectionString, _db.Mechanic);
            Assert.Throws<UnauthorizedAccessException>(() =>
                reports.GetOrdersReport(DateTime.Today.AddDays(-30), DateTime.Today));
        }

        [Test]
        public void Manager_CannotCreateUsers()
        {
            var auth = new AuthService(_db.ConnectionString);
            var result = auth.CreateUser(_db.Manager, "hacker", "123456", "Взломщик", Roles.Admin);

            Assert.That(result.Success, Is.False);
            Assert.That(result.Message, Does.Contain("Доступ запрещён"));
        }

        [Test]
        public void Manager_CannotEditPartsCatalog()
        {
            var catalog = new CatalogService(_db.ConnectionString, _db.Manager);
            var result = catalog.SavePart(new Part { Name = "Деталь", Article = "X-1", Price = 100, StockQuantity = 1 });
            Assert.That(result.Success, Is.False);
            Assert.That(result.Message, Does.Contain("Доступ запрещён"));
        }

        [Test]
        public void Mechanic_SeesOnlyAssignedOrders_WithoutAmounts()
        {
            var manager = new OrderService(_db.ConnectionString, _db.Manager);
            manager.AddItem(1, "Service", 1, 1);                                     // заказ 1 — механику 1
            manager.CreateOrder(TestDatabase.ClientId, TestDatabase.CarId, _db.OtherMechanic.UserId); // заказ 2 — механику 2

            var orders = new OrderService(_db.ConnectionString, _db.Mechanic).GetOrders();

            Assert.That(orders, Has.Count.EqualTo(1));
            Assert.That(orders[0].OrderId, Is.EqualTo(1));
            Assert.That(orders[0].TotalAmount, Is.EqualTo(0m), "механик не видит финансы");
        }

        [Test]
        public void Mechanic_CanCompleteOnlyOwnOrder()
        {
            var manager = new OrderService(_db.ConnectionString, _db.Manager);
            manager.AddItem(1, "Service", 1, 1);

            var other = new OrderService(_db.ConnectionString, _db.OtherMechanic).ChangeStatus(1, OrderStatus.InProgress);
            Assert.That(other.Success, Is.False, "чужой заказ менять нельзя");

            var mechanic = new OrderService(_db.ConnectionString, _db.Mechanic);
            Assert.That(mechanic.ChangeStatus(1, OrderStatus.InProgress).Success, Is.True);
            Assert.That(mechanic.CloseOrder(1).Success, Is.True);
            Assert.That(_db.OrderStatusOf(1), Is.EqualTo(OrderStatus.Done));
        }

        [Test]
        public void Mechanic_CannotCancelOrder()
        {
            var result = new OrderService(_db.ConnectionString, _db.Mechanic).CancelOrder(1);
            Assert.That(result.Success, Is.False);
            Assert.That(_db.OrderStatusOf(1), Is.EqualTo(OrderStatus.New));
        }
    }
}
