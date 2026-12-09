using ClinicApp.Data;
using ClinicApp.Models;
using ClinicApp.UI;

namespace ClinicApp.Forms;

/// <summary>Add / edit doctor dialog.</summary>
public class DoctorEditForm : Form
{
    private readonly IClinicDataService _data;
    private readonly Doctor? _existing;
    private readonly TextBox _name = new();
    private readonly TextBox _specialty = new();
    private readonly TextBox _phone = new();
    private readonly NumericUpDown _fee = new() { DecimalPlaces = 2, Maximum = 1000000, Increment = 5 };
    private readonly CheckBox _active = new() { Text = "طبيب نشط", Checked = true, AutoSize = true };
    private readonly Button _save;
    private readonly Button _cancel;

    public Doctor? Result { get; private set; }

    public DoctorEditForm(IClinicDataService data, Doctor? existing)
    {
        _data = data;
        _existing = existing;
        FormKit.SetupDialog(this, existing == null ? "طبيب جديد" : "تعديل بيانات الطبيب", new Size(460, 340));

        var grid = FormKit.CreateFieldGrid();
        FormKit.AddRow(grid, "الاسم *", _name);
        FormKit.AddRow(grid, "التخصص", _specialty);
        FormKit.AddRow(grid, "الهاتف", _phone);
        FormKit.AddRow(grid, "رسوم الكشف", _fee);
        _active.Dock = DockStyle.None;
        FormKit.AddRow(grid, "", _active);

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
            _specialty.Text = existing.Specialty ?? "";
            _phone.Text = existing.Phone ?? "";
            _fee.Value = Math.Clamp(existing.ConsultationFee, 0, _fee.Maximum);
            _active.Checked = existing.IsActive;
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
        var d = _existing ?? new Doctor();
        d.FullName = _name.Text.Trim();
        d.Specialty = NullIfEmpty(_specialty.Text);
        d.Phone = NullIfEmpty(_phone.Text);
        d.ConsultationFee = _fee.Value;
        d.IsActive = _active.Checked;

        _save.Enabled = _cancel.Enabled = false;
        UseWaitCursor = true;
        try
        {
            if (_existing == null) d.Id = await _data.AddDoctorAsync(d);
            else await _data.UpdateDoctorAsync(d);
            Result = d;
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
