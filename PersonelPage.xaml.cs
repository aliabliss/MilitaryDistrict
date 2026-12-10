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
        public string DismissalReason { get; set; }
    }

    public partial class PersonelPage : Page
    {
        private Military_districtEntities _context;

        public PersonelPage()
        {
            InitializeComponent();
            _context = new Military_districtEntities();

            // Загружаем все должности в фильтр
            var positions = _context.Personnel.Select(p => p.Position).Distinct().ToList();
            positions.Insert(0, "Все должности");
            ComboFiltr.ItemsSource = positions;
            ComboFiltr.SelectedIndex = 0;

            ComboSortField.SelectedIndex = 0;
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            update();
            ApplyPermissions();
        }

        private void ApplyPermissions()
        {
            // Верхние кнопки (Добавить, Архив) видят Админ и Кадровик
            if (Manager.CurrentUserRole == "AdminRole" || Manager.CurrentUserRole == "StaffRole")
            {
                Add_Button.Visibility = Visibility.Visible;
                Archive_Button.Visibility = Visibility.Visible;
            }
            else // Командир
            {
                Add_Button.Visibility = Visibility.Collapsed;
                Archive_Button.Visibility = Visibility.Collapsed;
            }
        }

        private void update()
        {
            _context = new Military_districtEntities();

            var people = _context.Personnel
                     .Include(p => p.Companies)
                     .Include(p => p.Ranks)
                     .AsNoTracking() // <--- ДОБАВИТЬ ЭТО
                     .Where(p => p.Status == "Служит" || p.Status == null)
                     .ToList();

            // Фильтр для Командира
            if (Manager.CurrentUserRole == "CommanderRole")
            {
                if (Manager.CurrentUserCompanyID.HasValue)
                    people = people.Where(p => p.CompanyID == Manager.CurrentUserCompanyID.Value).ToList();
                else
                    people.Clear();
            }

            // Поиск
            if (!string.IsNullOrWhiteSpace(TBox_Search.Text))
            {
                string text = TBox_Search.Text.ToLower().Trim();
                people = people.Where(p =>
                    p.LastName.ToLower().Contains(text) ||
                    p.FirstName.ToLower().Contains(text) ||
                    (p.MiddleName != null && p.MiddleName.ToLower().Contains(text)) ||
                    p.Position.ToLower().Contains(text)).ToList();
            }

            // Фильтр по должности
            if (ComboFiltr.SelectedItem != null && ComboFiltr.SelectedItem.ToString() != "Все должности")
            {
                string selectedPos = ComboFiltr.SelectedItem.ToString();
                people = people.Where(p => p.Position.Contains(selectedPos)).ToList();
            }

            // Сортировка
            if (ComboSortField.SelectedIndex == 1) people = people.OrderBy(p => p.LastName).ToList();
            else if (ComboSortField.SelectedIndex == 2) people = people.OrderBy(p => p.Position).ToList();
            else if (ComboSortField.SelectedIndex == 3) people = people.OrderBy(p => p.EnlistmentDate).ToList();
            else if (ComboSortField.SelectedIndex == 4) people = people.OrderBy(p => p.RankID).ToList();

            var displayList = new List<PersonnelDisplay>();

            foreach (var p in people)
            {
                var history = _context.RankHistory
                                      .Where(h => h.ServicemanID == p.ServicemanID)
                                      .AsNoTracking() // <--- ДОБАВИТЬ ЭТО
                                      .OrderBy(h => h.ChangeDate)
                                      .ToList(); var historyStrings = new List<string>();

                foreach (var h in history)
                {
                    var rankName = _context.Ranks.FirstOrDefault(r => r.RankID == h.RankID)?.RankName ?? "Неизвестно";
                    if (h.ChangeType == "Назначение на должность")
                        historyStrings.Add($"{h.ChangeDate:yyyy} - {h.ChangeType} ({h.Position})");
                    else
                        historyStrings.Add($"{h.ChangeDate:yyyy} - {h.ChangeType} ({rankName})");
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
                    HistoryStringList = historyStrings,
                    DismissalReason = p.DismissalReason
                });
            }

            ServicemanListView.ItemsSource = displayList;
        }

        private void Archive_Button_Click(object sender, RoutedEventArgs e) => NavigationService.Navigate(new ArchivePage());

        private void Add_Button_Click(object sender, RoutedEventArgs e)
        {
            var editWindow = new EditPersonelWindow(null);
            if (editWindow.ShowDialog() == true) update();
        }

        private void Edit_Button_Click(object sender, RoutedEventArgs e)
        {
            var selectedItem = (sender as Button)?.Tag as PersonnelDisplay;
            if (selectedItem == null) return;

            // 1. Открываем окно
            using (var freshContext = new Military_districtEntities())
            {
                var personToEdit = freshContext.Personnel.FirstOrDefault(p => p.ServicemanID == selectedItem.ServicemanID);
                if (personToEdit != null)
                {
                    var editWindow = new EditPersonelWindow(personToEdit);

                    // Если нажали "Сохранить"
                    if (editWindow.ShowDialog() == true)
                    {
                        // 2. ПОЛНОСТЬЮ СБРАСЫВАЕМ КОНТЕКСТ, чтобы стереть кэш
                        if (_context != null)
                        {
                            _context.Dispose();
                        }
                        _context = new Military_districtEntities();

                        // 3. Перерисовываем список
                        update();
                    }
                }
            }
        }

        private void Delete_Button_Click(object sender, RoutedEventArgs e)
        {
            if (Manager.CurrentUserRole != "AdminRole") return;

            var selectedItem = (sender as Button)?.Tag as PersonnelDisplay;
            if (selectedItem == null) return;

            var dialog = new DismissalWindow();
            if (dialog.ShowDialog() == true)
            {
                using (var context = new Military_districtEntities())
                {
                    var person = context.Personnel.Find(selectedItem.ServicemanID);
                    if (person != null)
                    {
                        person.Status = "Уволен";
                        person.DismissalReason = dialog.Reason;

                        // Если уволенный был командиром роты — освобождаем аккаунт
                        if (person.Position == "Командир роты")
                        {
                            var acc = context.AppUsers.FirstOrDefault(a => a.ServicemanID == person.ServicemanID);
                            if (acc != null)
                            {
                                acc.ServicemanID = null;

                                // Заполняем ФИО как NULL
                                acc.LastName = null;
                                acc.FirstName = null;
                                acc.MiddleName = null;

                                // Генерируем строго 3-значный пароль (от 100 до 999), чтобы не сломать CHECK
                                string dummyPass;
                                Random rnd = new Random();
                                do { dummyPass = rnd.Next(100, 1000).ToString(); }
                                while (context.AppUsers.Any(u => u.Password == dummyPass));

                                acc.Password = dummyPass;
                            }
                        }

                        context.SaveChanges();
                    }
                }
                update();
            }
        }

        private void TBox_Search_TextChanged(object sender, TextChangedEventArgs e) { update(); }
        private void ComboFiltr_SelectionChanged(object sender, SelectionChangedEventArgs e) { update(); }
        private void ComboSortField_SelectionChanged(object sender, SelectionChangedEventArgs e) { update(); }
        private void ServicemanListView_SelectionChanged(object sender, SelectionChangedEventArgs e) { }
    }
}