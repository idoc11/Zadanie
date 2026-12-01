using System.Data.SQLite;
using AutoService.DataAccess.Models;

namespace AutoService.DataAccess.Repositories
{
    /// <summary>Доступ к таблицам Clients и Cars.</summary>
    public class ClientRepository
    {
        private readonly string _connectionString;
        public ClientRepository(string connectionString) => _connectionString = connectionString;

        // ---------- Клиенты ----------

        public List<Client> GetAll(string search = null)
        {
            using var conn = Db.Open(_connectionString);
            var sql = "SELECT ClientId, FullName, Phone, Email FROM Clients";
            if (!string.IsNullOrWhiteSpace(search))
                sql += " WHERE FullName LIKE @s OR Phone LIKE @s OR Email LIKE @s";
            sql += " ORDER BY FullName";
            using var cmd = new SQLiteCommand(sql, conn);
            if (!string.IsNullOrWhiteSpace(search))
                cmd.Parameters.AddWithValue("@s", "%" + search.Trim() + "%");
            using var r = cmd.ExecuteReader();
            var list = new List<Client>();
            while (r.Read()) list.Add(MapClient(r));
            return list;
        }

        public Client GetById(int clientId)
        {
            using var conn = Db.Open(_connectionString);
            using var cmd = new SQLiteCommand(
                "SELECT ClientId, FullName, Phone, Email FROM Clients WHERE ClientId = @id", conn);
            cmd.Parameters.AddWithValue("@id", clientId);
            using var r = cmd.ExecuteReader();
            return r.Read() ? MapClient(r) : null;
        }

        public int Insert(Client c)
        {
            using var conn = Db.Open(_connectionString);
            using var cmd = new SQLiteCommand(@"
                INSERT INTO Clients (FullName, Phone, Email) VALUES (@n, @p, @e);
                SELECT last_insert_rowid();", conn);
            cmd.Parameters.AddWithValue("@n", c.FullName);
            cmd.Parameters.AddWithValue("@p", c.Phone);
            cmd.Parameters.AddWithValue("@e", Db.ToDb(c.Email));
            return Convert.ToInt32(cmd.ExecuteScalar());
        }

        public void Update(Client c)
        {
            using var conn = Db.Open(_connectionString);
            using var cmd = new SQLiteCommand(
                "UPDATE Clients SET FullName = @n, Phone = @p, Email = @e WHERE ClientId = @id", conn);
            cmd.Parameters.AddWithValue("@n", c.FullName);
            cmd.Parameters.AddWithValue("@p", c.Phone);
            cmd.Parameters.AddWithValue("@e", Db.ToDb(c.Email));
            cmd.Parameters.AddWithValue("@id", c.ClientId);
            cmd.ExecuteNonQuery();
        }

        public void Delete(int clientId)
        {
            using var conn = Db.Open(_connectionString);
            using var cmd = new SQLiteCommand("DELETE FROM Clients WHERE ClientId = @id", conn);
            cmd.Parameters.AddWithValue("@id", clientId);
            cmd.ExecuteNonQuery();
        }

        public bool HasOrders(int clientId)
        {
            using var conn = Db.Open(_connectionString);
            using var cmd = new SQLiteCommand("SELECT COUNT(*) FROM WorkOrders WHERE ClientId = @id", conn);
            cmd.Parameters.AddWithValue("@id", clientId);
            return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
        }

        public bool HasCars(int clientId)
        {
            using var conn = Db.Open(_connectionString);
            using var cmd = new SQLiteCommand("SELECT COUNT(*) FROM Cars WHERE ClientId = @id", conn);
            cmd.Parameters.AddWithValue("@id", clientId);
            return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
        }

        // ---------- Автомобили ----------

        public List<Car> GetCarsByClient(int clientId)
        {
            using var conn = Db.Open(_connectionString);
            using var cmd = new SQLiteCommand(
                "SELECT CarId, ClientId, Brand, Model, LicensePlate, VIN FROM Cars WHERE ClientId = @id ORDER BY Brand, Model",
                conn);
            cmd.Parameters.AddWithValue("@id", clientId);
            using var r = cmd.ExecuteReader();
            var list = new List<Car>();
            while (r.Read()) list.Add(MapCar(r));
            return list;
        }

        public Car GetCarById(int carId)
        {
            using var conn = Db.Open(_connectionString);
            using var cmd = new SQLiteCommand(
                "SELECT CarId, ClientId, Brand, Model, LicensePlate, VIN FROM Cars WHERE CarId = @id", conn);
            cmd.Parameters.AddWithValue("@id", carId);
            using var r = cmd.ExecuteReader();
            return r.Read() ? MapCar(r) : null;
        }

        public bool LicensePlateExists(string plate, int exceptCarId = 0)
        {
            using var conn = Db.Open(_connectionString);
            using var cmd = new SQLiteCommand(
                "SELECT COUNT(*) FROM Cars WHERE UPPER(LicensePlate) = UPPER(@p) AND CarId <> @id", conn);
            cmd.Parameters.AddWithValue("@p", plate);
            cmd.Parameters.AddWithValue("@id", exceptCarId);
            return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
        }

        public int InsertCar(Car car)
        {
            using var conn = Db.Open(_connectionString);
            using var cmd = new SQLiteCommand(@"
                INSERT INTO Cars (ClientId, Brand, Model, LicensePlate, VIN)
                VALUES (@c, @b, @m, @p, @v);
                SELECT last_insert_rowid();", conn);
            cmd.Parameters.AddWithValue("@c", car.ClientId);
            cmd.Parameters.AddWithValue("@b", car.Brand);
            cmd.Parameters.AddWithValue("@m", car.Model);
            cmd.Parameters.AddWithValue("@p", car.LicensePlate);
            cmd.Parameters.AddWithValue("@v", Db.ToDb(car.VIN));
            return Convert.ToInt32(cmd.ExecuteScalar());
        }

        public void UpdateCar(Car car)
        {
            using var conn = Db.Open(_connectionString);
            using var cmd = new SQLiteCommand(@"
                UPDATE Cars SET Brand = @b, Model = @m, LicensePlate = @p, VIN = @v
                WHERE CarId = @id", conn);
            cmd.Parameters.AddWithValue("@b", car.Brand);
            cmd.Parameters.AddWithValue("@m", car.Model);
            cmd.Parameters.AddWithValue("@p", car.LicensePlate);
            cmd.Parameters.AddWithValue("@v", Db.ToDb(car.VIN));
            cmd.Parameters.AddWithValue("@id", car.CarId);
            cmd.ExecuteNonQuery();
        }

        public void DeleteCar(int carId)
        {
            using var conn = Db.Open(_connectionString);
            using var cmd = new SQLiteCommand("DELETE FROM Cars WHERE CarId = @id", conn);
            cmd.Parameters.AddWithValue("@id", carId);
            cmd.ExecuteNonQuery();
        }

        public bool CarHasOrders(int carId)
        {
            using var conn = Db.Open(_connectionString);
            using var cmd = new SQLiteCommand("SELECT COUNT(*) FROM WorkOrders WHERE CarId = @id", conn);
            cmd.Parameters.AddWithValue("@id", carId);
            return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
        }

        private static Client MapClient(SQLiteDataReader r) => new Client
        {
            ClientId = Convert.ToInt32(r["ClientId"]),
            FullName = r["FullName"].ToString(),
            Phone = r["Phone"].ToString(),
            Email = Db.ToStr(r["Email"])
        };

        private static Car MapCar(SQLiteDataReader r) => new Car
        {
            CarId = Convert.ToInt32(r["CarId"]),
            ClientId = Convert.ToInt32(r["ClientId"]),
            Brand = r["Brand"].ToString(),
            Model = r["Model"].ToString(),
            LicensePlate = r["LicensePlate"].ToString(),
            VIN = Db.ToStr(r["VIN"])
        };
    }
}
