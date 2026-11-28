using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using patient_registration_system.Models;

namespace patient_registration_system.Data
{
  
  public class JsonPatientRepository : IPatientRepository
        {
            private readonly string _filePath;
            private readonly JavaScriptSerializer _serializer;

            public JsonPatientRepository(string filePath = null)
            {
                if (string.IsNullOrWhiteSpace(filePath))
                {
                    string dataDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data");
                    if (!Directory.Exists(dataDir))
                    {
                        Directory.CreateDirectory(dataDir);
                    }
                    _filePath = Path.Combine(dataDir, "patients.json");
                }
                else
                {
                    _filePath = filePath;
                }

                _serializer = new JavaScriptSerializer();
            }

            private List<Patient> LoadFromFile()
            {
                if (!File.Exists(_filePath))
                {
                    return new List<Patient>();
                }

                string json = File.ReadAllText(_filePath);
                if (string.IsNullOrWhiteSpace(json))
                {
                    return new List<Patient>();
                }

                return _serializer.Deserialize<List<Patient>>(json) ?? new List<Patient>();
            }

            private void SaveToFile(List<Patient> patients)
            {
                string json = _serializer.Serialize(patients);
                File.WriteAllText(_filePath, json);
            }

            public List<Patient> GetAll()
            {
                return LoadFromFile()
                    .Where(p => p.IsActive)
                    .ToList();
            }

            public Patient GetByPatientNumber(string patientNumber)
            {
                if (string.IsNullOrWhiteSpace(patientNumber))
                    return null;

                return LoadFromFile().FirstOrDefault(p =>
                    p.IsActive &&
                    p.PatientNumber.Equals(patientNumber.Trim(), StringComparison.OrdinalIgnoreCase));
            }

            public List<Patient> Search(string keyword)
            {
                List<Patient> activePatients = GetAll();
                if (string.IsNullOrWhiteSpace(keyword))
                    return activePatients;

                string term = keyword.Trim().ToLower();
                return activePatients.Where(p =>
                    (p.PatientNumber != null && p.PatientNumber.ToLower().Contains(term)) ||
                    (p.FirstName != null && p.FirstName.ToLower().Contains(term)) ||
                    (p.LastName != null && p.LastName.ToLower().Contains(term)) ||
                    (p.Phone != null && p.Phone.Contains(term))
                ).ToList();
            }

            public void Add(Patient patient)
            {
                if (patient == null)
                    throw new ArgumentNullException(nameof(patient));

                List<Patient> patients = LoadFromFile();

                if (string.IsNullOrWhiteSpace(patient.PatientNumber))
                {
                    patient.PatientNumber = GenerateNextPatientNumberFromList(patients);
                }

                patient.RegisteredOn = DateTime.Now;
                patient.IsActive = true;
                patients.Add(patient);
                SaveToFile(patients);
            }

            public void Update(Patient updatedPatient)
            {
                if (updatedPatient == null)
                    throw new ArgumentNullException(nameof(updatedPatient));

                List<Patient> patients = LoadFromFile();
                Patient existing = patients.FirstOrDefault(p =>
                    p.PatientNumber.Equals(updatedPatient.PatientNumber, StringComparison.OrdinalIgnoreCase));

                if (existing == null)
                    throw new InvalidOperationException("Patient record not found.");

                existing.FirstName = updatedPatient.FirstName;
                existing.LastName = updatedPatient.LastName;
                existing.DateOfBirth = updatedPatient.DateOfBirth;
                existing.Gender = updatedPatient.Gender;
                existing.Phone = updatedPatient.Phone;
                existing.Address = updatedPatient.Address;
                existing.NextOfKin = updatedPatient.NextOfKin;

                SaveToFile(patients);
            }

            public bool Deactivate(string patientNumber)
            {
                List<Patient> patients = LoadFromFile();
                Patient existing = patients.FirstOrDefault(p =>
                    p.IsActive &&
                    p.PatientNumber.Equals(patientNumber, StringComparison.OrdinalIgnoreCase));

                if (existing == null)
                    return false;

                existing.IsActive = false;
                SaveToFile(patients);
                return true;
            }

            public string GenerateNextPatientNumber()
            {
                List<Patient> patients = LoadFromFile();
                return GenerateNextPatientNumberFromList(patients);
            }

            private string GenerateNextPatientNumberFromList(List<Patient> patients)
            {
                int nextNumber = patients.Count + 1;
                return string.Format("PAT-{0:D4}", nextNumber);
            }
        }
    }




