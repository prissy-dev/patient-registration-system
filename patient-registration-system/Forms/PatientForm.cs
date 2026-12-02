using PatientRegistration.Models;
using PatientRegistration.Services;

namespace PatientRegistration.Forms;

/// <summary>Which job the PatientForm is doing.</summary>
public enum FormMode
{
    Register,
    Update,
    View
}

/// <summary>
/// One form used for three screens: Register a new patient, Update an existing patient,
/// and View a patient record (read-only). Presentation layer only: saving is delegated to PatientService.
/// </summary>
public class PatientForm : Form
{
    private readonly PatientService _service;
    private readonly PatientValidator _validator;
    private readonly FormMode _mode;
    private readonly Patient? _existing;

    private readonly TextBox _txtNumber = new();
    private readonly TextBox _txtFirstName = new();
    private readonly TextBox _txtLastName = new();
    private readonly DateTimePicker _dtpDob = new();
    private readonly ComboBox _cmbGender = new();
    private readonly TextBox _txtPhone = new();
    private readonly TextBox _txtAddress = new();
    private readonly TextBox _txtNextOfKin = new();
    private readonly Button _btnSave = new();
    private readonly Button _btnCancel = new();
    private readonly ErrorProvider _errors = new();

    public PatientForm(FormMode mode, PatientService service, PatientValidator validator, Patient? existing = null)
    {
        _mode = mode;
        _service = service;
        _validator = validator;
        _existing = existing;

        BuildLayout();

        if (existing != null)
            LoadPatient(existing);

        ApplyMode();
    }

    // ------------------------------------------------------------ Layout

    private void BuildLayout()
    {
        Text = _mode switch
        {
            FormMode.Register => "Register New Patient",
            FormMode.Update => "Update Patient",
            _ => "Patient Record"
        };

        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(480, 480);

        _errors.BlinkStyle = ErrorBlinkStyle.NeverBlink;

        _cmbGender.DropDownStyle = ComboBoxStyle.DropDownList;
        _cmbGender.Items.AddRange(PatientValidator.AllowedGenders);

        _dtpDob.Format = DateTimePickerFormat.Custom;
        _dtpDob.CustomFormat = "dd/MM/yyyy";
        _dtpDob.Value = new DateTime(2000, 1, 1);

        _txtFirstName.MaxLength = PatientValidator.MaxNameLength + 10;
        _txtLastName.MaxLength = PatientValidator.MaxNameLength + 10;
        _txtPhone.MaxLength = 20;                       // validator reports anything that is not 11 digits
        _txtAddress.Multiline = true;
        _txtAddress.Height = 60;
        _txtAddress.MinimumSize = new Size(0, 60);
        _txtAddress.ScrollBars = ScrollBars.Vertical;
        _txtAddress.MaxLength = PatientValidator.MaxAddressLength + 50; // validator reports > 200

        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            ColumnCount = 2,
            AutoSize = true,
            Padding = new Padding(15, 15, 25, 5)
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        int row = 0;
        AddRow(table, row++, "Patient number", _txtNumber);
        AddRow(table, row++, "First name *", _txtFirstName);
        AddRow(table, row++, "Last name *", _txtLastName);
        AddRow(table, row++, "Date of birth *", _dtpDob);
        AddRow(table, row++, "Gender *", _cmbGender);
        AddRow(table, row++, "Phone (11 digits) *", _txtPhone);
        AddRow(table, row++, "Address *", _txtAddress);
        AddRow(table, row++, "Next of kin *", _txtNextOfKin);

        _btnSave.Text = "Save";
        _btnSave.Width = 90;
        _btnSave.Click += SaveClicked;

        _btnCancel.Text = "Cancel";
        _btnCancel.Width = 90;
        _btnCancel.DialogResult = DialogResult.Cancel;

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            FlowDirection = FlowDirection.RightToLeft,
            Height = 50,
            Padding = new Padding(15, 10, 15, 0)
        };
        buttons.Controls.Add(_btnCancel);
        buttons.Controls.Add(_btnSave);

        Controls.Add(buttons);
        Controls.Add(table);

        AcceptButton = _btnSave;
        CancelButton = _btnCancel;
    }

    private static void AddRow(TableLayoutPanel table, int row, string labelText, Control input)
    {
        var label = new Label
        {
            Text = labelText,
            AutoSize = false,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Height = 30
        };

        input.Dock = DockStyle.Fill;
        input.Margin = new Padding(3, 5, 3, 5);

        table.Controls.Add(label, 0, row);
        table.Controls.Add(input, 1, row);
    }

    // ------------------------------------------------------------ Modes

    private void LoadPatient(Patient p)
    {
        _txtNumber.Text = p.PatientNumber;
        _txtFirstName.Text = p.FirstName;
        _txtLastName.Text = p.LastName;
        _dtpDob.Value = p.DateOfBirth;
        _cmbGender.SelectedItem = p.Gender;
        _txtPhone.Text = p.Phone;
        _txtAddress.Text = p.Address;
        _txtNextOfKin.Text = p.NextOfKin;
    }

    private void ApplyMode()
    {
        // The patient number is system generated and can never be edited (FR2, FR5).
        _txtNumber.ReadOnly = true;
        if (_mode == FormMode.Register)
            _txtNumber.Text = "(assigned automatically on save)";

        if (_mode == FormMode.View)
        {
            _txtFirstName.ReadOnly = true;
            _txtLastName.ReadOnly = true;
            _dtpDob.Enabled = false;
            _cmbGender.Enabled = false;
            _txtPhone.ReadOnly = true;
            _txtAddress.ReadOnly = true;
            _txtNextOfKin.ReadOnly = true;
            _btnSave.Visible = false;
            _btnCancel.Text = "Close";
            AcceptButton = _btnCancel;
        }
    }

    // ------------------------------------------------------------ Saving

    private void SaveClicked(object? sender, EventArgs e)
    {
        try
        {
            if (!ValidateFields())
                return;

            Patient patient = ReadFields();
            OperationResult result = _mode == FormMode.Register
                ? _service.Register(patient)
                : _service.Update(patient);

            if (!result.Success)
            {
                string message = string.Join(Environment.NewLine, result.Errors.Select(err => "- " + err));
                MessageBox.Show(message, "The record was not saved", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string success = _mode == FormMode.Register
                ? $"Patient registered successfully.{Environment.NewLine}Patient number: {result.Patient!.PatientNumber}"
                : $"Patient {result.Patient!.PatientNumber} updated successfully.";
            MessageBox.Show(success, "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);

            DialogResult = DialogResult.OK;
        }
        catch (Exception ex)
        {
            // NFR6: show a message instead of crashing.
            MessageBox.Show($"The operation could not be completed: {ex.Message}", "Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    /// <summary>Checks every field, shows a red error icon beside each bad one, returns true if all are valid.</summary>
    private bool ValidateFields()
    {
        _errors.Clear();

        bool ok = true;
        ok &= Check(_txtFirstName, _validator.NameError(_txtFirstName.Text, "First name"));
        ok &= Check(_txtLastName, _validator.NameError(_txtLastName.Text, "Last name"));
        ok &= Check(_dtpDob, _validator.DobError(_dtpDob.Value));
        ok &= Check(_cmbGender, _validator.GenderError(_cmbGender.SelectedItem?.ToString()));
        ok &= Check(_txtPhone, _validator.PhoneError(_txtPhone.Text));
        ok &= Check(_txtAddress, _validator.AddressError(_txtAddress.Text));
        ok &= Check(_txtNextOfKin, _validator.NextOfKinError(_txtNextOfKin.Text));

        if (!ok)
        {
            MessageBox.Show("Please correct the fields marked with a red icon (hover over an icon to see what is wrong).",
                "Invalid input", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        return ok;
    }

    private bool Check(Control control, string? error)
    {
        _errors.SetError(control, error ?? string.Empty);
        return error == null;
    }

    private Patient ReadFields() => new()
    {
        PatientNumber = _existing?.PatientNumber ?? string.Empty,
        FirstName = _txtFirstName.Text,
        LastName = _txtLastName.Text,
        DateOfBirth = _dtpDob.Value.Date,
        Gender = _cmbGender.SelectedItem?.ToString() ?? string.Empty,
        Phone = _txtPhone.Text,
        Address = _txtAddress.Text,
        NextOfKin = _txtNextOfKin.Text
    };
}
