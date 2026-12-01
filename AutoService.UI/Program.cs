using AutoService.BusinessLogic.Models;
using AutoService.BusinessLogic.Services;
using AutoService.DataAccess;
using AutoService.UI.Forms;

namespace AutoService.UI
{
    internal static class Program
    {
        /// <summary>Строка подключения к файлу БД рядом с exe.</summary>
        public static string ConnectionString { get; private set; }

        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();

            try
            {
                string dbPath = Path.Combine(AppContext.BaseDirectory, "autoservice.db");
                ConnectionString = Db.BuildConnectionString(dbPath);
                DatabaseInitializer.Initialize(ConnectionString);   // таблицы + справочники
                DemoDataSeeder.Seed(ConnectionString);              // пользователи и демо-заказы
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось открыть базу данных:\n" + ex.Message,
                    "Автосервис", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // Цикл «вход → работа → выход из учётной записи»
            while (true)
            {
                using (var login = new LoginForm())
                {
                    if (login.ShowDialog() != DialogResult.OK) break;
                }

                using var main = new MainForm();
                Application.Run(main);
                if (!main.LogoutRequested) break;
                Session.Clear();
            }
        }
    }
}
