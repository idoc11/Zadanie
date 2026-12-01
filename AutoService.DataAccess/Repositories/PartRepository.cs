using System.Data.SQLite;
using AutoService.DataAccess.Models;

namespace AutoService.DataAccess.Repositories
{
    /// <summary>Доступ к складу запчастей (таблица Parts).</summary>
    public class PartRepository
    {
        private readonly string _connectionString;
        public PartRepository(string connectionString) => _connectionString = connectionString;

        public List<Part> GetAll()
        {
            using var conn = Db.Open(_connectionString);
            using var cmd = new SQLiteCommand(
                "SELECT PartId, Name, Article, Price, StockQuantity FROM Parts ORDER BY Name", conn);
            using var r = cmd.ExecuteReader();
            var list = new List<Part>();
            while (r.Read()) list.Add(Map(r));
            return list;
        }

        public Part GetById(int partId)
        {
            using var conn = Db.Open(_connectionString);
            using var cmd = new SQLiteCommand(
                "SELECT PartId, Name, Article, Price, StockQuantity FROM Parts WHERE PartId = @id", conn);
            cmd.Parameters.AddWithValue("@id", partId);
            using var r = cmd.ExecuteReader();
            return r.Read() ? Map(r) : null;
        }

        /// <summary>Запчасти, остаток которых не превышает порог (п. 5.4 методички).</summary>
        public List<Part> GetLowStock(int threshold)
        {
            using var conn = Db.Open(_connectionString);
            using var cmd = new SQLiteCommand(@"
                SELECT PartId, Name, Article, Price, StockQuantity
                FROM Parts
                WHERE StockQuantity <= @t
                ORDER BY StockQuantity", conn);
            cmd.Parameters.AddWithValue("@t", threshold);
            using var r = cmd.ExecuteReader();
            var list = new List<Part>();
            while (r.Read()) list.Add(Map(r));
            return list;
        }

        public bool ArticleExists(string article, int exceptPartId = 0)
        {
            using var conn = Db.Open(_connectionString);
            using var cmd = new SQLiteCommand(
                "SELECT COUNT(*) FROM Parts WHERE UPPER(Article) = UPPER(@a) AND PartId <> @id", conn);
            cmd.Parameters.AddWithValue("@a", article);
            cmd.Parameters.AddWithValue("@id", exceptPartId);
            return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
        }

        public int Insert(Part p)
        {
            using var conn = Db.Open(_connectionString);
            using var cmd = new SQLiteCommand(@"
                INSERT INTO Parts (Name, Article, Price, StockQuantity) VALUES (@n, @a, @p, @q);
                SELECT last_insert_rowid();", conn);
            cmd.Parameters.AddWithValue("@n", p.Name);
            cmd.Parameters.AddWithValue("@a", p.Article);
            cmd.Parameters.AddWithValue("@p", p.Price);
            cmd.Parameters.AddWithValue("@q", p.StockQuantity);
            return Convert.ToInt32(cmd.ExecuteScalar());
        }

        public void Update(Part p)
        {
            using var conn = Db.Open(_connectionString);
            using var cmd = new SQLiteCommand(@"
                UPDATE Parts SET Name = @n, Article = @a, Price = @p, StockQuantity = @q
                WHERE PartId = @id", conn);
            cmd.Parameters.AddWithValue("@n", p.Name);
            cmd.Parameters.AddWithValue("@a", p.Article);
            cmd.Parameters.AddWithValue("@p", p.Price);
            cmd.Parameters.AddWithValue("@q", p.StockQuantity);
            cmd.Parameters.AddWithValue("@id", p.PartId);
            cmd.ExecuteNonQuery();
        }

        public void Delete(int partId)
        {
            using var conn = Db.Open(_connectionString);
            using var cmd = new SQLiteCommand("DELETE FROM Parts WHERE PartId = @id", conn);
            cmd.Parameters.AddWithValue("@id", partId);
            cmd.ExecuteNonQuery();
        }

        public bool IsUsedInOrders(int partId)
        {
            using var conn = Db.Open(_connectionString);
            using var cmd = new SQLiteCommand("SELECT COUNT(*) FROM OrderItems WHERE PartId = @id", conn);
            cmd.Parameters.AddWithValue("@id", partId);
            return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
        }

        private static Part Map(SQLiteDataReader r) => new Part
        {
            PartId = Convert.ToInt32(r["PartId"]),
            Name = r["Name"].ToString(),
            Article = r["Article"].ToString(),
            Price = Convert.ToDecimal(r["Price"]),
            StockQuantity = Convert.ToInt32(r["StockQuantity"])
        };
    }
}
