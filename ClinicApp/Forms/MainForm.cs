using ClinicApp.Config;
using ClinicApp.Data;
using ClinicApp.Forms.Pages;
using ClinicApp.UI;

namespace ClinicApp.Forms;

public enum PageKey { Dashboard, Appointments, Patients, Doctors, Settings }

public class MainForm : Form
{
    private readonly Panel _sidebar = new();
    private readonly Label _clinicLabel = new();
    private readonly Panel _header = new();
    private readonly Label _pageTitle = new();
    private readonly Label _connLabel = new();
    private readonly Panel _content = new();
    private readonly StatusStrip _status = new();
    private readonly ToolStripStatusLabel _statusTime = new();
    private readonly ToolStripStatusLabel _statusDb = new();
    private readonly System.Windows.Forms.Timer _clock = new() { Interval = 1000 };
    private readonly Dictionary<PageKey, Button> _navButtons = new();
    private readonly Dictionary<PageKey, PageBase> _pages = new();
    private PageKey? _current;
    private bool _busy;

    public IClinicDataService? Data { get; private set; }
    public AppSettings Settings { get; private set; } = new();

    public MainForm()
    {
        Text = "نظام حجوزات العيادة";
        RightToLeft = RightToLeft.Yes;
        RightToLeftLayout = true;
        Font = Theme.BaseFont;
        MinimumSize = new Size(1150, 720);
        Size = new Size(1280, 780);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Theme.Background;

        BuildLayout();
        _clock.Tick += (_, _) => UpdateStatusBar();
        _clock.Start();
        Load += async (_, _) => await InitializeAsync();
        FormClosed += (_, _) => _clock.Dispose();
    }

    // ---------------- Layout ----------------
    private void BuildLayout()
    {
        // Content area
        _content.Dock = DockStyle.Fill;
        _content.BackColor = Theme.Background;

        // Header
        _header.Dock = DockStyle.Top;
        _header.Height = 64;
        _header.BackColor = Theme.Card;
        _header.Padding = new Padding(20, 0, 20, 0);
        var headerLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Theme.Card
        };
        headerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        headerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _pageTitle.Font = Theme.H2;
        _pageTitle.ForeColor = Theme.Text;
        _pageTitle.Dock = DockStyle.Fill;
        _pageTitle.TextAlign = ContentAlignment.MiddleRight;
        _connLabel.AutoSize = true;
        _connLabel.Font = Theme.BoldFont;
        _connLabel.Anchor = AnchorStyles.None;
        _connLabel.Padding = new Padding(12, 6, 12, 6);
        headerLayout.Controls.Add(_pageTitle, 0, 0);
        headerLayout.Controls.Add(_connLabel, 1, 0);
        _header.Controls.Add(headerLayout);
        var headerLine = new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Theme.Border };

        // Status strip
        _status.BackColor = Theme.Card;
        _status.RightToLeft = RightToLeft.Yes;
        _statusDb.Spring = true;
        _statusDb.TextAlign = ContentAlignment.MiddleRight;
        _statusDb.ForeColor = Theme.TextMuted;
        _statusTime.ForeColor = Theme.TextMuted;
        _status.Items.Add(_statusDb);
        _status.Items.Add(_statusTime);

        // Sidebar
        _sidebar.Dock = DockStyle.Left; // mirrored by RightToLeftLayout => appears on the right
        _sidebar.Width = 230;
        _sidebar.BackColor = Theme.Sidebar;

        var brand = new Panel { Dock = DockStyle.Top, Height = 110, BackColor = Theme.Sidebar };
        var appTitle = new Label
        {
            Text = "نظام حجوزات العيادة",
            Dock = DockStyle.Top,
            Height = 44,
            Font = new Font("Segoe UI", 13F, FontStyle.Bold),
            ForeColor = Color.White,
            TextAlign = ContentAlignment.BottomCenter
        };
        _clinicLabel.Dock = DockStyle.Fill;
        _clinicLabel.Font = Theme.BaseFont;
        _clinicLabel.ForeColor = ColorTranslator.FromHtml("#5EEAD4");
        _clinicLabel.TextAlign = ContentAlignment.TopCenter;
        _clinicLabel.Padding = new Padding(0, 6, 0, 0);
        brand.Controls.Add(_clinicLabel);
        brand.Controls.Add(appTitle);

        var nav = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = Theme.Sidebar,
            Padding = new Padding(0, 10, 0, 0)
        };
        AddNav(nav, PageKey.Dashboard, "لوحة التحكم");
        AddNav(nav, PageKey.Appointments, "الحجوزات");
        AddNav(nav, PageKey.Patients, "المرضى");
        AddNav(nav, PageKey.Doctors, "الأطباء");
        AddNav(nav, PageKey.Settings, "الإعدادات");

        _sidebar.Controls.Add(nav);
        _sidebar.Controls.Add(brand);

        // Order matters for docking: add Fill first, then edges.
        Controls.Add(_content);
        Controls.Add(headerLine);
        Controls.Add(_header);
        Controls.Add(_sidebar);
        Controls.Add(_status);
    }

    private void AddNav(FlowLayoutPanel host, PageKey key, string text)
    {
        var b = new Button
        {
            Text = "   " + text,
            Width = 230,
            Height = 48,
            Margin = new Padding(0, 0, 0, 2),
            FlatStyle = FlatStyle.Flat,
            BackColor = Theme.Sidebar,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 11F),
            TextAlign = ContentAlignment.MiddleRight,
            Padding = new Padding(0, 0, 20, 0),
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false
        };
        b.FlatAppearance.BorderSize = 0;
        b.FlatAppearance.MouseOverBackColor = Theme.SidebarHover;
        b.FlatAppearance.MouseDownBackColor = Theme.Primary;
        b.Click += async (_, _) => await NavigateAsync(key);
        _navButtons[key] = b;
        host.Controls.Add(b);
    }

    private PageBase GetPage(PageKey key)
    {
        if (_pages.TryGetValue(key, out var p)) return p;
        p = key switch
        {
            PageKey.Dashboard => new DashboardPage(this),
            PageKey.Appointments => new AppointmentsPage(this),
            PageKey.Patients => new PatientsPage(this),
            PageKey.Doctors => new DoctorsPage(this),
            _ => new SettingsPage(this)
        };
        p.Dock = DockStyle.Fill;
        _pages[key] = p;
        return p;
    }

    // ---------------- Navigation ----------------
    public async Task NavigateAsync(PageKey key)
    {
        var page = GetPage(key);
        _content.SuspendLayout();
        _content.Controls.Clear();
        _content.Controls.Add(page);
        _content.ResumeLayout();
        _current = key;
        _pageTitle.Text = page.PageTitle;
        foreach (var kv in _navButtons)
        {
            bool active = kv.Key == key;
            kv.Value.BackColor = active ? Theme.Primary : Theme.Sidebar;
            kv.Value.Font = new Font("Segoe UI", 11F, active ? FontStyle.Bold : FontStyle.Regular);
        }
        try { await page.RefreshAsync(); }
        catch (Exception ex) { Msg.Error(ex.Message); }
    }

    // ---------------- Connection ----------------
    private async Task InitializeAsync()
    {
        try
        {
            Settings = SettingsStore.Load();
        }
        catch (Exception ex)
        {
            Msg.Error("تعذر تحميل الإعدادات: " + ex.Message);
            Settings = new AppSettings();
        }
        UpdateClinicName();
        UpdateConnectionIndicator();
        bool ok = await ReloadConnectionAsync(refreshPage: false);
        await NavigateAsync(ok ? PageKey.Dashboard : PageKey.Settings);
    }

    public ConnectionProfile? ActiveProfile =>
        Settings.Profiles.FirstOrDefault(p => p.Id == Settings.ActiveProfileId) ?? Settings.Profiles.FirstOrDefault();

    /// <summary>Connects using the active profile, ensures the schema and seeds sample data.</summary>
    public async Task<bool> ReloadConnectionAsync() => await ReloadConnectionAsync(true);

    private async Task<bool> ReloadConnectionAsync(bool refreshPage)
    {
        if (_busy) return false;
        _busy = true;
        UseWaitCursor = true;
        _sidebar.Enabled = false;
        try
        {
            var profile = ActiveProfile;
            if (profile == null)
            {
                Data = null;
                Msg.Warn("لا توجد اتصالات محفوظة. أضف اتصالاً من صفحة الإعدادات.");
                return false;
            }
            var svc = new ClinicDataService(profile);
            try
            {
                // EnsureSchema creates the database itself when missing (MySQL / SQL Server / PostgreSQL).
                await svc.EnsureSchemaAsync();
            }
            catch (Exception ex)
            {
                Data = null;
                Msg.Error("تعذر الاتصال بقاعدة البيانات:\r\n" + ex.Message + "\r\n\r\nيرجى تعديل إعدادات الاتصال.");
                return false;
            }
            await svc.SeedSampleDataAsync();
            Data = svc;
            return true;
        }
        catch (Exception ex)
        {
            Data = null;
            Msg.Error("حدث خطأ أثناء الاتصال: " + ex.Message);
            return false;
        }
        finally
        {
            _busy = false;
            UseWaitCursor = false;
            _sidebar.Enabled = true;
            UpdateConnectionIndicator();
            UpdateStatusBar();
            if (refreshPage && _current != null)
            {
                try { await GetPage(_current.Value).RefreshAsync(); } catch { /* shown by page */ }
            }
        }
    }

    public void UpdateClinicName() => _clinicLabel.Text = Settings.ClinicName;

    public void UpdateConnectionIndicator()
    {
        var p = Data?.Profile;
        if (p != null)
        {
            var shortType = Theme.DbTypeShort(p.Type);
            _connLabel.Text = p.Name.Contains(shortType, StringComparison.OrdinalIgnoreCase)
                ? $"●  {p.Name}"
                : $"●  {p.Name}  ({shortType})";
            _connLabel.ForeColor = Theme.Success;
            _connLabel.BackColor = ColorTranslator.FromHtml("#F0FDF4");
        }
        else
        {
            _connLabel.Text = "●  غير متصل";
            _connLabel.ForeColor = Theme.Danger;
            _connLabel.BackColor = ColorTranslator.FromHtml("#FEF2F2");
        }
    }

    private void UpdateStatusBar()
    {
        _statusTime.Text = DateTime.Now.ToString("yyyy/MM/dd   HH:mm:ss");
        var p = Data?.Profile;
        _statusDb.Text = p == null
            ? "قاعدة البيانات: غير متصل"
            : $"قاعدة البيانات: {Theme.DbTypeName(p.Type)} — {p.Name}";
    }
}
