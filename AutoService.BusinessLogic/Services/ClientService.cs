using System.Text.RegularExpressions;
using AutoService.BusinessLogic.Models;
using AutoService.DataAccess.Models;
using AutoService.DataAccess.Repositories;

namespace AutoService.BusinessLogic.Services
{
    /// <summary>Работа с клиентами и их автомобилями (CRUD + валидация).</summary>
    public class ClientService
    {
        private readonly ClientRepository _repo;
        private readonly UserContext _user;

        public ClientService(string connectionString, UserContext user)
        {
            _repo = new ClientRepository(connectionString);
            _user = user;
        }

        /// <summary>Конструктор для UI: пользователь берётся из текущей сессии.</summary>
        public ClientService(string connectionString) : this(connectionString, Session.Current) { }

        // ---------- Валидация (вынесена в статические методы, чтобы её было удобно тестировать) ----------

        public static string ValidateClient(Client c)
        {
            if (c == null) return "Нет данных клиента.";
            if (string.IsNullOrWhiteSpace(c.FullName)) return "Поле «ФИО» обязательно для заполнения.";
            if (c.FullName.Trim().Length < 2) return "ФИО слишком короткое.";
            if (string.IsNullOrWhiteSpace(c.Phone)) return "Поле «Телефон» обязательно для заполнения.";

            string digits = Regex.Replace(c.Phone, @"[\s\-\(\)\+]", "");
            if (!Regex.IsMatch(digits, @"^\d{10,11}$"))
                return "Телефон должен содержать 10–11 цифр, например +7 (900) 123-45-67.";

            if (!string.IsNullOrWhiteSpace(c.Email) &&
                !Regex.IsMatch(c.Email.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
                return "Некорректный адрес e-mail.";
            return null;
        }

        public static string ValidateCar(Car car)
        {
            if (car == null) return "Нет данных автомобиля.";
            if (car.ClientId <= 0) return "Не выбран владелец автомобиля.";
            if (string.IsNullOrWhiteSpace(car.Brand)) return "Поле «Марка» обязательно для заполнения.";
            if (string.IsNullOrWhiteSpace(car.Model)) return "Поле «Модель» обязательно для заполнения.";
            if (string.IsNullOrWhiteSpace(car.LicensePlate)) return "Поле «Госномер» обязательно для заполнения.";
            if (car.LicensePlate.Trim().Length > 12) return "Госномер слишком длинный.";
            if (!string.IsNullOrWhiteSpace(car.VIN) &&
                !Regex.IsMatch(car.VIN.Trim().ToUpperInvariant(), @"^[A-HJ-NPR-Z0-9]{17}$"))
                return "VIN должен состоять из 17 символов (латинские буквы, кроме I, O, Q, и цифры).";
            return null;
        }

        // ---------- Клиенты ----------

        public List<Client> GetClients(string search = null)
        {
            AccessControl.Demand(_user, Permission.ManageClients);
            return _repo.GetAll(search);
        }

        public Client GetClient(int clientId)
        {
            AccessControl.Demand(_user, Permission.ManageClients);
            return _repo.GetById(clientId);
        }

        public OperationResult SaveClient(Client client)
        {
            var denied = AccessControl.Check(_user, Permission.ManageClients);
            if (denied != null) return OperationResult.Fail(denied);

            var error = ValidateClient(client);
            if (error != null) return OperationResult.Fail(error);

            client.FullName = client.FullName.Trim();
            client.Phone = client.Phone.Trim();
            client.Email = string.IsNullOrWhiteSpace(client.Email) ? null : client.Email.Trim();

            if (client.ClientId == 0)
            {
                int id = _repo.Insert(client);
                client.ClientId = id;
                return OperationResult.Ok("Клиент добавлен.", id);
            }
            if (_repo.GetById(client.ClientId) == null) return OperationResult.Fail("Клиент не найден.");
            _repo.Update(client);
            return OperationResult.Ok("Данные клиента сохранены.", client.ClientId);
        }

        public OperationResult DeleteClient(int clientId)
        {
            var denied = AccessControl.Check(_user, Permission.ManageClients);
            if (denied != null) return OperationResult.Fail(denied);

            if (_repo.GetById(clientId) == null) return OperationResult.Fail("Клиент не найден.");
            if (_repo.HasOrders(clientId))
                return OperationResult.Fail("Нельзя удалить клиента, по которому есть заказы.");
            if (_repo.HasCars(clientId))
                return OperationResult.Fail("Сначала удалите автомобили клиента.");
            _repo.Delete(clientId);
            return OperationResult.Ok("Клиент удалён.", clientId);
        }

        // ---------- Автомобили ----------

        public List<Car> GetCars(int clientId)
        {
            AccessControl.Demand(_user, Permission.ManageClients);
            return _repo.GetCarsByClient(clientId);
        }

        public OperationResult SaveCar(Car car)
        {
            var denied = AccessControl.Check(_user, Permission.ManageClients);
            if (denied != null) return OperationResult.Fail(denied);

            var error = ValidateCar(car);
            if (error != null) return OperationResult.Fail(error);
            if (_repo.GetById(car.ClientId) == null) return OperationResult.Fail("Владелец не найден.");

            car.Brand = car.Brand.Trim();
            car.Model = car.Model.Trim();
            car.LicensePlate = car.LicensePlate.Trim().ToUpperInvariant();
            car.VIN = string.IsNullOrWhiteSpace(car.VIN) ? null : car.VIN.Trim().ToUpperInvariant();

            if (_repo.LicensePlateExists(car.LicensePlate, car.CarId))
                return OperationResult.Fail("Автомобиль с таким госномером уже зарегистрирован.");

            if (car.CarId == 0)
            {
                int id = _repo.InsertCar(car);
                car.CarId = id;
                return OperationResult.Ok("Автомобиль добавлен.", id);
            }
            if (_repo.GetCarById(car.CarId) == null) return OperationResult.Fail("Автомобиль не найден.");
            _repo.UpdateCar(car);
            return OperationResult.Ok("Данные автомобиля сохранены.", car.CarId);
        }

        public OperationResult DeleteCar(int carId)
        {
            var denied = AccessControl.Check(_user, Permission.ManageClients);
            if (denied != null) return OperationResult.Fail(denied);

            if (_repo.GetCarById(carId) == null) return OperationResult.Fail("Автомобиль не найден.");
            if (_repo.CarHasOrders(carId))
                return OperationResult.Fail("Нельзя удалить автомобиль, по которому есть заказы.");
            _repo.DeleteCar(carId);
            return OperationResult.Ok("Автомобиль удалён.", carId);
        }
    }
}
