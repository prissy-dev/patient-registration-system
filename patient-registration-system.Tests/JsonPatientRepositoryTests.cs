using PatientRegistration.Data;
using PatientRegistration.Services;

namespace PatientRegistration.Tests;

/// <summary>INTEGRATION TESTS for JsonPatientRepository: real files in a temporary folder.</summary>
public class JsonPatientRepositoryTests : IDisposable
{
    private readonly string _folder;
    private readonly string _file;

    public JsonPatientRepositoryTests()
    {
        _folder = Path.Combine(Path.GetTempPath(), "PatientRegTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_folder);
        _file = Path.Combine(_folder, "patients.json");
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public void MissingFile_StartsEmpty_WithoutError()
    {
        var repo = new JsonPatientRepository(_file);

        Assert.Empty(repo.GetAll());
        Assert.Null(repo.LoadWarning);
    }

    [Fact]
    public void Add_SavesToFile_AndANewRepositoryCanLoadIt()
    {
        var service = new PatientService(new JsonPatientRepository(_file), new PatientValidator(TestClock.Now), TestClock.Now);
        var number = service.Register(TestData.ValidPatient()).Patient!.PatientNumber;

        Assert.True(File.Exists(_file));

        // Simulate closing and reopening the application.
        var reopened = new JsonPatientRepository(_file);
        var loaded = reopened.GetByNumber(number);

        Assert.NotNull(loaded);
        Assert.Equal("Adaeze", loaded!.FirstName);
        Assert.Equal(new DateTime(1990, 5, 20), loaded.DateOfBirth);
    }

    [Fact]
    public void Update_And_Delete_ArePersisted()
    {
        var service = new PatientService(new JsonPatientRepository(_file), new PatientValidator(TestClock.Now), TestClock.Now);
        var p = service.Register(TestData.ValidPatient()).Patient!;

        var changes = p.Clone();
        changes.Address = "New address, Lagos";
        service.Update(changes);
        service.Delete(p.PatientNumber, Models.UserRole.Administrator);

        var stored = new JsonPatientRepository(_file).GetByNumber(p.PatientNumber)!;
        Assert.Equal("New address, Lagos", stored.Address);
        Assert.False(stored.IsActive);   // kept in the file, but inactive
    }

    [Fact]
    public void CorruptFile_DoesNotCrash_StartsEmpty_AndKeepsBackup()
    {
        File.WriteAllText(_file, "{ this is not valid json ]]]");

        var repo = new JsonPatientRepository(_file);

        Assert.Empty(repo.GetAll());
        Assert.NotNull(repo.LoadWarning);
        Assert.Single(Directory.GetFiles(_folder, "*.bak"));
    }

    [Fact]
    public void EmptyFile_StartsEmpty()
    {
        File.WriteAllText(_file, "");

        var repo = new JsonPatientRepository(_file);

        Assert.Empty(repo.GetAll());
    }

    [Fact]
    public void ReturnedPatients_AreCopies_SoOutsideChangesDoNotAffectStorage()
    {
        var repo = new JsonPatientRepository(_file);
        var service = new PatientService(repo, new PatientValidator(TestClock.Now), TestClock.Now);
        var number = service.Register(TestData.ValidPatient()).Patient!.PatientNumber;

        var copy = repo.GetByNumber(number)!;
        copy.FirstName = "Changed";

        Assert.Equal("Adaeze", repo.GetByNumber(number)!.FirstName);
    }
}
