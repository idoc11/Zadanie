using AutoService.BusinessLogic.Models;
using AutoService.BusinessLogic.Services;
using AutoService.DataAccess.Models;

namespace AutoService.UI.Forms
{
    /// <summary>Справочники услуг и запчастей. Редактирование — только администратор.</summary>
    public class CatalogForm : Form
    {
        private readonly CatalogService _service;
        private readonly bool _canEdit;
        private readonly DataGridView gridServices;
        private readonly DataGridView gridParts;

        public CatalogForm()
        {
            _service = new CatalogService(Program.ConnectionString);
            _canEdit = AccessControl.HasPermission(Session.RoleName, Permission.ManageCatalogs);
            UiHelper.ApplyFormStyle(this, "Справочники: услуги и запчасти", 900, 560);

            var tabs = new TabControl { Dock = DockStyle.Fill, Padding = new Point(14, 6) };

            // ----- услуги -----
            gridServices = UiHelper.CreateGrid();
            var servicesBar = UiHelper.CreateToolbar();
            servicesBar.Controls.Add(UiHelper.CreateButton("Добавить", (s, e) => EditService(null), 120, primary: true));
            servicesBar.Controls.Add(UiHelper.CreateButton("Изменить", (s, e) => EditService(UiHelper.Selected<ServiceItem>(gridServices)), 120));
            servicesBar.Controls.Add(UiHelper.CreateButton("Удалить", BtnDeleteService_Click, 120));
            servicesBar.Visible = _canEdit;
            var tabServices = new TabPage("Услуги (работы)") { Padding = new Padding(8) };
            tabServices.Controls.Add(gridServices);
            tabServices.Controls.Add(servicesBar);

            // ----- запчасти -----
            gridParts = UiHelper.CreateGrid();
            gridParts.CellFormatting += (s, e) =>
            {
                if (gridParts.Columns[e.ColumnIndex].Name == "StockQuantity" && e.Value is int q
                    && q <= CatalogService.DefaultLowStockThreshold)
                {
                    e.CellStyle.ForeColor = Color.Firebrick;
                    e.CellStyle.Font = new Font(gridParts.Font, FontStyle.Bold);
                }
            };
            var partsBar = UiHelper.CreateToolbar();
            partsBar.Controls.Add(UiHelper.CreateButton("Добавить", (s, e) => EditPart(null), 120, primary: true));
            partsBar.Controls.Add(UiHelper.CreateButton("Изменить", (s, e) => EditPart(UiHelper.Selected<Part>(gridParts)), 120));
            partsBar.Controls.Add(UiHelper.CreateButton("Удалить", BtnDeletePart_Click, 120));
            partsBar.Visible = _canEdit;
            var tabParts = new TabPage("Запчасти (склад)") { Padding = new Padding(8) };
            tabParts.Controls.Add(gridParts);
            tabParts.Controls.Add(partsBar);

            tabs.TabPages.Add(tabServices);
            tabs.TabPages.Add(tabParts);
            Controls.Add(tabs);

            if (!_canEdit)
                Text += " (только просмотр)";

            Load += (s, e) => LoadData();
        }

        private void LoadData()
        {
            gridServices.DataSource = _service.GetServices();
            UiHelper.HideColumns(gridServices, "ServiceId");
            UiHelper.SetHeaders(gridServices, ("Name", "Название"), ("Price", "Цена, ₽"), ("DurationMinutes", "Норматив, мин"));
            gridServices.Columns["Price"].DefaultCellStyle.Format = "N2";
            gridServices.Columns["Price"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            gridServices.Columns["DurationMinutes"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

            gridParts.DataSource = _service.GetParts();
            UiHelper.HideColumns(gridParts, "PartId");
            UiHelper.SetHeaders(gridParts, ("Name", "Наименование"), ("Article", "Артикул"), ("Price", "Цена, ₽"), ("StockQuantity", "Остаток, шт."));
            gridParts.Columns["Price"].DefaultCellStyle.Format = "N2";
            gridParts.Columns["Price"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            gridParts.Columns["StockQuantity"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        }

        private void EditService(ServiceItem s)
        {
            using var dlg = new FieldsDialog(s == null ? "Новая услуга" : "Редактирование услуги")
                .AddText("name", "Название *", s?.Name)
                .AddNumber("price", "Цена, ₽ *", s?.Price ?? 1000, 0, 1_000_000, 2)
                .AddNumber("dur", "Норматив, мин *", s?.DurationMinutes ?? 60, 1, 10_000);
            if (dlg.ShowDialog(this) != DialogResult.OK) return;

            var result = _service.SaveService(new ServiceItem
            {
                ServiceId = s?.ServiceId ?? 0,
                Name = dlg.Str("name"),
                Price = dlg.Number("price"),
                DurationMinutes = (int)dlg.Number("dur")
            });
            UiHelper.ShowResult(this, result);
            LoadData();
        }

        private void BtnDeleteService_Click(object sender, EventArgs e)
        {
            var s = UiHelper.Selected<ServiceItem>(gridServices);
            if (s == null || !UiHelper.Confirm(this, $"Удалить услугу «{s.Name}»?")) return;
            UiHelper.ShowResult(this, _service.DeleteService(s.ServiceId));
            LoadData();
        }

        private void EditPart(Part p)
        {
            using var dlg = new FieldsDialog(p == null ? "Новая запчасть" : "Редактирование запчасти")
                .AddText("name", "Наименование *", p?.Name)
                .AddText("article", "Артикул *", p?.Article)
                .AddNumber("price", "Цена, ₽ *", p?.Price ?? 100, 0, 10_000_000, 2)
                .AddNumber("qty", "Остаток, шт.", p?.StockQuantity ?? 0, 0, 1_000_000);
            if (dlg.ShowDialog(this) != DialogResult.OK) return;

            var result = _service.SavePart(new Part
            {
                PartId = p?.PartId ?? 0,
                Name = dlg.Str("name"),
                Article = dlg.Str("article"),
                Price = dlg.Number("price"),
                StockQuantity = (int)dlg.Number("qty")
            });
            UiHelper.ShowResult(this, result);
            LoadData();
        }

        private void BtnDeletePart_Click(object sender, EventArgs e)
        {
            var p = UiHelper.Selected<Part>(gridParts);
            if (p == null || !UiHelper.Confirm(this, $"Удалить запчасть «{p.Name}»?")) return;
            UiHelper.ShowResult(this, _service.DeletePart(p.PartId));
            LoadData();
        }
    }
}
