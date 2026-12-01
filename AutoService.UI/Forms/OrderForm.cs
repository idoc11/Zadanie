using AutoService.BusinessLogic.Models;
using AutoService.BusinessLogic.Services;
using AutoService.DataAccess.Models;

namespace AutoService.UI.Forms
{
    /// <summary>
    /// Форма оформления заказа (OrderForm): клиент, авто, мастер, работы, запчасти, итоговая сумма.
    /// </summary>
    public class OrderForm : Form
    {
        private int? _orderId;
        private readonly bool _canEdit;
        private readonly bool _isMechanic;
        private readonly OrderService _orders;

        private readonly ComboBox cmbClient, cmbCar, cmbMaster, cmbService, cmbPart;
        private readonly NumericUpDown numServiceQty, numPartQty;
        private readonly DataGridView gridItems;
        private readonly Label lblStatus, lblTotal, lblTitle;
        private readonly Button btnCreate, btnSaveMaster, btnAddService, btnAddPart, btnRemove,
                                btnInProgress, btnClose, btnCancel;
        private readonly GroupBox grpAdd;
        private readonly TableLayoutPanel head;
        private readonly Dictionary<ComboBox, TextBox> _readOnlyViews = new();

        public OrderForm(int? orderId)
        {
            _orderId = orderId;
            _orders = new OrderService(Program.ConnectionString);
            _canEdit = AccessControl.HasPermission(Session.RoleName, Permission.EditOrders);
            _isMechanic = Session.RoleName == Roles.Mechanic;

            UiHelper.ApplyFormStyle(this, "Заказ-наряд", 980, 640);

            // ----- шапка заказа -----
            head = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 4, Padding = new Padding(12) };
            head.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
            head.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            head.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 115));
            head.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

            lblTitle = new Label { Font = UiHelper.TitleFont, AutoSize = true };
            head.Controls.Add(lblTitle, 0, 0);
            head.SetColumnSpan(lblTitle, 2);
            lblStatus = new Label { AutoSize = true, Font = new Font("Segoe UI Semibold", 11F), Anchor = AnchorStyles.Left };
            head.Controls.Add(lblStatus, 2, 0);
            head.SetColumnSpan(lblStatus, 2);

            cmbClient = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
            cmbCar = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
            cmbMaster = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
            cmbClient.SelectedIndexChanged += (s, e) => LoadCars();

            head.Controls.Add(Lbl("Клиент:"), 0, 1); head.Controls.Add(cmbClient, 1, 1);
            head.Controls.Add(Lbl("Автомобиль:"), 2, 1); head.Controls.Add(cmbCar, 3, 1);
            head.Controls.Add(Lbl("Мастер:"), 0, 2); head.Controls.Add(cmbMaster, 1, 2);

            var headButtons = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill };
            btnCreate = UiHelper.CreateButton("Создать заказ", BtnCreate_Click, 150, primary: true);
            btnSaveMaster = UiHelper.CreateButton("Назначить мастера", BtnSaveMaster_Click, 170);
            headButtons.Controls.Add(btnCreate);
            headButtons.Controls.Add(btnSaveMaster);
            head.Controls.Add(headButtons, 2, 2);
            head.SetColumnSpan(headButtons, 2);

            // ----- добавление работ и запчастей -----
            grpAdd = new GroupBox { Text = "Добавить в заказ", Dock = DockStyle.Top, Height = 135, Padding = new Padding(10) };
            var addTable = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4 };
            addTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));
            addTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            addTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 80));
            addTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170));
            cmbService = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
            cmbPart = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
            numServiceQty = new NumericUpDown { Minimum = 1, Maximum = 100, Value = 1, Width = 70 };
            numPartQty = new NumericUpDown { Minimum = 1, Maximum = 1000, Value = 1, Width = 70 };
            btnAddService = UiHelper.CreateButton("Добавить работу", BtnAddService_Click, 160);
            btnAddPart = UiHelper.CreateButton("Добавить запчасть", BtnAddPart_Click, 160);
            addTable.Controls.Add(Lbl("Работа:"), 0, 0); addTable.Controls.Add(cmbService, 1, 0);
            addTable.Controls.Add(numServiceQty, 2, 0); addTable.Controls.Add(btnAddService, 3, 0);
            addTable.Controls.Add(Lbl("Запчасть:"), 0, 1); addTable.Controls.Add(cmbPart, 1, 1);
            addTable.Controls.Add(numPartQty, 2, 1); addTable.Controls.Add(btnAddPart, 3, 1);
            grpAdd.Controls.Add(addTable);

            // ----- строки заказа -----
            gridItems = UiHelper.CreateGrid();
            var itemsPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12, 6, 12, 6) };
            itemsPanel.Controls.Add(gridItems);

            // ----- нижняя панель -----
            var bottom = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, Padding = new Padding(10) };
            btnRemove = UiHelper.CreateButton("Удалить позицию", BtnRemove_Click, 150);
            btnInProgress = UiHelper.CreateButton("В работу", (s, e) => ChangeStatus(OrderStatus.InProgress), 120);
            btnClose = UiHelper.CreateButton("Закрыть заказ", (s, e) => ChangeStatus(OrderStatus.Done), 150, primary: true);
            btnCancel = UiHelper.CreateButton("Отменить заказ", (s, e) => ChangeStatus(OrderStatus.Cancelled), 150);
            lblTotal = new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI Semibold", 13F),
                Margin = new Padding(30, 8, 4, 4)
            };
            bottom.Controls.AddRange(new Control[] { btnRemove, btnInProgress, btnClose, btnCancel, lblTotal });

            Controls.Add(itemsPanel);
            Controls.Add(bottom);
            Controls.Add(grpAdd);
            Controls.Add(head);

            Load += (s, e) => LoadAll();
        }

        private static Label Lbl(string text) =>
            new Label { Text = text, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 8, 3, 3) };

        // ================= загрузка данных =================

        private void LoadAll()
        {
            try
            {
                var masters = new AuthService(Program.ConnectionString).GetMechanics();
                cmbMaster.Items.Clear();
                cmbMaster.Items.Add("— не назначен —");
                cmbMaster.Items.AddRange(masters.ToArray());
                cmbMaster.SelectedIndex = 0;

                if (_canEdit)
                {
                    var catalog = new CatalogService(Program.ConnectionString);
                    cmbService.DataSource = catalog.GetServices();
                    cmbPart.DataSource = catalog.GetParts();
                    cmbClient.DataSource = new ClientService(Program.ConnectionString).GetClients();
                }

                if (_orderId.HasValue) LoadOrder();
                else
                {
                    lblTitle.Text = "Новый заказ";
                    lblStatus.Text = "";
                    lblTotal.Text = "";
                    UpdateControls(null);
                }
            }
            catch (Exception ex)
            {
                UiHelper.ShowError(this, ex.Message);
                Close();
            }
        }

        private void LoadCars()
        {
            if (cmbClient.SelectedItem is Client c)
                cmbCar.DataSource = new ClientService(Program.ConnectionString).GetCars(c.ClientId);
            else
                cmbCar.DataSource = null;
        }

        private void LoadOrder()
        {
            var order = _orders.GetOrder(_orderId.Value);
            if (order == null)
            {
                UiHelper.ShowError(this, "Заказ не найден.");
                Close();
                return;
            }

            lblTitle.Text = $"Заказ № {order.OrderId} от {order.CreatedAt:dd.MM.yyyy HH:mm}";
            lblStatus.Text = "Статус: " + OrderStatus.ToRussian(order.Status);

            // клиента и автомобиль у созданного заказа менять нельзя — показываем их как текст
            ShowReadOnly(cmbClient, order.ClientName);
            ShowReadOnly(cmbCar, order.CarTitle);
            foreach (var item in cmbMaster.Items)
                if (item is User u && u.UserId == order.MasterId) cmbMaster.SelectedItem = item;
            if (!_canEdit || OrderService.IsClosed(order.Status))
                ShowReadOnly(cmbMaster, order.MasterName ?? "— не назначен —");

            var items = _orders.GetOrderItems(order.OrderId);
            gridItems.DataSource = items.Select(i => new
            {
                i.ItemId,
                Тип = i.ItemType == "Service" ? "Работа" : "Запчасть",
                Наименование = i.ItemName,
                Количество = i.Quantity,
                Цена = i.UnitPrice,
                Сумма = i.Sum
            }).ToList();
            UiHelper.HideColumns(gridItems, "ItemId");
            if (gridItems.Columns.Contains("Наименование")) gridItems.Columns["Наименование"].FillWeight = 260;
            if (gridItems.Columns.Contains("Тип")) gridItems.Columns["Тип"].FillWeight = 70;
            if (gridItems.Columns.Contains("Количество")) gridItems.Columns["Количество"].FillWeight = 70;
            if (_isMechanic) UiHelper.HideColumns(gridItems, "Цена", "Сумма");
            foreach (var col in new[] { "Цена", "Сумма" })
                if (gridItems.Columns.Contains(col)) gridItems.Columns[col].DefaultCellStyle.Format = "N2";
            foreach (var col in new[] { "Количество", "Цена", "Сумма" })
                if (gridItems.Columns.Contains(col))
                    gridItems.Columns[col].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

            lblTotal.Text = _isMechanic ? "" : $"Итого: {order.TotalAmount:N2} ₽";
            UpdateControls(order);
        }

        /// <summary>
        /// Заменяет выпадающий список полем «только для чтения»: текст отключённого списка
        /// отображается бледно-серым и плохо читается.
        /// </summary>
        private void ShowReadOnly(ComboBox combo, string text)
        {
            if (!_readOnlyViews.TryGetValue(combo, out var box))
            {
                var pos = head.GetPositionFromControl(combo);
                box = new TextBox { ReadOnly = true, BackColor = UiHelper.Light, Dock = DockStyle.Fill, Margin = combo.Margin };
                head.Controls.Remove(combo);
                head.Controls.Add(box, pos.Column, pos.Row);
                _readOnlyViews[combo] = box;
            }
            box.Text = text;
        }

        /// <summary>Включает/выключает элементы в зависимости от роли и статуса заказа.</summary>
        private void UpdateControls(WorkOrder order)
        {
            bool isNew = order == null;
            bool closed = order != null && OrderService.IsClosed(order.Status);

            cmbClient.Enabled = cmbCar.Enabled = isNew && _canEdit;
            cmbMaster.Enabled = _canEdit && !closed;
            btnCreate.Visible = isNew && _canEdit;
            btnSaveMaster.Visible = !isNew && _canEdit && !closed;

            grpAdd.Visible = !isNew && _canEdit && !closed;
            btnRemove.Visible = !isNew && _canEdit && !closed;

            btnInProgress.Visible = order != null && order.Status == OrderStatus.New;
            btnClose.Visible = order != null && !closed;
            btnCancel.Visible = order != null && !closed && _canEdit;
        }

        // ================= обработчики =================

        private int? SelectedMasterId => (cmbMaster.SelectedItem as User)?.UserId;

        private void BtnCreate_Click(object sender, EventArgs e)
        {
            if (cmbClient.SelectedItem is not Client client) { UiHelper.ShowError(this, "Выберите клиента."); return; }
            if (cmbCar.SelectedItem is not Car car) { UiHelper.ShowError(this, "У клиента нет автомобилей — добавьте автомобиль в разделе «Клиенты и авто»."); return; }

            var result = _orders.CreateOrder(client.ClientId, car.CarId, SelectedMasterId);
            if (UiHelper.ShowResult(this, result))
            {
                _orderId = result.Id;
                LoadOrder();
            }
        }

        private void BtnSaveMaster_Click(object sender, EventArgs e)
        {
            var result = _orders.AssignMaster(_orderId.Value, SelectedMasterId);
            UiHelper.ShowResult(this, result);
            LoadOrder();
        }

        private void BtnAddService_Click(object sender, EventArgs e)
        {
            if (cmbService.SelectedItem is not ServiceItem s) return;
            var result = _orders.AddItem(_orderId.Value, "Service", s.ServiceId, (int)numServiceQty.Value);
            UiHelper.ShowIfFailed(this, result);
            LoadOrder();
        }

        private void BtnAddPart_Click(object sender, EventArgs e)
        {
            if (cmbPart.SelectedItem is not Part p) return;
            var result = _orders.AddItem(_orderId.Value, "Part", p.PartId, (int)numPartQty.Value);
            UiHelper.ShowIfFailed(this, result);
            RefreshParts();
            LoadOrder();
        }

        private void BtnRemove_Click(object sender, EventArgs e)
        {
            if (gridItems.CurrentRow == null) return;
            int itemId = (int)gridItems.CurrentRow.Cells["ItemId"].Value;
            if (!UiHelper.Confirm(this, "Удалить выбранную позицию из заказа?")) return;
            var result = _orders.RemoveItem(itemId);
            UiHelper.ShowIfFailed(this, result);
            RefreshParts();
            LoadOrder();
        }

        private void ChangeStatus(string status)
        {
            string question = status switch
            {
                OrderStatus.Done => "Закрыть заказ? После закрытия изменить его будет нельзя.",
                OrderStatus.Cancelled => "Отменить заказ? Запчасти будут возвращены на склад.",
                _ => "Взять заказ в работу?"
            };
            if (!UiHelper.Confirm(this, question)) return;
            UiHelper.ShowResult(this, _orders.ChangeStatus(_orderId.Value, status));
            RefreshParts();
            LoadOrder();
        }

        /// <summary>Обновляет остатки запчастей в выпадающем списке.</summary>
        private void RefreshParts()
        {
            if (!_canEdit) return;
            int idx = cmbPart.SelectedIndex;
            cmbPart.DataSource = new CatalogService(Program.ConnectionString).GetParts();
            if (idx >= 0 && idx < cmbPart.Items.Count) cmbPart.SelectedIndex = idx;
        }
    }
}
