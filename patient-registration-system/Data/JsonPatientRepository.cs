using System.Text.Json;
using PatientRegistration.Models;

namespace PatientRegistration.Data;

/// <summary>
/// Stores patients in a local JSON file (patients.json).
/// - Loads the file when created (FR8).
/// - Saves after every change (FR8, NFR5).
/// - Survives a missing or corrupt file without crashing (NFR6).
/// </summary>
public class JsonPatientRepository : IPatientRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private readonly string _filePath;
    private List<Patient> _patients = new();

    /// <summary>
    /// Set when the data file was corrupt and had to be replaced by an empty list.
    /// The UI shows this to the user.
    /// </summary>
    public string? LoadWarning { get; private set; }

    public JsonPatientRepository(string filePath)
    {
        _filePath = filePath;
        Load();
    }

    /// <summary>Reads the JSON file into memory. A missing file simply means "no patients yet".</summary>
    public void Load()
    {
        if (!File.Exists(_filePath))
        {
            _patients = new List<Patient>();
            return;
        }

        try
        {
            string json = File.ReadAllText(_filePath);

            if (string.IsNullOrWhiteSpace(json))
            {
                _patients = new List<Patient>();
                return;
            }

            var loaded = JsonSerializer.Deserialize<List<Patient>>(json);
            _patients = loaded?.Where(p => p != null).ToList() ?? new List<Patient>();
        }
        catch (JsonException)
        {
            // The file is damaged: keep a backup copy and start with an empty list.
            _patients = new List<Patient>();
            string backupPath = BackupCorruptFile();
            LoadWarning = $"The data file could not be read and was backed up to '{backupPath}'. Starting with an empty patient list.";
        }
    }

    /// <summary>Writes all patients to disk. Uses a temp file so a crash cannot leave a half-written file.</summary>
    public void Save()
    {
        string? directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        string tempPath = _filePath + ".tmp";
        string json = JsonSerializer.Serialize(_patients, JsonOptions);
        File.WriteAllText(tempPath, json);
        File.Move(tempPath, _filePath, overwrite: true);
    }

    public List<Patient> GetAll() => _patients.Select(p => p.Clone()).ToList();

    public Patient? GetByNumber(string number)
    {
        var found = _patients.FirstOrDefault(p =>
            string.Equals(p.PatientNumber, number, StringComparison.OrdinalIgnoreCase));
        return found?.Clone();
    }

    public void Add(Patient patient)
    {
        Commit(() => _patients.Add(patient.Clone()));
    }

    public void Update(Patient patient)
    {
        Commit(() =>
        {
            int index = FindIndex(patient.PatientNumber);
            if (index < 0)
            {
                throw new KeyNotFoundException($"Patient {patient.PatientNumber} does not exist.");
            }
            _patients[index] = patient.Clone();
        });
    }

    public void Delete(string number)
    {
        Commit(() =>
        {
            int index = FindIndex(number);
            if (index < 0)
            {
                throw new KeyNotFoundException($"Patient {number} does not exist.");
            }
            var copy = _patients[index].Clone();
            copy.IsActive = false; // soft delete: the record stays in the file
            _patients[index] = copy;
        });
    }

    private int FindIndex(string number) =>
        _patients.FindIndex(p => string.Equals(p.PatientNumber, number, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Applies a change and saves. If saving fails, the in-memory list is restored
    /// so memory and disk never disagree.
    /// </summary>
    private void Commit(Action change)
    {
        var backup = new List<Patient>(_patients);
        try
        {
            change();
            Save();
        }
        catch
        {
            _patients = backup;
            throw;
        }
    }

    private string BackupCorruptFile()
    {
        string backupPath = $"{_filePath}.corrupt-{DateTime.Now:yyyyMMddHHmmss}.bak";
        try
        {
            File.Copy(_filePath, backupPath, overwrite: true);
        }
        catch (IOException)
        {
            // Backup is a best effort; do not crash because of it.
        }
        return backupPath;
    }
}
