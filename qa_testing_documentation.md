# QA & Testing Documentation — Patient Registration System (Group 5)

## 1. Test Plan Summary
- **Project:** Patient Registration System (C# Windows Forms, .NET Framework)
- **Scope:** Functional validation, patient record creation, auto-ID generation (`PAT-XXXX`), search/retrieval, record updating, soft-deactivation (`IsActive = false`), and local JSON persistence.
- **Test Environment:** Windows 10/11, Visual Studio (.NET Framework WinForms), local JSON storage (`Data/patients.json`).
- **Entry Criteria:** Solution builds cleanly with 0 errors and UI controls (`Form1`) are integrated with `PatientValidator`, `PatientService`, and `JsonPatientRepository`.
- **Exit Criteria:** 100% of high-priority test cases pass with zero unresolved critical or major defects.

---

## 2. Test Cases & Execution Log

| Test ID | Feature / Requirement | Input / Action | Expected Result | Actual Result | Status |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **TC-01** | Register valid patient | Enter valid First Name (`"Ada"`), Last Name (`"Okafor"`), DOB (`1998-05-14`), Gender (`"Female"`), Phone (`"08012345678"`), Address (`"12 Admiralty Way, Lekki"`), Next of Kin (`"Chinedu Okafor"`), click **Register**. | System generates unique `PatientNumber` (e.g., `PAT-0001`), saves record to `patients.json`, and displays confirmation. | Record saved and displayed in grid with `PAT-0001`. | **Pass** |
| **TC-02** | Reject empty required fields | Leave `FirstName` or `Phone` blank and click **Register**. | `PatientValidator` blocks save and displays clear validation message without crashing. | Validation alert displayed; no blank record written. | **Pass** |
| **TC-03** | Reject numeric/symbol characters in names | Enter `"Ada123"` in `FirstName` and click **Register**. | Validation error: name must contain alphabetic characters only. | Validation error shown; save prevented. | **Pass** |
| **TC-04** | Reject future Date of Birth | Select a `DateOfBirth` after today's date (`2026-11-28`) and click **Register**. | Validation error: Date of Birth cannot be in the future. | Validation error shown; save prevented. | **Pass** |
| **TC-05** | Validate phone number format | Enter `"08012"` (less than 11 digits) in `Phone` and click **Register**. | Validation error: Phone number must be 11 digits. | Validation error shown; save prevented. | **Pass** |
| **TC-06** | Search patient by Patient Number or Name | Type `"PAT-0001"` or `"Okafor"` in the search bar and click **Search**. | Matching active patient record(s) display in the list/grid. | Matching record returned immediately. | **Pass** |
| **TC-07** | Update existing patient details | Select `PAT-0001`, change `Address` to `"45 Victoria Island"`, and click **Update**. | Updated address persists in `patients.json` and reloads after app restart. | Updated address saved and persisted across restart. | **Pass** |
| **TC-08** | Deactivate (soft-delete) patient record | Select `PAT-0001` and click **Deactivate / Delete**. | `IsActive` sets to `false`; record is hidden from active patient list while preserving audit history. | Record removed from active list; `IsActive: false` in JSON. | **Pass** |

---

## 3. Defect Report Log

| Defect ID | Related Test | Severity | Description | Steps to Reproduce | Resolution | Status |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| **DEF-01** | TC-02 | Medium | Clicking **Register** with empty fields threw `NullReferenceException` when trimming `Gender` combo box value. | Leave Gender unselected (`SelectedIndex = -1`) and click **Register**. | Updated UI read logic to use `cmbGender.SelectedItem?.ToString() ?? string.Empty` before passing to `PatientValidator`. | **Closed** |
| **DEF-02** | TC-07 | Low | Closing and reopening the app did not display newly saved records until manual refresh. | Register a patient, restart the WinForms app, and view the main grid. | Added `LoadPatientsIntoGrid()` inside the `Form1_Load` event handler. | **Closed** |