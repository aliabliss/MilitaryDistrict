using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace MilitaryDistrict
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            Manager.MainFrame = MainFrame;
            MainFrame.Navigate(new AuthPage());
        }

        private void MainFrame_Navigated(object sender, System.Windows.Navigation.NavigationEventArgs e)
        {
            if (e.Content is AuthPage)
            {
                HeaderPanel.Visibility = Visibility.Collapsed;
            }
            else
            {
                HeaderPanel.Visibility = Visibility.Visible;
                TxtUserInfo.Text = "Вы вошли как: " + Manager.CurrentUserDisplayName;
            }
        }

        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            Manager.CurrentUserRole = null;
            Manager.CurrentUserCompanyID = null;
            Manager.CurrentUserDisplayName = null;

            MainFrame.Navigate(new AuthPage());
        }
    }
}