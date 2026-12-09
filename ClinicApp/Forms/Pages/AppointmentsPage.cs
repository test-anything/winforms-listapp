using System.Text;
using ClinicApp.Models;
using ClinicApp.UI;

namespace ClinicApp.Forms.Pages;

public class AppointmentsPage : PageBase
{
    private readonly DateTimePicker _from = new() { Format = DateTimePickerFormat.Short, ShowCheckBox = true, Width = 130 };
    private readonly DateTimePicker _to = new() { Format = DateTimePickerFormat.Short, ShowCheckBox = true, Width = 130 };
    private readonly ComboBox _doctor = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 170 };
    private readonly ComboBox _statusFilter = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 130 };
    private readonly TextBox _search = new() { Width = 180, PlaceholderText = "بحث بالاسم / الهاتف / السبب" };
    private readonly System.Windows.Forms.Timer _debounce = new() { Interval = 450 };
    private readonly DataGridView _grid = new();
    private readonly Label _footer = new();
    private readonly ContextMenuStrip _statusMenu = new();
    private readonly ContextMenuStrip _rowMenu = new();
    private bool _loadingFilters;
    private List<Doctor> _doctors = new();

    public override string PageTitle => "الحجوزات";

    public AppointmentsPage(MainForm main) : base(main)
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Theme.Background };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        // ---- filter bar ----
        var filters = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.RightToLeft,
            WrapContents = true, BackColor = Theme.Card, Padding = new Padding(8, 6, 8, 6), Margin = new Padding(0, 0, 0, 8)
        };
        filters.Controls.Add(FilterLabel("من"));
        filters.Controls.Add(_from);
        filters.Controls.Add(FilterLabel("إلى"));
        filters.Controls.Add(_to);
        filters.Controls.Add(Theme.MakeButton("اليوم", ButtonKind.Secondary, async (_, _) => { SetRange(DateTime.Today, DateTime.Today); await ReloadAsync(); }));
        filters.Controls.Add(Theme.MakeButton("هذا الأسبوع", ButtonKind.Secondary, async (_, _) =>
        {
            int sinceSat = ((int)DateTime.Today.DayOfWeek + 1) % 7;
            var start = DateTime.Today.AddDays(-sinceSat);
            SetRange(start, start.AddDays(6));
            await ReloadAsync();
        }));
        filters.Controls.Add(Theme.MakeButton("الكل", ButtonKind.Secondary, async (_, _) => { SetRange(null, null); await ReloadAsync(); }));
        filters.Controls.Add(FilterLabel("الطبيب"));
        filters.Controls.Add(_doctor);
        filters.Controls.Add(FilterLabel("الحالة"));
        filters.Controls.Add(_statusFilter);
        filters.Controls.Add(_search);
        filters.Controls.Add(Theme.MakeButton("بحث", ButtonKind.Primary, async (_, _) => await ReloadAsync()));
        foreach (Control c in new Control[] { _from, _to, _doctor, _statusFilter, _search }) c.Margin = new Padding(4, 8, 4, 4);
        root.Controls.Add(filters, 0, 0);

        _statusFilter.Items.Add("كل الحالات");
        foreach (AppointmentStatus s in Enum.GetValues<AppointmentStatus>()) _statusFilter.Items.Add(new StatusItem(s));
        _statusFilter.SelectedIndex = 0;
        _doctor.Items.Add("كل الأطباء");
        _doctor.SelectedIndex = 0;
        SetRange(DateTime.Today, DateTime.Today.AddDays(7));

        _from.ValueChanged += async (_, _) => { if (!_loadingFilters) await ReloadAsync(); };
        _to.ValueChanged += async (_, _) => { if (!_loadingFilters) await ReloadAsync(); };
        _doctor.SelectedIndexChanged += async (_, _) => { if (!_loadingFilters) await ReloadAsync(); };
        _statusFilter.SelectedIndexChanged += async (_, _) => { if (!_loadingFilters) await ReloadAsync(); };
        _search.TextChanged += (_, _) => { _debounce.Stop(); _debounce.Start(); };
        _search.KeyDown += async (_, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; _debounce.Stop(); await ReloadAsync(); } };
        _debounce.Tick += async (_, _) => { _debounce.Stop(); await ReloadAsync(); };

        // ---- toolbar ----
        var bar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.RightToLeft, WrapContents = true };
        var btnStatus = Theme.MakeButton("تغيير الحالة ▾", ButtonKind.Secondary);
        foreach (var it in BuildStatusItems()) _statusMenu.Items.Add(it);
        btnStatus.Click += (_, _) => _statusMenu.Show(btnStatus, new Point(btnStatus.Width, btnStatus.Height), ToolStripDropDownDirection.BelowLeft);
        bar.Controls.Add(Theme.MakeButton("حجز جديد", ButtonKind.Primary, async (_, _) => await NewAsync()));
        bar.Controls.Add(Theme.MakeButton("تعديل", ButtonKind.Secondary, async (_, _) => await EditAsync()));
        bar.Controls.Add(btnStatus);
        bar.Controls.Add(Theme.MakeButton("حذف", ButtonKind.Danger, async (_, _) => await DeleteAsync()));
        bar.Controls.Add(Theme.MakeButton("تحديث", ButtonKind.Secondary, async (_, _) => await ReloadAsync()));
        bar.Controls.Add(Theme.MakeButton("تصدير CSV", ButtonKind.Secondary, (_, _) => ExportCsv()));

        // ---- grid ----
        Theme.StyleGrid(_grid);
        _grid.Dock = DockStyle.Fill;
        Theme.AddColumn(_grid, "id", "رقم", 40);
        Theme.AddColumn(_grid, "date", "التاريخ", 70);
        Theme.AddColumn(_grid, "time", "الوقت", 60);
        Theme.AddColumn(_grid, "dur", "المدة", 50);
        Theme.AddColumn(_grid, "patient", "المريض", 120);
        Theme.AddColumn(_grid, "phone", "الهاتف", 90);
        Theme.AddColumn(_grid, "doctor", "الطبيب", 110);
        Theme.AddColumn(_grid, "status", "الحالة", 70);
        Theme.AddColumn(_grid, "fee", "الرسوم", 60);
        Theme.AddColumn(_grid, "reason", "السبب", 130);
        _grid.CellDoubleClick += async (_, e) => { if (e.RowIndex >= 0) await EditAsync(); };
        _grid.CellMouseDown += (_, e) =>
        {
            if (e.Button == MouseButtons.Right && e.RowIndex >= 0)
            {
                _grid.ClearSelection();
                _grid.Rows[e.RowIndex].Selected = true;
                _grid.CurrentCell = _grid.Rows[e.RowIndex].Cells[Math.Max(0, e.ColumnIndex)];
            }
        };

        _rowMenu.RightToLeft = RightToLeft.Yes;
        _statusMenu.RightToLeft = RightToLeft.Yes;
        _rowMenu.Items.Add(MenuItem("حجز جديد", async (_, _) => await NewAsync()));
        _rowMenu.Items.Add(MenuItem("تعديل", async (_, _) => await EditAsync()));
        var sub = new ToolStripMenuItem("تغيير الحالة");
        foreach (var it in BuildStatusItems()) sub.DropDownItems.Add(it);
        _rowMenu.Items.Add(sub);
        _rowMenu.Items.Add(new ToolStripSeparator());
        _rowMenu.Items.Add(MenuItem("حذف", async (_, _) => await DeleteAsync()));
        _rowMenu.Items.Add(MenuItem("تحديث", async (_, _) => await ReloadAsync()));
        _grid.ContextMenuStrip = _rowMenu;

        var gridHost = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background, Padding = new Padding(0, 8, 0, 0) };
        gridHost.Controls.Add(_grid);

        _footer.AutoSize = true;
        _footer.ForeColor = Theme.TextMuted;
        _footer.Margin = new Padding(4, 8, 4, 0);

        // layout order: filters, toolbar+grid, footer
        var middle = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        middle.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        middle.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        middle.Controls.Add(bar, 0, 0);
        middle.Controls.Add(gridHost, 0, 1);
        root.Controls.Add(middle, 0, 1);
        root.Controls.Add(_footer, 0, 2);
        Controls.Add(root);
        root.SendToBack();
    }

    private sealed class StatusItem
    {
        public AppointmentStatus Status { get; }
        public StatusItem(AppointmentStatus s) => Status = s;
        public override string ToString() => Theme.StatusName(Status);
    }

    private static Label FilterLabel(string t) => new() { Text = t, AutoSize = true, Margin = new Padding(8, 12, 4, 4) };

    private IEnumerable<ToolStripMenuItem> BuildStatusItems()
    {
        yield return MenuItem("تأكيد", async (_, _) => await ChangeStatusAsync(AppointmentStatus.Confirmed));
        yield return MenuItem("إكمال", async (_, _) => await ChangeStatusAsync(AppointmentStatus.Completed));
        yield return MenuItem("إلغاء", async (_, _) => await ChangeStatusAsync(AppointmentStatus.Cancelled));
        yield return MenuItem("لم يحضر", async (_, _) => await ChangeStatusAsync(AppointmentStatus.NoShow));
    }

    private void SetRange(DateTime? from, DateTime? to)
    {
        _loadingFilters = true;
        try
        {
            if (from != null) { _from.Value = from.Value; _from.Checked = true; } else _from.Checked = false;
            if (to != null) { _to.Value = to.Value; _to.Checked = true; } else _to.Checked = false;
        }
        finally { _loadingFilters = false; }
    }

    private Appointment? Selected => _grid.CurrentRow?.Tag as Appointment;

    public override async Task RefreshAsync()
    {
        if (!CheckConnection()) { _grid.Rows.Clear(); _footer.Text = ""; return; }
        await RunAsync(async () =>
        {
            _doctors = await Data!.GetDoctorsAsync();
            int? keep = (_doctor.SelectedItem as Doctor)?.Id;
            _loadingFilters = true;
            try
            {
                _doctor.Items.Clear();
                _doctor.Items.Add("كل الأطباء");
                foreach (var d in _doctors) _doctor.Items.Add(d);
                var sel = keep == null ? null : _doctors.FirstOrDefault(d => d.Id == keep);
                _doctor.SelectedItem = (object?)sel ?? _doctor.Items[0];
            }
            finally { _loadingFilters = false; }
            await LoadAsync();
        });
    }

    private Task ReloadAsync() => CheckConnection() ? RunAsync(LoadAsync) : Task.CompletedTask;

    private async Task LoadAsync()
    {
        if (Data == null) return;
        var f = new AppointmentFilter
        {
            From = _from.Checked ? _from.Value.Date : null,
            To = _to.Checked ? _to.Value.Date.AddDays(1) : null,
            DoctorId = (_doctor.SelectedItem as Doctor)?.Id,
            Status = (_statusFilter.SelectedItem as StatusItem)?.Status,
            Search = string.IsNullOrWhiteSpace(_search.Text) ? null : _search.Text.Trim()
        };
        var list = await Data.GetAppointmentsAsync(f);
        int? keepId = Selected?.Id;
        _grid.SuspendLayout();
        _grid.Rows.Clear();
        decimal total = 0;
        foreach (var a in list)
        {
            int i = _grid.Rows.Add(a.Id, a.StartTime.ToString("yyyy/MM/dd"), a.StartTime.ToString("hh:mm tt"),
                a.DurationMinutes + " د", a.PatientName, a.PatientPhone ?? "", a.DoctorName,
                Theme.StatusName(a.Status), Theme.Money(a.Fee), a.Reason ?? "");
            var row = _grid.Rows[i];
            row.Tag = a;
            var c = row.Cells["status"];
            c.Style.ForeColor = Theme.StatusColor(a.Status);
            c.Style.Font = Theme.BoldFont;
            if (a.Status == AppointmentStatus.Completed) total += a.Fee;
            if (keepId == a.Id) { row.Selected = true; _grid.CurrentCell = row.Cells[0]; }
        }
        _grid.ResumeLayout();
        _footer.Text = $"عدد الحجوزات: {list.Count}    |    إجمالي رسوم المكتملة: {Theme.Money(total)}";
    }

    private async Task NewAsync()
    {
        if (!CheckConnection()) return;
        if (OpenAppointmentEditor(null)) await ReloadAsync();
    }

    private async Task EditAsync()
    {
        if (!CheckConnection()) return;
        var a = Selected;
        if (a == null) { Msg.Info("اختر حجزاً أولاً."); return; }
        if (OpenAppointmentEditor(a)) await ReloadAsync();
    }

    private async Task ChangeStatusAsync(AppointmentStatus status)
    {
        var a = Selected;
        if (a == null) { Msg.Info("اختر حجزاً أولاً."); return; }
        if (a.Status == status) return;
        await RunAsync(async () =>
        {
            await Data!.UpdateAppointmentStatusAsync(a.Id, status);
            await LoadAsync();
        });
    }

    private async Task DeleteAsync()
    {
        var a = Selected;
        if (a == null) { Msg.Info("اختر حجزاً أولاً."); return; }
        if (!Msg.Confirm($"هل تريد حذف حجز المريض \"{a.PatientName}\" بتاريخ {a.StartTime:yyyy/MM/dd}؟")) return;
        await RunAsync(async () =>
        {
            await Data!.DeleteAppointmentAsync(a.Id);
            await LoadAsync();
        });
    }

    private void ExportCsv()
    {
        if (_grid.Rows.Count == 0) { Msg.Info("لا توجد بيانات للتصدير."); return; }
        using var dlg = new SaveFileDialog
        {
            Filter = "CSV (*.csv)|*.csv",
            FileName = $"appointments_{DateTime.Now:yyyyMMdd_HHmm}.csv",
        };
        if (dlg.ShowDialog(FindForm()) != DialogResult.OK) return;
        try
        {
            var sb = new StringBuilder();
            sb.AppendLine(string.Join(",", _grid.Columns.Cast<DataGridViewColumn>().Select(c => Csv(c.HeaderText))));
            foreach (DataGridViewRow r in _grid.Rows)
                sb.AppendLine(string.Join(",", r.Cells.Cast<DataGridViewCell>().Select(c => Csv(Convert.ToString(c.Value) ?? ""))));
            File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(true));
            Msg.Info("تم تصدير الملف بنجاح.");
        }
        catch (Exception ex) { Msg.Error(ex.Message); }
    }

    private static string Csv(string s) => "\"" + s.Replace("\"", "\"\"") + "\"";
}
