using System.Windows;

namespace EmployeeManagementApp
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            var mainWindow = new MainWindow();
            var loginWindow = new LoginWindow();
            if ( loginWindow.ShowDialog() == true )
            {
                try
                {
                    mainWindow.Show();
                }
                catch ( Exception ex )
                {
                    MessageBox.Show($"An error occurred: {ex.Message}\n\n{ex.StackTrace}" , "Error" , MessageBoxButton.OK , MessageBoxImage.Error);
                    Shutdown();
                }
            }
            else
            {
                MessageBox.Show("Login canceled or failed. Application will now close." , "Login Failed" , MessageBoxButton.OK , MessageBoxImage.Warning);
                Shutdown();
            }
        }

    }
}
