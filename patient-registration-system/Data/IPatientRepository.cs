using PatientRegistration.Models;

namespace PatientRegistration.Data;

/// <summary>
/// Contract for storing Patient objects. The business layer depends on this
/// interface only, so the JSON file could later be swapped for a database
/// without changing any other layer.
/// </summary>
public interface IPatientRepository
{
    /// <summary>Returns ALL patients, including inactive (deactivated) ones.</summary>
    List<Patient> GetAll();

    /// <summary>Returns the patient with this number (active or not), or null if none exists.</summary>
    Patient? GetByNumber(string number);

    /// <summary>Adds a new patient and saves to storage.</summary>
    void Add(Patient patient);

    /// <summary>Replaces the stored patient that has the same PatientNumber and saves.</summary>
    void Update(Patient patient);

    /// <summary>Soft delete: marks the patient inactive (the record is kept) and saves.</summary>
    void Delete(string number);
}
