using ClinicApp.Models;
using ClinicApp.UI;

namespace ClinicApp.Forms.Pages;

public class DashboardPage : PageBase
{
    private readonly FlowLayoutPanel _cards = new();
    private readonly DataGridView _grid = new();
    private readonly Label _lblToday = new();
    private readonly Dictionary<string, Label> _values = new();

    public override string PageTitle => "لوحة التحكم";

    public DashboardPage(MainForm main) : base(main)
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Theme.Background };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // toolbar
        var bar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.RightToLeft, WrapContents = false };
        bar.Controls.Add(Theme.MakeButton("حجز جديد", ButtonKind.Primary, async (_, _) =>
        {
            if (OpenAppointmentEditor(null)) await RunAsync(LoadAsync);
        }));
        bar.Controls.Add(Theme.MakeButton("تحديث", ButtonKind.Secondary, async (_, _) => await RunAsync(LoadAsync)));
        root.Controls.Add(bar, 0, 0);

        // cards
        _cards.Dock = DockStyle.Fill;
        _cards.AutoSize = true;
        _cards.WrapContents = true;
        _cards.FlowDirection = FlowDirection.RightToLeft;
        AddCard("today", "مواعيد اليوم", Theme.Primary);
        AddCard("done", "المكتملة", Theme.Success);
        AddCard("cancelled", "الملغاة", Theme.Danger);
        AddCard("week", "القادمة خلال أسبوع", Theme.Info);
        AddCard("patients", "عدد المرضى", Theme.Primary);
        AddCard("doctors", "الأطباء النشطون", Theme.Info);
        AddCard("revenue", "إيراد اليوم", Theme.Success);
        root.Controls.Add(_cards, 0, 1);

        _lblToday.Text = "مواعيد اليوم";
        _lblToday.Font = Theme.H2;
        _lblToday.AutoSize = true;
        _lblToday.Margin = new Padding(8, 12, 8, 6);
        root.Controls.Add(_lblToday, 0, 2);

        Theme.StyleGrid(_grid);
        _grid.Dock = DockStyle.Fill;
        Theme.AddColumn(_grid, "time", "الوقت", 60);
        Theme.AddColumn(_grid, "patient", "المريض", 140);
        Theme.AddColumn(_grid, "phone", "الهاتف", 100);
        Theme.AddColumn(_grid, "doctor", "الطبيب", 120);
        Theme.AddColumn(_grid, "status", "الحالة", 80);
        var gridHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8, 0, 8, 0), BackColor = Theme.Background };
        gridHost.Controls.Add(_grid);
        root.Controls.Add(gridHost, 0, 3);

        Controls.Add(root);
        root.SendToBack();
    }

    private void AddCard(string key, string title, Color accent)
    {
        var card = Theme.CreateCard(title, "-", accent, out var lbl);
        _values[key] = lbl;
        _cards.Controls.Add(card);
    }

    public override async Task RefreshAsync()
    {
        if (!CheckConnection())
        {
            _grid.Rows.Clear();
            foreach (var l in _values.Values) l.Text = "-";
            return;
        }
        await RunAsync(LoadAsync);
    }

    private async Task LoadAsync()
    {
        if (Data == null) return;
        var s = await Data.GetDashboardStatsAsync(DateTime.Today);
        _values["today"].Text = s.TodayTotal.ToString();
        _values["done"].Text = s.TodayCompleted.ToString();
        _values["cancelled"].Text = s.TodayCancelled.ToString();
        _values["week"].Text = s.UpcomingWeek.ToString();
        _values["patients"].Text = s.TotalPatients.ToString();
        _values["doctors"].Text = s.ActiveDoctors.ToString();
        _values["revenue"].Text = Theme.Money(s.TodayRevenue);

        _grid.Rows.Clear();
        foreach (var a in s.TodayAppointments.OrderBy(x => x.StartTime))
        {
            int i = _grid.Rows.Add(a.StartTime.ToString("hh:mm tt"), a.PatientName, a.PatientPhone ?? "", a.DoctorName, Theme.StatusName(a.Status));
            var cell = _grid.Rows[i].Cells["status"];
            cell.Style.ForeColor = Theme.StatusColor(a.Status);
            cell.Style.Font = Theme.BoldFont;
            _grid.Rows[i].Tag = a;
        }
        _lblToday.Text = $"مواعيد اليوم ({s.TodayAppointments.Count})";
    }
}
