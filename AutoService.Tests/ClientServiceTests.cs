using AutoService.BusinessLogic.Services;
using AutoService.DataAccess.Models;
using NUnit.Framework;

namespace AutoService.Tests
{
    /// <summary>Валидация обязательных полей клиента и автомобиля + CRUD.</summary>
    [TestFixture]
    public class ClientServiceTests
    {
        private TestDatabase _db;
        private ClientService _service;

        [SetUp]
        public void Setup()
        {
            _db = new TestDatabase();
            _service = new ClientService(_db.ConnectionString, _db.Manager);
        }

        [TearDown]
        public void TearDown() => _db.Dispose();

        [TestCase("", "+79001234567", "ФИО")]
        [TestCase("   ", "+79001234567", "ФИО")]
        [TestCase("Иванов Иван", "", "Телефон")]
        [TestCase("Иванов Иван", "12345", "10–11 цифр")]
        public void ValidateClient_InvalidRequiredFields_ReturnsError(string name, string phone, string expected)
        {
            string error = ClientService.ValidateClient(new Client { FullName = name, Phone = phone });
            Assert.That(error, Does.Contain(expected));
        }

        [Test]
        public void ValidateClient_InvalidEmail_ReturnsError()
        {
            var client = new Client { FullName = "Иванов Иван", Phone = "+7 (900) 123-45-67", Email = "ivanov@" };
            Assert.That(ClientService.ValidateClient(client), Does.Contain("e-mail"));
        }

        [Test]
        public void ValidateClient_ValidData_ReturnsNull()
        {
            var client = new Client { FullName = "Иванов Иван", Phone = "+7 (900) 123-45-67", Email = "ivanov@mail.ru" };
            Assert.That(ClientService.ValidateClient(client), Is.Null);
        }

        [TestCase("", "Camry", "А123ВС77", null, "Марка")]
        [TestCase("Toyota", "", "А123ВС77", null, "Модель")]
        [TestCase("Toyota", "Camry", "", null, "Госномер")]
        [TestCase("Toyota", "Camry", "А123ВС77", "123", "VIN")]
        [TestCase("Toyota", "Camry", "А123ВС77", "JTNB11HK10345678O", "VIN")] // буква O запрещена
        public void ValidateCar_InvalidFields_ReturnsError(string brand, string model, string plate, string vin, string expected)
        {
            var car = new Car { ClientId = 1, Brand = brand, Model = model, LicensePlate = plate, VIN = vin };
            Assert.That(ClientService.ValidateCar(car), Does.Contain(expected));
        }

        [Test]
        public void SaveClient_Invalid_IsNotSavedToDatabase()
        {
            int before = Convert.ToInt32(_db.Scalar("SELECT COUNT(*) FROM Clients"));

            var result = _service.SaveClient(new Client { FullName = "", Phone = "" });

            Assert.That(result.Success, Is.False);
            Assert.That(Convert.ToInt32(_db.Scalar("SELECT COUNT(*) FROM Clients")), Is.EqualTo(before));
        }

        [Test]
        public void SaveCar_DuplicateLicensePlate_IsRejected()
        {
            // госномер А001АА77 уже есть в тестовой базе (ввод в нижнем регистре)
            var result = _service.SaveCar(new Car { ClientId = 1, Brand = "Kia", Model = "Rio", LicensePlate = "а001аа77" });

            Assert.That(result.Success, Is.False);
            Assert.That(result.Message, Does.Contain("уже зарегистрирован"));
        }

        [Test]
        public void ClientCrud_AddUpdateDelete_Works()
        {
            var add = _service.SaveClient(new Client { FullName = "Новый Клиент", Phone = "8 (900) 000-00-01" });
            Assert.That(add.Success, Is.True, add.Message);

            var client = _service.GetClient(add.Id);
            client.Email = "new@client.ru";
            Assert.That(_service.SaveClient(client).Success, Is.True);
            Assert.That(_service.GetClient(add.Id).Email, Is.EqualTo("new@client.ru"));

            Assert.That(_service.DeleteClient(add.Id).Success, Is.True);
            Assert.That(_service.GetClient(add.Id), Is.Null);
        }

        [Test]
        public void DeleteClient_WithOrders_IsRejected()
        {
            var result = _service.DeleteClient(TestDatabase.ClientId); // у клиента есть заказ № 1
            Assert.That(result.Success, Is.False);
            Assert.That(result.Message, Does.Contain("есть заказы"));
        }
    }
}
