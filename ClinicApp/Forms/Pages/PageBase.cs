using ClinicApp.Data;
using ClinicApp.UI;

namespace ClinicApp.Forms.Pages;

/// <summary>Base class for all pages hosted in the main content panel.</summary>
public abstract class PageBase : UserControl
{
    private readonly Label _noConnection;
    private bool _busy;

    protected MainForm Main { get; }
    protected IClinicDataService? Data => Main.Data;
    public abstract string PageTitle { get; }

    protected PageBase(MainForm main)
    {
        Main = main;
        RightToLeft = RightToLeft.Yes;
        BackColor = Theme.Background;
        Font = Theme.BaseFont;
        Padding = new Padding(16);

        _noConnection = new Label
        {
            Text = "لا يوجد اتصال بقاعدة البيانات\r\nيرجى ضبط الاتصال من صفحة الإعدادات",
            TextAlign = ContentAlignment.MiddleCenter,
            Font = Theme.H2,
            ForeColor = Theme.TextMuted,
            BackColor = Theme.Background,
            Visible = false,
            AutoSize = false,
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
            Location = Point.Empty,
            Size = ClientSize
        };
        Controls.Add(_noConnection);
        Resize += (_, _) => _noConnection.Size = ClientSize;
    }

    /// <summary>Reload data from the database (called when the page is shown or the connection changes).</summary>
    public abstract Task RefreshAsync();

    /// <summary>Shows the "no connection" overlay when Data is null. Returns true if a connection exists.</summary>
    protected bool CheckConnection()
    {
        bool ok = Data != null;
        _noConnection.Visible = !ok;
        if (!ok) _noConnection.BringToFront();
        return ok;
    }

    /// <summary>Runs an async operation with a wait cursor and error reporting. Ignores re-entrant calls.</summary>
    protected async Task RunAsync(Func<Task> work)
    {
        if (_busy) return;
        _busy = true;
        UseWaitCursor = true;
        try
        {
            await work();
        }
        catch (Exception ex)
        {
            Msg.Error(ex.Message);
        }
        finally
        {
            UseWaitCursor = false;
            _busy = false;
        }
    }

    protected static ToolStripMenuItem MenuItem(string text, EventHandler onClick)
    {
        var item = new ToolStripMenuItem(text);
        item.Click += onClick;
        return item;
    }

    /// <summary>Opens the appointment editor and returns true if saved.</summary>
    protected bool OpenAppointmentEditor(Models.Appointment? existing, int? patientId = null)
    {
        if (Data == null) { Msg.Warn("لا يوجد اتصال بقاعدة البيانات"); return false; }
        using var f = new AppointmentEditForm(Data, Main.Settings, existing, patientId);
        return f.ShowDialog(FindForm()) == DialogResult.OK;
    }
}
