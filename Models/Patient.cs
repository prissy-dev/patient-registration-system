using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace patient_registration_system.Models
{
    public class Patient
    {
        public string PatientNumber { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public DateTime DateOfBirth { get; set; }
        public string Gender { get; set; }
        public string Phone { get; set; }
        public string Address { get; set; }
        public string NextOfKin { get; set; }
        public DateTime RegisteredOn { get; set; }
        public bool IsActive { get; set; }

        public Patient()
        {
            PatientNumber = string.Empty;
            FirstName = string.Empty;
            LastName = string.Empty;
            Gender = string.Empty;
            Phone = string.Empty;
            Address = string.Empty;
            NextOfKin = string.Empty;
            RegisteredOn = DateTime.Now;
            IsActive = true;
        }
    }
}

