using ClinicApp.Data;
using ClinicApp.Models;
using ClinicApp.UI;

namespace ClinicApp.Forms;

/// <summary>Add / edit patient dialog. After OK, <see cref="Result"/> holds the saved patient (with Id).</summary>
public class PatientEditForm : Form
{
    private readonly IClinicDataService _data;
    private readonly Patient? _existing;
    private readonly TextBox _name = new();
    private readonly TextBox _phone = new();
    private readonly ComboBox _gender = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly DateTimePicker _birth = new() { Format = DateTimePickerFormat.Short, ShowCheckBox = true };
    private readonly TextBox _nid = new();
    private readonly TextBox _address = new();
    private readonly TextBox _notes = new() { Multiline = true, ScrollBars = ScrollBars.Vertical };
    private readonly Button _save;
    private readonly Button _cancel;

    public Patient? Result { get; private set; }

    public PatientEditForm(IClinicDataService data, Patient? existing)
    {
        _data = data;
        _existing = existing;
        FormKit.SetupDialog(this, existing == null ? "مريض جديد" : "تعديل بيانات المريض", new Size(500, 520));

        _gender.Items.Add("ذكر");
        _gender.Items.Add("أنثى");
        _gender.SelectedIndex = 0;
        _birth.MaxDate = DateTime.Today;
        _birth.Checked = false;

        var grid = FormKit.CreateFieldGrid();
        FormKit.AddRow(grid, "الاسم الكامل *", _name);
        FormKit.AddRow(grid, "الهاتف", _phone);
        FormKit.AddRow(grid, "الجنس", _gender);
        FormKit.AddRow(grid, "تاريخ الميلاد", _birth);
        FormKit.AddRow(grid, "رقم الهوية", _nid);
        FormKit.AddRow(grid, "العنوان", _address);
        FormKit.AddRow(grid, "ملاحظات", _notes, tall: true);

        _save = Theme.MakeButton("حفظ", ButtonKind.Primary, async (_, _) => await SaveAsync());
        _cancel = Theme.MakeButton("إلغاء", ButtonKind.Secondary);
        _cancel.DialogResult = DialogResult.Cancel;
        AcceptButton = _save;
        CancelButton = _cancel;

        Controls.Add(grid);
        Controls.Add(FormKit.CreateButtonBar(_save, _cancel));

        if (existing != null)
        {
            _name.Text = existing.FullName;
            _phone.Text = existing.Phone ?? "";
            _gender.SelectedIndex = (int)existing.Gender;
            if (existing.BirthDate != null)
            {
                var d = existing.BirthDate.Value;
                if (d > _birth.MaxDate) d = _birth.MaxDate;
                if (d < _birth.MinDate) d = _birth.MinDate;
                _birth.Value = d;
                _birth.Checked = true;
            }
            _nid.Text = existing.NationalId ?? "";
            _address.Text = existing.Address ?? "";
            _notes.Text = existing.Notes ?? "";
        }
    }

    private static string? NullIfEmpty(string s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    private async Task SaveAsync()
    {
        if (string.IsNullOrWhiteSpace(_name.Text))
        {
            Msg.Warn("الاسم مطلوب.");
            _name.Focus();
            return;
        }
        var p = _existing ?? new Patient();
        p.FullName = _name.Text.Trim();
        p.Phone = NullIfEmpty(_phone.Text);
        p.Gender = (Gender)_gender.SelectedIndex;
        p.BirthDate = _birth.Checked ? _birth.Value.Date : null;
        p.NationalId = NullIfEmpty(_nid.Text);
        p.Address = NullIfEmpty(_address.Text);
        p.Notes = NullIfEmpty(_notes.Text);

        _save.Enabled = _cancel.Enabled = false;
        UseWaitCursor = true;
        try
        {
            if (_existing == null) p.Id = await _data.AddPatientAsync(p);
            else await _data.UpdatePatientAsync(p);
            Result = p;
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            Msg.Error(ex.Message);
        }
        finally
        {
            if (!IsDisposed) { UseWaitCursor = false; _save.Enabled = _cancel.Enabled = true; }
        }
    }
}
