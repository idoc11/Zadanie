namespace AutoService.UI.Forms
{
    /// <summary>
    /// Универсальное окно ввода: набор подписанных полей (текст, число, список, флажок).
    /// Используется для добавления/редактирования клиентов, авто, услуг, запчастей, пользователей.
    /// </summary>
    internal class FieldsDialog : Form
    {
        private readonly TableLayoutPanel _table;
        private readonly Dictionary<string, Control> _fields = new();

        /// <summary>Проверка перед закрытием по OK: вернуть текст ошибки или null.</summary>
        public Func<FieldsDialog, string> Validator { get; set; }

        public FieldsDialog(string title)
        {
            UiHelper.ApplyFormStyle(this, title, 460, 200);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;

            _table = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                ColumnCount = 2,
                Padding = new Padding(14, 14, 14, 4)
            };
            _table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));
            _table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 270));

            var buttons = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                FlowDirection = FlowDirection.RightToLeft,
                AutoSize = true,
                Padding = new Padding(10)
            };
            var cancel = UiHelper.CreateButton("Отмена", null, 110);
            cancel.DialogResult = DialogResult.Cancel;
            var ok = UiHelper.CreateButton("Сохранить", OnOk, 120, primary: true);
            buttons.Controls.Add(cancel);
            buttons.Controls.Add(ok);

            Controls.Add(_table);
            Controls.Add(buttons);
            AcceptButton = ok;
            CancelButton = cancel;
        }

        private void AddRow(string label, Control control)
        {
            control.Width = 260;
            control.Margin = new Padding(3, 4, 3, 4);
            _table.Controls.Add(new Label
            {
                Text = label,
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(3, 8, 3, 3)
            });
            _table.Controls.Add(control);
        }

        public FieldsDialog AddText(string key, string label, string value = "", bool password = false)
        {
            var tb = new TextBox { Text = value ?? "", UseSystemPasswordChar = password };
            _fields[key] = tb;
            AddRow(label, tb);
            return this;
        }

        public FieldsDialog AddNumber(string key, string label, decimal value, decimal min, decimal max, int decimals = 0)
        {
            var nud = new NumericUpDown
            {
                Minimum = min,
                Maximum = max,
                DecimalPlaces = decimals,
                ThousandsSeparator = true,
                Value = Math.Min(Math.Max(value, min), max)
            };
            _fields[key] = nud;
            AddRow(label, nud);
            return this;
        }

        public FieldsDialog AddCombo(string key, string label, object[] items, object selected = null)
        {
            var cb = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            cb.Items.AddRange(items);
            if (selected != null) cb.SelectedItem = selected;
            if (cb.SelectedIndex < 0 && cb.Items.Count > 0) cb.SelectedIndex = 0;
            _fields[key] = cb;
            AddRow(label, cb);
            return this;
        }

        public FieldsDialog AddCheck(string key, string label, bool value)
        {
            var chk = new CheckBox { Checked = value, AutoSize = true };
            _fields[key] = chk;
            AddRow(label, chk);
            return this;
        }

        public string Str(string key) => ((TextBox)_fields[key]).Text.Trim();
        public decimal Number(string key) => ((NumericUpDown)_fields[key]).Value;
        public object Combo(string key) => ((ComboBox)_fields[key]).SelectedItem;
        public bool Check(string key) => ((CheckBox)_fields[key]).Checked;

        private void OnOk(object sender, EventArgs e)
        {
            var error = Validator?.Invoke(this);
            if (error != null)
            {
                MessageBox.Show(this, error, "Проверьте данные", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            DialogResult = DialogResult.OK;
        }
    }
}
