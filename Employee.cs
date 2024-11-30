using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System;
using System.ComponentModel;
using System.Linq;

namespace EmployeeManagementApp
{
    public class Employee : INotifyPropertyChanged, IDataErrorInfo
    {
        private int _employeeID;
        private string _lastName = string.Empty;
        private string _firstName = string.Empty;
        private DateTime _dateOfBirth = DateTime.Today; 
        private string _gender = string.Empty;
        private string _department = string.Empty;
        public int EmployeeID
        {
            get => _employeeID;
            set
            {
                _employeeID = value;
                OnPropertyChanged(nameof(EmployeeID));
            }
        }
        public string LastName
        {
            get => _lastName;
            set
            {
                _lastName = value;
                OnPropertyChanged(nameof(LastName));
            }
        }

        public string FirstName
        {
            get => _firstName;
            set
            {
                _firstName = value;
                OnPropertyChanged(nameof(FirstName));
            }
        }

        public DateTime? DateOfBirth
        {
            get => _dateOfBirth;
            set
            {
                _dateOfBirth = value ?? DateTime.MinValue; 
                OnPropertyChanged(nameof(DateOfBirth));
            }
        }
        public string Gender
        {
            get => _gender;
            set
            {
                _gender = value;
                OnPropertyChanged(nameof(Gender));
            }
        }

        public string Department
        {
            get => _department;
            set
            {
                _department = value;
                OnPropertyChanged(nameof(Department));
            }
        }

        public string Error => string.Empty;

        public string this[string columnName]
        {
            get
            {
                if ( !IsValidationActive ) return string.Empty; 

                return columnName switch
                {
                    nameof(LastName) when string.IsNullOrWhiteSpace(LastName) => "Last Name cannot be empty.",
                    nameof(LastName) when LastName.Any(char.IsDigit) => "Last Name cannot contain numbers.",
                    nameof(FirstName) when string.IsNullOrWhiteSpace(FirstName) => "First Name cannot be empty.",
                    nameof(FirstName) when FirstName.Any(char.IsDigit) => "First Name cannot contain numbers.",
                    nameof(DateOfBirth) when DateOfBirth.HasValue && DateOfBirth > DateTime.Now => "Date of Birth cannot be in the future.",
                    _ => string.Empty
                };
            }
        }
        public bool IsValidationActive { get; set; } = false;

        public event PropertyChangedEventHandler? PropertyChanged; 


        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this , new PropertyChangedEventArgs(propertyName));
        }
    }
}
