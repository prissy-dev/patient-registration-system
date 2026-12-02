using PatientRegistration.Data;
using PatientRegistration.Models;

namespace PatientRegistration.Tests;

/// <summary>Fixed "today" used by all tests so results never depend on the real date.</summary>
public static class TestClock
{
    public static readonly DateTime Today = new(2026, 11, 26, 10, 0, 0);
    public static DateTime Now() => Today;
}

public static class TestData
{
    /// <summary>A valid patient. Override individual fields to create variations.</summary>
    public static Patient ValidPatient(
        string first = "Adaeze",
        string last = "Okafor",
        string phone = "08012345678",
        DateTime? dob = null) => new()
    {
        FirstName = first,
        LastName = last,
        DateOfBirth = dob ?? new DateTime(1990, 5, 20),
        Gender = "Female",
        Phone = phone,
        Address = "12 Allen Avenue, Ikeja, Lagos",
        NextOfKin = "Chidi Okafor"
    };
}

/// <summary>A simple in-memory repository so service tests need no file.</summary>
public class InMemoryPatientRepository : IPatientRepository
{
    private readonly List<Patient> _patients = new();

    public List<Patient> GetAll() => _patients.Select(p => p.Clone()).ToList();

    public Patient? GetByNumber(string number) =>
        _patients.FirstOrDefault(p => p.PatientNumber == number)?.Clone();

    public void Add(Patient patient) => _patients.Add(patient.Clone());

    public void Update(Patient patient)
    {
        int i = _patients.FindIndex(p => p.PatientNumber == patient.PatientNumber);
        _patients[i] = patient.Clone();
    }

    public void Delete(string number)
    {
        int i = _patients.FindIndex(p => p.PatientNumber == number);
        var copy = _patients[i].Clone();
        copy.IsActive = false;
        _patients[i] = copy;
    }
}
