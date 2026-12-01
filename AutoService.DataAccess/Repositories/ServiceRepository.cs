using System.Data.SQLite;
using AutoService.DataAccess.Models;

namespace AutoService.DataAccess.Repositories
{
    /// <summary>Доступ к справочнику услуг (таблица Services).</summary>
    public class ServiceRepository
    {
        private readonly string _connectionString;
        public ServiceRepository(string connectionString) => _connectionString = connectionString;

        public List<ServiceItem> GetAll()
        {
            using var conn = Db.Open(_connectionString);
            using var cmd = new SQLiteCommand(
                "SELECT ServiceId, Name, Price, DurationMinutes FROM Services ORDER BY Name", conn);
            using var r = cmd.ExecuteReader();
            var list = new List<ServiceItem>();
            while (r.Read()) list.Add(Map(r));
            return list;
        }

        public ServiceItem GetById(int serviceId)
        {
            using var conn = Db.Open(_connectionString);
            using var cmd = new SQLiteCommand(
                "SELECT ServiceId, Name, Price, DurationMinutes FROM Services WHERE ServiceId = @id", conn);
            cmd.Parameters.AddWithValue("@id", serviceId);
            using var r = cmd.ExecuteReader();
            return r.Read() ? Map(r) : null;
        }

        public int Insert(ServiceItem s)
        {
            using var conn = Db.Open(_connectionString);
            using var cmd = new SQLiteCommand(@"
                INSERT INTO Services (Name, Price, DurationMinutes) VALUES (@n, @p, @d);
                SELECT last_insert_rowid();", conn);
            cmd.Parameters.AddWithValue("@n", s.Name);
            cmd.Parameters.AddWithValue("@p", s.Price);
            cmd.Parameters.AddWithValue("@d", s.DurationMinutes);
            return Convert.ToInt32(cmd.ExecuteScalar());
        }

        public void Update(ServiceItem s)
        {
            using var conn = Db.Open(_connectionString);
            using var cmd = new SQLiteCommand(
                "UPDATE Services SET Name = @n, Price = @p, DurationMinutes = @d WHERE ServiceId = @id", conn);
            cmd.Parameters.AddWithValue("@n", s.Name);
            cmd.Parameters.AddWithValue("@p", s.Price);
            cmd.Parameters.AddWithValue("@d", s.DurationMinutes);
            cmd.Parameters.AddWithValue("@id", s.ServiceId);
            cmd.ExecuteNonQuery();
        }

        public void Delete(int serviceId)
        {
            using var conn = Db.Open(_connectionString);
            using var cmd = new SQLiteCommand("DELETE FROM Services WHERE ServiceId = @id", conn);
            cmd.Parameters.AddWithValue("@id", serviceId);
            cmd.ExecuteNonQuery();
        }

        public bool IsUsedInOrders(int serviceId)
        {
            using var conn = Db.Open(_connectionString);
            using var cmd = new SQLiteCommand("SELECT COUNT(*) FROM OrderItems WHERE ServiceId = @id", conn);
            cmd.Parameters.AddWithValue("@id", serviceId);
            return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
        }

        private static ServiceItem Map(SQLiteDataReader r) => new ServiceItem
        {
            ServiceId = Convert.ToInt32(r["ServiceId"]),
            Name = r["Name"].ToString(),
            Price = Convert.ToDecimal(r["Price"]),
            DurationMinutes = Convert.ToInt32(r["DurationMinutes"])
        };
    }
}
