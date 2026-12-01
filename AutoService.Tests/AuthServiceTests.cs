using AutoService.BusinessLogic.Models;
using AutoService.BusinessLogic.Services;
using NUnit.Framework;

namespace AutoService.Tests
{
    /// <summary>Хеширование паролей (SHA-256 + соль) и вход в систему.</summary>
    [TestFixture]
    public class AuthServiceTests
    {
        private TestDatabase _db;
        private AuthService _auth;

        [SetUp]
        public void Setup()
        {
            _db = new TestDatabase();
            _auth = new AuthService(_db.ConnectionString);
        }

        [TearDown]
        public void TearDown() => _db.Dispose();

        [Test]
        public void PasswordHasher_CorrectPassword_Verifies()
        {
            var (hash, salt) = PasswordHasher.CreateHash("Secret123");
            Assert.That(PasswordHasher.Verify("Secret123", hash, salt), Is.True);
        }

        [Test]
        public void PasswordHasher_WrongPassword_DoesNotVerify()
        {
            var (hash, salt) = PasswordHasher.CreateHash("Secret123");
            Assert.That(PasswordHasher.Verify("secret123", hash, salt), Is.False);
        }

        [Test]
        public void PasswordHasher_SamePassword_GivesDifferentHashesBecauseOfSalt()
        {
            var first = PasswordHasher.CreateHash("Secret123");
            var second = PasswordHasher.CreateHash("Secret123");

            Assert.That(first.Salt, Is.Not.EqualTo(second.Salt));
            Assert.That(first.Hash, Is.Not.EqualTo(second.Hash));
        }

        [Test]
        public void Database_StoresHashNotPlainPassword()
        {
            var stored = Convert.ToString(_db.Scalar("SELECT PasswordHash FROM Users WHERE Login = 'admin'"));
            Assert.That(stored, Is.Not.EqualTo("admin123"));
            Assert.That(stored, Has.Length.EqualTo(44)); // 32 байта SHA-256 в Base64
        }

        [Test]
        public void Login_ValidCredentials_ReturnsUserWithRole()
        {
            var user = _auth.Login("manager", "manager123", out string error);

            Assert.That(error, Is.Null);
            Assert.That(user, Is.Not.Null);
            Assert.That(user.RoleName, Is.EqualTo(Roles.Manager));
        }

        [Test]
        public void Login_WrongPassword_ReturnsNull()
        {
            var user = _auth.Login("admin", "wrong", out string error);

            Assert.That(user, Is.Null);
            Assert.That(error, Is.EqualTo("Неверный логин или пароль."));
        }

        [Test]
        public void Login_BlockedUser_IsDenied()
        {
            _db.Exec("UPDATE Users SET IsActive = 0 WHERE Login = 'mechanic'");

            var user = _auth.Login("mechanic", "mechanic123", out string error);

            Assert.That(user, Is.Null);
            Assert.That(error, Does.Contain("заблокирована"));
        }

        [Test]
        public void CreateUser_ByAdmin_NewUserCanLogin()
        {
            var result = _auth.CreateUser(_db.Admin, "newmech", "pass1234", "Новый Механик", Roles.Mechanic);

            Assert.That(result.Success, Is.True, result.Message);
            Assert.That(_auth.Login("newmech", "pass1234", out _), Is.Not.Null);
        }

        [Test]
        public void CreateUser_ShortPassword_IsRejected()
        {
            var result = _auth.CreateUser(_db.Admin, "newuser", "123", "Новый Пользователь", Roles.Manager);
            Assert.That(result.Success, Is.False);
            Assert.That(result.Message, Does.Contain("не менее"));
        }
    }
}
