using ClinicApp.Models;
using ClinicApp.UI;

namespace ClinicApp.Forms.Pages;

public class DoctorsPage : PageBase
{
    private readonly DataGridView _grid = new();
    private readonly Label _footer = new();

    public override string PageTitle => "الأطباء";

    public DoctorsPage(MainForm main) : base(main)
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Theme.Background };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var bar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.RightToLeft, WrapContents = true };
        bar.Controls.Add(Theme.MakeButton("طبيب جديد", ButtonKind.Primary, async (_, _) => await AddAsync()));
        bar.Controls.Add(Theme.MakeButton("تعديل", ButtonKind.Secondary, async (_, _) => await EditAsync()));
        bar.Controls.Add(Theme.MakeButton("تفعيل / إيقاف", ButtonKind.Secondary, async (_, _) => await ToggleAsync()));
        bar.Controls.Add(Theme.MakeButton("حذف", ButtonKind.Danger, async (_, _) => await DeleteAsync()));
        bar.Controls.Add(Theme.MakeButton("تحديث", ButtonKind.Secondary, async (_, _) => await ReloadAsync()));
        root.Controls.Add(bar, 0, 0);

        Theme.StyleGrid(_grid);
        _grid.Dock = DockStyle.Fill;
        Theme.AddColumn(_grid, "name", "الاسم", 140);
        Theme.AddColumn(_grid, "specialty", "التخصص", 110);
        Theme.AddColumn(_grid, "phone", "الهاتف", 90);
        Theme.AddColumn(_grid, "fee", "رسوم الكشف", 80);
        Theme.AddColumn(_grid, "active", "نشط", 50);
        _grid.CellDoubleClick += async (_, e) => { if (e.RowIndex >= 0) await EditAsync(); };

        var menu = new ContextMenuStrip { RightToLeft = RightToLeft.Yes };
        menu.Items.Add(MenuItem("تعديل", async (_, _) => await EditAsync()));
        menu.Items.Add(MenuItem("تفعيل / إيقاف", async (_, _) => await ToggleAsync()));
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

    private Doctor? Selected => _grid.CurrentRow?.Tag as Doctor;

    public override async Task RefreshAsync()
    {
        if (!CheckConnection()) { _grid.Rows.Clear(); _footer.Text = ""; return; }
        await ReloadAsync();
    }

    private Task ReloadAsync() => CheckConnection() ? RunAsync(LoadAsync) : Task.CompletedTask;

    private async Task LoadAsync()
    {
        if (Data == null) return;
        var list = await Data.GetDoctorsAsync();
        int? keep = Selected?.Id;
        _grid.SuspendLayout();
        _grid.Rows.Clear();
        foreach (var d in list)
        {
            int i = _grid.Rows.Add(d.FullName, d.Specialty ?? "", d.Phone ?? "", Theme.Money(d.ConsultationFee), d.IsActive ? "نعم" : "لا");
            var row = _grid.Rows[i];
            row.Tag = d;
            row.Cells["active"].Style.ForeColor = d.IsActive ? Theme.Success : Theme.Danger;
            row.Cells["active"].Style.Font = Theme.BoldFont;
            if (keep == d.Id) { row.Selected = true; _grid.CurrentCell = row.Cells[0]; }
        }
        _grid.ResumeLayout();
        _footer.Text = $"عدد الأطباء: {list.Count}";
    }

    private async Task AddAsync()
    {
        if (!CheckConnection()) return;
        using var f = new DoctorEditForm(Data!, null);
        if (f.ShowDialog(FindForm()) == DialogResult.OK) await ReloadAsync();
    }

    private async Task EditAsync()
    {
        if (!CheckConnection()) return;
        var d = Selected;
        if (d == null) { Msg.Info("اختر طبيباً أولاً."); return; }
        using var f = new DoctorEditForm(Data!, d);
        if (f.ShowDialog(FindForm()) == DialogResult.OK) await ReloadAsync();
    }

    private async Task ToggleAsync()
    {
        var d = Selected;
        if (d == null) { Msg.Info("اختر طبيباً أولاً."); return; }
        await RunAsync(async () =>
        {
            d.IsActive = !d.IsActive;
            await Data!.UpdateDoctorAsync(d);
            await LoadAsync();
        });
    }

    private async Task DeleteAsync()
    {
        var d = Selected;
        if (d == null) { Msg.Info("اختر طبيباً أولاً."); return; }
        if (!Msg.Confirm($"هل تريد حذف الطبيب \"{d.FullName}\"؟")) return;
        await RunAsync(async () =>
        {
            await Data!.DeleteDoctorAsync(d.Id);
            await LoadAsync();
        });
    }
}
