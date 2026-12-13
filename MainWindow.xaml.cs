using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Data;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Xml.Linq;
using MySqlConnector;
using Newtonsoft.Json;

namespace EmployeeManagementApp
{
    public partial class MainWindow : Window
    {
        // Connection string to the MariaDB
        // NOTE: Placeholder values only. Supply real connection details via configuration before running.
        private readonly string connectionString = "Server=localhost;Port=3306;Database=EmployeeDB;Uid=demo_user;Pwd=demo_password;CharSet=utf8mb4;Connection Timeout=60;";
        private string selectedDataSource = "MariaDB"; 
        public Employee CurrentEmployee { get; set; } = new Employee();
        private bool IsValidationActive { get; set; } = false;
        private ObservableCollection<Employee> employees = new ObservableCollection<Employee>();
        private ICollectionView employeesView;
        private List<Employee> allEmployees = new List<Employee>();
        private List<Employee> CurrentEmployeeList { get; set; } = new List<Employee>();
        private string CurrentSearchTerm = string.Empty; // Store the current search term
        public MainWindow()
        {
            ClearValidationErrors();
            InitializeComponent();
            employeesView = CollectionViewSource.GetDefaultView(employees);
            EmployeeDataGrid.ItemsSource = employeesView;
            CurrentEmployee = new Employee();
            DataContext = this; // Set the DataContext to MainWindow or bind to `CurrentEmployee` directly
            Loaded += MainWindow_Loaded;
        }
        private void ActivateValidation(object sender , RoutedEventArgs e)
        {
            IsValidationActive = true; 
            BindingExpression lastNameBinding = TxtLastName.GetBindingExpression(TextBox.TextProperty);
            lastNameBinding?.UpdateSource();

            // Validate FirstName field
            BindingExpression firstNameBinding = TxtFirstName.GetBindingExpression(TextBox.TextProperty);
            firstNameBinding?.UpdateSource();
            BindingExpression dobBinding = DateOfBirthPicker.GetBindingExpression(DatePicker.SelectedDateProperty);
            dobBinding?.UpdateSource();
        }
        // Clrear Validations
        private void ClearValidationErrors()
        {
            if ( CurrentEmployee == null )
                CurrentEmployee = new Employee();

            // Clear Employee properties
            CurrentEmployee.LastName = string.Empty;
            CurrentEmployee.FirstName = string.Empty;
            CurrentEmployee.DateOfBirth = null; // Clear DateOfBirth
            CurrentEmployee.Gender = string.Empty;
            CurrentEmployee.Department = string.Empty;

            // Refresh bindings to clear UI fields
            RefreshBinding(TxtLastName , TextBox.TextProperty);
            RefreshBinding(TxtFirstName , TextBox.TextProperty);
            RefreshBinding(DateOfBirthPicker , DatePicker.SelectedDateProperty);
            RefreshBinding(GenderComboBox , ComboBox.SelectedValueProperty);
            RefreshBinding(DepartmentComboBox , ComboBox.SelectedValueProperty);
        }
        // Helper Method to Refresh Bindings Safely
        private void RefreshBinding(FrameworkElement control , DependencyProperty property)
        {
            var binding = control?.GetBindingExpression(property);
            binding?.UpdateTarget();
        }
        private void MainWindow_Loaded(object sender , RoutedEventArgs e)
        {

            LoadEmployees();
        }
        // Data Source Combo Box Selectoin Chaneges
        private void DataSourceComboBox_SelectionChanged(object sender , SelectionChangedEventArgs e)
        {
            ClearValidationErrors(); // Clear errors before switching data sources
            if ( EmployeeDataGrid == null )
            {
                return;
            }

            // Get the selected data source
            selectedDataSource = (DataSourceComboBox.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "MariaDB";

            // Clear the DataGrid
            EmployeeDataGrid.ItemsSource = null;

            // Load data based on the selected data source
            ClearForm();
            ShowMessage($"Switched to {selectedDataSource}" , true , true);
            LoadEmployees();
        }
        // Data Loading
        private void LoadEmployees()
        {
            try
            {
                if ( selectedDataSource == "MariaDB" )
                {
                    CurrentEmployeeList = LoadEmployeesFromDatabase();
                }
                else if ( selectedDataSource == "XML" )
                {
                    CurrentEmployeeList = LoadEmployeesFromXml();
                }
                else if ( selectedDataSource == "JSON" )
                {
                    CurrentEmployeeList = LoadEmployeesFromJson();
                }
               
                EmployeeDataGrid.ItemsSource = CurrentEmployeeList; // Bind to DataGrid

            }
            catch ( Exception ex )
            {
                ShowMessage($"Error loading employees: {ex.Message}" , false);
            }
             
        }
        //Load Data MariaDB
        private List<Employee> LoadEmployeesFromDatabase()
        {
            var employees = new List<Employee>();

            try
            {
                using ( var conn = new MySqlConnection(connectionString) )
                {
                    conn.Open();
                    string query = "SELECT EmployeeID, LastName, FirstName, DateOfBirth, Gender, Department FROM Employees;";
                    using ( var cmd = new MySqlCommand(query , conn) )
                    using ( var adapter = new MySqlDataAdapter(cmd) )
                    {
                        DataTable dataTable = new DataTable();
                        adapter.Fill(dataTable);

                        employees = dataTable.AsEnumerable().Select(row => new Employee
                        {
                            EmployeeID = row.Field<int>("EmployeeID") ,
                            LastName = row.Field<string>("LastName") ?? string.Empty ,
                            FirstName = row.Field<string>("FirstName") ?? string.Empty ,
                            DateOfBirth = row.Field<DateTime?>("DateOfBirth") ?? DateTime.MinValue ,
                            Gender = row.Field<string>("Gender") ?? "N/A" ,
                            Department = row.Field<string>("Department") ?? "Unassigned"
                        }).ToList();
                    }
                }
            }
            catch ( Exception ex )
            {
                ShowMessage($"Unexpected error: {ex.Message}" , false);
            }

            return employees;
        }
        // Load Data XML
        private List<Employee> LoadEmployeesFromXml()
        {
            var employees = new List<Employee>();

            try
            {
                if ( File.Exists("employees.xml") )
                {
                    var xmlDoc = XElement.Load("employees.xml");
                    employees = xmlDoc.Elements("Employee")
                                      .Select(emp => new Employee
                                      {
                                          EmployeeID = int.Parse(emp.Element("EmployeeID")?.Value ?? "0") ,
                                          LastName = emp.Element("LastName")?.Value ?? string.Empty ,
                                          FirstName = emp.Element("FirstName")?.Value ?? string.Empty ,
                                          DateOfBirth = DateTime.TryParse(emp.Element("DateOfBirth")?.Value , out var dob) ? dob : DateTime.MinValue ,
                                          Gender = emp.Element("Gender")?.Value ?? "N/A" ,
                                          Department = emp.Element("Department")?.Value ?? "Unassigned"
                                      }).ToList();
                }
                else
                {
                    ShowMessage("No XML file found." , false);
                }
            }
            catch ( Exception ex )
            {
                ShowMessage($"XML error: {ex.Message}" , false);
            }

            return employees;
        }

        //Load Data JSON
        private List<Employee> LoadEmployeesFromJson()
        {
            var employees = new List<Employee>();

            try
            {
                if ( File.Exists("employees.json") )
                {
                    var json = File.ReadAllText("employees.json");
                    employees = JsonConvert.DeserializeObject<List<Employee>>(json) ?? new List<Employee>();
                }
                else
                {
                    ShowMessage("No JSON file found." , false);
                }
            }
            catch ( Exception ex )
            {
                ShowMessage($"Error loading JSON: {ex.Message}" , false);
            }

            return employees;
        }

        // Add Data in MariaDB
        private void AddEmployee(string lastName , string firstName , DateTime dob , string gender , string department)
        {
            if ( string.IsNullOrEmpty(lastName) || string.IsNullOrEmpty(firstName) || string.IsNullOrEmpty(gender) || string.IsNullOrEmpty(department) )
            {
                ShowMessage("Invalid employee data. Please check the input values." , false);
                return;
            }

            var allowedGenders = new[] { "m" , "f" , "d" , "N/A" };
            if ( !allowedGenders.Contains(gender) )
            {
                ShowMessage("Invalid gender selected. Please select a valid gender." , false);
                return;
            }

            if ( selectedDataSource == "MariaDB" )
            {
                try
                {
                    using ( var conn = new MySqlConnector.MySqlConnection(connectionString) )
                    {
                        conn.Open();
                        string query = "INSERT INTO Employees (LastName, FirstName, DateOfBirth, Gender, Department) VALUES (@LastName, @FirstName, @DateOfBirth, @Gender, @Department)";
                        using ( var cmd = new MySqlConnector.MySqlCommand(query , conn) )
                        {
                            cmd.Parameters.AddWithValue("@LastName" , lastName);
                            cmd.Parameters.AddWithValue("@FirstName" , firstName);
                            cmd.Parameters.AddWithValue("@DateOfBirth" , dob);
                            cmd.Parameters.AddWithValue("@Gender" , gender);
                            cmd.Parameters.AddWithValue("@Department" , department);
                            cmd.ExecuteNonQuery();
                        }
                    }

                    ShowMessage("Added successfully to MariaDB!" , true , true);
                    ClearForm();
                    LoadEmployees();
                }
                catch ( Exception ex )
                {
                    ShowMessage($"Error adding employee to MariaDB: {ex.Message}" , false);
                }
            }
            else if ( selectedDataSource == "XML" )
            {
                try
                {
                    var employee = new Employee
                    {
                        EmployeeID = GenerateNewEmployeeId() ,
                        LastName = lastName ,
                        FirstName = firstName ,
                        DateOfBirth = dob ,
                        Gender = gender ,
                        Department = department
                    };

                    AddEmployeeToXml(employee);
                    ShowMessage("Added successfully to XML!" , true);
                    LoadEmployees();
                }
                catch ( Exception ex )
                {
                    ShowMessage($"Error adding employee to XML: {ex.Message}" , false);
                }
            }
            else if ( selectedDataSource == "JSON" )
            {
                try
                {
                    var employee = new Employee
                    {
                        EmployeeID = GenerateNewEmployeeId() ,
                        LastName = lastName ,
                        FirstName = firstName ,
                        DateOfBirth = dob ,
                        Gender = gender ,
                        Department = department
                    };

                    AddEmployeeToJson(employee);
                    ShowMessage("Added successfully to JSON!" , true);
                    LoadEmployees();
                }
                catch ( Exception ex )
                {
                    ShowMessage($"Error adding employee to JSON: {ex.Message}" , false);
                }
            }
        }
        //Add Data in XML
        private void AddEmployeeToXml(Employee employee)
        {
            try
            {
                // Load existing employees or create a new document if none exists
                XElement xmlDoc;
                if ( File.Exists("employees.xml") )
                {
                    xmlDoc = XElement.Load("employees.xml");
                }
                else
                {
                    xmlDoc = new XElement("Employees");
                }

                // Add the new employee
                var newEmployee = new XElement("Employee" ,
                    new XElement("EmployeeID" , employee.EmployeeID) ,
                    new XElement("LastName" , employee.LastName) ,
                    new XElement("FirstName" , employee.FirstName) ,
                    new XElement("DateOfBirth" , employee.DateOfBirth?.ToString("yyyy-MM-dd") ?? string.Empty) ,
                    new XElement("Gender" , employee.Gender) ,
                    new XElement("Department" , employee.Department)
                );

                xmlDoc.Add(newEmployee);

                // Save the updated XML
                xmlDoc.Save("employees.xml");

                ShowMessage("Added successfully to XML!" , true , true);
                ClearForm();
                LoadEmployees();
            }
            catch ( Exception ex )
            {
                ShowMessage($"Error adding employee to XML: {ex.Message}" , false);
            }
        }
        // Add Data in JSON
        private void AddEmployeeToJson(Employee employee)
        {
            try
            {
                List<Employee> employees;

                if ( File.Exists("employees.json") )
                {
                    var json = File.ReadAllText("employees.json");
                    employees = JsonConvert.DeserializeObject<List<Employee>>(json) ?? new List<Employee>();
                }
                else
                {
                    employees = new List<Employee>();
                }

                // Ensure unique EmployeeID for the new employee
                employee.EmployeeID = employees.Any() ? employees.Max(emp => emp.EmployeeID) + 1 : 1;

                employees.Add(employee);

                var updatedJson = JsonConvert.SerializeObject(employees , Formatting.Indented);
                File.WriteAllText("employees.json" , updatedJson);

                ShowMessage("Added successfully to JSON." , true , true);
                ClearForm();
                LoadEmployees();
            }
            catch ( Exception ex )
            {
                ShowMessage($"Error adding employee to JSON: {ex.Message}" , false);
            }
        }
        // Update Data in MariaDB
        private void UpdateEmployee(int employeeId , string lastName , string firstName , DateTime dob , string gender , string department)
        {
            // Validate input
            if ( !ValidateInput() )
            {
                ShowMessage("Please correct the highlighted fields." , false);
                return;
            }

            if ( selectedDataSource == "MariaDB" )
            {
                try
                {
                    using ( var conn = new MySqlConnection(connectionString) )
                    {
                        conn.Open();
                        string query = "UPDATE Employees SET LastName = @LastName, FirstName = @FirstName, DateOfBirth = @DateOfBirth, Gender = @Gender, Department = @Department WHERE EmployeeID = @EmployeeID";
                        using ( var cmd = new MySqlCommand(query , conn) )
                        {
                            cmd.Parameters.AddWithValue("@EmployeeID" , employeeId);
                            cmd.Parameters.AddWithValue("@LastName" , lastName);
                            cmd.Parameters.AddWithValue("@FirstName" , firstName);
                            cmd.Parameters.AddWithValue("@DateOfBirth" , dob);
                            cmd.Parameters.AddWithValue("@Gender" , gender);
                            cmd.Parameters.AddWithValue("@Department" , department);
                            cmd.ExecuteNonQuery();
                        }
                    }

                    ShowMessage("Updated successfully in MariaDB!" , true , true);
                    ClearForm();
                    LoadEmployees();
                }
                catch ( Exception ex )
                {
                    ShowMessage($"Error updating employee in MariaDB: {ex.Message}" , false);
                }
            }
            else if ( selectedDataSource == "XML" )
            {
                try
                {
                    var employee = new Employee
                    {
                        EmployeeID = employeeId ,
                        LastName = lastName ,
                        FirstName = firstName ,
                        DateOfBirth = dob ,
                        Gender = gender ,
                        Department = department
                    };

                    UpdateEmployeeInXml(employee);
                    ShowMessage("Employee updated successfully in XML!" , true);
                    LoadEmployees();
                }
                catch ( Exception ex )
                {
                    ShowMessage($"Error updating employee in XML: {ex.Message}" , false);
                }
            }
        }
        // Update Data in XML
        private void UpdateEmployeeInXml(Employee employee)
        {
            try
            {
                if ( !File.Exists("employees.xml") )
                {
                    ShowMessage("XML file not found. Unable to update." , false);
                    return;
                }

                var xmlDoc = XElement.Load("employees.xml");

                // Find the employee by EmployeeID
                var target = xmlDoc.Elements("Employee").FirstOrDefault(emp =>
                    emp.Element("EmployeeID")?.Value == employee.EmployeeID.ToString());

                if ( target != null )
                {
                    target.Element("LastName")?.SetValue(employee.LastName ?? string.Empty);
                    target.Element("FirstName")?.SetValue(employee.FirstName ?? string.Empty);
                    target.Element("DateOfBirth")?.SetValue(employee.DateOfBirth?.ToString("yyyy-MM-dd") ?? string.Empty);
                    target.Element("Gender")?.SetValue(employee.Gender ?? string.Empty);
                    target.Element("Department")?.SetValue(employee.Department ?? string.Empty);


                    // Save the updated XML
                    xmlDoc.Save("employees.xml");

                    ShowMessage("Updated successfully in XML!" , true , true);
                    ClearForm();
                    LoadEmployees();
                }
                else
                {
                    ShowMessage("Employee not found in XML." , false);
                }
            }
            catch ( Exception ex )
            {
                ShowMessage($"Error updating employee in XML: {ex.Message}" , false);
            }
        }
        // Update Data in JSON
        private void UpdateEmployeeInJson(Employee employee)
        {
            try
            {
                if ( !File.Exists("employees.json") )
                {
                    ShowMessage("JSON file not found. Unable to update." , false);
                    return;
                }

                var json = File.ReadAllText("employees.json");
                // Find the employee by EmployeeID
                var employees = JsonConvert.DeserializeObject<List<Employee>>(json) ?? new List<Employee>();
                var target = employees.FirstOrDefault(emp => emp.EmployeeID == employee.EmployeeID);
                if ( employees != null )
                {
                   
                    if ( target != null )
                    {
                        target.LastName = employee.LastName;
                        target.FirstName = employee.FirstName;
                        target.DateOfBirth = employee.DateOfBirth;
                        target.Gender = employee.Gender;
                        target.Department = employee.Department;

                        var updatedJson = JsonConvert.SerializeObject(employees , Formatting.Indented);
                        File.WriteAllText("employees.json" , updatedJson);
                        ShowMessage("Updated successfully in JSON" , true ,true);
                        ClearForm();
                        LoadEmployees();
                    }
                    else
                    {
                        ShowMessage("Employee not found in JSON." , false);
                    }
                }
            }
            catch ( Exception ex )
            {
                ShowMessage($"Error updating employee in JSON: {ex.Message}" , false);
            }
        }
        // Delete Data From MariaDB
        private void DeleteEmployee(int employeeId)
        {
            try
            {
                using ( var conn = new MySqlConnection(connectionString) )
                {
                    conn.Open();

                    string query = "DELETE FROM Employees WHERE EmployeeID = @EmployeeID;";

                    using ( var cmd = new MySqlCommand(query , conn) )
                    {
                        cmd.Parameters.AddWithValue("@EmployeeID" , employeeId);
                        cmd.ExecuteNonQuery();
                    }
                }

                ShowMessage("Deleted successfully!" , true , true);
                LoadEmployees();
            }
            catch ( MySqlException sqlEx )
            {
                MessageBox.Show($"MySQL error: {sqlEx.Message}\nStack Trace: {sqlEx.StackTrace}" , "Error" , MessageBoxButton.OK , MessageBoxImage.Error);
            }
            catch ( Exception ex )
            {
                MessageBox.Show($"Error deleting employee: {ex.Message}\n{ex.StackTrace}" , "Error" , MessageBoxButton.OK , MessageBoxImage.Error);
            }
        }
        // Delete Data From XML
        private void DeleteEmployeeFromXml(int employeeId)
        {
            try
            {
                if ( !File.Exists("employees.xml") )
                {
                    ShowMessage("XML file not found. Unable to delete." , false);
                    return;
                }

                var xmlDoc = XElement.Load("employees.xml");

                // Find the employee by EmployeeID
                var target = xmlDoc.Elements("Employee").FirstOrDefault(emp =>
                    emp.Element("EmployeeID")?.Value == employeeId.ToString());

                if ( target != null )
                {
                    target.Remove();

                    // Save the updated XML
                    xmlDoc.Save("employees.xml");

                    ShowMessage("Deleted successfully from XML!" , true , true);
                    LoadEmployees();
                }
                else
                {
                    ShowMessage("Employee not found in XML." , false);
                }
            }
            catch ( Exception ex )
            {
                ShowMessage($"Error deleting employee from XML: {ex.Message}" , false);
            }
        }
        // Delete Data From JSON
        private void DeleteEmployeeFromJson(int employeeId)
        {
            try
            {
                if ( !File.Exists("employees.json") )
                {
                    ShowMessage("JSON file not found. Unable to delete." , false);
                    return;
                }

                var json = File.ReadAllText("employees.json");
                var employees = JsonConvert.DeserializeObject<List<Employee>>(json);

                if ( employees != null )
                {
                    var target = employees.FirstOrDefault(emp => emp.EmployeeID == employeeId);

                    if ( target != null )
                    {
                        employees.Remove(target);

                        var updatedJson = JsonConvert.SerializeObject(employees , Formatting.Indented);
                        File.WriteAllText("employees.json" , updatedJson);
                    }
                    else
                    {
                        ShowMessage("Employee not found in JSON." , false);
                    }
                    ShowMessage("Deleted successfully From JSON!" , true , true);
                    LoadEmployees();
                }
            }
            catch ( Exception ex )
            {
                ShowMessage($"Error deleting employee from JSON: {ex.Message}" , false);
            }
        }
        // General Save Button
        private void BtnSave_Click(object sender , RoutedEventArgs e)
        {
            string lastName = TxtLastName.Text.Trim();
            string firstName = TxtFirstName.Text.Trim();
            DateTime dateOfBirth = DateOfBirthPicker.SelectedDate ?? DateTime.MinValue;

            // Get the selected gender as a string
            string gender = (GenderComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "N/A";

            // Get the selected department as a string
            string department = (DepartmentComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Unassigned";

            // Validate input
            if ( !ValidateInput() )
            {
                ShowMessage("Please correct the highlighted fields." , false);
                return;
            }

            if ( string.IsNullOrEmpty(lastName) || string.IsNullOrEmpty(firstName) || dateOfBirth == DateTime.MinValue || string.IsNullOrEmpty(gender) || string.IsNullOrEmpty(department) )
            {
                ShowMessage("Please fill out all fields before saving." , false);
                return;
            }

            if ( selectedDataSource == "MariaDB" )
            {
                if ( EmployeeDataGrid.SelectedItem is DataRowView selectedRow )
                {
                    // Update existing employee in MariaDB
                    int employeeId = Convert.ToInt32(selectedRow["EmployeeID"]);
                    UpdateEmployee(employeeId , lastName , firstName , dateOfBirth , gender , department);
                }
                else
                {
                    // Add new employee to MariaDB
                    AddEmployee(lastName , firstName , dateOfBirth , gender , department);
                }
            }
            else if ( selectedDataSource == "XML" )
            {
                if ( EmployeeDataGrid.SelectedItem is Employee selectedEmployee )
                {
                    // Update existing employee in XML
                    selectedEmployee.LastName = lastName;
                    selectedEmployee.FirstName = firstName;
                    selectedEmployee.DateOfBirth = dateOfBirth;
                    selectedEmployee.Gender = gender;
                    selectedEmployee.Department = department;

                    UpdateEmployeeInXml(selectedEmployee);
                }
                else
                {
                    // Add new employee to XML
                    var newEmployee = new Employee
                    {
                        EmployeeID = GenerateNewEmployeeId() ,
                        LastName = lastName ,
                        FirstName = firstName ,
                        DateOfBirth = dateOfBirth ,
                        Gender = gender ,
                        Department = department
                    };

                    AddEmployeeToXml(newEmployee);
                }
            }
            else if ( selectedDataSource == "JSON" )
            {
                // JSON-specific logic
                if ( EmployeeDataGrid.SelectedItem is Employee selectedEmployee )
                {
                    // Update existing employee in JSON
                    selectedEmployee.LastName = lastName;
                    selectedEmployee.FirstName = firstName;
                    selectedEmployee.DateOfBirth = dateOfBirth;
                    selectedEmployee.Gender = gender;
                    selectedEmployee.Department = department;

                    UpdateEmployeeInJson(selectedEmployee);
                }
                else
                {
                    // Ensure the new EmployeeID is unique
                    var newEmployeeId = GenerateNewEmployeeId();
                    var newEmployee = new Employee
                    {
                        EmployeeID = newEmployeeId ,
                        LastName = lastName ,
                        FirstName = firstName ,
                        DateOfBirth = dateOfBirth ,
                        Gender = gender ,
                        Department = department
                    };

                    AddEmployeeToJson(newEmployee);
                }
            }

            LoadEmployees(); // Refresh the DataGrid
        }
        private void BtnDelete_Click(object sender , RoutedEventArgs e)
        {
            // Check the selected data source and handle accordingly
            if ( selectedDataSource == "MariaDB" && EmployeeDataGrid.SelectedItem is DataRowView selectedRow )
            {
                int employeeId = Convert.ToInt32(selectedRow["EmployeeID"]);

                MessageBoxResult result = MessageBox.Show(
                    "Are you sure you want to delete this employee?" ,
                    "Confirm Delete" ,
                    MessageBoxButton.YesNo ,
                    MessageBoxImage.Warning);

                if ( result == MessageBoxResult.Yes )
                {
                    DeleteEmployee(employeeId); // MariaDB-specific delete
                    LoadEmployees(); // Refresh the grid
                }
            }
            else if ( selectedDataSource == "XML" && EmployeeDataGrid.SelectedItem is Employee selectedEmployeeXml )
            {
                MessageBoxResult result = MessageBox.Show(
                    "Are you sure you want to delete this employee?" ,
                    "Confirm Delete" ,
                    MessageBoxButton.YesNo ,
                    MessageBoxImage.Warning);

                if ( result == MessageBoxResult.Yes )
                {
                    DeleteEmployeeFromXml(selectedEmployeeXml.EmployeeID); // XML-specific delete
                    LoadEmployees(); // Refresh the grid
                }
            }
            else if ( selectedDataSource == "JSON" && EmployeeDataGrid.SelectedItem is Employee selectedEmployeeJson )
            {
                MessageBoxResult result = MessageBox.Show(
                    "Are you sure you want to delete this employee?" ,
                    "Confirm Delete" ,
                    MessageBoxButton.YesNo ,
                    MessageBoxImage.Warning);

                if ( result == MessageBoxResult.Yes )
                {
                    DeleteEmployeeFromJson(selectedEmployeeJson.EmployeeID); // JSON-specific delete
                    LoadEmployees(); // Refresh the grid
                }
            }
            else
            {
                ShowMessage("Select an employee to delete." , false , false);
            }
        }
        // Button to Clear the Form after each operaton
        private void BtnClearForm_Click(object sender , RoutedEventArgs e)
        {
            ClearValidationErrors(); // Clear errors before switching data sources
            // Clear all the input fields
            TxtLastName.Text = string.Empty;
            TxtFirstName.Text = string.Empty;
            DateOfBirthPicker.SelectedDate = null;
            GenderComboBox.SelectedIndex = -1;
            DepartmentComboBox.SelectedIndex = -1;

            // Reset focus to the first input field
            TxtLastName.Focus();
        }
        // Clear Fom Funtoin
        private void ClearForm()
        {
            // Clear all the input fields
            TxtLastName.Text = string.Empty;
            TxtFirstName.Text = string.Empty;
            DateOfBirthPicker.SelectedDate = null;
            GenderComboBox.SelectedIndex = -1;
            DepartmentComboBox.SelectedIndex = -1;

            // Reset focus to the first input field
            TxtLastName.Focus();
        }
        // Display Message for Insertion , Updation , Deletion
        private void ShowMessage(string message , bool isSuccess)
        {
            StatusBorder.Background = isSuccess ? Brushes.LightGreen : Brushes.IndianRed;
            StatusMessage.Text = message;
        }
        private async void ShowMessage(string message , bool isSuccess , bool clearFormAfter = false)
        {
            // Set the background color based on success or failure
            StatusBorder.Background = isSuccess ? Brushes.LightGreen : Brushes.IndianRed;

            // Set the message text and style
            StatusMessage.Text = message;
            StatusMessage.Foreground = Brushes.White;
            StatusMessage.FontSize = 16;

            // Display the message for 5 seconds
            await Task.Delay(5000);

            // Reset the status message and border
            StatusBorder.Background = Brushes.Transparent;
            StatusMessage.Text = string.Empty;

            // Clear the form if requested
            //if ( clearFormAfter )
            //{
            //    ClearForm();
            //}
        }
        // Data Binding On Selection to Update , Delete
        private void EmployeeDataGrid_SelectionChanged(object sender , SelectionChangedEventArgs e)
        {
            if ( EmployeeDataGrid.SelectedItem == null )
            {
                return;
            }

            if ( selectedDataSource == "MariaDB" && EmployeeDataGrid.SelectedItem is Employee selctedEmployee )
            {
                CurrentEmployee.EmployeeID = selctedEmployee.EmployeeID; // Ensure EmployeeID is set
                CurrentEmployee.LastName = selctedEmployee.LastName;
                CurrentEmployee.FirstName = selctedEmployee.FirstName;
                CurrentEmployee.DateOfBirth = selctedEmployee.DateOfBirth;
                CurrentEmployee.Gender = selctedEmployee.Gender;
                CurrentEmployee.Department = selctedEmployee.Department;

                // Update UI fields
                TxtLastName.Text = selctedEmployee.LastName;
                TxtFirstName.Text = selctedEmployee.FirstName;
                DateOfBirthPicker.SelectedDate = selctedEmployee.DateOfBirth;

                // Match the selected Gender and Department
                GenderComboBox.SelectedItem = GenderComboBox.Items.Cast<ComboBoxItem>()
                                                 .FirstOrDefault(item => item.Content.ToString() == selctedEmployee.Gender);
                DepartmentComboBox.SelectedItem = DepartmentComboBox.Items.Cast<ComboBoxItem>()
                                                 .FirstOrDefault(item => item.Content.ToString() == selctedEmployee.Department);
            }
            //if ( selectedDataSource == "MariaDB" && EmployeeDataGrid.SelectedItem is DataRowView selectedRow )
            //{
            //    // Populate form fields with selected employee data from MariaDB
            //    TxtLastName.Text = selectedRow["LastName"].ToString();
            //    TxtFirstName.Text = selectedRow["FirstName"].ToString();
            //    DateOfBirthPicker.SelectedDate = DateTime.TryParse(selectedRow["DateOfBirth"].ToString() , out var dob) ? dob : null;

            //    // Match the selected Gender and Department
            //    GenderComboBox.SelectedItem = GenderComboBox.Items.Cast<ComboBoxItem>()
            //                                 .FirstOrDefault(item => item.Content.ToString() == selectedRow["Gender"].ToString());
            //    DepartmentComboBox.SelectedItem = DepartmentComboBox.Items.Cast<ComboBoxItem>()
            //                                 .FirstOrDefault(item => item.Content.ToString() == selectedRow["Department"].ToString());
            //}
            else if ( selectedDataSource == "XML" )
            {
                if ( EmployeeDataGrid.SelectedItem is Employee selectedEmployee )
                {
                    // Populate CurrentEmployee with selected employee data
                    CurrentEmployee.EmployeeID = selectedEmployee.EmployeeID; // Ensure EmployeeID is set
                    CurrentEmployee.LastName = selectedEmployee.LastName;
                    CurrentEmployee.FirstName = selectedEmployee.FirstName;
                    CurrentEmployee.DateOfBirth = selectedEmployee.DateOfBirth;
                    CurrentEmployee.Gender = selectedEmployee.Gender;
                    CurrentEmployee.Department = selectedEmployee.Department;

                    // Update UI fields
                    TxtLastName.Text = selectedEmployee.LastName;
                    TxtFirstName.Text = selectedEmployee.FirstName;
                    DateOfBirthPicker.SelectedDate = selectedEmployee.DateOfBirth;

                    // Match the selected Gender and Department
                    GenderComboBox.SelectedItem = GenderComboBox.Items.Cast<ComboBoxItem>()
                                                     .FirstOrDefault(item => item.Content.ToString() == selectedEmployee.Gender);
                    DepartmentComboBox.SelectedItem = DepartmentComboBox.Items.Cast<ComboBoxItem>()
                                                     .FirstOrDefault(item => item.Content.ToString() == selectedEmployee.Department);
                }
                else
                {
                    ShowMessage($"Unexpected item type in XML: {EmployeeDataGrid.SelectedItem?.GetType().Name}" , false);
                    ClearForm();
                }
            }
            else if ( selectedDataSource == "JSON" )
            {
                if ( EmployeeDataGrid.SelectedItem is Employee selectedEmployee )
                {
                    // Populate CurrentEmployee with selected employee data
                    CurrentEmployee.EmployeeID = selectedEmployee.EmployeeID; // Ensure EmployeeID is set
                    CurrentEmployee.LastName = selectedEmployee.LastName;
                    CurrentEmployee.FirstName = selectedEmployee.FirstName;
                    CurrentEmployee.DateOfBirth = selectedEmployee.DateOfBirth;
                    CurrentEmployee.Gender = selectedEmployee.Gender;
                    CurrentEmployee.Department = selectedEmployee.Department;

                    // Update UI fields
                    TxtLastName.Text = selectedEmployee.LastName;
                    TxtFirstName.Text = selectedEmployee.FirstName;
                    DateOfBirthPicker.SelectedDate = selectedEmployee.DateOfBirth;

                    // Match the selected Gender and Department
                    GenderComboBox.SelectedItem = GenderComboBox.Items.Cast<ComboBoxItem>()
                                                     .FirstOrDefault(item => item.Content.ToString() == selectedEmployee.Gender);
                    DepartmentComboBox.SelectedItem = DepartmentComboBox.Items.Cast<ComboBoxItem>()
                                                     .FirstOrDefault(item => item.Content.ToString() == selectedEmployee.Department);
                }
                else
                {
                    ShowMessage($"Unexpected item type in JSON: {EmployeeDataGrid.SelectedItem?.GetType().Name}" , false);
                    ClearForm();
                }
            }
            else
            {
                ClearForm(); // Clear form fields if selection doesn't match expected types
            }
        }
        private void TextBox_GotFocus(object sender , RoutedEventArgs e)
        {
            if ( sender is TextBox textBox && textBox.Foreground == Brushes.Gray )
            {
                textBox.Text = string.Empty;
                textBox.Foreground = Brushes.Black;
            }
        }
        private void TextBox_LostFocus(object sender , RoutedEventArgs e)
        {
            if ( sender is TextBox textBox && string.IsNullOrWhiteSpace(textBox.Text) )
            {
                if ( textBox.Name == "TxtLastName" )
                    textBox.Text = "Last Name";
                else if ( textBox.Name == "TxtFirstName" )
                    textBox.Text = "First Name";

                textBox.Foreground = Brushes.Gray;
            }
        }
        // Generate New ID ,Record
        private int GenerateNewEmployeeId()
        {
            if ( selectedDataSource == "MariaDB" )
            {
                using ( var conn = new MySqlConnector.MySqlConnection(connectionString) )
                {
                    conn.Open();
                    var query = "SELECT MAX(EmployeeID) FROM Employees";
                    using ( var cmd = new MySqlConnector.MySqlCommand(query , conn) )
                    {
                        var result = cmd.ExecuteScalar();
                        return result != DBNull.Value ? Convert.ToInt32(result) + 1 : 1;
                    }
                }
            }
            else if ( selectedDataSource == "XML" && File.Exists("employees.xml") )
            {
                var xmlDoc = XElement.Load("employees.xml");
                return xmlDoc.Elements("Employee").Max(emp => int.Parse(emp.Element("EmployeeID")?.Value ?? "0")) + 1;
            }
            else if ( selectedDataSource == "JSON" && File.Exists("employees.json") )
            {
                var json = File.ReadAllText("employees.json");
                var employees = JsonConvert.DeserializeObject<List<Employee>>(json) ?? new List<Employee>();
                return employees.Any() ? employees.Max(emp => emp.EmployeeID) + 1 : 1;
            }

            return 1; // Default ID for new files or empty databases
        }
        private bool ValidateInput()
        {
            // Ensure validation is consistent with IDataErrorInfo
            if ( Validation.GetHasError(TxtLastName) )
            {
                ShowMessage("Invalid Last Name" , false);
                return false;
            }

            if ( Validation.GetHasError(TxtFirstName) )
            {
                ShowMessage("Invalid First Name" , false);
                return false;
            }

            // Optional: Validate additional fields if required
            if ( string.IsNullOrWhiteSpace(CurrentEmployee.LastName) )
            {
                ShowMessage("Last Name cannot be empty." , false);
                return false;
            }

            if ( string.IsNullOrWhiteSpace(CurrentEmployee.FirstName) )
            {
                ShowMessage("First Name cannot be empty." , false);
                return false;
            }

            // All validations passed
            return true;
        }
        // Search logic for filtering employees
        private void SearchButton_Click(object sender , RoutedEventArgs e)
        {
            string searchTerm = SearchTextBox.Text.Trim().ToLower();

            if ( !string.IsNullOrWhiteSpace(searchTerm) )
            {
                var filteredList = CurrentEmployeeList.Where(emp =>
                    emp.EmployeeID.ToString().Contains(searchTerm) ||
                    emp.LastName.ToLower().Contains(searchTerm) ||
                    emp.FirstName.ToLower().Contains(searchTerm)).ToList();

                EmployeeDataGrid.ItemsSource = filteredList;
            }
            else
            {
                ShowMessage("Please enter a search term." , false);
            }
        }
        // Clear search and reset the filter
        private void ClearSearchButton_Click(object sender , RoutedEventArgs e)
        {
            SearchTextBox.Text = string.Empty;
            EmployeeDataGrid.ItemsSource = CurrentEmployeeList; // Reset to full list
        }
        private void FilterEmployeesInDatabase(string query)
        {
            try
            {
                using ( var conn = new MySqlConnection(connectionString) )
                {
                    conn.Open();

                    string queryString = "SELECT * FROM Employees WHERE " +
                                         "EmployeeID LIKE @Query OR " +
                                         "LastName LIKE @Query OR " +
                                         "FirstName LIKE @Query";

                    using ( var cmd = new MySqlCommand(queryString , conn) )
                    {
                        cmd.Parameters.AddWithValue("@Query" , $"%{query}%");

                        using ( var adapter = new MySqlDataAdapter(cmd) )
                        {
                            DataTable table = new DataTable();
                            adapter.Fill(table);

                            EmployeeDataGrid.ItemsSource = table.DefaultView;
                        }
                    }
                }

                ShowMessage("Filtered results displayed." , true);
            }
            catch ( Exception ex )
            {
                ShowMessage($"Error filtering employees in database: {ex.Message}" , false);
            }
        }
        private void FilterEmployeesInXml(string query)
        {
            try
            {
                if ( !File.Exists("employees.xml") )
                {
                    ShowMessage("XML file not found." , false);
                    return;
                }

                var xmlDoc = XElement.Load("employees.xml");

                var filteredEmployees = xmlDoc.Elements("Employee")
                    .Where(emp =>
                        emp.Element("EmployeeID")?.Value.ToLower().Contains(query) == true ||
                        emp.Element("LastName")?.Value.ToLower().Contains(query) == true ||
                        emp.Element("FirstName")?.Value.ToLower().Contains(query) == true)
                    .Select(emp => new Employee
                    {
                        EmployeeID = int.Parse(emp.Element("EmployeeID")?.Value ?? "0") ,
                        LastName = emp.Element("LastName")?.Value ?? string.Empty ,
                        FirstName = emp.Element("FirstName")?.Value ?? string.Empty ,
                        DateOfBirth = DateTime.TryParse(emp.Element("DateOfBirth")?.Value , out var dob) ? dob : (DateTime?)null ,
                        Gender = emp.Element("Gender")?.Value ?? string.Empty ,
                        Department = emp.Element("Department")?.Value ?? string.Empty
                    })
                    .ToList();

                EmployeeDataGrid.ItemsSource = filteredEmployees;
                ShowMessage("Filtered results displayed." , true);
            }
            catch ( Exception ex )
            {
                ShowMessage($"Error filtering employees in XML: {ex.Message}" , false);
            }
        }
        private void FilterEmployeesInJson(string query)
        {
            try
            {
                if ( !File.Exists("employees.json") )
                {
                    ShowMessage("JSON file not found." , false);
                    return;
                }

                var json = File.ReadAllText("employees.json");
                var employees = JsonConvert.DeserializeObject<List<Employee>>(json) ?? new List<Employee>();

                var filteredEmployees = employees.Where(emp =>
                    emp.EmployeeID.ToString().Contains(query) ||
                    emp.LastName.ToLower().Contains(query) ||
                    emp.FirstName.ToLower().Contains(query))
                    .ToList();

                EmployeeDataGrid.ItemsSource = filteredEmployees;
                ShowMessage("Filtered results displayed." , true);
            }
            catch ( Exception ex )
            {
                ShowMessage($"Error filtering employees in JSON: {ex.Message}" , false);
            }
        }
        private void SearchTextBox_TextChanged(object sender , TextChangedEventArgs e)
        {
            CurrentSearchTerm = SearchTextBox.Text.Trim().ToLower();

            if ( string.IsNullOrWhiteSpace(CurrentSearchTerm) )
            {
                // Reload all data if the search term is cleared
                LoadEmployees();
            }
            else
            {
                // Apply filtering based on the search term
                ApplySearchFilter();
            }
        }
        private void ApplySearchFilter()
        {
            if ( string.IsNullOrWhiteSpace(CurrentSearchTerm) )
            {
                // No filtering required if search term is empty
                return;
            }

            var searchText = CurrentSearchTerm;

            // Filter employees based on the current data source
            if ( selectedDataSource == "MariaDB" )
            {
                var employees = LoadEmployeesFromDatabase();
                EmployeeDataGrid.ItemsSource = employees
                    ?.Where(emp =>
                        emp.LastName.ToLower().Contains(searchText) ||
                        emp.FirstName.ToLower().Contains(searchText) ||
                        emp.EmployeeID.ToString().Contains(searchText))
                    .ToList();
            }
            else if ( selectedDataSource == "XML" )
            {
                var employees = LoadEmployeesFromXml();
                EmployeeDataGrid.ItemsSource = employees
                    ?.Where(emp =>
                        emp.LastName.ToLower().Contains(searchText) ||
                        emp.FirstName.ToLower().Contains(searchText) ||
                        emp.EmployeeID.ToString().Contains(searchText))
                    .ToList();
            }
            else if ( selectedDataSource == "JSON" )
            {
                var employees = LoadEmployeesFromJson();
                EmployeeDataGrid.ItemsSource = employees
                    ?.Where(emp =>
                        emp.LastName.ToLower().Contains(searchText) ||
                        emp.FirstName.ToLower().Contains(searchText) ||
                        emp.EmployeeID.ToString().Contains(searchText))
                    .ToList();
            }
        }
        private void ModeRadioButton_Checked(object sender , RoutedEventArgs e)
        {
            if ( BtnSave == null || BtnDelete == null )
            {
                // Skip if buttons are not yet initialized
                return;
            }

            if ( ReadModeRadioButton.IsChecked == true )
            {
                BtnSave.IsEnabled = false;
                BtnDelete.IsEnabled = false;
            }
            else if ( WriteModeRadioButton.IsChecked == true )
            {
                BtnSave.IsEnabled = true;
                BtnDelete.IsEnabled = true;
            }
        }
    }
}