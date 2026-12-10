using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace MilitaryDistrict
{
    // Конвертер для кнопки "Редактировать" (Виден Админу и Кадровику)
    public class RoleToEditVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string role = value as string;
            if (role == "AdminRole" || role == "StaffRole") return Visibility.Visible;
            return Visibility.Collapsed;
        }
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => null;
    }

    // Конвертер для кнопки "Уволить" (Видит ТОЛЬКО Админ)
    public class RoleToDeleteVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string role = value as string;
            if (role == "AdminRole") return Visibility.Visible;
            return Visibility.Collapsed;
        }
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => null;
    }

    // Умный конвертер для кнопки "Вернуть в строй" (проверяет и роль, и причину)
    public class AdminAndAliveVisibilityConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            // values[0] - роль, values[1] - причина увольнения
            string role = values[0] as string;
            string reason = values[1] as string;

            // Если роль не Админ - скрываем
            if (role != "AdminRole") return Visibility.Collapsed;

            // Если причина "смерть" - скрываем
            if (reason != null && reason.Contains("смерть")) return Visibility.Collapsed;

            return Visibility.Visible;
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) => null;
    }
}