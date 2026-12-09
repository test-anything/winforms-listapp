using ClinicApp.Config;
using ClinicApp.Data;
using ClinicApp.Models;
using ClinicApp.UI;

namespace ClinicApp.Forms;

/// <summary>Add / edit appointment dialog.</summary>
public class AppointmentEditForm : Form
{
    private readonly IClinicDataService _data;
    private readonly AppSettings _settings;
    private readonly Appointment? _existing;
    private readonly int? _presetPatientId;

    private readonly ComboBox _cmbPatient = new();
    private readonly Button _btnNewPatient;
    private readonly ComboBox _cmbDoctor = new();
    private readonly DateTimePicker _dtpDate = new();
    private readonly DateTimePicker _dtpTime = new();
    private readonly NumericUpDown _numDuration = new();
    private readonly ComboBox _cmbStatus = new();
    private readonly NumericUpDown _numFee = new();
    private readonly TextBox _txtReason = new();
    private readonly TextBox _txtNotes = new();
    private readonly Button _btnSave;
    private readonly Button _btnCancel;
    private bool _loading = true;

    private List<Patient> _patients = new();
    private List<Doctor> _doctors = new();

    public AppointmentEditForm(IClinicDataService data, AppSettings settings, Appointment? existing = null, int? patientId = null)
    {
        _data = data;
        _settings = settings;
        _existing = existing;
        _presetPatientId = patientId;

        Text = existing == null ? "حجز جديد" : "تعديل الحجز";
        RightToLeft = RightToLeft.Yes;
        RightToLeftLayout = true;
        Font = Theme.BaseFont;
        BackColor = Theme.Card;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(560, 600);

        _btnNewPatient = Theme.MakeButton("مريض جديد", ButtonKind.Secondary, OnNewPatient);
        _btnNewPatient.Margin = new Padding(6, 0, 0, 0);
        _btnSave = Theme.MakeButton("حفظ", ButtonKind.Primary, async (_, _) => await SaveAsync());
        _btnCancel = Theme.MakeButton("إلغاء", ButtonKind.Secondary);
        _btnCancel.DialogResult = DialogResult.Cancel;
        AcceptButton = _btnSave;
        CancelButton = _btnCancel;

        BuildLayout();
        Load += async (_, _) => await LoadDataAsync();
    }

    private void BuildLayout()
    {
        _cmbPatient.DropDownStyle = ComboBoxStyle.DropDown;
        _cmbPatient.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
        _cmbPatient.AutoCompleteSource = AutoCompleteSource.ListItems;
        _cmbPatient.Dock = DockStyle.Fill;

        _cmbDoctor.DropDownStyle = ComboBoxStyle.DropDownList;
        _cmbDoctor.Dock = DockStyle.Fill;
        _cmbDoctor.SelectedIndexChanged += (_, _) =>
        {
            if (_loading) return;
            if (_cmbDoctor.SelectedItem is Doctor d) _numFee.Value = Math.Min(_numFee.Maximum, d.ConsultationFee);
        };

        _dtpDate.Format = DateTimePickerFormat.Short;
        _dtpDate.Dock = DockStyle.Fill;
        _dtpTime.Format = DateTimePickerFormat.Custom;
        _dtpTime.CustomFormat = "hh:mm tt";
        _dtpTime.ShowUpDown = true;
        _dtpTime.Dock = DockStyle.Fill;

        _numDuration.Minimum = 5;
        _numDuration.Maximum = 480;
        _numDuration.Increment = 5;
        _numDuration.Value = Math.Clamp(_settings.DefaultAppointmentMinutes, 5, 480);
        _numDuration.Dock = DockStyle.Fill;

        _cmbStatus.DropDownStyle = ComboBoxStyle.DropDownList;
        _cmbStatus.Dock = DockStyle.Fill;
        foreach (AppointmentStatus s in Enum.GetValues<AppointmentStatus>())
            _cmbStatus.Items.Add(new StatusItem(s));
        _cmbStatus.SelectedIndex = 0;

        _numFee.DecimalPlaces = 2;
        _numFee.Maximum = 1000000;
        _numFee.Increment = 5;
        _numFee.Dock = DockStyle.Fill;

        _txtReason.Dock = DockStyle.Fill;
        _txtNotes.Multiline = true;
        _txtNotes.ScrollBars = ScrollBars.Vertical;
        _txtNotes.Dock = DockStyle.Fill;
        _txtNotes.Height = 90;

        var patientRow = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, AutoSize = true };
        patientRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        patientRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        patientRow.Controls.Add(_cmbPatient, 0, 0);
        patientRow.Controls.Add(_btnNewPatient, 1, 0);

        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            Padding = new Padding(20, 16, 20, 8),
            AutoScroll = true
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        void Row(string label, Control c, bool tall = false)
        {
            int r = grid.RowCount++;
            grid.RowStyles.Add(tall ? new RowStyle(SizeType.Percent, 100) : new RowStyle(SizeType.AutoSize));
            var l = Theme.CreateFieldLabel(label);
            l.Anchor = tall ? AnchorStyles.Top | AnchorStyles.Right : AnchorStyles.Right;
            grid.Controls.Add(l, 0, r);
            c.Margin = new Padding(3, 5, 3, 5);
            grid.Controls.Add(c, 1, r);
        }

        Row("المريض *", patientRow);
        Row("الطبيب *", _cmbDoctor);
        Row("التاريخ", _dtpDate);
        Row("الوقت", _dtpTime);
        Row("المدة (دقيقة)", _numDuration);
        Row("الحالة", _cmbStatus);
        Row("الرسوم", _numFee);
        Row("سبب الزيارة", _txtReason);
        Row("ملاحظات", _txtNotes, tall: true);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 56,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(16, 10, 16, 10),
            BackColor = Theme.Background
        };
        buttons.Controls.Add(_btnSave);
        buttons.Controls.Add(_btnCancel);

        Controls.Add(grid);
        Controls.Add(buttons);
    }

    private sealed class StatusItem
    {
        public AppointmentStatus Status { get; }
        public StatusItem(AppointmentStatus s) => Status = s;
        public override string ToString() => Theme.StatusName(Status);
    }

    private async Task LoadDataAsync()
    {
        UseWaitCursor = true;
        try
        {
            _patients = await _data.GetPatientsAsync();
            _doctors = await _data.GetDoctorsAsync();
            _doctors = _doctors.Where(d => d.IsActive || (_existing != null && d.Id == _existing.DoctorId)).ToList();

            _cmbPatient.DataSource = null;
            _cmbPatient.DataSource = _patients;
            _cmbPatient.DisplayMember = nameof(Patient.FullName);
            _cmbPatient.ValueMember = nameof(Patient.Id);
            _cmbPatient.SelectedIndex = -1;

            _cmbDoctor.DataSource = _doctors;
            _cmbDoctor.DisplayMember = nameof(Doctor.FullName);
            _cmbDoctor.ValueMember = nameof(Doctor.Id);
            _cmbDoctor.SelectedIndex = -1;

            if (_existing != null)
            {
                SelectPatient(_existing.PatientId);
                SelectDoctor(_existing.DoctorId);
                _dtpDate.Value = _existing.StartTime.Date;
                _dtpTime.Value = DateTime.Today.Add(_existing.StartTime.TimeOfDay);
                _numDuration.Value = Math.Clamp(_existing.DurationMinutes, 5, 480);
                _cmbStatus.SelectedIndex = (int)_existing.Status;
                _numFee.Value = Math.Clamp(_existing.Fee, 0, _numFee.Maximum);
                _txtReason.Text = _existing.Reason ?? "";
                _txtNotes.Text = _existing.Notes ?? "";
            }
            else
            {
                if (_presetPatientId != null) SelectPatient(_presetPatientId.Value);
                if (_doctors.Count > 0)
                {
                    _cmbDoctor.SelectedIndex = 0;
                    _numFee.Value = Math.Min(_numFee.Maximum, _doctors[0].ConsultationFee);
                }
                var start = _settings.WorkDayStart;
                var now = DateTime.Now;
                var t = now.TimeOfDay < start ? start : TimeSpan.FromMinutes(Math.Ceiling(now.TimeOfDay.TotalMinutes / 15) * 15);
                if (t >= TimeSpan.FromHours(24)) t = start;
                _dtpDate.Value = DateTime.Today;
                _dtpTime.Value = DateTime.Today.Add(t);
            }
        }
        catch (Exception ex)
        {
            Msg.Error(ex.Message);
        }
        finally
        {
            _loading = false;
            UseWaitCursor = false;
        }
    }

    private void SelectPatient(int id)
    {
        int idx = _patients.FindIndex(p => p.Id == id);
        _cmbPatient.SelectedIndex = idx;
    }

    private void SelectDoctor(int id)
    {
        int idx = _doctors.FindIndex(d => d.Id == id);
        _cmbDoctor.SelectedIndex = idx;
    }

    private async void OnNewPatient(object? sender, EventArgs e)
    {
        using var f = new PatientEditForm(_data, null);
        if (f.ShowDialog(this) != DialogResult.OK || f.Result == null) return;
        try
        {
            _patients = await _data.GetPatientsAsync();
            _cmbPatient.DataSource = null;
            _cmbPatient.DataSource = _patients;
            _cmbPatient.DisplayMember = nameof(Patient.FullName);
            _cmbPatient.ValueMember = nameof(Patient.Id);
            SelectPatient(f.Result.Id);
        }
        catch (Exception ex)
        {
            Msg.Error(ex.Message);
        }
    }

    private Patient? ResolvePatient()
    {
        if (_cmbPatient.SelectedItem is Patient p) return p;
        var text = _cmbPatient.Text.Trim();
        if (text.Length == 0) return null;
        return _patients.FirstOrDefault(x => string.Equals(x.FullName, text, StringComparison.CurrentCultureIgnoreCase));
    }

    private async Task SaveAsync()
    {
        var patient = ResolvePatient();
        if (patient == null)
        {
            Msg.Warn("يرجى اختيار المريض من القائمة أو إضافة مريض جديد.");
            _cmbPatient.Focus();
            return;
        }
        if (_cmbDoctor.SelectedItem is not Doctor doctor)
        {
            Msg.Warn("يرجى اختيار الطبيب.");
            _cmbDoctor.Focus();
            return;
        }
        var start = _dtpDate.Value.Date + _dtpTime.Value.TimeOfDay;
        start = new DateTime(start.Year, start.Month, start.Day, start.Hour, start.Minute, 0);
        int duration = (int)_numDuration.Value;
        var status = ((StatusItem)_cmbStatus.SelectedItem!).Status;

        if (_existing == null && start < DateTime.Now)
        {
            if (!Msg.Confirm("الموعد المحدد في الماضي. هل تريد المتابعة؟")) return;
        }

        SetBusy(true);
        try
        {
            if (status != AppointmentStatus.Cancelled &&
                await _data.HasConflictAsync(doctor.Id, start, duration, _existing?.Id))
            {
                Msg.Error("يوجد موعد آخر للطبيب في نفس الوقت");
                return;
            }

            var a = _existing ?? new Appointment();
            a.PatientId = patient.Id;
            a.DoctorId = doctor.Id;
            a.StartTime = start;
            a.DurationMinutes = duration;
            a.Status = status;
            a.Fee = _numFee.Value;
            a.Reason = string.IsNullOrWhiteSpace(_txtReason.Text) ? null : _txtReason.Text.Trim();
            a.Notes = string.IsNullOrWhiteSpace(_txtNotes.Text) ? null : _txtNotes.Text.Trim();

            if (_existing == null) a.Id = await _data.AddAppointmentAsync(a);
            else await _data.UpdateAppointmentAsync(a);

            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            Msg.Error(ex.Message);
        }
        finally
        {
            if (!IsDisposed) SetBusy(false);
        }
    }

    private void SetBusy(bool busy)
    {
        UseWaitCursor = busy;
        _btnSave.Enabled = !busy;
        _btnCancel.Enabled = !busy;
    }
}
