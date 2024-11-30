using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Globalization;
using System.Windows.Controls;

namespace EmployeeManagementApp
{
    public class TextValidationRule : ValidationRule
    {
        public override ValidationResult Validate(object value , CultureInfo cultureInfo)
        {
            if ( value == null || string.IsNullOrWhiteSpace(value.ToString()) )
            {
                return new ValidationResult(false , "Field cannot be empty.");
            }
            if ( value is not string text || text.Any(char.IsDigit) )

            {
                return new ValidationResult(false , "Field cannot contain numbers.");
            }
            return ValidationResult.ValidResult;
        }
    }
}

