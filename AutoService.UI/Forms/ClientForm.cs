using AutoService.BusinessLogic.Services;
using AutoService.DataAccess.Models;

namespace AutoService.UI.Forms
{
    /// <summary>Справочник клиентов и их автомобилей (ClientForm).</summary>
    public class ClientForm : Form
    {
        private readonly ClientService _service;
        private readonly DataGridView gridClients;
        private readonly DataGridView gridCars;
        private readonly TextBox txtSearch;

        public ClientForm()
        {
            _service = new ClientService(Program.ConnectionString);
            UiHelper.ApplyFormStyle(this, "Клиенты и автомобили", 1000, 620);

            // ----- клиенты -----
            var top = UiHelper.CreateToolbar();
            top.Controls.Add(new Label { Text = "Поиск:", AutoSize = true, Margin = new Padding(4, 12, 4, 4) });
            txtSearch = new TextBox { Width = 240, Margin = new Padding(4, 9, 4, 4) };
            txtSearch.TextChanged += (s, e) => LoadClients();
            top.Controls.Add(txtSearch);
            top.Controls.Add(UiHelper.CreateButton("Добавить клиента", (s, e) => EditClient(null), 160, primary: true));
            top.Controls.Add(UiHelper.CreateButton("Изменить", (s, e) => EditClient(UiHelper.Selected<Client>(gridClients)), 110));
            top.Controls.Add(UiHelper.CreateButton("Удалить", BtnDeleteClient_Click, 110));

            gridClients = UiHelper.CreateGrid();
            gridClients.SelectionChanged += (s, e) => LoadCars();
            gridClients.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) EditClient(UiHelper.Selected<Client>(gridClients)); };

            // ----- автомобили выбранного клиента -----
            var carsBar = UiHelper.CreateToolbar();
            carsBar.Controls.Add(new Label { Text = "Автомобили клиента", Font = new Font("Segoe UI Semibold", 11F), AutoSize = true, Margin = new Padding(4, 10, 20, 4) });
            carsBar.Controls.Add(UiHelper.CreateButton("Добавить авто", (s, e) => EditCar(null), 140, primary: true));
            carsBar.Controls.Add(UiHelper.CreateButton("Изменить", (s, e) => EditCar(UiHelper.Selected<Car>(gridCars)), 110));
            carsBar.Controls.Add(UiHelper.CreateButton("Удалить", BtnDeleteCar_Click, 110));

            gridCars = UiHelper.CreateGrid();
            gridCars.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) EditCar(UiHelper.Selected<Car>(gridCars)); };

            var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, SplitterDistance = 300 };
            split.Panel1.Padding = split.Panel2.Padding = new Padding(10, 0, 10, 10);
            split.Panel1.Controls.Add(gridClients);
            split.Panel1.Controls.Add(top);
            split.Panel2.Controls.Add(gridCars);
            split.Panel2.Controls.Add(carsBar);
            Controls.Add(split);

            Load += (s, e) => LoadClients();
        }

        private void LoadClients()
        {
            gridClients.DataSource = _service.GetClients(txtSearch.Text);
            UiHelper.HideColumns(gridClients, "ClientId");
            UiHelper.SetHeaders(gridClients, ("FullName", "ФИО"), ("Phone", "Телефон"), ("Email", "E-mail"));
            LoadCars();
        }

        private void LoadCars()
        {
            var client = UiHelper.Selected<Client>(gridClients);
            gridCars.DataSource = client == null ? new List<Car>() : _service.GetCars(client.ClientId);
            UiHelper.HideColumns(gridCars, "CarId", "ClientId");
            UiHelper.SetHeaders(gridCars, ("Brand", "Марка"), ("Model", "Модель"), ("LicensePlate", "Госномер"), ("VIN", "VIN"));
        }

        private void EditClient(Client client)
        {
            bool isNew = client == null;
            using var dlg = new FieldsDialog(isNew ? "Новый клиент" : "Редактирование клиента")
                .AddText("name", "ФИО *", client?.FullName)
                .AddText("phone", "Телефон *", client?.Phone)
                .AddText("email", "E-mail", client?.Email);
            dlg.Validator = d => ClientService.ValidateClient(new Client
            {
                FullName = d.Str("name"), Phone = d.Str("phone"), Email = d.Str("email")
            });
            if (dlg.ShowDialog(this) != DialogResult.OK) return;

            var result = _service.SaveClient(new Client
            {
                ClientId = client?.ClientId ?? 0,
                FullName = dlg.Str("name"),
                Phone = dlg.Str("phone"),
                Email = dlg.Str("email")
            });
            UiHelper.ShowResult(this, result);
            LoadClients();
        }

        private void BtnDeleteClient_Click(object sender, EventArgs e)
        {
            var client = UiHelper.Selected<Client>(gridClients);
            if (client == null || !UiHelper.Confirm(this, $"Удалить клиента «{client.FullName}»?")) return;
            UiHelper.ShowResult(this, _service.DeleteClient(client.ClientId));
            LoadClients();
        }

        private void EditCar(Car car)
        {
            var client = UiHelper.Selected<Client>(gridClients);
            if (client == null) { UiHelper.ShowError(this, "Сначала выберите клиента."); return; }

            bool isNew = car == null;
            using var dlg = new FieldsDialog(isNew ? "Новый автомобиль" : "Редактирование автомобиля")
                .AddText("brand", "Марка *", car?.Brand)
                .AddText("model", "Модель *", car?.Model)
                .AddText("plate", "Госномер *", car?.LicensePlate)
                .AddText("vin", "VIN", car?.VIN);
            dlg.Validator = d => ClientService.ValidateCar(new Car
            {
                ClientId = client.ClientId, Brand = d.Str("brand"), Model = d.Str("model"),
                LicensePlate = d.Str("plate"), VIN = d.Str("vin")
            });
            if (dlg.ShowDialog(this) != DialogResult.OK) return;

            var result = _service.SaveCar(new Car
            {
                CarId = car?.CarId ?? 0,
                ClientId = client.ClientId,
                Brand = dlg.Str("brand"),
                Model = dlg.Str("model"),
                LicensePlate = dlg.Str("plate"),
                VIN = dlg.Str("vin")
            });
            UiHelper.ShowResult(this, result);
            LoadCars();
        }

        private void BtnDeleteCar_Click(object sender, EventArgs e)
        {
            var car = UiHelper.Selected<Car>(gridCars);
            if (car == null || !UiHelper.Confirm(this, $"Удалить автомобиль {car}?")) return;
            UiHelper.ShowResult(this, _service.DeleteCar(car.CarId));
            LoadCars();
        }
    }
}
