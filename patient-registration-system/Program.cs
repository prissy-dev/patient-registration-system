using PatientRegistration.Data;
using PatientRegistration.Forms;
using PatientRegistration.Services;

namespace PatientRegistration;

/// <summary>
/// Entry point. Creates each layer and connects them:
/// JsonPatientRepository -> PatientService -> MainForm.
/// </summary>
public static class Program
{
    [STAThread]
    public static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        try
        {
            // patients.json is stored next to the program.
            string dataFile = Path.Combine(AppContext.BaseDirectory, "patients.json");

            var repository = new JsonPatientRepository(dataFile);
            var validator = new PatientValidator();
            var service = new PatientService(repository, validator);

            if (repository.LoadWarning != null)
            {
                MessageBox.Show(repository.LoadWarning, "Data file warning",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            using var login = new RoleSelectForm();
            if (login.ShowDialog() != DialogResult.OK)
                return;

            Application.Run(new MainForm(service, validator, login.SelectedRole));
        }
        catch (Exception ex)
        {
            MessageBox.Show($"The application could not start: {ex.Message}", "Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
