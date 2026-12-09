using ClinicApp.Data;
using ClinicApp.Models;
using ClinicApp.UI;

namespace ClinicApp.Forms.Pages;

public class PatientsPage : PageBase
{
    private readonly TextBox _search = new() { Width = 260, PlaceholderText = "بحث بالاسم / الهاتف / الهوية" };
    private readonly System.Windows.Forms.Timer _debounce = new() { Interval = 450 };
    private readonly DataGridView _grid = new();
    private readonly Label _footer = new();

    public override string PageTitle => "المرضى";

    public PatientsPage(MainForm main) : base(main)
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Theme.Background };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var bar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.RightToLeft, WrapContents = true };
        _search.Margin = new Padding(4, 8, 4, 4);
        bar.Controls.Add(_search);
        bar.Controls.Add(Theme.MakeButton("بحث", ButtonKind.Secondary, async (_, _) => await ReloadAsync()));
        bar.Controls.Add(Theme.MakeButton("مريض جديد", ButtonKind.Primary, async (_, _) => await AddAsync()));
        bar.Controls.Add(Theme.MakeButton("تعديل", ButtonKind.Secondary, async (_, _) => await EditAsync()));
        bar.Controls.Add(Theme.MakeButton("سجل المواعيد", ButtonKind.Secondary, (_, _) => ShowHistory()));
        bar.Controls.Add(Theme.MakeButton("حذف", ButtonKind.Danger, async (_, _) => await DeleteAsync()));
        bar.Controls.Add(Theme.MakeButton("تحديث", ButtonKind.Secondary, async (_, _) => await ReloadAsync()));
        root.Controls.Add(bar, 0, 0);

        _search.TextChanged += (_, _) => { _debounce.Stop(); _debounce.Start(); };
        _search.KeyDown += async (_, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; _debounce.Stop(); await ReloadAsync(); } };
        _debounce.Tick += async (_, _) => { _debounce.Stop(); await ReloadAsync(); };

        Theme.StyleGrid(_grid);
        _grid.Dock = DockStyle.Fill;
        Theme.AddColumn(_grid, "name", "الاسم", 140);
        Theme.AddColumn(_grid, "phone", "الهاتف", 90);
        Theme.AddColumn(_grid, "gender", "الجنس", 50);
        Theme.AddColumn(_grid, "age", "العمر", 45);
        Theme.AddColumn(_grid, "nid", "رقم الهوية", 90);
        Theme.AddColumn(_grid, "address", "العنوان", 160);
        _grid.CellDoubleClick += async (_, e) => { if (e.RowIndex >= 0) await EditAsync(); };

        var menu = new ContextMenuStrip { RightToLeft = RightToLeft.Yes };
        menu.Items.Add(MenuItem("تعديل", async (_, _) => await EditAsync()));
        menu.Items.Add(MenuItem("حجز موعد", async (_, _) => await BookAsync()));
        menu.Items.Add(MenuItem("سجل المواعيد", (_, _) => ShowHistory()));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(MenuItem("حذف", async (_, _) => await DeleteAsync()));
        _grid.ContextMenuStrip = menu;
        _grid.CellMouseDown += (_, e) =>
        {
            if (e.Button == MouseButtons.Right && e.RowIndex >= 0)
            {
                _grid.ClearSelection();
                _grid.Rows[e.RowIndex].Selected = true;
                _grid.CurrentCell = _grid.Rows[e.RowIndex].Cells[Math.Max(0, e.ColumnIndex)];
            }
        };

        var gridHost = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background, Padding = new Padding(0, 8, 0, 0) };
        gridHost.Controls.Add(_grid);
        root.Controls.Add(gridHost, 0, 1);

        _footer.AutoSize = true;
        _footer.ForeColor = Theme.TextMuted;
        _footer.Margin = new Padding(4, 8, 4, 0);
        root.Controls.Add(_footer, 0, 2);

        Controls.Add(root);
        root.SendToBack();
    }

    private Patient? Selected => _grid.CurrentRow?.Tag as Patient;

    public override async Task RefreshAsync()
    {
        if (!CheckConnection()) { _grid.Rows.Clear(); _footer.Text = ""; return; }
        await ReloadAsync();
    }

    private Task ReloadAsync() => CheckConnection() ? RunAsync(LoadAsync) : Task.CompletedTask;

    private async Task LoadAsync()
    {
        if (Data == null) return;
        var list = await Data.GetPatientsAsync(string.IsNullOrWhiteSpace(_search.Text) ? null : _search.Text.Trim());
        int? keep = Selected?.Id;
        _grid.SuspendLayout();
        _grid.Rows.Clear();
        foreach (var p in list)
        {
            int i = _grid.Rows.Add(p.FullName, p.Phone ?? "", Theme.GenderName(p.Gender), Theme.AgeText(p.BirthDate), p.NationalId ?? "", p.Address ?? "");
            _grid.Rows[i].Tag = p;
            if (keep == p.Id) { _grid.Rows[i].Selected = true; _grid.CurrentCell = _grid.Rows[i].Cells[0]; }
        }
        _grid.ResumeLayout();
        _footer.Text = $"عدد المرضى: {list.Count}";
    }

    private async Task AddAsync()
    {
        if (!CheckConnection()) return;
        using var f = new PatientEditForm(Data!, null);
        if (f.ShowDialog(FindForm()) == DialogResult.OK) await ReloadAsync();
    }

    private async Task EditAsync()
    {
        if (!CheckConnection()) return;
        var p = Selected;
        if (p == null) { Msg.Info("اختر مريضاً أولاً."); return; }
        using var f = new PatientEditForm(Data!, p);
        if (f.ShowDialog(FindForm()) == DialogResult.OK) await ReloadAsync();
    }

    private async Task BookAsync()
    {
        var p = Selected;
        if (p == null) { Msg.Info("اختر مريضاً أولاً."); return; }
        if (OpenAppointmentEditor(null, p.Id)) await ReloadAsync();
    }

    private async Task DeleteAsync()
    {
        var p = Selected;
        if (p == null) { Msg.Info("اختر مريضاً أولاً."); return; }
        if (!Msg.Confirm($"هل تريد حذف المريض \"{p.FullName}\"؟")) return;
        await RunAsync(async () =>
        {
            await Data!.DeletePatientAsync(p.Id);
            await LoadAsync();
        });
    }

    private void ShowHistory()
    {
        var p = Selected;
        if (p == null) { Msg.Info("اختر مريضاً أولاً."); return; }
        if (Data == null) return;
        using var f = new PatientHistoryForm(Data, p);
        f.ShowDialog(FindForm());
    }
}

/// <summary>Simple dialog listing all appointments of one patient.</summary>
internal sealed class PatientHistoryForm : Form
{
    private readonly IClinicDataService _data;
    private readonly Patient _patient;
    private readonly DataGridView _grid = new();
    private readonly Label _footer = new();

    public PatientHistoryForm(IClinicDataService data, Patient patient)
    {
        _data = data;
        _patient = patient;
        FormKit.SetupDialog(this, $"سجل مواعيد: {patient.FullName}", new Size(760, 460));
        FormBorderStyle = FormBorderStyle.Sizable;
        MaximizeBox = true;
        MinimumSize = new Size(600, 380);
        BackColor = Theme.Background;

        Theme.StyleGrid(_grid);
        _grid.Dock = DockStyle.Fill;
        Theme.AddColumn(_grid, "date", "التاريخ", 70);
        Theme.AddColumn(_grid, "time", "الوقت", 60);
        Theme.AddColumn(_grid, "doctor", "الطبيب", 110);
        Theme.AddColumn(_grid, "status", "الحالة", 70);
        Theme.AddColumn(_grid, "fee", "الرسوم", 60);
        Theme.AddColumn(_grid, "reason", "السبب", 130);

        _footer.Dock = DockStyle.Bottom;
        _footer.Height = 32;
        _footer.TextAlign = ContentAlignment.MiddleRight;
        _footer.Padding = new Padding(8, 0, 8, 0);
        var close = Theme.MakeButton("إغلاق", ButtonKind.Secondary);
        close.DialogResult = DialogResult.Cancel;
        CancelButton = close;

        Controls.Add(_grid);
        Controls.Add(_footer);
        Controls.Add(FormKit.CreateButtonBar(close));
        Load += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        UseWaitCursor = true;
        try
        {
            var list = await _data.GetAppointmentsAsync(new AppointmentFilter { PatientId = _patient.Id });
            foreach (var a in list.OrderByDescending(x => x.StartTime))
            {
                int i = _grid.Rows.Add(a.StartTime.ToString("yyyy/MM/dd"), a.StartTime.ToString("hh:mm tt"), a.DoctorName,
                    Theme.StatusName(a.Status), Theme.Money(a.Fee), a.Reason ?? "");
                _grid.Rows[i].Cells["status"].Style.ForeColor = Theme.StatusColor(a.Status);
                _grid.Rows[i].Cells["status"].Style.Font = Theme.BoldFont;
            }
            _footer.Text = $"عدد المواعيد: {list.Count}";
        }
        catch (Exception ex) { Msg.Error(ex.Message); }
        finally { UseWaitCursor = false; }
    }
}
