using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace MilitaryDistrict
{
    public partial class AuthPage : Page
    {
        public AuthPage()
        {
            InitializeComponent();
        }

        private void Login_Click(object sender, RoutedEventArgs e)
        {
            string login = TBox_Login.Text.Trim();
            string password = TBox_Password.Text.Trim();

            if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Введите логин и пароль!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            using (var context = new Military_districtEntities())
            {
                var user = context.AppUsers.FirstOrDefault(u => u.Login == login && u.Password == password);

                if (user != null)
                {
                    Manager.CurrentUserRole = user.RoleName;
                    Manager.CurrentUserCompanyID = user.CompanyID;

                    if (!string.IsNullOrWhiteSpace(user.LastName) || !string.IsNullOrWhiteSpace(user.FirstName))
                    {
                        Manager.CurrentUserDisplayName = $"{user.LastName} {user.FirstName} {user.MiddleName}".Replace("  ", " ").Trim();
                    }
                    else
                    {
                        if (user.RoleName == "AdminRole") Manager.CurrentUserDisplayName = "Администратор";
                        else if (user.RoleName == "StaffRole") Manager.CurrentUserDisplayName = "Кадровик";
                        else Manager.CurrentUserDisplayName = "Пользователь";
                    }

                    NavigationService.Navigate(new PersonelPage());
                }
                else
                {
                    MessageBox.Show("Неверный логин или пароль!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
    }
}