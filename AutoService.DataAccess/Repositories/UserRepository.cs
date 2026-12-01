using System.Data.SQLite;
using AutoService.DataAccess.Models;

namespace AutoService.DataAccess.Repositories
{
    /// <summary>Доступ к таблицам Users и Roles.</summary>
    public class UserRepository
    {
        private readonly string _connectionString;
        public UserRepository(string connectionString) => _connectionString = connectionString;

        private const string SelectSql = @"
            SELECT u.UserId, u.Login, u.PasswordHash, u.Salt, u.FullName, u.RoleId, u.IsActive, r.RoleName
            FROM Users u JOIN Roles r ON r.RoleId = u.RoleId";

        public User GetByLogin(string login)
        {
            using var conn = Db.Open(_connectionString);
            using var cmd = new SQLiteCommand(SelectSql + " WHERE u.Login = @login", conn);
            cmd.Parameters.AddWithValue("@login", login);
            using var r = cmd.ExecuteReader();
            return r.Read() ? Map(r) : null;
        }

        public User GetById(int userId)
        {
            using var conn = Db.Open(_connectionString);
            using var cmd = new SQLiteCommand(SelectSql + " WHERE u.UserId = @id", conn);
            cmd.Parameters.AddWithValue("@id", userId);
            using var r = cmd.ExecuteReader();
            return r.Read() ? Map(r) : null;
        }

        public List<User> GetAll()
        {
            using var conn = Db.Open(_connectionString);
            using var cmd = new SQLiteCommand(SelectSql + " ORDER BY u.FullName", conn);
            using var r = cmd.ExecuteReader();
            var list = new List<User>();
            while (r.Read()) list.Add(Map(r));
            return list;
        }

        public List<User> GetByRole(string roleName)
        {
            using var conn = Db.Open(_connectionString);
            using var cmd = new SQLiteCommand(
                SelectSql + " WHERE r.RoleName = @role AND u.IsActive = 1 ORDER BY u.FullName", conn);
            cmd.Parameters.AddWithValue("@role", roleName);
            using var r = cmd.ExecuteReader();
            var list = new List<User>();
            while (r.Read()) list.Add(Map(r));
            return list;
        }

        public int? GetRoleId(string roleName)
        {
            using var conn = Db.Open(_connectionString);
            using var cmd = new SQLiteCommand("SELECT RoleId FROM Roles WHERE RoleName = @n", conn);
            cmd.Parameters.AddWithValue("@n", roleName);
            var res = cmd.ExecuteScalar();
            return res == null ? null : Convert.ToInt32(res);
        }

        public List<Role> GetRoles()
        {
            using var conn = Db.Open(_connectionString);
            using var cmd = new SQLiteCommand("SELECT RoleId, RoleName FROM Roles ORDER BY RoleId", conn);
            using var r = cmd.ExecuteReader();
            var list = new List<Role>();
            while (r.Read())
                list.Add(new Role { RoleId = Convert.ToInt32(r["RoleId"]), RoleName = r["RoleName"].ToString() });
            return list;
        }

        public bool LoginExists(string login, int exceptUserId = 0)
        {
            using var conn = Db.Open(_connectionString);
            using var cmd = new SQLiteCommand(
                "SELECT COUNT(*) FROM Users WHERE Login = @l AND UserId <> @id", conn);
            cmd.Parameters.AddWithValue("@l", login);
            cmd.Parameters.AddWithValue("@id", exceptUserId);
            return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
        }

        public int Insert(User user)
        {
            using var conn = Db.Open(_connectionString);
            using var cmd = new SQLiteCommand(@"
                INSERT INTO Users (Login, PasswordHash, Salt, FullName, RoleId, IsActive)
                VALUES (@login, @hash, @salt, @name, @role, @active);
                SELECT last_insert_rowid();", conn);
            cmd.Parameters.AddWithValue("@login", user.Login);
            cmd.Parameters.AddWithValue("@hash", user.PasswordHash);
            cmd.Parameters.AddWithValue("@salt", user.Salt);
            cmd.Parameters.AddWithValue("@name", user.FullName);
            cmd.Parameters.AddWithValue("@role", user.RoleId);
            cmd.Parameters.AddWithValue("@active", user.IsActive ? 1 : 0);
            return Convert.ToInt32(cmd.ExecuteScalar());
        }

        public void Update(User user)
        {
            using var conn = Db.Open(_connectionString);
            using var cmd = new SQLiteCommand(@"
                UPDATE Users SET Login = @login, FullName = @name, RoleId = @role, IsActive = @active
                WHERE UserId = @id", conn);
            cmd.Parameters.AddWithValue("@login", user.Login);
            cmd.Parameters.AddWithValue("@name", user.FullName);
            cmd.Parameters.AddWithValue("@role", user.RoleId);
            cmd.Parameters.AddWithValue("@active", user.IsActive ? 1 : 0);
            cmd.Parameters.AddWithValue("@id", user.UserId);
            cmd.ExecuteNonQuery();
        }

        public void UpdatePassword(int userId, string hash, string salt)
        {
            using var conn = Db.Open(_connectionString);
            using var cmd = new SQLiteCommand(
                "UPDATE Users SET PasswordHash = @h, Salt = @s WHERE UserId = @id", conn);
            cmd.Parameters.AddWithValue("@h", hash);
            cmd.Parameters.AddWithValue("@s", salt);
            cmd.Parameters.AddWithValue("@id", userId);
            cmd.ExecuteNonQuery();
        }

        public int Count()
        {
            using var conn = Db.Open(_connectionString);
            using var cmd = new SQLiteCommand("SELECT COUNT(*) FROM Users", conn);
            return Convert.ToInt32(cmd.ExecuteScalar());
        }

        private static User Map(SQLiteDataReader r) => new User
        {
            UserId = Convert.ToInt32(r["UserId"]),
            Login = r["Login"].ToString(),
            PasswordHash = r["PasswordHash"].ToString(),
            Salt = r["Salt"].ToString(),
            FullName = r["FullName"].ToString(),
            RoleId = Convert.ToInt32(r["RoleId"]),
            RoleName = r["RoleName"].ToString(),
            IsActive = Convert.ToInt32(r["IsActive"]) == 1
        };
    }
}
