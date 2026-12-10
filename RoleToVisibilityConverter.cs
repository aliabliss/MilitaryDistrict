using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace MilitaryDistrict
{
    //конвертер для кнопки "редактировать" (Админ и Кадровик)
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

    //конвертер для кнопки "уволить" (Админ)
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

    //конвертер для кнопки "вернуть в строй" 
    public class AdminAndAliveVisibilityConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            string role = values[0] as string;
            string reason = values[1] as string;

            if (role != "AdminRole") return Visibility.Collapsed;

            if (reason != null && reason.Contains("смерть")) return Visibility.Collapsed;

            return Visibility.Visible;
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) => null;
    }
}