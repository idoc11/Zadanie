using System.Data.SQLite;
using System.Globalization;

namespace AutoService.DataAccess
{
    /// <summary>
    /// Вспомогательные методы для работы с SQLite.
    /// </summary>
    public static class Db
    {
        /// <summary>Формат хранения дат в SQLite (ISO, см. п. 3.2 методички).</summary>
        public const string DateFormat = "yyyy-MM-dd HH:mm:ss";

        public static string BuildConnectionString(string dbFilePath) =>
            $"Data Source={dbFilePath};Version=3;";

        /// <summary>Открывает соединение и включает проверку внешних ключей.</summary>
        public static SQLiteConnection Open(string connectionString)
        {
            var conn = new SQLiteConnection(connectionString);
            conn.Open();
            using (var pragma = new SQLiteCommand("PRAGMA foreign_keys = ON;", conn))
                pragma.ExecuteNonQuery();
            return conn;
        }

        public static string FormatDate(DateTime date) =>
            date.ToString(DateFormat, CultureInfo.InvariantCulture);

        public static DateTime ParseDate(object value) =>
            DateTime.ParseExact(Convert.ToString(value), DateFormat, CultureInfo.InvariantCulture);

        public static DateTime? ParseNullableDate(object value) =>
            value == null || value == DBNull.Value ? null : ParseDate(value);

        public static object ToDb(object value) => value ?? DBNull.Value;

        public static string ToStr(object value) =>
            value == null || value == DBNull.Value ? null : Convert.ToString(value);

        public static int? ToNullableInt(object value) =>
            value == null || value == DBNull.Value ? null : Convert.ToInt32(value);
    }
}
