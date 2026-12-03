# Requirements Traceability Matrix

**Project:** Patient Registration System (Group 5, SEN 201)
**Maintained by:** Requirements Analyst

This table links every requirement in the SRS to the code that implements it and the test that verifies it.
Project folder: `patient-registration-system/`. Automated tests are in `patient-registration-system.Tests/`.

## Functional requirements

| ID | Requirement (short) | Implemented in | Verified by |
|---|---|---|---|
| FR1 | Register a patient with all required details | `Services/PatientService.cs` (`Register`), `Forms/PatientForm.cs` | `PatientServiceTests`: `Register_ValidPatient_GetsFirstPatientNumber`, `Register_NormalisesGenderAndTrimsSpaces`; manual system test: register patient |
| FR2 | Auto-generate unique number `PT-YYYY-NNNN` | `PatientService.GenerateNumber` | `Register_ValidPatient_GetsFirstPatientNumber`, `Register_SecondPatient_GetsNextNumber`, `Register_NumberRestartsEachYear` |
| FR3 | Retrieve a patient by patient number | `PatientService.GetByNumber`, "Find" box in `Forms/MainForm.cs` | `GetByNumber_ExistingPatient_ReturnsRecord`, `GetByNumber_UnknownNumber_ReturnsNull` |
| FR4 | Search by full/partial name or phone | `PatientService.Search`, search box in `MainForm` | `Search_FindsPatientByNameOrPhone`, `Search_NoMatch_ReturnsEmptyList`, `Search_BlankTerm_ReturnsEmptyList` |
| FR5 | Update patient details (not the number) | `PatientService.Update`, `PatientForm` (Update mode) | `Update_ChangesDetails_ButNotPatientNumber`, `Update_InvalidData_IsRejectedAndOldDataKept`, `Update_UnknownPatient_Fails` |
| FR6 | Delete = deactivate, with confirmation, authorised user only | `PatientService.Delete`, `JsonPatientRepository.Delete`, Delete button and confirmation in `MainForm` (Administrator only) | `Delete_ByAdministrator_DeactivatesAndHidesRecord`, `Delete_ByReceptionist_IsRefused`, `Delete_UnknownNumber_Fails` |
| FR7 | List all registered patients | `PatientService.GetAll`, grid in `MainForm` | `GetAll_ReturnsAllActivePatients` |
| FR8 | Save after every change, load on start | `Data/JsonPatientRepository.cs` (`Load`, `Save`, `Commit`) | `JsonPatientRepositoryTests`: `Add_SavesToFile_AndANewRepositoryCanLoadIt`, `Update_And_Delete_ArePersisted` |
| FR9 | Validate all input, clear error messages | `Services/PatientValidator.cs`, red error icons in `PatientForm` | all of `PatientValidatorTests`; `Register_InvalidPhone_IsRejectedAndNotSaved` |
| FR10 | Prevent duplicate patients (name + DOB + phone) | `PatientService.IsDuplicate` | `Register_SameNameDobAndPhone_IsRejectedAsDuplicate`, `Register_SameNameButDifferentPhone_IsAllowed`, `Update_MakingItADuplicateOfAnotherPatient_IsRejected`, `DuplicateCheck_IgnoresDeletedPatients` |

## Non-functional requirements

| ID | Category | Implemented in | Verified by |
|---|---|---|---|
| NFR1 | Usability: simple forms, clear prompts | `Forms/` (labelled fields, dropdowns, date picker) | Acceptance test: a new user registers a patient without help |
| NFR2 | Usability: error messages say what is wrong and how to fix it | Message text in `PatientValidator`; error icons in `PatientForm` | `PhoneError_Abc123_GivesTheScenario3Message`; manual test of each invalid field |
| NFR3 | Performance: retrieval by number within 2 s for 10,000 records | In-memory list lookup in `JsonPatientRepository` | Manual system test (load 10,000 records, time a lookup) |
| NFR4 | Performance: start and load within 5 s | `Program.cs`, `JsonPatientRepository.Load` | Manual system test (time start-up with a large file) |
| NFR5 | Reliability: save after every change | `JsonPatientRepository.Commit`/`Save` (temp file, then replace) | `Add_SavesToFile_AndANewRepositoryCanLoadIt`, `Update_And_Delete_ArePersisted` |
| NFR6 | Reliability: no crash on invalid input or corrupt/missing file | `JsonPatientRepository.Load` (backup, empty start), try/catch in `Forms/` | `CorruptFile_DoesNotCrash_StartsEmpty_AndKeepsBackup`, `MissingFile_StartsEmpty_WithoutError`, `EmptyFile_StartsEmpty` |
| NFR7 | Mandatory fields not empty | `PatientValidator.Validate` | `IsValidName_RejectsEmptyOrIllegalCharacters`, `Validate_EmptyPatient_ReportsEveryMissingField` |
| NFR8 | Phone: digits only, exactly 11 | `PatientValidator.PhoneError` | `IsValidPhone_AcceptsExactly11Digits`, `IsValidPhone_RejectsAnythingElse` |
| NFR9 | Date of birth not in the future | `PatientValidator.DobError` | `IsValidDob_FutureDate_IsRejected`, `IsValidDob_Today_IsAccepted`, `Register_FutureDob_IsRejected` |
| NFR10 | Patient numbers unique and never reused | `PatientService.GenerateNumber` (counts inactive records too) | `PatientNumber_IsNeverReused_AfterDelete` |
| NFR11 | Layered, OOP, commented code | Folders `Forms/`, `Services/`, `Data/`, `Models/`; `IPatientRepository` interface | Code review against the class and architecture diagrams |
| NFR12 | Runs on Windows with .NET, no database server | WinForms project (`net8.0-windows`), JSON file storage | System test on a clean Windows machine |
| NFR13 | Data stored only on the local machine | `patients.json` next to the program; no network code anywhere | Code review (no network calls) |

## SRS validation rules, checked against `PatientValidator`

| Field | SRS rule | Matches the code |
|---|---|---|
| First name, last name | Required; letters, spaces, hyphens, apostrophes only | Yes (`NameError`) |
| Date of birth | Required; valid date; not in the future | Yes (`DobError`, `DobTextError`) |
| Gender | Required; Male, Female or Other | Yes (`GenderError`) |
| Phone | Required; digits only; exactly 11 | Yes (`PhoneError`) |
| Address | Required; max 200 characters | Yes (`AddressError`) |
| Next of kin | Required | Yes (`NextOfKinError`) |
| Patient number | System generated; unique; read-only | Yes (`GenerateNumber`; field is read-only in `PatientForm`) |

**Extra rules added in code (not in the SRS):** names are limited to 50 characters, and the date of birth must be 1900 or later.

## Differences from the design documents (to update in the report)

- The class diagram's `ConsoleUI` is replaced by three forms: `MainForm`, `PatientForm`, `RoleSelectForm`.
- `PatientService.Delete` takes the user's role as well as the patient number: `Delete(number, role)`.
- Two classes were added that are not in the class diagram: `UserRole` (enum) and `OperationResult`.
