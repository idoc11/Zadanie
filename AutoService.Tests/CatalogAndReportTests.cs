using AutoService.BusinessLogic.Services;
using AutoService.DataAccess.Models;
using ClosedXML.Excel;
using NUnit.Framework;

namespace AutoService.Tests
{
    /// <summary>Справочники, предупреждение о низком остатке, отчёты и экспорт в Excel.</summary>
    [TestFixture]
    public class CatalogAndReportTests
    {
        private TestDatabase _db;

        [SetUp]
        public void Setup() => _db = new TestDatabase();

        [TearDown]
        public void TearDown() => _db.Dispose();

        [Test]
        public void GetLowStockParts_ReturnsOnlyPartsBelowThreshold()
        {
            var catalog = new CatalogService(_db.ConnectionString, _db.Admin);

            var low = catalog.GetLowStockParts(threshold: 5);

            Assert.That(low, Has.Count.EqualTo(1));
            Assert.That(low[0], Is.EqualTo("Колодки тормозные (арт. BRK-01) — остаток 3 шт."));
        }

        [Test]
        public void GetLowStockParts_AfterWriteOff_PartAppearsInWarning()
        {
            // фильтр: остаток 10 → после списания 6 шт. станет 4 (ниже порога 5)
            new OrderService(_db.ConnectionString, _db.Manager).AddItem(1, "Part", TestDatabase.Part2Id, 6);

            var low = new CatalogService(_db.ConnectionString, _db.Admin).GetLowStockParts(5);

            Assert.That(low, Has.Count.EqualTo(2));
            Assert.That(low, Has.Some.Contains("Фильтр масляный"));
        }

        [Test]
        public void SavePart_NegativeStockOrZeroPrice_IsRejected()
        {
            var catalog = new CatalogService(_db.ConnectionString, _db.Admin);

            Assert.That(catalog.SavePart(new Part { Name = "Деталь", Article = "D-1", Price = 0, StockQuantity = 1 }).Success, Is.False);
            Assert.That(catalog.SavePart(new Part { Name = "Деталь", Article = "D-1", Price = 10, StockQuantity = -1 }).Success, Is.False);
            Assert.That(catalog.SavePart(new Part { Name = "Деталь", Article = "D-1", Price = 10, StockQuantity = 1 }).Success, Is.True);
        }

        [Test]
        public void DeleteService_UsedInOrder_IsRejected()
        {
            new OrderService(_db.ConnectionString, _db.Manager).AddItem(1, "Service", TestDatabase.ServiceId, 1);

            var result = new CatalogService(_db.ConnectionString, _db.Admin).DeleteService(TestDatabase.ServiceId);

            Assert.That(result.Success, Is.False);
            Assert.That(result.Message, Does.Contain("используется"));
        }

        [Test]
        public void OrdersReport_ContainsOrderWithTotal_AndSummaryIsCorrect()
        {
            var orders = new OrderService(_db.ConnectionString, _db.Manager);
            orders.AddItem(1, "Service", TestDatabase.ServiceId, 2); // 2000
            orders.CloseOrder(1);

            var reports = new ReportService(_db.ConnectionString, _db.Manager);
            var table = reports.GetOrdersReport(DateTime.Today.AddDays(-1), DateTime.Today);
            var summary = ReportService.Summarize(table);

            Assert.That(table.Rows, Has.Count.EqualTo(1));
            Assert.That(table.Rows[0]["Статус"], Is.EqualTo("Выполнен"));
            Assert.That(summary.DoneOrders, Is.EqualTo(1));
            Assert.That(summary.Revenue, Is.EqualTo(2000m));
        }

        [Test]
        public void ExportOrdersReport_CreatesXlsxWithHeaderAndRows()
        {
            new OrderService(_db.ConnectionString, _db.Manager).AddItem(1, "Service", TestDatabase.ServiceId, 1);
            var reports = new ReportService(_db.ConnectionString, _db.Manager);
            var table = reports.GetOrdersReport(DateTime.Today, DateTime.Today);
            string path = Path.Combine(Path.GetTempPath(), $"report_{Guid.NewGuid():N}.xlsx");

            try
            {
                reports.ExportOrdersReport(table, path);

                Assert.That(File.Exists(path), Is.True);
                using var wb = new XLWorkbook(path);
                var ws = wb.Worksheet("Заказы");
                Assert.That(ws.Cell(1, 1).GetString(), Is.EqualTo("№ заказа"));
                Assert.That(ws.Cell(1, 1).Style.Font.Bold, Is.True);
                Assert.That(ws.Cell(2, 3).GetString(), Is.EqualTo("Тестов Тест Тестович"));
                Assert.That(ws.LastRowUsed().RowNumber(), Is.EqualTo(2));
                // сумма записана числом, а не текстом
                Assert.That(ws.Cell(2, 8).DataType, Is.EqualTo(XLDataType.Number));
                Assert.That(ws.Cell(2, 8).GetDouble(), Is.EqualTo(1000d));
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }
    }
}
