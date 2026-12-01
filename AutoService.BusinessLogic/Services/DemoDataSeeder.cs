using AutoService.BusinessLogic.Models;
using AutoService.DataAccess.Models;
using AutoService.DataAccess.Repositories;

namespace AutoService.BusinessLogic.Services
{
    /// <summary>
    /// Заполняет пустую базу демонстрационными данными: пользователи, клиенты, автомобили, заказы.
    /// Вызывается при первом запуске приложения.
    /// </summary>
    public static class DemoDataSeeder
    {
        public static void Seed(string connectionString)
        {
            var auth = new AuthService(connectionString);
            auth.EnsureDefaultUsers();

            var clientsRepo = new ClientRepository(connectionString);
            if (clientsRepo.GetAll().Count > 0) return; // данные уже есть

            var admin = new UserRepository(connectionString).GetByLogin("admin");
            var ctx = new UserContext(admin.UserId, admin.FullName, Roles.Admin);
            var clients = new ClientService(connectionString, ctx);
            var orders = new OrderService(connectionString, ctx);
            var mechanics = auth.GetMechanics();

            int c1 = clients.SaveClient(new Client { FullName = "Смирнов Алексей Петрович", Phone = "+7 (912) 345-67-89", Email = "smirnov@mail.ru" }).Id;
            int c2 = clients.SaveClient(new Client { FullName = "Волкова Мария Игоревна", Phone = "+7 (905) 111-22-33", Email = "volkova@yandex.ru" }).Id;
            int c3 = clients.SaveClient(new Client { FullName = "Козлов Дмитрий Андреевич", Phone = "89031234567" }).Id;

            int car1 = clients.SaveCar(new Car { ClientId = c1, Brand = "Toyota", Model = "Camry", LicensePlate = "А123ВС77", VIN = "JTNB11HK103456789" }).Id;
            int car2 = clients.SaveCar(new Car { ClientId = c2, Brand = "Kia", Model = "Rio", LicensePlate = "К456МН199" }).Id;
            int car3 = clients.SaveCar(new Car { ClientId = c3, Brand = "Lada", Model = "Vesta", LicensePlate = "О789РТ50", VIN = "XTAGFL110KY123456" }).Id;
            clients.SaveCar(new Car { ClientId = c1, Brand = "Skoda", Model = "Octavia", LicensePlate = "Е321КХ77" });

            // Заказ 1 — выполнен (ТО)
            int o1 = orders.CreateOrder(c1, car1, mechanics[0].UserId).Id;
            orders.AddItem(o1, "Service", 1, 1);
            orders.AddItem(o1, "Part", 1, 1);
            orders.AddItem(o1, "Part", 2, 1);
            orders.ChangeStatus(o1, OrderStatus.InProgress);
            orders.CloseOrder(o1);

            // Заказ 2 — в работе (тормоза)
            int o2 = orders.CreateOrder(c2, car2, mechanics[^1].UserId).Id;
            orders.AddItem(o2, "Service", 2, 1);
            orders.AddItem(o2, "Service", 3, 1);
            orders.AddItem(o2, "Part", 4, 1);
            orders.ChangeStatus(o2, OrderStatus.InProgress);

            // Заказ 3 — новый
            int o3 = orders.CreateOrder(c3, car3, mechanics[0].UserId).Id;
            orders.AddItem(o3, "Service", 5, 1);
        }
    }
}
