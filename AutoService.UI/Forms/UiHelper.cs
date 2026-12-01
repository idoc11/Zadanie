using AutoService.BusinessLogic.Models;

namespace AutoService.UI.Forms
{
    /// <summary>Общие методы оформления и уведомлений для всех форм.</summary>
    internal static class UiHelper
    {
        public static readonly Color Accent = Color.FromArgb(33, 87, 153);
        public static readonly Color Light = Color.FromArgb(244, 246, 249);
        public static readonly Font BaseFont = new Font("Segoe UI", 10F);
        public static readonly Font TitleFont = new Font("Segoe UI Semibold", 14F);

        public static void ApplyFormStyle(Form form, string title, int width, int height)
        {
            form.Text = title;
            form.Font = BaseFont;
            form.BackColor = Color.White;
            form.StartPosition = FormStartPosition.CenterParent;
            form.ClientSize = new Size(width, height);
            form.MinimumSize = new Size(Math.Min(width, 640), Math.Min(height, 420));
        }

        public static DataGridView CreateGrid()
        {
            var grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                MultiSelect = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                RowHeadersVisible = false,
                EnableHeadersVisualStyles = false,
                ScrollBars = ScrollBars.Vertical   // столбцы растягиваются по ширине, горизонтальная прокрутка не нужна
            };
            grid.ColumnHeadersDefaultCellStyle.BackColor = Light;
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 10F);
            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(250, 251, 253);
            // после привязки данных растягиваем столбцы на всю ширину таблицы
            // После привязки данных заново включаем режим Fill, чтобы столбцы
            // растянулись на всю ширину таблицы и при первом показе окна.
            void Refill()
            {
                grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
                grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            }
            grid.DataBindingComplete += (s, e) =>
            {
                Refill();
                if (grid.IsHandleCreated) grid.BeginInvoke((Action)Refill);
            };
            grid.HandleCreated += (s, e) => grid.BeginInvoke((Action)Refill);
            grid.SizeChanged += (s, e) => { if (grid.Columns.Count > 0) Refill(); };
            return grid;
        }

        public static Button CreateButton(string text, EventHandler onClick, int width = 140, bool primary = false)
        {
            var b = new Button
            {
                Text = text,
                Width = width,
                Height = 34,
                FlatStyle = FlatStyle.Flat,
                Margin = new Padding(4),
                Cursor = Cursors.Hand
            };
            if (primary)
            {
                b.BackColor = Accent;
                b.ForeColor = Color.White;
                b.FlatAppearance.BorderColor = Accent;
            }
            else
            {
                b.BackColor = Light;
                b.FlatAppearance.BorderColor = Color.FromArgb(200, 205, 212);
            }
            if (onClick != null) b.Click += onClick;
            return b;
        }

        public static FlowLayoutPanel CreateToolbar(DockStyle dock = DockStyle.Top) => new FlowLayoutPanel
        {
            Dock = dock,
            AutoSize = true,
            Padding = new Padding(6),
            WrapContents = true,
            BackColor = Color.White
        };

        /// <summary>Уведомление об успехе/ошибке операции.</summary>
        public static bool ShowResult(IWin32Window owner, OperationResult result)
        {
            MessageBox.Show(owner, result.Message, result.Success ? "Готово" : "Ошибка",
                MessageBoxButtons.OK, result.Success ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
            return result.Success;
        }

        /// <summary>Показывает ошибку только если операция не удалась (для частых действий).</summary>
        public static bool ShowIfFailed(IWin32Window owner, OperationResult result)
        {
            if (!result.Success)
                MessageBox.Show(owner, result.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return result.Success;
        }

        public static void ShowError(IWin32Window owner, string message) =>
            MessageBox.Show(owner, message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);

        public static bool Confirm(IWin32Window owner, string question) =>
            MessageBox.Show(owner, question, "Подтверждение",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;

        /// <summary>Возвращает объект выбранной строки (если грид привязан к List&lt;T&gt;).</summary>
        public static T Selected<T>(DataGridView grid) where T : class =>
            grid.CurrentRow?.DataBoundItem as T;

        public static void HideColumns(DataGridView grid, params string[] names)
        {
            foreach (var n in names)
                if (grid.Columns.Contains(n))
                {
                    grid.Columns[n].Visible = false;
                    // скрытый столбец не должен участвовать в распределении ширины
                    grid.Columns[n].AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
                    grid.Columns[n].MinimumWidth = 2;
                    grid.Columns[n].Width = 2;
                }
        }

        public static void SetHeaders(DataGridView grid, params (string Column, string Header)[] headers)
        {
            foreach (var (col, header) in headers)
                if (grid.Columns.Contains(col)) grid.Columns[col].HeaderText = header;
        }
    }
}
