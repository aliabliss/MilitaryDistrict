using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Data.Entity;

namespace MilitaryDistrict
{
    public partial class ArchivePage : Page
    {
        public ArchivePage()
        {
            InitializeComponent();
            update();
        }

        private void update()
        {
            using (var context = new Military_districtEntities())
            {
                var people = context.Personnel
                                    .Include(p => p.Companies)
                                    .Include(p => p.Ranks)
                                    .Where(p => p.Status == "Уволен")
                                    .ToList();

                if (!string.IsNullOrWhiteSpace(TBox_Search.Text))
                {
                    string text = TBox_Search.Text.ToLower().Trim();
                    people = people.Where(p => p.LastName.ToLower().Contains(text) || p.FirstName.ToLower().Contains(text)).ToList();
                }

                var displayList = new List<PersonnelDisplay>();

                foreach (var p in people)
                {
                    var history = context.RankHistory.Where(h => h.ServicemanID == p.ServicemanID).OrderBy(h => h.ChangeDate).ToList();
                    var historyStrings = new List<string>();
                    foreach (var h in history)
                    {
                        var rankName = context.Ranks.FirstOrDefault(r => r.RankID == h.RankID)?.RankName ?? "Неизвестно";
                        if (h.ChangeType == "Назначение на должность")
                            historyStrings.Add($"{h.ChangeDate:yyyy} - {h.ChangeType} ({h.Position})");
                        else
                            historyStrings.Add($"{h.ChangeDate:yyyy} - {h.ChangeType} ({rankName})");
                    }

                    displayList.Add(new PersonnelDisplay
                    {
                        ServicemanID = p.ServicemanID,
                        FullName = p.LastName + " " + p.FirstName + " " + p.MiddleName,
                        Position = p.Position,
                        Companies = p.Companies,
                        Ranks = p.Ranks,
                        DismissalReason = p.DismissalReason,
                        HistoryStringList = historyStrings
                    });
                }

                ArchiveListView.ItemsSource = displayList;
            }
        }

        private void Restore_Button_Click(object sender, RoutedEventArgs e)
        {
            if (Manager.CurrentUserRole != "AdminRole") return; // Защита

            var selectedItem = (sender as Button)?.Tag as PersonnelDisplay;
            if (selectedItem == null) return;

            if (MessageBox.Show($"Вернуть {selectedItem.FullName} в текущий состав?", "Восстановление", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                using (var context = new Military_districtEntities())
                {
                    var person = context.Personnel.Find(selectedItem.ServicemanID);
                    if (person != null)
                    {
                        // Если возвращаем командира роты
                        if (person.Position == "Командир роты")
                        {
                            string commanderLogin = "com" + person.CompanyID;
                            var acc = context.AppUsers.FirstOrDefault(a => a.Login == commanderLogin);

                            if (acc != null)
                            {
                                // Проверяем, не занял ли уже эту роту кто-то другой
                                // Проверяем, не занял ли уже эту роту кто-то другой
                                if (acc.ServicemanID.HasValue && acc.ServicemanID.Value != person.ServicemanID)
                                {
                                    // Ищем действующего командира в БД, чтобы узнать его ФИО
                                    var currentCommander = context.Personnel.FirstOrDefault(p => p.ServicemanID == acc.ServicemanID.Value);

                                    string commanderName = currentCommander != null
                                        ? $"{currentCommander.LastName} {currentCommander.FirstName} {currentCommander.MiddleName}".Trim()
                                        : "Неизвестный военный";

                                    MessageBox.Show(
                                        $"В этой роте уже есть командир: {commanderName}!\n" +
                                        $"Сначала снимите его с должности, чтобы вернуть этого военного.",
                                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                                    return; // Прерываем восстановление
                                }

                                // Привязываем Павла обратно к аккаунту
                                acc.ServicemanID = person.ServicemanID;
                                acc.LastName = person.LastName;
                                acc.FirstName = person.FirstName;
                                acc.MiddleName = person.MiddleName;
                                acc.RoleName = "CommanderRole";
                                acc.DisplayName = "Командир роты №" + person.CompanyID;

                                // Генерируем новый 3-значный пароль (чтобы не нарушить ограничения БД)
                                string newPass;
                                Random rnd = new Random();
                                do { newPass = rnd.Next(100, 1000).ToString(); }
                                while (context.AppUsers.Any(u => u.Password == newPass));

                                acc.Password = newPass;

                                MessageBox.Show(
                                    $"Командир восстановлен!\nЛогин: {acc.Login}\nНовый пароль: {newPass}",
                                    "Успех");
                            }
                        }

                        // Меняем статус
                        person.Status = "Служит";
                        person.DismissalReason = null;

                        // Сохраняем все изменения разом
                        context.SaveChanges();
                    }
                }
                update();
            }
        }

        private void Back_Button_Click(object sender, RoutedEventArgs e) => NavigationService.GoBack();
        private void TBox_Search_TextChanged(object sender, TextChangedEventArgs e) { update(); }
    }
}