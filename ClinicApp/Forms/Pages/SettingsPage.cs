using System.Text.RegularExpressions;
using ClinicApp.Config;
using ClinicApp.Data;
using ClinicApp.UI;

namespace ClinicApp.Forms.Pages;

/// <summary>Connection profiles manager + clinic settings.</summary>
public class SettingsPage : PageBase
{
    // profiles list
    private readonly ListBox _list = new();

    // editor controls
    private readonly TextBox _name = new();
    private readonly ComboBox _type = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox _filePath = new();
    private readonly Button _browse;
    private readonly TextBox _host = new();
    private readonly NumericUpDown _port = new() { Minimum = 0, Maximum = 65535 };
    private readonly Label _dbLabel = new();
    private readonly TextBox _database = new();
    private readonly TextBox _user = new();
    private readonly TextBox _password = new() { UseSystemPasswordChar = true };
    private readonly CheckBox _showPwd = new() { Text = "إظهار", AutoSize = true };
    private readonly CheckBox _winAuth = new() { Text = "مصادقة Windows", AutoSize = true };
    private readonly CheckBox _trustCert = new() { Text = "الوثوق بشهادة الخادم", AutoSize = true };
    private readonly NumericUpDown _timeout = new() { Minimum = 1, Maximum = 600, Value = 15 };
    private readonly TextBox _extra = new();
    private readonly CheckBox _advanced = new() { Text = "متقدم: استخدام سلسلة اتصال مخصصة", AutoSize = true };
    private readonly TextBox _custom = new() { Multiline = true, Height = 60, ScrollBars = ScrollBars.Vertical };
    private readonly TextBox _preview = new() { Multiline = true, ReadOnly = true, Height = 60, BackColor = ColorTranslator.FromHtml("#F8FAFC"), ScrollBars = ScrollBars.Vertical, RightToLeft = RightToLeft.No };

    private readonly Dictionary<string, Control[]> _rows = new();
    private readonly Label _result = new();
    private readonly ProgressBar _progress = new() { Style = ProgressBarStyle.Marquee, MarqueeAnimationSpeed = 30, Height = 8, Visible = false };
    private readonly List<Button> _actionButtons = new();

    // clinic settings
    private readonly TextBox _clinicName = new();
    private readonly NumericUpDown _defMinutes = new() { Minimum = 5, Maximum = 480, Increment = 5, Value = 30 };
    private readonly DateTimePicker _dayStart = new() { Format = DateTimePickerFormat.Custom, CustomFormat = "hh:mm tt", ShowUpDown = true };
    private readonly DateTimePicker _dayEnd = new() { Format = DateTimePickerFormat.Custom, CustomFormat = "hh:mm tt", ShowUpDown = true };

    private ConnectionProfile? _current;
    private bool _loading;
    private bool _dirty;

    public override string PageTitle => "الإعدادات";

    private sealed class TypeItem
    {
        public DatabaseType Type { get; }
        public TypeItem(DatabaseType t) => Type = t;
        public override string ToString() => Theme.DbTypeName(Type);
    }

    private sealed class ProfileItem
    {
        public ConnectionProfile Profile { get; }
        public bool Active { get; }
        public ProfileItem(ConnectionProfile p, bool active) { Profile = p; Active = active; }
        public override string ToString() => $"{(Active ? "✔ (نشط) " : "")}{Profile.Name} — {Theme.DbTypeShort(Profile.Type)}";
    }

    public SettingsPage(MainForm main) : base(main)
    {
        _browse = Theme.MakeButton("استعراض...", ButtonKind.Secondary, OnBrowse);

        var scroller = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Theme.Background };
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1, BackColor = Theme.Background
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var split = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Height = 700, BackColor = Theme.Background };
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 290));
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        split.Controls.Add(BuildProfilesCard(), 0, 0);
        split.Controls.Add(BuildEditorCard(), 1, 0);
        root.Controls.Add(split, 0, 0);
        root.Controls.Add(BuildClinicCard(), 0, 1);

        scroller.Controls.Add(root);
        Controls.Add(scroller);
        scroller.SendToBack();

        foreach (var t in Enum.GetValues<DatabaseType>()) _type.Items.Add(new TypeItem(t));
        WireEditorEvents();
        _list.SelectedIndexChanged += (_, _) => OnProfileSelected();
        LoadClinicSettings();
    }

    // ------------------------------------------------------------------ UI building
    private Panel Card(string title, Control body)
    {
        var card = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Card, Padding = new Padding(14), Margin = new Padding(6) };
        var head = new Label { Text = title, Dock = DockStyle.Top, Height = 34, Font = new Font("Segoe UI", 12F, FontStyle.Bold), ForeColor = Theme.Primary, TextAlign = ContentAlignment.MiddleRight };
        body.Dock = DockStyle.Fill;
        card.Controls.Add(body);
        card.Controls.Add(head);
        return card;
    }

    private Control BuildProfilesCard()
    {
        var body = new Panel { BackColor = Theme.Card };
        _list.Dock = DockStyle.Fill;
        _list.Font = Theme.BaseFont;
        _list.IntegralHeight = false;
        _list.BorderStyle = BorderStyle.FixedSingle;
        _list.ItemHeight = 24;
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 46, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 6, 0, 0) };
        buttons.Controls.Add(Theme.MakeButton("جديد", ButtonKind.Primary, (_, _) => NewProfile()));
        buttons.Controls.Add(Theme.MakeButton("نسخ", ButtonKind.Secondary, (_, _) => CopyProfile()));
        buttons.Controls.Add(Theme.MakeButton("حذف", ButtonKind.Danger, (_, _) => DeleteProfile()));
        body.Controls.Add(_list);
        body.Controls.Add(buttons);
        return Card("الاتصالات المحفوظة", body);
    }

    private (Label, Control) AddRow(TableLayoutPanel grid, string key, string label, Control c, Label? existingLabel = null)
    {
        int r = grid.RowCount++;
        grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var l = existingLabel ?? Theme.CreateFieldLabel(label);
        if (existingLabel != null) { l.Text = label; l.AutoSize = true; l.Anchor = AnchorStyles.Right; l.Margin = new Padding(3, 8, 8, 3); }
        c.Margin = new Padding(3, 5, 3, 5);
        c.Dock = DockStyle.Fill;
        grid.Controls.Add(l, 0, r);
        grid.Controls.Add(c, 1, r);
        _rows[key] = new Control[] { l, c };
        return (l, c);
    }

    private Control BuildEditorCard()
    {
        var stack = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1, BackColor = Theme.Card };
        stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var grid = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2, BackColor = Theme.Card };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        AddRow(grid, "name", "اسم الاتصال", _name);
        AddRow(grid, "type", "نوع قاعدة البيانات", _type);

        var pathRow = new TableLayoutPanel { ColumnCount = 2, AutoSize = true };
        pathRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        pathRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _filePath.Dock = DockStyle.Fill;
        _filePath.Margin = new Padding(0, 3, 0, 3);
        pathRow.Controls.Add(_filePath, 0, 0);
        pathRow.Controls.Add(_browse, 1, 0);
        AddRow(grid, "file", "مسار الملف", pathRow);

        AddRow(grid, "host", "الخادم (Host)", _host);
        AddRow(grid, "port", "المنفذ (Port)", _port);
        AddRow(grid, "db", "قاعدة البيانات", _database, _dbLabel);
        AddRow(grid, "user", "اسم المستخدم", _user);

        var pwdRow = new TableLayoutPanel { ColumnCount = 2, AutoSize = true };
        pwdRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        pwdRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _password.Dock = DockStyle.Fill;
        _password.Margin = new Padding(0, 3, 0, 3);
        _showPwd.Margin = new Padding(8, 6, 0, 0);
        pwdRow.Controls.Add(_password, 0, 0);
        pwdRow.Controls.Add(_showPwd, 1, 0);
        AddRow(grid, "pass", "كلمة المرور", pwdRow);

        AddRow(grid, "winauth", "", _winAuth);
        AddRow(grid, "trust", "", _trustCert);
        AddRow(grid, "timeout", "مهلة الاتصال (ثواني)", _timeout);
        AddRow(grid, "extra", "خيارات إضافية", _extra);
        AddRow(grid, "adv", "", _advanced);
        AddRow(grid, "custom", "سلسلة الاتصال", _custom);
        AddRow(grid, "preview", "معاينة (مخفية)", _preview);
        _winAuth.Dock = DockStyle.None;
        _trustCert.Dock = DockStyle.None;
        _advanced.Dock = DockStyle.None;
        stack.Controls.Add(grid, 0, 0);

        // action buttons
        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.RightToLeft, WrapContents = true, Margin = new Padding(0, 8, 0, 0) };
        var btnTest = Theme.MakeButton("فحص الاتصال", ButtonKind.Secondary, async (_, _) => await TestAsync());
        var btnSave = Theme.MakeButton("حفظ", ButtonKind.Primary, (_, _) => SaveProfile());
        var btnActivate = Theme.MakeButton("تعيين كاتصال نشط والاتصال", ButtonKind.Success, async (_, _) => await ActivateAsync());
        var btnSchema = Theme.MakeButton("إنشاء الجداول", ButtonKind.Secondary, async (_, _) => await CreateSchemaAsync());
        _actionButtons.AddRange(new[] { btnTest, btnSave, btnActivate, btnSchema });
        foreach (var b in _actionButtons) actions.Controls.Add(b);
        stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        stack.Controls.Add(actions, 0, 1);

        _result.AutoSize = true;
        _result.MaximumSize = new Size(640, 0);
        _result.Font = Theme.BoldFont;
        _result.Margin = new Padding(6, 8, 6, 4);
        stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        stack.Controls.Add(_result, 0, 2);
        _progress.Dock = DockStyle.Fill;
        _progress.Margin = new Padding(6, 2, 6, 2);
        stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        stack.Controls.Add(_progress, 0, 3);

        var host = new Panel { AutoScroll = true, BackColor = Theme.Card };
        host.Controls.Add(stack);
        return Card("تفاصيل الاتصال", host);
    }

    private Control BuildClinicCard()
    {
        var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 2, AutoSize = true, BackColor = Theme.Card };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        void Put(string label, Control c, int col, int row)
        {
            grid.Controls.Add(Theme.CreateFieldLabel(label), col, row);
            c.Dock = DockStyle.Fill;
            c.Margin = new Padding(3, 5, 12, 5);
            grid.Controls.Add(c, col + 1, row);
        }
        Put("اسم العيادة", _clinicName, 0, 0);
        Put("مدة الموعد الافتراضية (دقيقة)", _defMinutes, 2, 0);
        Put("بداية الدوام", _dayStart, 0, 1);
        Put("نهاية الدوام", _dayEnd, 2, 1);

        var body = new Panel { AutoSize = true, BackColor = Theme.Card };
        var save = Theme.MakeButton("حفظ إعدادات العيادة", ButtonKind.Primary, (_, _) => SaveClinicSettings());
        var bar = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, FlowDirection = FlowDirection.RightToLeft };
        bar.Controls.Add(save);
        body.Controls.Add(grid);
        body.Controls.Add(bar);
        var card = Card("إعدادات العيادة", body);
        card.Dock = DockStyle.Top;
        card.AutoSize = true;
        card.Height = 190;
        return card;
    }

    // ------------------------------------------------------------------ editor wiring
    private void WireEditorEvents()
    {
        void Touch(object? s, EventArgs e) => OnEditorChanged();
        _name.TextChanged += Touch;
        _filePath.TextChanged += Touch;
        _host.TextChanged += Touch;
        _port.ValueChanged += Touch;
        _database.TextChanged += Touch;
        _user.TextChanged += Touch;
        _password.TextChanged += Touch;
        _timeout.ValueChanged += Touch;
        _extra.TextChanged += Touch;
        _custom.TextChanged += Touch;
        _winAuth.CheckedChanged += (s, e) => { ApplyVisibility(); OnEditorChanged(); };
        _trustCert.CheckedChanged += Touch;
        _advanced.CheckedChanged += (s, e) => { ApplyVisibility(); OnEditorChanged(); };
        _showPwd.CheckedChanged += (_, _) => _password.UseSystemPasswordChar = !_showPwd.Checked;
        _type.SelectedIndexChanged += (_, _) =>
        {
            if (_loading) return;
            var t = SelectedType;
            _loading = true;
            try
            {
                if (t != DatabaseType.SQLite)
                    _port.Value = Math.Clamp(ConnectionStringBuilder.DefaultPort(t), 0, 65535);
                else if (string.IsNullOrWhiteSpace(_filePath.Text))
                    _filePath.Text = SettingsStore.DefaultSqlitePath;
            }
            finally { _loading = false; }
            ApplyVisibility();
            OnEditorChanged();
        };
    }

    private DatabaseType SelectedType => (_type.SelectedItem as TypeItem)?.Type ?? DatabaseType.SQLite;

    private void OnEditorChanged()
    {
        if (_loading) return;
        _dirty = true;
        UpdatePreview();
    }

    private void ApplyVisibility()
    {
        var t = SelectedType;
        bool sqlite = t == DatabaseType.SQLite;
        bool mssql = t == DatabaseType.SqlServer;
        void Show(string key, bool v) { foreach (var c in _rows[key]) c.Visible = v; }
        Show("file", sqlite);
        Show("host", !sqlite);
        Show("port", !sqlite);
        Show("db", !sqlite);
        Show("user", !sqlite);
        Show("pass", !sqlite);
        Show("winauth", mssql);
        Show("trust", mssql);
        _dbLabel.Text = t == DatabaseType.Oracle ? "اسم الخدمة (Service Name)" : "قاعدة البيانات";
        bool cred = !(mssql && _winAuth.Checked);
        _user.Enabled = cred;
        _password.Enabled = cred;
        _custom.Enabled = _advanced.Checked;
    }

    private void UpdatePreview()
    {
        try
        {
            var tmp = new ConnectionProfile { Id = Guid.NewGuid() };
            ReadEditor(tmp, passwordOverride: "****");
            var s = ConnectionStringBuilder.Build(tmp);
            _preview.Text = Regex.Replace(s, @"(?i)\b(password|pwd)\s*=\s*[^;]*", "$1=****");
        }
        catch (Exception ex)
        {
            _preview.Text = "(تعذر إنشاء السلسلة: " + ex.Message + ")";
        }
    }

    private void ReadEditor(ConnectionProfile p, string? passwordOverride = null)
    {
        p.Name = _name.Text.Trim();
        p.Type = SelectedType;
        p.FilePath = _filePath.Text.Trim();
        p.Host = _host.Text.Trim();
        p.Port = (int)_port.Value;
        p.Database = _database.Text.Trim();
        p.Username = _user.Text.Trim();
        SettingsStore.SetPassword(p, passwordOverride ?? _password.Text);
        p.IntegratedSecurity = SelectedType == DatabaseType.SqlServer && _winAuth.Checked;
        p.TrustServerCertificate = _trustCert.Checked;
        p.TimeoutSeconds = (int)_timeout.Value;
        p.ExtraOptions = _extra.Text.Trim();
        p.CustomConnectionString = _advanced.Checked ? _custom.Text.Trim() : "";
    }

    private void WriteEditor(ConnectionProfile p)
    {
        _loading = true;
        try
        {
            _name.Text = p.Name;
            var item = _type.Items.Cast<TypeItem>().FirstOrDefault(i => i.Type == p.Type);
            _type.SelectedItem = item;
            _filePath.Text = string.IsNullOrWhiteSpace(p.FilePath) ? SettingsStore.DefaultSqlitePath : p.FilePath;
            _host.Text = p.Host;
            int port = p.Port > 0 ? p.Port : (p.Type == DatabaseType.SQLite ? 0 : ConnectionStringBuilder.DefaultPort(p.Type));
            _port.Value = Math.Clamp(port, 0, 65535);
            _database.Text = p.Database;
            _user.Text = p.Username;
            string pwd = "";
            try { pwd = SettingsStore.GetPassword(p); } catch { /* unreadable password */ }
            _password.Text = pwd;
            _winAuth.Checked = p.IntegratedSecurity;
            _trustCert.Checked = p.TrustServerCertificate;
            _timeout.Value = Math.Clamp(p.TimeoutSeconds <= 0 ? 15 : p.TimeoutSeconds, 1, 600);
            _extra.Text = p.ExtraOptions;
            _advanced.Checked = !string.IsNullOrWhiteSpace(p.CustomConnectionString);
            _custom.Text = p.CustomConnectionString;
            _result.Text = "";
        }
        finally { _loading = false; }
        _dirty = false;
        ApplyVisibility();
        UpdatePreview();
    }

    private void OnBrowse(object? sender, EventArgs e)
    {
        using var dlg = new SaveFileDialog
        {
            Title = "ملف قاعدة بيانات SQLite",
            Filter = "SQLite database (*.db)|*.db|All files (*.*)|*.*",
            DefaultExt = "db",
            OverwritePrompt = false,
            CheckFileExists = false,
        };
        try
        {
            var cur = string.IsNullOrWhiteSpace(_filePath.Text) ? SettingsStore.DefaultSqlitePath : _filePath.Text;
            dlg.InitialDirectory = Path.GetDirectoryName(cur);
            dlg.FileName = Path.GetFileName(cur);
        }
        catch { /* ignore invalid path */ }
        if (dlg.ShowDialog(FindForm()) == DialogResult.OK) _filePath.Text = dlg.FileName;
    }

    // ------------------------------------------------------------------ profiles list
    private AppSettings S => Main.Settings;

    private Guid? ActiveId => S.ActiveProfileId ?? S.Profiles.FirstOrDefault()?.Id;

    private void RefreshList(Guid? select)
    {
        _loading = true;
        try
        {
            _list.Items.Clear();
            int sel = -1;
            foreach (var p in S.Profiles)
            {
                int i = _list.Items.Add(new ProfileItem(p, p.Id == ActiveId));
                if (select == p.Id) sel = i;
            }
            if (sel >= 0) _list.SelectedIndex = sel;
        }
        finally { _loading = false; }
    }

    public override Task RefreshAsync()
    {
        if (_current != null && S.Profiles.Contains(_current))
        {
            RefreshList(_current.Id);
        }
        else
        {
            var target = S.Profiles.FirstOrDefault(p => p.Id == ActiveId) ?? S.Profiles.FirstOrDefault();
            RefreshList(target?.Id);
            _current = target;
            if (target != null) WriteEditor(target);
        }
        LoadClinicSettings();
        return Task.CompletedTask;
    }

    private void OnProfileSelected()
    {
        if (_loading) return;
        if (_list.SelectedItem is not ProfileItem item) return;
        if (_dirty && _current != null && item.Profile != _current)
        {
            if (!Msg.Confirm("توجد تعديلات غير محفوظة على الاتصال الحالي. هل تريد تجاهلها؟"))
            {
                RefreshList(_current.Id);
                return;
            }
        }
        _current = item.Profile;
        WriteEditor(_current);
    }

    private void PersistSettings()
    {
        try { SettingsStore.Save(S); }
        catch (Exception ex) { Msg.Error("تعذر حفظ الإعدادات: " + ex.Message); }
    }

    private void NewProfile()
    {
        var p = new ConnectionProfile { Name = "اتصال جديد", Type = DatabaseType.SQLite, FilePath = SettingsStore.DefaultSqlitePath };
        p.FilePath = Path.Combine(Path.GetDirectoryName(SettingsStore.DefaultSqlitePath) ?? "", "clinic2.db");
        S.Profiles.Add(p);
        PersistSettings();
        _dirty = false;
        _current = p;
        RefreshList(p.Id);
        WriteEditor(p);
        _name.Focus();
        _name.SelectAll();
    }

    private void CopyProfile()
    {
        if (_current == null) return;
        var src = _current;
        var c = new ConnectionProfile
        {
            Name = src.Name + " (نسخة)", Type = src.Type, Host = src.Host, Port = src.Port, Database = src.Database,
            Username = src.Username, IntegratedSecurity = src.IntegratedSecurity, TrustServerCertificate = src.TrustServerCertificate,
            TimeoutSeconds = src.TimeoutSeconds, ExtraOptions = src.ExtraOptions,
            CustomConnectionString = src.CustomConnectionString, FilePath = src.FilePath
        };
        try { SettingsStore.SetPassword(c, SettingsStore.GetPassword(src)); } catch { /* ignore */ }
        S.Profiles.Add(c);
        PersistSettings();
        _dirty = false;
        _current = c;
        RefreshList(c.Id);
        WriteEditor(c);
    }

    private void DeleteProfile()
    {
        if (_current == null) return;
        if (S.Profiles.Count <= 1) { Msg.Warn("لا يمكن حذف الاتصال الوحيد المتبقي."); return; }
        if (!Msg.Confirm($"هل تريد حذف الاتصال \"{_current.Name}\"؟")) return;
        bool wasActive = _current.Id == ActiveId;
        S.Profiles.Remove(_current);
        if (wasActive) S.ActiveProfileId = S.Profiles.FirstOrDefault()?.Id;
        PersistSettings();
        var next = S.Profiles.FirstOrDefault();
        _current = next;
        _dirty = false;
        RefreshList(next?.Id);
        if (next != null) WriteEditor(next);
        if (wasActive) Msg.Info("تم حذف الاتصال النشط. اختر اتصالاً واضغط \"تعيين كاتصال نشط والاتصال\".");
    }

    private bool SaveProfile()
    {
        if (_current == null) return false;
        if (string.IsNullOrWhiteSpace(_name.Text)) { Msg.Warn("اسم الاتصال مطلوب."); _name.Focus(); return false; }
        if (SelectedType == DatabaseType.SQLite && string.IsNullOrWhiteSpace(_filePath.Text))
            _filePath.Text = SettingsStore.DefaultSqlitePath;
        if (_advanced.Checked && string.IsNullOrWhiteSpace(_custom.Text))
        {
            Msg.Warn("أدخل سلسلة الاتصال المخصصة أو ألغِ خيار \"متقدم\".");
            _custom.Focus();
            return false;
        }
        ReadEditor(_current);
        PersistSettings();
        _dirty = false;
        RefreshList(_current.Id);
        SetResult("✔ تم حفظ الاتصال.", Theme.Success);
        return true;
    }

    // ------------------------------------------------------------------ actions
    private void SetBusy(bool busy)
    {
        _progress.Visible = busy;
        foreach (var b in _actionButtons) b.Enabled = !busy;
        UseWaitCursor = busy;
    }

    private void SetResult(string text, Color color)
    {
        _result.Text = text;
        _result.ForeColor = color;
    }

    private ConnectionProfile BuildTempProfile()
    {
        var tmp = new ConnectionProfile { Id = _current?.Id ?? Guid.NewGuid() };
        ReadEditor(tmp);
        if (tmp.Type == DatabaseType.SQLite && string.IsNullOrWhiteSpace(tmp.FilePath)) tmp.FilePath = SettingsStore.DefaultSqlitePath;
        return tmp;
    }

    private async Task TestAsync()
    {
        SetBusy(true);
        SetResult("جارٍ فحص الاتصال...", Theme.TextMuted);
        try
        {
            var svc = new ClinicDataService(BuildTempProfile());
            var r = await svc.TestConnectionAsync();
            if (r.Success)
            {
                var ver = string.IsNullOrWhiteSpace(r.ServerVersion) ? "" : $" — إصدار الخادم: {r.ServerVersion}";
                SetResult($"✔ نجح الاتصال{ver} — {(int)r.Elapsed.TotalMilliseconds} مللي ثانية", Theme.Success);
            }
            else
            {
                var hint = r.Message.Contains("غير موجودة") ? "\r\nاضغط (إنشاء الجداول) لإنشاء قاعدة البيانات تلقائياً" : "";
                SetResult("✖ فشل الاتصال: " + r.Message + hint, Theme.Danger);
            }
        }
        catch (Exception ex)
        {
            SetResult("✖ فشل الاتصال: " + ex.Message, Theme.Danger);
        }
        finally { SetBusy(false); }
    }

    private async Task CreateSchemaAsync()
    {
        SetBusy(true);
        SetResult("جارٍ إنشاء الجداول...", Theme.TextMuted);
        try
        {
            var svc = new ClinicDataService(BuildTempProfile());
            await svc.EnsureSchemaAsync();
            SetResult("✔ تم إنشاء/التحقق من الجداول بنجاح.", Theme.Success);
        }
        catch (Exception ex)
        {
            SetResult("✖ تعذر إنشاء الجداول: " + ex.Message, Theme.Danger);
        }
        finally { SetBusy(false); }
    }

    private async Task ActivateAsync()
    {
        if (!SaveProfile() || _current == null) return;
        S.ActiveProfileId = _current.Id;
        PersistSettings();
        RefreshList(_current.Id);
        SetBusy(true);
        SetResult("جارٍ الاتصال...", Theme.TextMuted);
        try
        {
            bool ok = await Main.ReloadConnectionAsync();
            if (ok) SetResult("✔ تم الاتصال وتفعيل هذا الاتصال.", Theme.Success);
            else SetResult("✖ تعذر الاتصال بهذه القاعدة. راجع الإعدادات.", Theme.Danger);
        }
        catch (Exception ex)
        {
            SetResult("✖ " + ex.Message, Theme.Danger);
        }
        finally { SetBusy(false); }
    }

    // ------------------------------------------------------------------ clinic settings
    private void LoadClinicSettings()
    {
        _clinicName.Text = S.ClinicName;
        _defMinutes.Value = Math.Clamp(S.DefaultAppointmentMinutes, 5, 480);
        _dayStart.Value = DateTime.Today.Add(S.WorkDayStart);
        _dayEnd.Value = DateTime.Today.Add(S.WorkDayEnd);
    }

    private void SaveClinicSettings()
    {
        if (string.IsNullOrWhiteSpace(_clinicName.Text)) { Msg.Warn("اسم العيادة مطلوب."); _clinicName.Focus(); return; }
        if (_dayEnd.Value.TimeOfDay <= _dayStart.Value.TimeOfDay) { Msg.Warn("نهاية الدوام يجب أن تكون بعد بدايته."); return; }
        S.ClinicName = _clinicName.Text.Trim();
        S.DefaultAppointmentMinutes = (int)_defMinutes.Value;
        S.WorkDayStart = _dayStart.Value.TimeOfDay;
        S.WorkDayEnd = _dayEnd.Value.TimeOfDay;
        PersistSettings();
        Main.UpdateClinicName();
        Msg.Info("تم حفظ إعدادات العيادة.");
    }
}
