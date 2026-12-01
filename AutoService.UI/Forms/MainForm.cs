using AutoService.BusinessLogic.Models;
using AutoService.BusinessLogic.Services;
using AutoService.DataAccess.Models;

namespace AutoService.UI.Forms
{
    /// <summary>Главная форма (MainForm): список заказов и навигация по разделам.</summary>
    public class MainForm : Form
    {
        private readonly DataGridView gridOrders;
        private readonly ComboBox cmbStatus;
        private readonly Label lblUser;
        private readonly Label lblLowStock;

        private readonly Button btnNewOrder;
        private readonly Button btnEditOrder;
        private readonly Button btnOpenOrder;
        private readonly Button btnClients;
        private readonly Button btnCatalog;
        private readonly Button btnReports;
        private readonly Button btnManageUsers;

        public bool LogoutRequested { get; private set; }

        public MainForm()
        {
            UiHelper.ApplyFormStyle(this, "Автосервис — учёт заказов", 1150, 650);
            StartPosition = FormStartPosition.CenterScreen;
            WindowState = FormWindowState.Maximized;

            // ----- левое меню навигации -----
            var nav = new FlowLayoutPanel
            {
                Dock = DockStyle.Left,
                Width = 220,
                FlowDirection = FlowDirection.TopDown,
                BackColor = UiHelper.Accent,
                Padding = new Padding(10, 16, 10, 10)
            };
            var logo = new Label
            {
                Text = "Автосервис",
                ForeColor = Color.White,
                Font = new Font("Segoe UI Semibold", 15F),
                AutoSize = true,
                Margin = new Padding(4, 0, 4, 18)
            };
            nav.Controls.Add(logo);

            btnNewOrder = NavButton("Новый заказ", (s, e) => OpenOrder(null));
            btnEditOrder = NavButton("Редактировать заказ", (s, e) => OpenSelectedOrder());
            btnOpenOrder = NavButton("Открыть заказ", (s, e) => OpenSelectedOrder());
            btnClients = NavButton("Клиенты и авто", (s, e) => ShowDialogForm(new ClientForm()));
            btnCatalog = NavButton("Услуги и запчасти", (s, e) => ShowDialogForm(new CatalogForm()));
            btnReports = NavButton("Отчёты", (s, e) => ShowDialogForm(new ReportForm()));
            btnManageUsers = NavButton("Пользователи", (s, e) => ShowDialogForm(new UserForm()));
            var btnLogout = NavButton("Сменить пользователя", (s, e) => { LogoutRequested = true; Close(); });

            nav.Controls.AddRange(new Control[] { btnNewOrder, btnEditOrder, btnOpenOrder, btnClients,
                                                  btnCatalog, btnReports, btnManageUsers, btnLogout });

            // ----- верхняя панель: заголовок, пользователь, фильтр -----
            var header = new Panel { Dock = DockStyle.Top, Height = 92, Padding = new Padding(16, 10, 16, 6) };
            var title = new Label { Text = "Заказы-наряды", Font = UiHelper.TitleFont, AutoSize = true, Location = new Point(14, 10) };
            lblUser = new Label { AutoSize = true, ForeColor = Color.DimGray, Location = new Point(16, 44) };
            var lblFilter = new Label { Text = "Статус:", AutoSize = true, Location = new Point(16, 68) };
            cmbStatus = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 160, Location = new Point(76, 64) };
            cmbStatus.Items.Add("Все");
            foreach (var s in OrderStatus.All) cmbStatus.Items.Add(OrderStatus.ToRussian(s));
            cmbStatus.SelectedIndex = 0;
            cmbStatus.SelectedIndexChanged += (s, e) => LoadOrders();
            var btnRefresh = UiHelper.CreateButton("Обновить", (s, e) => { LoadOrders(); CheckLowStock(); }, 100);
            btnRefresh.Location = new Point(246, 60);
            btnRefresh.Height = 30;
            header.Controls.AddRange(new Control[] { title, lblUser, lblFilter, cmbStatus, btnRefresh });

            // ----- предупреждение о низком остатке -----
            lblLowStock = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 0,
                BackColor = Color.FromArgb(255, 243, 205),
                ForeColor = Color.FromArgb(133, 100, 4),
                Padding = new Padding(12, 6, 12, 6),
                Visible = false
            };

            gridOrders = UiHelper.CreateGrid();
            gridOrders.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) OpenSelectedOrder(); };
            gridOrders.CellFormatting += GridOrders_CellFormatting;

            var content = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16, 0, 16, 16) };
            content.Controls.Add(gridOrders);

            Controls.Add(content);
            Controls.Add(lblLowStock);
            Controls.Add(header);
            Controls.Add(nav);

            Load += MainForm_Load;
        }

        private static Button NavButton(string text, EventHandler click)
        {
            var b = UiHelper.CreateButton(text, click, 196);
            b.Height = 40;
            b.TextAlign = ContentAlignment.MiddleLeft;
            b.BackColor = Color.FromArgb(45, 103, 172);
            b.ForeColor = Color.White;
            b.FlatAppearance.BorderSize = 0;
            return b;
        }

        /// <summary>Ограничение доступа по ролям (п. 5.5 методички).</summary>
        private void MainForm_Load(object sender, EventArgs e)
        {
            lblUser.Text = $"Пользователь: {Session.UserName} · роль: {Roles.ToRussian(Session.RoleName)}";

            if (Session.RoleName != "Admin")
                btnManageUsers.Visible = false;   // управление пользователями — только админ

            if (Session.RoleName == "Mechanic")
            {
                btnReports.Visible = false;       // механик не видит отчёты и финансы
                btnEditOrder.Enabled = false;     // и не редактирует заказы
                btnEditOrder.Visible = false;     // вместо неё механику показана кнопка «Открыть заказ»
                btnNewOrder.Visible = false;
                btnClients.Visible = false;
                btnCatalog.Visible = false;       // нет доступа к справочникам
            }
            else
            {
                btnOpenOrder.Visible = false;     // для админа/приёмщика достаточно «Редактировать»
            }

            LoadOrders();
            CheckLowStock();
        }

        private void LoadOrders()
        {
            try
            {
                string status = cmbStatus.SelectedIndex > 0 ? OrderStatus.All[cmbStatus.SelectedIndex - 1] : null;
                var orders = new OrderService(Program.ConnectionString).GetOrders(status);
                gridOrders.DataSource = orders;

                UiHelper.HideColumns(gridOrders, "ClientId", "CarId", "MasterId");
                UiHelper.SetHeaders(gridOrders,
                    ("OrderId", "№"), ("Status", "Статус"), ("CreatedAt", "Создан"), ("ClosedAt", "Закрыт"),
                    ("TotalAmount", "Сумма, ₽"), ("ClientName", "Клиент"), ("CarTitle", "Автомобиль"),
                    ("MasterName", "Мастер"));
                if (gridOrders.Columns.Contains("OrderId")) gridOrders.Columns["OrderId"].FillWeight = 30;
                if (gridOrders.Columns.Contains("TotalAmount"))
                {
                    gridOrders.Columns["TotalAmount"].DefaultCellStyle.Format = "N2";
                    gridOrders.Columns["TotalAmount"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                    if (Session.RoleName == Roles.Mechanic)
                        UiHelper.HideColumns(gridOrders, "TotalAmount"); // механик не видит финансы
                }
                foreach (var c in new[] { "CreatedAt", "ClosedAt" })
                    if (gridOrders.Columns.Contains(c)) gridOrders.Columns[c].DefaultCellStyle.Format = "dd.MM.yyyy HH:mm";
            }
            catch (Exception ex)
            {
                UiHelper.ShowError(this, "Не удалось загрузить заказы: " + ex.Message);
            }
        }

        private void GridOrders_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (gridOrders.Columns[e.ColumnIndex].Name != "Status" || e.Value == null) return;
            string status = e.Value.ToString();
            e.Value = OrderStatus.ToRussian(status);
            e.CellStyle.ForeColor = status switch
            {
                OrderStatus.New => Color.RoyalBlue,
                OrderStatus.InProgress => Color.DarkOrange,
                OrderStatus.Done => Color.ForestGreen,
                _ => Color.Gray
            };
            e.FormattingApplied = true;
        }

        /// <summary>Предупреждение о запчастях с остатком ниже порога (п. 5.4).</summary>
        private void CheckLowStock()
        {
            if (Session.RoleName == Roles.Mechanic) return;
            var low = new CatalogService(Program.ConnectionString).GetLowStockParts();
            lblLowStock.Visible = low.Count > 0;
            if (low.Count > 0)
            {
                lblLowStock.Text = "Внимание! Заканчиваются запчасти: " + string.Join(";   ", low);
                lblLowStock.Height = 34;
            }
        }

        private void OpenSelectedOrder()
        {
            var order = UiHelper.Selected<WorkOrder>(gridOrders);
            if (order == null)
            {
                MessageBox.Show(this, "Выберите заказ в списке.", "Заказы", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            OpenOrder(order.OrderId);
        }

        private void OpenOrder(int? orderId)
        {
            using var form = new OrderForm(orderId);
            form.ShowDialog(this);
            LoadOrders();
            CheckLowStock();
        }

        private void ShowDialogForm(Form form)
        {
            using (form) form.ShowDialog(this);
            LoadOrders();
            CheckLowStock();
        }
    }
}
