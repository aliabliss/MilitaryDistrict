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

            // Запускаем страницу авторизации при старте
            MainFrame.Navigate(new AuthPage());
        }

        // Событие срабатывает при переходе между страницами
        private void MainFrame_Navigated(object sender, System.Windows.Navigation.NavigationEventArgs e)
        {
            // Если мы ушли с окна авторизации — показываем шапку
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

        // Выход из системы
        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            Manager.CurrentUserRole = null;
            Manager.CurrentUserCompanyID = null;
            Manager.CurrentUserDisplayName = null;

            MainFrame.Navigate(new AuthPage());
        }
    }
}