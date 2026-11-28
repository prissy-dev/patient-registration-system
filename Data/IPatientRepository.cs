using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using patient_registration_system.Models;

namespace patient_registration_system.Data
{
  
        public interface IPatientRepository
        {
            List<Patient> GetAll();
            Patient GetByPatientNumber(string patientNumber);
            List<Patient> Search(string keyword);
            void Add(Patient patient);
            void Update(Patient patient);
            bool Deactivate(string patientNumber);
            string GenerateNextPatientNumber();
        }
    }

    






