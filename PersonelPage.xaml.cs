using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Data.Entity;

namespace MilitaryDistrict
{
    public class PersonnelDisplay
    {
        public int ServicemanID { get; set; }
        public string FullName { get; set; }
        public string Position { get; set; }
        public Companies Companies { get; set; }
        public Ranks Ranks { get; set; }
        public DateTime EnlistmentDate { get; set; }
        public string AwardsString { get; set; }
        public string CombatString { get; set; }
        public List<string> HistoryStringList { get; set; }
    }

    public partial class PersonelPage : Page
    {
        private Military_districtEntities _context;

        public PersonelPage()
        {
            InitializeComponent();
            _context = new Military_districtEntities();
            ComboFiltr.SelectedIndex = 0;
            ComboSortField.SelectedIndex = 0;
            update();
        }

        private void update()
        {
            // ВАЖНО: Очищаем кэш перед загрузкой, чтобы подтянулись свежие данные
            _context = new Military_districtEntities();

            var people = _context.Personnel.Include(p => p.Companies).Include(p => p.Ranks).ToList();

            if (!string.IsNullOrWhiteSpace(TBox_Search.Text))
            {
                string text = TBox_Search.Text.ToLower().Trim();
                people = people.Where(p => p.LastName.ToLower().Contains(text) || p.FirstName.ToLower().Contains(text) || (p.MiddleName != null && p.MiddleName.ToLower().Contains(text)) || p.Position.ToLower().Contains(text)).ToList();
            }

            if (ComboFiltr.SelectedIndex == 1) people = people.Where(p => p.Position.Contains("Командир роты")).ToList();
            else if (ComboFiltr.SelectedIndex == 2) people = people.Where(p => p.Position.Contains("Стрелок")).ToList();
            else if (ComboFiltr.SelectedIndex == 3) people = people.Where(p => p.Position.Contains("Наводчик")).ToList();
            else if (ComboFiltr.SelectedIndex == 4) people = people.Where(p => p.Position.Contains("Механик-водитель")).ToList();
            else if (ComboFiltr.SelectedIndex == 5) people = people.Where(p => p.Position.Contains("Старшина")).ToList();

            if (ComboSortField.SelectedIndex == 1) people = people.OrderBy(p => p.LastName).ToList();
            else if (ComboSortField.SelectedIndex == 2) people = people.OrderBy(p => p.Position).ToList();
            else if (ComboSortField.SelectedIndex == 3) people = people.OrderBy(p => p.BirthDate).ToList();
            else if (ComboSortField.SelectedIndex == 4) people = people.OrderBy(p => p.EnlistmentDate).ToList();

            var displayList = new List<PersonnelDisplay>();

            foreach (var p in people)
            {
                var history = _context.RankHistory.Where(h => h.ServicemanID == p.ServicemanID).OrderBy(h => h.ChangeDate).ToList();
                var historyStrings = new List<string>();

                foreach (var h in history)
                {
                    var rankName = _context.Ranks.FirstOrDefault(r => r.RankID == h.RankID)?.RankName ?? "Неизвестно";

                    // ВОТ ЗДЕСЬ ИСПРАВЛЕНИЕ: Проверяем, что именно изменилось
                    if (h.ChangeType == "Назначение на должность")
                    {
                        // Если это должность - выводим должность из истории
                        historyStrings.Add($"{h.ChangeDate:yyyy} - {h.ChangeType} ({h.Position})");
                    }
                    else
                    {
                        // В остальных случаях выводим звание
                        historyStrings.Add($"{h.ChangeDate:yyyy} - {h.ChangeType} ({rankName})");
                    }
                }

                var awards = _context.PersonnelAwards.Where(pa => pa.ServicemanID == p.ServicemanID).Select(pa => pa.Awards.AwardName).ToList();
                var combats = _context.PersonnelCombatParticipation.Where(pc => pc.ServicemanID == p.ServicemanID).Select(pc => pc.CombatOperations.OperationName).ToList();

                displayList.Add(new PersonnelDisplay
                {
                    ServicemanID = p.ServicemanID,
                    FullName = p.LastName + " " + p.FirstName + " " + p.MiddleName,
                    Position = p.Position,
                    Companies = p.Companies,
                    Ranks = p.Ranks,
                    EnlistmentDate = p.EnlistmentDate,
                    AwardsString = awards.Any() ? string.Join(", ", awards) : "нет",
                    CombatString = combats.Any() ? string.Join(", ", combats) : "нет",
                    HistoryStringList = historyStrings
                });
            }

            ServicemanListView.ItemsSource = displayList;
        }

        private void Add_Button_Click(object sender, RoutedEventArgs e)
        {
            var editWindow = new EditPersonelWindow(null);
            if (editWindow.ShowDialog() == true) update();
        }

        private void Edit_Button_Click(object sender, RoutedEventArgs e)
        {
            var selectedItem = (sender as Button)?.Tag as PersonnelDisplay;
            if (selectedItem == null) return;

            using (var freshContext = new Military_districtEntities())
            {
                var personToEdit = freshContext.Personnel.Include(p => p.Ranks).Include(p => p.Companies).FirstOrDefault(p => p.ServicemanID == selectedItem.ServicemanID);
                if (personToEdit != null)
                {
                    var editWindow = new EditPersonelWindow(personToEdit);
                    editWindow.ShowDialog();
                    update();
                }
            }
        }

        private void Delete_Button_Click(object sender, RoutedEventArgs e)
        {
            var selectedItem = (sender as Button)?.Tag as PersonnelDisplay;
            if (selectedItem == null) return;
            if (MessageBox.Show($"Удалить {selectedItem.FullName}?", "Подтверждение", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                var personToDelete = _context.Personnel.Find(selectedItem.ServicemanID);
                if (personToDelete != null) { _context.Personnel.Remove(personToDelete); _context.SaveChanges(); update(); }
            }
        }

        private void ServicemanListView_SelectionChanged(object sender, SelectionChangedEventArgs e) { }
        private void TBox_Search_TextChanged(object sender, TextChangedEventArgs e) { update(); }
        private void ComboFiltr_SelectionChanged(object sender, SelectionChangedEventArgs e) { update(); }
        private void ComboSortField_SelectionChanged(object sender, SelectionChangedEventArgs e) { update(); }
        private void ComboFiltr_SelectionChanged_1(object sender, SelectionChangedEventArgs e) { }
    }
}