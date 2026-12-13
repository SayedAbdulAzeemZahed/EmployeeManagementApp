using MySqlConnector;
using System;
using System.Windows;

namespace EmployeeManagementApp
{
    public partial class LoginWindow : Window
    {
        public string Username { get; private set; } = string.Empty; // Initialize with default value
        public string Password { get; private set; } = string.Empty; // Initialize with default value

        public LoginWindow()
        {
            InitializeComponent();
        }

        private void LoginButton_Click(object sender , RoutedEventArgs e)
        {
            string username = UsernameTextBox.Text;
            string password = PasswordBox.Password;

            if ( string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password) )
            {
                MessageBox.Show("Please enter both username and password." , "Validation Error" , MessageBoxButton.OK , MessageBoxImage.Warning);
                return;
            }

            // Simulated or real authentication logic
            // NOTE: Placeholder credentials only. Supply real credentials via configuration before running.
            if ( username == "demo_user" && password == "demo_password" )
            //if ( ValidateCredentials(username , password) )
            {
                Username = username;
                Password = password;
                DialogResult = true; // Close the dialog and signal success
                Close();
            }
            else
            {
                MessageBox.Show("Invalid username or password. Please try again." , "Login Failed" , MessageBoxButton.OK , MessageBoxImage.Error);
                PasswordBox.Clear(); 
                PasswordBox.Focus(); 
            }
        }

        //private bool ValidateCredentials(string username , string password)
        //{
        //    try
        //    {
        //        // Example of database validation
        //        using ( var conn = new MySqlConnection($"Server=localhost;Database=EmployeeDB;Uid={username};Pwd={password};") )
        //        {
        
        //            conn.Open();
        //            return true; // Successful connection means valid credentials
        //        }
        //    }
        //    catch
        //    {
        //        return false; // Connection failed, invalid credentials
        //    }
        //}

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            if ( DialogResult == null ) 
            {
                DialogResult = false; 
            }

            base.OnClosing(e);
        }
    }
}
