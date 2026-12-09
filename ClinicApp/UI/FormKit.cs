using ClinicApp.UI;

namespace ClinicApp.UI;

/// <summary>Small helpers to build simple label/field dialogs.</summary>
public static class FormKit
{
    public static void SetupDialog(Form f, string title, Size clientSize)
    {
        f.Text = title;
        f.RightToLeft = RightToLeft.Yes;
        f.RightToLeftLayout = true;
        f.Font = Theme.BaseFont;
        f.BackColor = Theme.Card;
        f.FormBorderStyle = FormBorderStyle.FixedDialog;
        f.MaximizeBox = false;
        f.MinimizeBox = false;
        f.ShowInTaskbar = false;
        f.StartPosition = FormStartPosition.CenterParent;
        f.ClientSize = clientSize;
    }

    public static TableLayoutPanel CreateFieldGrid()
    {
        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            Padding = new Padding(20, 16, 20, 8),
            AutoScroll = true
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        return grid;
    }

    public static void AddRow(TableLayoutPanel grid, string label, Control c, bool tall = false)
    {
        int r = grid.RowCount++;
        grid.RowStyles.Add(tall ? new RowStyle(SizeType.Percent, 100) : new RowStyle(SizeType.AutoSize));
        var l = Theme.CreateFieldLabel(label);
        l.Anchor = tall ? AnchorStyles.Top | AnchorStyles.Right : AnchorStyles.Right;
        grid.Controls.Add(l, 0, r);
        c.Margin = new Padding(3, 5, 3, 5);
        c.Dock = DockStyle.Fill;
        grid.Controls.Add(c, 1, r);
    }

    public static FlowLayoutPanel CreateButtonBar(params Button[] buttons)
    {
        var bar = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 56,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(16, 10, 16, 10),
            BackColor = Theme.Background
        };
        bar.Controls.AddRange(buttons);
        return bar;
    }
}
