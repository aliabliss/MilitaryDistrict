using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace MilitaryDistrict
{
    public partial class EditPersonelWindow : Window
    {
        private Personnel _person;
        private bool _isNew;
        private int _oldRankID;
        private string _oldPosition;

        private List<Awards> _selectedAwards = new List<Awards>();
        private List<CombatOperations> _selectedCombat = new List<CombatOperations>();

        public EditPersonelWindow(Personnel person)
        {
            InitializeComponent();
            _isNew = (person == null);

            using (var context = new Military_districtEntities())
            {
                ComboCompany.ItemsSource = context.Companies.ToList();
                ComboRank.ItemsSource = context.Ranks.ToList();
                ComboAward.ItemsSource = context.Awards.ToList();
                ComboCombat.ItemsSource = context.CombatOperations.ToList();

                var positions = context.Personnel.Select(p => p.Position).Distinct().ToList();
                string[] defPos = { "Командир роты", "Командир мотострелкового взвода", "Заместитель командира роты", "Старшина", "Стрелок", "Наводчик", "Механик-водитель", "Сапёр" };
                foreach (var pos in defPos)
                    if (!positions.Contains(pos)) positions.Add(pos);
                ComboPosition.ItemsSource = positions.OrderBy(p => p).ToList();

                if (!_isNew)
                {
                    _person = context.Personnel.FirstOrDefault(p => p.ServicemanID == person.ServicemanID);
                    this.Title = "Редактирование военнослужащего";

                    TBox_LastName.Text = _person.LastName;
                    TBox_FirstName.Text = _person.FirstName;
                    TBox_MiddleName.Text = _person.MiddleName;
                    ComboPosition.SelectedItem = _person.Position;
                    ComboCompany.SelectedValue = _person.CompanyID;
                    ComboRank.SelectedValue = _person.RankID;
                    DP_BirthDate.SelectedDate = _person.BirthDate;
                    DP_EnlistmentDate.SelectedDate = _person.EnlistmentDate;

                    var existingAwards = context.PersonnelAwards.Where(pa => pa.ServicemanID == _person.ServicemanID).Select(pa => pa.Awards).ToList();
                    _selectedAwards.AddRange(existingAwards);
                    ListAwards.ItemsSource = _selectedAwards;

                    var existingCombats = context.PersonnelCombatParticipation.Where(pc => pc.ServicemanID == _person.ServicemanID).Select(pc => pc.CombatOperations).ToList();
                    _selectedCombat.AddRange(existingCombats);
                    ListCombat.ItemsSource = _selectedCombat;

                    // Запоминаем старые значения для сравнения
                    _oldRankID = _person.RankID;
                    _oldPosition = _person.Position?.Trim() ?? "";

                    ComboReason.IsEnabled = true;
                    ComboReason.SelectedIndex = 0;

                    foreach (ComboBoxItem item in ComboReason.Items)
                    {
                        if (item.Content.ToString() == "Призыв")
                        {
                            ComboReason.Items.Remove(item);
                            break;
                        }
                    }
                }
                else
                {
                    this.Title = "Добавление военнослужащего";
                    DP_BirthDate.SelectedDate = DateTime.Now.AddYears(-18);
                    DP_EnlistmentDate.SelectedDate = DateTime.Now;
                    ComboRank.SelectedIndex = 0;
                    ComboPosition.SelectedIndex = 0;
                    ComboReason.SelectedIndex = 3;
                    ComboReason.IsEnabled = false;
                }
            }
        }

        private void DP_BirthDate_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DP_BirthDate.SelectedDate != null && _isNew)
                DP_EnlistmentDate.SelectedDate = DP_BirthDate.SelectedDate.Value.AddYears(18);
        }

        private void AddAward_Click(object sender, RoutedEventArgs e)
        {
            if (ComboAward.SelectedItem is Awards selectedAward)
            {
                if (!_selectedAwards.Any(a => a.AwardID == selectedAward.AwardID))
                {
                    _selectedAwards.Add(selectedAward);
                    ListAwards.ItemsSource = null;
                    ListAwards.ItemsSource = _selectedAwards;
                }
                else MessageBox.Show("Эта награда уже добавлена!");
            }
        }

        private void RemoveAward_Click(object sender, RoutedEventArgs e)
        {
            if (ListAwards.SelectedItem is Awards awardToRemove)
            {
                _selectedAwards.Remove(awardToRemove);
                ListAwards.ItemsSource = null;
                ListAwards.ItemsSource = _selectedAwards;
            }
        }

        private void AddCombat_Click(object sender, RoutedEventArgs e)
        {
            if (ComboCombat.SelectedItem is CombatOperations selectedOp)
            {
                if (!_selectedCombat.Any(c => c.OperationID == selectedOp.OperationID))
                {
                    _selectedCombat.Add(selectedOp);
                    ListCombat.ItemsSource = null;
                    ListCombat.ItemsSource = _selectedCombat;
                }
                else MessageBox.Show("Эта операция уже добавлена!");
            }
        }

        private void RemoveCombat_Click(object sender, RoutedEventArgs e)
        {
            if (ListCombat.SelectedItem is CombatOperations opToRemove)
            {
                _selectedCombat.Remove(opToRemove);
                ListCombat.ItemsSource = null;
                ListCombat.ItemsSource = _selectedCombat;
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TBox_LastName.Text) || ComboCompany.SelectedValue == null ||
                ComboRank.SelectedValue == null || ComboPosition.SelectedItem == null)
            {
                MessageBox.Show("Заполните обязательные поля!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string newPosition = ComboPosition.SelectedItem.ToString().Trim();
            int selectedCompanyId = (int)ComboCompany.SelectedValue;

            // Проверка второго командира
            if (newPosition == "Командир роты")
            {
                using (var checkContext = new Military_districtEntities())
                {
                    int currentId = _isNew ? 0 : (_person != null ? _person.ServicemanID : 0);
                    var existingCommander = checkContext.Personnel.FirstOrDefault(p =>
                        p.CompanyID == selectedCompanyId &&
                        p.Position == "Командир роты" &&
                        (p.Status == "Служит" || p.Status == null) &&
                        p.ServicemanID != currentId);

                    if (existingCommander != null)
                    {
                        MessageBox.Show($"В выбранной роте уже есть командир: {existingCommander.LastName} {existingCommander.FirstName}!\nСначала смените его должность.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                }
            }

            string commanderLogin = "com" + selectedCompanyId;
            string generatedPassword = null;
            string generatedLogin = null;

            try
            {
                using (var context = new Military_districtEntities())
                {
                    Personnel personToSave = _isNew ? new Personnel() : context.Personnel.Find(_person.ServicemanID);

                    if (personToSave == null) return;

                    bool wasCommanderBefore = !_isNew && _oldPosition == "Командир роты" && newPosition != "Командир роты";

                    if (_isNew)
                    {
                        context.Personnel.Add(personToSave);
                        personToSave.Status = "Служит";
                    }

                    // ЗАПОМИНАЕМ СТАРЫЕ ЗНАЧЕНИЯ ДЛЯ ИСТОРИИ (на случай если _person null при создании)
                    int prevRankId = personToSave.RankID;
                    string prevPosition = personToSave.Position;

                    personToSave.LastName = TBox_LastName.Text;
                    personToSave.FirstName = TBox_FirstName.Text;
                    personToSave.MiddleName = TBox_MiddleName.Text;
                    personToSave.Position = newPosition;
                    personToSave.CompanyID = selectedCompanyId;
                    personToSave.BirthDate = DP_BirthDate.SelectedDate.Value;
                    personToSave.EnlistmentDate = DP_EnlistmentDate.SelectedDate.Value;
                    personToSave.RankID = (int)ComboRank.SelectedValue;

                    if (_isNew)
                        context.SaveChanges();

                    // Очистка старых аккаунтов
                    var allOldAccounts = context.AppUsers.Where(a => a.ServicemanID == personToSave.ServicemanID).ToList();
                    foreach (var oldAcc in allOldAccounts)
                    {
                        if (oldAcc.Login != commanderLogin || newPosition != "Командир роты")
                        {
                            oldAcc.ServicemanID = null;
                            oldAcc.LastName = null;
                            oldAcc.FirstName = null;
                            oldAcc.MiddleName = null;
                            string dummyPass;
                            Random rnd = new Random();
                            do { dummyPass = rnd.Next(100, 1000).ToString(); }
                            while (context.AppUsers.Any(u => u.Password == dummyPass));
                            oldAcc.Password = dummyPass;
                        }
                    }

                    // Назначение на должность
                    if (newPosition == "Командир роты")
                    {
                        var account = context.AppUsers.FirstOrDefault(a => a.Login == commanderLogin);
                        if (account == null)
                        {
                            account = new AppUsers { Login = commanderLogin, CompanyID = selectedCompanyId, RoleName = "CommanderRole" };
                            context.AppUsers.Add(account);
                        }
                        else if (account.ServicemanID.HasValue && account.ServicemanID.Value != personToSave.ServicemanID)
                        {
                            MessageBox.Show($"Аккаунт для этой роты уже занят! Сначала снимите его с должности командира.", "Ошибка");
                            return;
                        }

                        account.ServicemanID = personToSave.ServicemanID;
                        account.LastName = personToSave.LastName;
                        account.FirstName = personToSave.FirstName;
                        account.MiddleName = personToSave.MiddleName;
                        account.CompanyID = selectedCompanyId;
                        account.RoleName = "CommanderRole";
                        account.DisplayName = "Командир роты №" + selectedCompanyId;

                        if (string.IsNullOrEmpty(account.Password) || account.Password.Length != 3)
                        {
                            string newPass;
                            Random rnd = new Random();
                            do { newPass = rnd.Next(100, 1000).ToString(); }
                            while (context.AppUsers.Any(u => u.Password == newPass));
                            account.Password = newPass;
                            generatedPassword = newPass;
                            generatedLogin = account.Login;
                        }
                        else
                        {
                            generatedPassword = account.Password;
                            generatedLogin = account.Login;
                        }
                    }

                    // Сохранение наград и операций
                    var existingAwards = context.PersonnelAwards.Where(pa => pa.ServicemanID == personToSave.ServicemanID).ToList();
                    foreach (var old in existingAwards)
                        if (!_selectedAwards.Any(a => a.AwardID == old.AwardID)) context.PersonnelAwards.Remove(old);
                    foreach (var aw in _selectedAwards)
                        if (!existingAwards.Any(x => x.AwardID == aw.AwardID))
                            context.PersonnelAwards.Add(new PersonnelAwards { ServicemanID = personToSave.ServicemanID, AwardID = aw.AwardID, Quantity = 1, AwardDate = DateTime.Now });

                    var existingCombats = context.PersonnelCombatParticipation.Where(pc => pc.ServicemanID == personToSave.ServicemanID).ToList();
                    foreach (var old in existingCombats)
                        if (!_selectedCombat.Any(c => c.OperationID == old.OperationID)) context.PersonnelCombatParticipation.Remove(old);
                    foreach (var op in _selectedCombat)
                        if (!existingCombats.Any(x => x.OperationID == op.OperationID))
                            context.PersonnelCombatParticipation.Add(new PersonnelCombatParticipation { ServicemanID = personToSave.ServicemanID, OperationID = op.OperationID });

                    context.SaveChanges();

                    // ==========================================
                    // ДОБАВЛЕНИЕ ИСТОРИИ (Строго в конце)
                    // ==========================================
                    if (_isNew)
                    {
                        AddHistory(context, personToSave, "Призыв");
                        AddHistory(context, personToSave, "Назначение на должность");
                    }
                    else
                    {
                        if (prevRankId != personToSave.RankID)
                            AddHistory(context, personToSave, "Присвоение звания");
                        if (prevPosition != personToSave.Position)
                            AddHistory(context, personToSave, "Назначение на должность");
                    }
                }

                if (newPosition == "Командир роты" && generatedLogin != null)
                    MessageBox.Show($"Аккаунт командира готов!\nЛогин: {generatedLogin}\nПароль: {generatedPassword}", "Успех");

                this.DialogResult = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Произошла ошибка:\n" + ex.Message, "Ошибка");
            }
        }

        private void AddHistory(Military_districtEntities context, Personnel person, string changeType)
        {
            var allNumbers = context.RankHistory.Where(h => h.OrderNumber.StartsWith("Приказ №")).Select(h => h.OrderNumber).ToList()
                                    .Select(s => { int num; return int.TryParse(s.Replace("Приказ №", "").Trim(), out num) ? num : 0; }).ToList();
            int nextNumber = (allNumbers.Any() ? allNumbers.Max() : 0) + 1;

            context.RankHistory.Add(new RankHistory
            {
                ServicemanID = person.ServicemanID,
                RankID = person.RankID,
                Position = person.Position,
                ChangeType = changeType,
                OrderNumber = "Приказ №" + nextNumber,
                ChangeDate = DateTime.Now
            });
            context.SaveChanges();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e) => this.DialogResult = false;
    }
}