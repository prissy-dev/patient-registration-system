using PatientRegistration.Models;

namespace PatientRegistration.Forms;

/// <summary>
/// Small start-up dialog where the user chooses to log in as Receptionist or Administrator.
/// (Real authentication is out of scope in the SRS.)
/// </summary>
public class RoleSelectForm : Form
{
    private readonly ComboBox _cmbRole = new();

    /// <summary>The role chosen by the user (valid after the dialog returns OK).</summary>
    public UserRole SelectedRole =>
        _cmbRole.SelectedIndex == 1 ? UserRole.Administrator : UserRole.Receptionist;

    public RoleSelectForm()
    {
        Text = "Patient Registration System - Login";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(340, 150);

        var title = new Label
        {
            Text = "Patient Registration System",
            Font = new Font(Font.FontFamily, 13, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(20, 15)
        };

        var prompt = new Label { Text = "Log in as:", AutoSize = true, Location = new Point(20, 62) };

        _cmbRole.DropDownStyle = ComboBoxStyle.DropDownList;
        _cmbRole.Items.AddRange(new object[] { "Receptionist", "Administrator" });
        _cmbRole.SelectedIndex = 0;
        _cmbRole.Location = new Point(100, 58);
        _cmbRole.Width = 200;

        var btnOk = new Button { Text = "Continue", DialogResult = DialogResult.OK, Location = new Point(140, 105), Width = 80 };
        var btnCancel = new Button { Text = "Exit", DialogResult = DialogResult.Cancel, Location = new Point(230, 105), Width = 80 };

        Controls.AddRange(new Control[] { title, prompt, _cmbRole, btnOk, btnCancel });
        AcceptButton = btnOk;
        CancelButton = btnCancel;
    }
}
