using System.Windows;
using System.Windows.Controls;

namespace MilitaryDistrict
{
    public partial class DismissalWindow : Window
    {
        public string Reason { get; private set; }

        public DismissalWindow()
        {
            InitializeComponent();
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (ComboReason.SelectedItem is ComboBoxItem selectedReason)
            {
                Reason = selectedReason.Content.ToString();
                this.DialogResult = true;
            }
            else
            {
                MessageBox.Show("Выберите причину!");
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
        }
    }
}