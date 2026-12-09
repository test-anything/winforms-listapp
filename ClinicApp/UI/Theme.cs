using System.Drawing;
using System.Windows.Forms;
using ClinicApp.Config;
using ClinicApp.Models;

namespace ClinicApp.UI;

public enum ButtonKind { Primary, Secondary, Danger, Success }

/// <summary>Colors, fonts and styling helpers shared by all screens.</summary>
public static class Theme
{
    public static readonly Color Primary = ColorTranslator.FromHtml("#0F766E");
    public static readonly Color PrimaryDark = ColorTranslator.FromHtml("#115E59");
    public static readonly Color PrimaryLight = ColorTranslator.FromHtml("#CCFBF1");
    public static readonly Color Sidebar = ColorTranslator.FromHtml("#1E293B");
    public static readonly Color SidebarHover = ColorTranslator.FromHtml("#334155");
    public static readonly Color Background = ColorTranslator.FromHtml("#F1F5F9");
    public static readonly Color Card = Color.White;
    public static readonly Color Border = ColorTranslator.FromHtml("#E2E8F0");
    public static readonly Color Text = ColorTranslator.FromHtml("#0F172A");
    public static readonly Color TextMuted = ColorTranslator.FromHtml("#64748B");
    public static readonly Color Success = ColorTranslator.FromHtml("#16A34A");
    public static readonly Color Danger = ColorTranslator.FromHtml("#DC2626");
    public static readonly Color Warning = ColorTranslator.FromHtml("#D97706");
    public static readonly Color Info = ColorTranslator.FromHtml("#2563EB");
    public static readonly Color RowAlt = ColorTranslator.FromHtml("#F8FAFC");

    public static readonly Font BaseFont = new("Segoe UI", 10F);
    public static readonly Font BoldFont = new("Segoe UI", 10F, FontStyle.Bold);
    public static readonly Font H1 = new("Segoe UI", 20F, FontStyle.Bold);
    public static readonly Font H2 = new("Segoe UI", 16F, FontStyle.Bold);
    public static readonly Font Small = new("Segoe UI", 9F);

    // ---------- Display names ----------
    public static string StatusName(AppointmentStatus s) => s switch
    {
        AppointmentStatus.Scheduled => "مجدول",
        AppointmentStatus.Confirmed => "مؤكد",
        AppointmentStatus.Completed => "مكتمل",
        AppointmentStatus.Cancelled => "ملغي",
        AppointmentStatus.NoShow => "لم يحضر",
        _ => s.ToString()
    };

    public static Color StatusColor(AppointmentStatus s) => s switch
    {
        AppointmentStatus.Scheduled => Info,
        AppointmentStatus.Confirmed => Primary,
        AppointmentStatus.Completed => Success,
        AppointmentStatus.Cancelled => Danger,
        AppointmentStatus.NoShow => Warning,
        _ => TextMuted
    };

    public static string GenderName(Gender g) => g == Gender.Male ? "ذكر" : "أنثى";

    public static string DbTypeName(DatabaseType t) => t switch
    {
        DatabaseType.SQLite => "SQLite (ملف محلي)",
        DatabaseType.MySql => "MySQL / MariaDB",
        DatabaseType.SqlServer => "SQL Server",
        DatabaseType.PostgreSql => "PostgreSQL",
        DatabaseType.Oracle => "Oracle",
        _ => t.ToString()
    };

    public static string DbTypeShort(DatabaseType t) => t switch
    {
        DatabaseType.SQLite => "SQLite",
        DatabaseType.MySql => "MySQL",
        DatabaseType.SqlServer => "SQL Server",
        DatabaseType.PostgreSql => "PostgreSQL",
        DatabaseType.Oracle => "Oracle",
        _ => t.ToString()
    };

    public static string Money(decimal v) => v.ToString("N2", System.Globalization.CultureInfo.InvariantCulture);

    public static string AgeText(DateTime? birth)
    {
        if (birth == null) return "";
        var today = DateTime.Today;
        int age = today.Year - birth.Value.Year;
        if (birth.Value.Date > today.AddYears(-age)) age--;
        return age < 0 ? "" : age.ToString();
    }

    // ---------- Styling ----------
    public static Button StyleButton(Button b, ButtonKind kind = ButtonKind.Primary)
    {
        Color back, fore, border;
        switch (kind)
        {
            case ButtonKind.Primary: back = Primary; fore = Color.White; border = Primary; break;
            case ButtonKind.Danger: back = Danger; fore = Color.White; border = Danger; break;
            case ButtonKind.Success: back = Success; fore = Color.White; border = Success; break;
            default: back = Color.White; fore = Text; border = ColorTranslator.FromHtml("#CBD5E1"); break;
        }
        b.FlatStyle = FlatStyle.Flat;
        b.FlatAppearance.BorderSize = 1;
        b.FlatAppearance.BorderColor = border;
        b.BackColor = back;
        b.ForeColor = fore;
        b.Font = BaseFont;
        b.Cursor = Cursors.Hand;
        b.UseVisualStyleBackColor = false;
        b.AutoSize = true;
        b.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        b.MinimumSize = new Size(80, 34);
        b.Padding = new Padding(10, 0, 10, 0);
        b.Margin = new Padding(4);
        b.FlatAppearance.MouseOverBackColor = kind == ButtonKind.Secondary ? ColorTranslator.FromHtml("#F1F5F9") : ControlPaint.Dark(back, 0.08f);
        b.FlatAppearance.MouseDownBackColor = kind == ButtonKind.Secondary ? ColorTranslator.FromHtml("#E2E8F0") : ControlPaint.Dark(back, 0.15f);
        return b;
    }

    public static Button MakeButton(string text, ButtonKind kind = ButtonKind.Primary, EventHandler? onClick = null)
    {
        var b = new Button { Text = text };
        StyleButton(b, kind);
        if (onClick != null) b.Click += onClick;
        return b;
    }

    public static void StyleGrid(DataGridView g)
    {
        g.RightToLeft = RightToLeft.Yes;
        g.BackgroundColor = Card;
        g.BorderStyle = BorderStyle.None;
        g.RowHeadersVisible = false;
        g.AllowUserToAddRows = false;
        g.AllowUserToDeleteRows = false;
        g.AllowUserToResizeRows = false;
        g.ReadOnly = true;
        g.MultiSelect = false;
        g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        g.EnableHeadersVisualStyles = false;
        g.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        g.GridColor = Border;
        g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        g.ColumnHeadersHeight = 40;
        g.RowTemplate.Height = 34;
        g.Font = BaseFont;
        g.DefaultCellStyle.BackColor = Card;
        g.DefaultCellStyle.ForeColor = Text;
        g.DefaultCellStyle.SelectionBackColor = PrimaryLight;
        g.DefaultCellStyle.SelectionForeColor = Text;
        g.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        g.AlternatingRowsDefaultCellStyle.BackColor = RowAlt;
        g.ColumnHeadersDefaultCellStyle.BackColor = Primary;
        g.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        g.ColumnHeadersDefaultCellStyle.SelectionBackColor = Primary;
        g.ColumnHeadersDefaultCellStyle.SelectionForeColor = Color.White;
        g.ColumnHeadersDefaultCellStyle.Font = BoldFont;
        g.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
    }

    public static DataGridViewTextBoxColumn AddColumn(DataGridView g, string name, string header, float fillWeight = 100, int minWidth = 50)
    {
        var c = new DataGridViewTextBoxColumn
        {
            Name = name,
            HeaderText = header,
            FillWeight = fillWeight,
            MinimumWidth = minWidth,
            SortMode = DataGridViewColumnSortMode.Automatic
        };
        g.Columns.Add(c);
        return c;
    }

    /// <summary>Creates a dashboard stat card. The value label is returned so it can be updated.</summary>
    public static Panel CreateCard(string title, string value, Color accent, out Label valueLabel)
    {
        var card = new Panel
        {
            Size = new Size(190, 96),
            BackColor = Card,
            Margin = new Padding(8),
            Padding = new Padding(0)
        };
        var bar = new Panel { Dock = DockStyle.Right, Width = 6, BackColor = accent };
        var inner = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(12, 8, 12, 8),
            BackColor = Card
        };
        inner.RowStyles.Add(new RowStyle(SizeType.Percent, 60));
        inner.RowStyles.Add(new RowStyle(SizeType.Percent, 40));
        valueLabel = new Label
        {
            Text = value,
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 22F, FontStyle.Bold),
            ForeColor = accent,
            TextAlign = ContentAlignment.MiddleRight,
            AutoSize = false
        };
        var titleLabel = new Label
        {
            Text = title,
            Dock = DockStyle.Fill,
            Font = Small,
            ForeColor = TextMuted,
            TextAlign = ContentAlignment.TopRight,
            AutoSize = false
        };
        inner.Controls.Add(valueLabel, 0, 0);
        inner.Controls.Add(titleLabel, 0, 1);
        card.Controls.Add(inner);
        card.Controls.Add(bar);
        return card;
    }

    public static Label CreateFieldLabel(string text) => new()
    {
        Text = text,
        AutoSize = true,
        Anchor = AnchorStyles.Right,
        Margin = new Padding(3, 8, 8, 3),
        ForeColor = Text,
        Font = BaseFont
    };
}

/// <summary>RTL message boxes.</summary>
public static class Msg
{
    private const MessageBoxOptions Rtl = MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign;

    public static void Info(string text, string title = "نظام حجوزات العيادة") =>
        MessageBox.Show(text, title, MessageBoxButtons.OK, MessageBoxIcon.Information, MessageBoxDefaultButton.Button1, Rtl);

    public static void Warn(string text, string title = "تنبيه") =>
        MessageBox.Show(text, title, MessageBoxButtons.OK, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button1, Rtl);

    public static void Error(string text, string title = "خطأ") =>
        MessageBox.Show(text, title, MessageBoxButtons.OK, MessageBoxIcon.Error, MessageBoxDefaultButton.Button1, Rtl);

    public static bool Confirm(string text, string title = "تأكيد") =>
        MessageBox.Show(text, title, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2, Rtl) == DialogResult.Yes;
}
