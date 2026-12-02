using System.Text.Json.Serialization;

namespace PatientRegistration.Models;

/// <summary>
/// The Patient entity. This is the shared model used by every layer
/// (UI, business logic and data access).
/// </summary>
public class Patient
{
    /// <summary>System-generated unique number, format PT-YYYY-NNNN. Read-only after registration.</summary>
    public string PatientNumber { get; set; } = string.Empty;

    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public DateTime DateOfBirth { get; set; }

    /// <summary>One of: Male, Female, Other.</summary>
    public string Gender { get; set; } = string.Empty;

    /// <summary>11-digit Nigerian phone number (digits only).</summary>
    public string Phone { get; set; } = string.Empty;

    public string Address { get; set; } = string.Empty;

    public string NextOfKin { get; set; } = string.Empty;

    public DateTime RegisteredOn { get; set; }

    /// <summary>False means the record has been "deleted" (deactivated) but is kept in the file.</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Convenience property, not stored in the JSON file.</summary>
    [JsonIgnore]
    public string FullName => $"{FirstName} {LastName}".Trim();

    /// <summary>Creates an independent copy so callers cannot change stored data by accident.</summary>
    public Patient Clone() => (Patient)MemberwiseClone();

    public override string ToString() => $"{PatientNumber} - {FullName}";
}
