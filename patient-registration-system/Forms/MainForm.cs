using PatientRegistration.Models;
using PatientRegistration.Services;

namespace PatientRegistration.Forms;

/// <summary>
/// Main window (presentation layer). Shows the patient list and offers Register, Search,
/// Find by number, View, Update and Delete. It never touches storage: everything goes
/// through PatientService.
/// </summary>
public class MainForm : Form
{
    private readonly PatientService _service;
    private readonly PatientValidator _validator;
    private readonly UserRole _role;

    private readonly TextBox _txtSearch = new();
    private readonly TextBox _txtNumber = new();
    private readonly DataGridView _grid = new();
    private readonly ToolStripStatusLabel _status = new();

    // Remembers what the list is currently showing so it can be refreshed after a change.
    private Func<List<Patient>> _currentQuery;
    private string _queryDescription = "All patients";

    public MainForm(PatientService service, PatientValidator validator, UserRole role)
    {
        _service = service;
        _validator = validator;
        _role = role;
        _currentQuery = () => _service.GetAll();

        BuildLayout();
        RefreshList();
    }

    // ------------------------------------------------------------ Layout

    private void BuildLayout()
    {
        Text = $"Patient Registration System - {_role}";
        ClientSize = new Size(900, 560);
        MinimumSize = new Size(820, 480);
        StartPosition = FormStartPosition.CenterScreen;

        // ----- grid (fills the middle) -----
        _grid.Dock = DockStyle.Fill;
        _grid.ReadOnly = true;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.MultiSelect = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.RowHeadersVisible = false;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _grid.BackgroundColor = SystemColors.Window;
        _grid.Columns.Add("number", "Patient No.");
        _grid.Columns.Add("name", "Name");
        _grid.Columns.Add("phone", "Phone");
        _grid.Columns.Add("dob", "Date of birth");
        _grid.Columns.Add("gender", "Gender");
        _grid.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) ViewSelected(); };

        // ----- top bar: search + find by number -----
        var top = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 55,
            Padding = new Padding(10, 12, 10, 0),
            WrapContents = false
        };

        _txtSearch.Width = 200;
        _txtSearch.KeyDown += (s, e) => EnterKeyRuns(e, DoSearch);

        _txtNumber.Width = 130;
        _txtNumber.KeyDown += (s, e) => EnterKeyRuns(e, DoFindByNumber);

        var btnSearch = MakeButton("Search", DoSearch);
        var btnFind = MakeButton("Find", DoFindByNumber);
        var btnShowAll = MakeButton("Show all", () =>
        {
            _txtSearch.Clear();
            _txtNumber.Clear();
            _currentQuery = () => _service.GetAll();
            _queryDescription = "All patients";
            RefreshList();
        });

        top.Controls.Add(MakeLabel("Search name or phone:"));
        top.Controls.Add(_txtSearch);
        top.Controls.Add(btnSearch);
        top.Controls.Add(MakeLabel("   Patient No.:"));
        top.Controls.Add(_txtNumber);
        top.Controls.Add(btnFind);
        top.Controls.Add(btnShowAll);

        // ----- bottom bar: actions -----
        var actions = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 55,
            Padding = new Padding(10, 10, 10, 0)
        };
        actions.Controls.Add(MakeButton("Register patient", RegisterPatient, 130));
        actions.Controls.Add(MakeButton("View record", ViewSelected, 110));
        actions.Controls.Add(MakeButton("Update", UpdateSelected, 90));

        if (_role == UserRole.Administrator)
            actions.Controls.Add(MakeButton("Delete", DeleteSelected, 90));

        actions.Controls.Add(MakeButton("Exit", Close, 80));

        // ----- status bar -----
        var statusStrip = new StatusStrip();
        statusStrip.Items.Add(_status);

        // Add the Fill control first, then the docked edges.
        Controls.Add(_grid);
        Controls.Add(actions);
        Controls.Add(statusStrip);
        Controls.Add(top);
    }

    private static Label MakeLabel(string text) => new()
    {
        Text = text,
        AutoSize = true,
        Margin = new Padding(3, 6, 3, 0)
    };

    private static Button MakeButton(string text, Action onClick, int width = 90)
    {
        var button = new Button { Text = text, Width = width, Height = 28 };
        button.Click += (s, e) => onClick();
        return button;
    }

    private static void EnterKeyRuns(KeyEventArgs e, Action action)
    {
        if (e.KeyCode == Keys.Enter)
        {
            e.SuppressKeyPress = true;
            action();
        }
    }

    // ------------------------------------------------------------ List

    private void ShowPatients(List<Patient> patients)
    {
        _grid.Rows.Clear();

        foreach (var p in patients)
        {
            int index = _grid.Rows.Add(p.PatientNumber, p.FullName, p.Phone,
                p.DateOfBirth.ToString("dd/MM/yyyy"), p.Gender);
            _grid.Rows[index].Tag = p;
        }

        _status.Text = $"{_queryDescription}: {patients.Count} patient(s)   |   Logged in as {_role}";
    }

    private void RefreshList()
    {
        try
        {
            ShowPatients(_currentQuery());
        }
        catch (Exception ex)
        {
            ShowError($"The list could not be loaded: {ex.Message}");
        }
    }

    /// <summary>The patient on the selected grid row (looked up fresh from the service), or null.</summary>
    private Patient? GetSelectedPatient()
    {
        if (_grid.CurrentRow?.Tag is not Patient selected)
        {
            MessageBox.Show("Please select a patient in the list first.", "No patient selected",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return null;
        }

        var fresh = _service.GetByNumber(selected.PatientNumber);
        if (fresh == null)
        {
            ShowError("That patient record no longer exists.");
            RefreshList();
        }
        return fresh;
    }

    // ------------------------------------------------------------ Actions

    private void RegisterPatient()
    {
        using var form = new PatientForm(FormMode.Register, _service, _validator);
        if (form.ShowDialog(this) == DialogResult.OK)
            RefreshList();
    }

    private void DoSearch()
    {
        string term = _txtSearch.Text.Trim();
        if (term.Length == 0)
        {
            MessageBox.Show("Please enter a name (full or partial) or a phone number to search for.",
                "Search", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        _currentQuery = () => _service.Search(term);
        _queryDescription = $"Search results for '{term}'";
        RefreshList();

        if (_grid.Rows.Count == 0)
        {
            MessageBox.Show("No patient found.", "Search", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    private void DoFindByNumber()
    {
        string number = _txtNumber.Text.Trim();
        if (number.Length == 0)
        {
            MessageBox.Show("Please enter a patient number, e.g. PT-2026-0001.",
                "Find patient", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var patient = _service.GetByNumber(number);
        if (patient == null)
        {
            MessageBox.Show($"No patient found with number '{number}'.", "Find patient",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        _currentQuery = () =>
        {
            var current = _service.GetByNumber(patient.PatientNumber);
            return current == null ? new List<Patient>() : new List<Patient> { current };
        };
        _queryDescription = $"Patient {patient.PatientNumber}";
        RefreshList();

        using var form = new PatientForm(FormMode.View, _service, _validator, patient);
        form.ShowDialog(this);
    }

    private void ViewSelected()
    {
        var patient = GetSelectedPatient();
        if (patient == null) return;

        using var form = new PatientForm(FormMode.View, _service, _validator, patient);
        form.ShowDialog(this);
    }

    private void UpdateSelected()
    {
        var patient = GetSelectedPatient();
        if (patient == null) return;

        using var form = new PatientForm(FormMode.Update, _service, _validator, patient);
        if (form.ShowDialog(this) == DialogResult.OK)
            RefreshList();
    }

    private void DeleteSelected()
    {
        var patient = GetSelectedPatient();
        if (patient == null) return;

        var answer = MessageBox.Show(
            $"Are you sure you want to delete {patient.FullName} ({patient.PatientNumber})?{Environment.NewLine}{Environment.NewLine}" +
            "The record will be deactivated and hidden from searches and lists.",
            "Confirm delete", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);

        if (answer != DialogResult.Yes)
            return;

        try
        {
            var result = _service.Delete(patient.PatientNumber, _role);

            if (result.Success)
            {
                MessageBox.Show("Patient record deactivated.", "Deleted",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                RefreshList();
            }
            else
            {
                ShowError(string.Join(Environment.NewLine, result.Errors));
            }
        }
        catch (Exception ex)
        {
            ShowError($"The operation could not be completed: {ex.Message}");
        }
    }

    private static void ShowError(string message) =>
        MessageBox.Show(message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
}
