using AutoService.BusinessLogic.Models;
using AutoService.DataAccess.Models;
using AutoService.DataAccess.Repositories;

namespace AutoService.BusinessLogic.Services
{
    /// <summary>Справочники услуг и запчастей + контроль складских остатков.</summary>
    public class CatalogService
    {
        public const int DefaultLowStockThreshold = 5;

        private readonly ServiceRepository _services;
        private readonly PartRepository _parts;
        private readonly UserContext _user;

        public CatalogService(string connectionString, UserContext user)
        {
            _services = new ServiceRepository(connectionString);
            _parts = new PartRepository(connectionString);
            _user = user;
        }

        public CatalogService(string connectionString) : this(connectionString, Session.Current) { }

        // ---------- Услуги ----------

        public List<ServiceItem> GetServices()
        {
            AccessControl.Demand(_user, Permission.ViewCatalogs);
            return _services.GetAll();
        }

        public OperationResult SaveService(ServiceItem s)
        {
            var denied = AccessControl.Check(_user, Permission.ManageCatalogs);
            if (denied != null) return OperationResult.Fail(denied);

            if (s == null || string.IsNullOrWhiteSpace(s.Name)) return OperationResult.Fail("Укажите название услуги.");
            if (s.Price <= 0) return OperationResult.Fail("Цена услуги должна быть больше нуля.");
            if (s.DurationMinutes <= 0) return OperationResult.Fail("Длительность должна быть больше нуля.");
            s.Name = s.Name.Trim();

            if (s.ServiceId == 0)
                return OperationResult.Ok("Услуга добавлена.", _services.Insert(s));
            if (_services.GetById(s.ServiceId) == null) return OperationResult.Fail("Услуга не найдена.");
            _services.Update(s);
            return OperationResult.Ok("Услуга сохранена.", s.ServiceId);
        }

        public OperationResult DeleteService(int serviceId)
        {
            var denied = AccessControl.Check(_user, Permission.ManageCatalogs);
            if (denied != null) return OperationResult.Fail(denied);
            if (_services.GetById(serviceId) == null) return OperationResult.Fail("Услуга не найдена.");
            if (_services.IsUsedInOrders(serviceId))
                return OperationResult.Fail("Услуга используется в заказах — удаление невозможно.");
            _services.Delete(serviceId);
            return OperationResult.Ok("Услуга удалена.", serviceId);
        }

        // ---------- Запчасти ----------

        public List<Part> GetParts()
        {
            AccessControl.Demand(_user, Permission.ViewCatalogs);
            return _parts.GetAll();
        }

        public OperationResult SavePart(Part p)
        {
            var denied = AccessControl.Check(_user, Permission.ManageCatalogs);
            if (denied != null) return OperationResult.Fail(denied);

            if (p == null || string.IsNullOrWhiteSpace(p.Name)) return OperationResult.Fail("Укажите наименование запчасти.");
            if (string.IsNullOrWhiteSpace(p.Article)) return OperationResult.Fail("Укажите артикул.");
            if (p.Price <= 0) return OperationResult.Fail("Цена запчасти должна быть больше нуля.");
            if (p.StockQuantity < 0) return OperationResult.Fail("Остаток не может быть отрицательным.");
            p.Name = p.Name.Trim();
            p.Article = p.Article.Trim().ToUpperInvariant();
            if (_parts.ArticleExists(p.Article, p.PartId))
                return OperationResult.Fail("Запчасть с таким артикулом уже есть.");

            if (p.PartId == 0)
                return OperationResult.Ok("Запчасть добавлена.", _parts.Insert(p));
            if (_parts.GetById(p.PartId) == null) return OperationResult.Fail("Запчасть не найдена.");
            _parts.Update(p);
            return OperationResult.Ok("Запчасть сохранена.", p.PartId);
        }

        public OperationResult DeletePart(int partId)
        {
            var denied = AccessControl.Check(_user, Permission.ManageCatalogs);
            if (denied != null) return OperationResult.Fail(denied);
            if (_parts.GetById(partId) == null) return OperationResult.Fail("Запчасть не найдена.");
            if (_parts.IsUsedInOrders(partId))
                return OperationResult.Fail("Запчасть используется в заказах — удаление невозможно.");
            _parts.Delete(partId);
            return OperationResult.Ok("Запчасть удалена.", partId);
        }

        /// <summary>
        /// Предупреждение о низком остатке запчастей (п. 5.4 методички).
        /// Возвращает строки вида «Колодки (арт. BRK-PAD-F) — остаток 4 шт.».
        /// </summary>
        public List<string> GetLowStockParts(int threshold = DefaultLowStockThreshold)
        {
            return _parts.GetLowStock(threshold)
                .Select(p => $"{p.Name} (арт. {p.Article}) — остаток {p.StockQuantity} шт.")
                .ToList();
        }
    }
}
