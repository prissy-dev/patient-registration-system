namespace PatientRegistration.Models;

/// <summary>
/// The two kinds of user described in the SRS. The Administrator can do
/// everything a Receptionist can, and can also delete (deactivate) records.
/// </summary>
public enum UserRole
{
    Receptionist,
    Administrator
}
