using System.Data;
using AutoService.BusinessLogic.Models;
using AutoService.DataAccess.Repositories;
using ClosedXML.Excel;

namespace AutoService.BusinessLogic.Services
{
    /// <summary>Отчёты по заказам и экспорт в Excel через ClosedXML (п. 5.3 методички).</summary>
    public class ReportService
    {
        private readonly OrderRepository _orders;
        private readonly UserContext _user;

        public ReportService(string connectionString, UserContext user)
        {
            _orders = new OrderRepository(connectionString);
            _user = user;
        }

        public ReportService(string connectionString) : this(connectionString, Session.Current) { }

        /// <summary>Сводка по заказам за период (таблица для DataGridView и для экспорта).</summary>
        public DataTable GetOrdersReport(DateTime from, DateTime to)
        {
            AccessControl.Demand(_user, Permission.ViewReports);
            if (from.Date > to.Date) throw new ArgumentException("Дата начала периода больше даты окончания.");
            return _orders.GetOrdersReport(from, to);
        }

        /// <summary>Загрузка мастеров за период.</summary>
        public DataTable GetMechanicsWorkload(DateTime from, DateTime to)
        {
            AccessControl.Demand(_user, Permission.ViewReports);
            return _orders.GetMechanicsWorkload(from, to);
        }

        /// <summary>Итоги по отчёту: количество заказов по статусам и выручка по выполненным.</summary>
        public static ReportSummary Summarize(DataTable report)
        {
            var s = new ReportSummary();
            foreach (DataRow row in report.Rows)
            {
                s.TotalOrders++;
                string status = row["Статус"].ToString();
                decimal amount = Convert.ToDecimal(row["Сумма, руб."]);
                switch (status)
                {
                    case "Выполнен": s.DoneOrders++; s.Revenue += amount; break;
                    case "Отменён": s.CancelledOrders++; break;
                    default: s.ActiveOrders++; break;
                }
            }
            s.AverageCheck = s.DoneOrders > 0 ? Math.Round(s.Revenue / s.DoneOrders, 2) : 0;
            return s;
        }

        /// <summary>Экспорт таблицы в .xlsx (код из методички, п. 5.3).</summary>
        public void ExportOrdersReport(DataTable data, string filePath)
        {
            AccessControl.Demand(_user, Permission.ViewReports);

            using var wb = new XLWorkbook();
            var ws = wb.Worksheets.Add("Заказы");

            for (int col = 0; col < data.Columns.Count; col++)
            {
                ws.Cell(1, col + 1).Value = data.Columns[col].ColumnName;
                ws.Cell(1, col + 1).Style.Font.Bold = true;
                ws.Cell(1, col + 1).Style.Fill.BackgroundColor = XLColor.LightGray;
            }
            for (int row = 0; row < data.Rows.Count; row++)
                for (int col = 0; col < data.Columns.Count; col++)
                {
                    object value = data.Rows[row][col];
                    var cell = ws.Cell(row + 2, col + 1);
                    if (value is double || value is decimal || value is float)
                    {
                        // суммы записываем числом, чтобы в Excel их можно было складывать
                        cell.Value = Convert.ToDouble(value);
                        cell.Style.NumberFormat.Format = "#,##0.00";
                    }
                    else if (value is long || value is int)
                        cell.Value = Convert.ToDouble(value);
                    else
                        cell.Value = value?.ToString() ?? "";
                }

            ws.SheetView.FreezeRows(1);                 // заголовок остаётся на месте при прокрутке
            if (data.Rows.Count > 0) ws.RangeUsed().SetAutoFilter();
            ws.Columns().AdjustToContents();
            foreach (var column in ws.ColumnsUsed())
                column.Width += 2;                      // запас под кнопку автофильтра
            wb.SaveAs(filePath);
        }
    }

    public class ReportSummary
    {
        public int TotalOrders { get; set; }
        public int ActiveOrders { get; set; }
        public int DoneOrders { get; set; }
        public int CancelledOrders { get; set; }
        public decimal Revenue { get; set; }
        public decimal AverageCheck { get; set; }
    }
}
