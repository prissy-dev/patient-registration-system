using PatientRegistration.Data;
using PatientRegistration.Models;

namespace PatientRegistration.Services;

/// <summary>
/// Business logic layer. Every request from the UI goes through this class:
/// it validates input, applies the business rules (duplicates, numbering,
/// who may delete) and uses the repository for storage.
/// </summary>
public class PatientService
{
    private readonly PatientValidator _validator;
    private readonly IPatientRepository _repository;
    private readonly Func<DateTime> _clock;

    /// <param name="clock">Supplies "now". Tests pass a fixed date so patient numbers are predictable.</param>
    public PatientService(IPatientRepository repository, PatientValidator validator, Func<DateTime>? clock = null)
    {
        _repository = repository;
        _validator = validator;
        _clock = clock ?? (() => DateTime.Now);
    }

    /// <summary>FR1, FR2, FR9, FR10: validate, reject duplicates, number and save a new patient.</summary>
    public OperationResult Register(Patient input)
    {
        Patient patient = Normalize(input);

        var errors = _validator.Validate(patient);
        if (errors.Count > 0)
            return OperationResult.Fail(errors);

        // GetAll includes inactive records, so numbers of deactivated patients are never reused (NFR10).
        var all = _repository.GetAll();

        if (IsDuplicate(patient, all, ignoreNumber: null))
            return OperationResult.Fail(DuplicateMessage);

        patient.PatientNumber = GenerateNumber(all);
        patient.RegisteredOn = _clock();
        patient.IsActive = true;

        _repository.Add(patient);
        return OperationResult.Ok(patient);
    }

    /// <summary>FR3: returns an ACTIVE patient with this number, or null.</summary>
    public Patient? GetByNumber(string number)
    {
        if (string.IsNullOrWhiteSpace(number))
            return null;

        var patient = _repository.GetByNumber(number.Trim());
        return patient is { IsActive: true } ? patient : null;
    }

    /// <summary>FR4: search active patients by full/partial name or by phone number.</summary>
    public List<Patient> Search(string term)
    {
        if (string.IsNullOrWhiteSpace(term))
            return new List<Patient>();

        term = term.Trim();
        bool looksLikePhone = term.All(char.IsAsciiDigit);

        return _repository.GetAll()
            .Where(p => p.IsActive)
            .Where(p =>
                p.FullName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                $"{p.LastName} {p.FirstName}".Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (looksLikePhone && p.Phone.Contains(term)))
            .OrderBy(p => p.LastName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(p => p.FirstName, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>FR7: all ACTIVE patients, sorted by last name.</summary>
    public List<Patient> GetAll()
    {
        return _repository.GetAll()
            .Where(p => p.IsActive)
            .OrderBy(p => p.LastName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(p => p.FirstName, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>FR5: update the details of an existing patient. The patient number can never change.</summary>
    public OperationResult Update(Patient changes)
    {
        var all = _repository.GetAll();
        var existing = all.FirstOrDefault(p =>
            p.IsActive && string.Equals(p.PatientNumber, changes.PatientNumber, StringComparison.OrdinalIgnoreCase));

        if (existing == null)
            return OperationResult.Fail($"No active patient found with number '{changes.PatientNumber}'.");

        Patient candidate = Normalize(changes);
        candidate.PatientNumber = existing.PatientNumber;   // read-only
        candidate.RegisteredOn = existing.RegisteredOn;     // read-only
        candidate.IsActive = true;

        var errors = _validator.Validate(candidate);
        if (errors.Count > 0)
            return OperationResult.Fail(errors);

        if (IsDuplicate(candidate, all, ignoreNumber: existing.PatientNumber))
            return OperationResult.Fail(DuplicateMessage);

        _repository.Update(candidate);
        return OperationResult.Ok(candidate);
    }

    /// <summary>FR6: deactivate a patient. Only an Administrator may do this.</summary>
    public OperationResult Delete(string number, UserRole role)
    {
        if (role != UserRole.Administrator)
            return OperationResult.Fail("Only an administrator can delete patient records.");

        var patient = GetByNumber(number);
        if (patient == null)
            return OperationResult.Fail($"No active patient found with number '{number}'.");

        _repository.Delete(patient.PatientNumber);
        return OperationResult.Ok(patient);
    }

    // ---------- private helpers ----------

    private const string DuplicateMessage =
        "A patient with the same name, date of birth and phone number is already registered.";

    /// <summary>
    /// Next number for the current year: highest existing sequence + 1, formatted PT-YYYY-NNNN.
    /// The sequence restarts at 0001 each new year.
    /// </summary>
    private string GenerateNumber(List<Patient> all)
    {
        string prefix = $"PT-{_clock().Year}-";
        int highest = 0;

        foreach (var p in all)
        {
            if (p.PatientNumber.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) &&
                int.TryParse(p.PatientNumber.AsSpan(prefix.Length), out int sequence) &&
                sequence > highest)
            {
                highest = sequence;
            }
        }

        return $"{prefix}{highest + 1:D4}";
    }

    /// <summary>FR10: same name, date of birth and phone as another ACTIVE patient.</summary>
    private static bool IsDuplicate(Patient candidate, List<Patient> all, string? ignoreNumber)
    {
        return all.Any(p =>
            p.IsActive &&
            !string.Equals(p.PatientNumber, ignoreNumber, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(p.FirstName, candidate.FirstName, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(p.LastName, candidate.LastName, StringComparison.OrdinalIgnoreCase) &&
            p.DateOfBirth.Date == candidate.DateOfBirth.Date &&
            p.Phone == candidate.Phone);
    }

    /// <summary>Returns a trimmed copy with the gender written in its standard form (e.g. "male" becomes "Male").</summary>
    private static Patient Normalize(Patient input)
    {
        var copy = input.Clone();
        copy.FirstName = (input.FirstName ?? string.Empty).Trim();
        copy.LastName = (input.LastName ?? string.Empty).Trim();
        copy.Phone = (input.Phone ?? string.Empty).Trim();
        copy.Address = (input.Address ?? string.Empty).Trim();
        copy.NextOfKin = (input.NextOfKin ?? string.Empty).Trim();
        copy.DateOfBirth = input.DateOfBirth.Date;

        string gender = (input.Gender ?? string.Empty).Trim();
        copy.Gender = PatientValidator.AllowedGenders
            .FirstOrDefault(g => string.Equals(g, gender, StringComparison.OrdinalIgnoreCase)) ?? gender;

        return copy;
    }
}
