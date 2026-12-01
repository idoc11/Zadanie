using System.Data;
using AutoService.BusinessLogic.Services;

namespace AutoService.UI.Forms
{
    /// <summary>Форма отчётов (ReportForm): сводка по заказам и экспорт в Excel.</summary>
    public class ReportForm : Form
    {
        private readonly ReportService _service;
        private readonly DateTimePicker dtFrom, dtTo;
        private readonly DataGridView gridOrders, gridWorkload;
        private readonly Label lblSummary;
        private DataTable _report;

        public ReportForm()
        {
            _service = new ReportService(Program.ConnectionString);
            UiHelper.ApplyFormStyle(this, "Отчёты", 1050, 640);

            var bar = UiHelper.CreateToolbar();
            bar.Controls.Add(new Label { Text = "Период с", AutoSize = true, Margin = new Padding(4, 12, 4, 4) });
            dtFrom = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 130, Value = DateTime.Today.AddDays(1 - DateTime.Today.Day), Margin = new Padding(4, 9, 4, 4) };
            bar.Controls.Add(dtFrom);
            bar.Controls.Add(new Label { Text = "по", AutoSize = true, Margin = new Padding(4, 12, 4, 4) });
            dtTo = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 130, Value = DateTime.Today, Margin = new Padding(4, 9, 4, 4) };
            bar.Controls.Add(dtTo);
            bar.Controls.Add(UiHelper.CreateButton("Сформировать", (s, e) => BuildReport(), 150, primary: true));
            bar.Controls.Add(UiHelper.CreateButton("Экспорт в Excel", BtnExport_Click, 160));

            lblSummary = new Label
            {
                Dock = DockStyle.Top,
                Height = 40,
                Padding = new Padding(12, 10, 12, 4),
                Font = new Font("Segoe UI Semibold", 10.5F),
                BackColor = UiHelper.Light
            };

            gridOrders = UiHelper.CreateGrid();
            gridWorkload = UiHelper.CreateGrid();

            var tabs = new TabControl { Dock = DockStyle.Fill };
            var t1 = new TabPage("Сводка по заказам") { Padding = new Padding(6) };
            t1.Controls.Add(gridOrders);
            var t2 = new TabPage("Загрузка мастеров") { Padding = new Padding(6) };
            t2.Controls.Add(gridWorkload);
            tabs.TabPages.Add(t1);
            tabs.TabPages.Add(t2);

            Controls.Add(tabs);
            Controls.Add(lblSummary);
            Controls.Add(bar);

            Load += (s, e) => BuildReport();
        }

        private void BuildReport()
        {
            try
            {
                _report = _service.GetOrdersReport(dtFrom.Value, dtTo.Value);
                gridOrders.DataSource = _report;
                if (gridOrders.Columns.Contains("Сумма, руб."))
                {
                    gridOrders.Columns["Сумма, руб."].DefaultCellStyle.Format = "N2";
                    gridOrders.Columns["Сумма, руб."].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                }
                if (gridOrders.Columns.Contains("№ заказа")) gridOrders.Columns["№ заказа"].FillWeight = 50;
                gridWorkload.DataSource = _service.GetMechanicsWorkload(dtFrom.Value, dtTo.Value);

                var s = ReportService.Summarize(_report);
                lblSummary.Text = $"Заказов: {s.TotalOrders}   ·   в работе: {s.ActiveOrders}   ·   выполнено: {s.DoneOrders}" +
                                  $"   ·   отменено: {s.CancelledOrders}   ·   выручка: {s.Revenue:N2} ₽   ·   средний чек: {s.AverageCheck:N2} ₽";
            }
            catch (Exception ex)
            {
                UiHelper.ShowError(this, ex.Message);
            }
        }

        private void BtnExport_Click(object sender, EventArgs e)
        {
            if (_report == null || _report.Rows.Count == 0)
            {
                MessageBox.Show(this, "Нет данных для экспорта за выбранный период.", "Экспорт",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using var dlg = new SaveFileDialog
            {
                Filter = "Книга Excel (*.xlsx)|*.xlsx",
                FileName = $"Отчёт_по_заказам_{dtFrom.Value:yyyyMMdd}-{dtTo.Value:yyyyMMdd}.xlsx"
            };
            if (dlg.ShowDialog(this) != DialogResult.OK) return;

            try
            {
                _service.ExportOrdersReport(_report, dlg.FileName);
                MessageBox.Show(this, "Отчёт сохранён:\n" + dlg.FileName, "Экспорт",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (IOException)
            {
                UiHelper.ShowError(this, "Не удалось сохранить файл. Возможно, он открыт в Excel — закройте его и повторите.");
            }
            catch (Exception ex)
            {
                UiHelper.ShowError(this, "Ошибка экспорта: " + ex.Message);
            }
        }
    }
}
