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

                    // Загружаем награды
                    var existingAwards = context.PersonnelAwards
                                                .Where(pa => pa.ServicemanID == _person.ServicemanID)
                                                .Select(pa => pa.Awards)
                                                .ToList();
                    _selectedAwards.AddRange(existingAwards);
                    ListAwards.ItemsSource = _selectedAwards;

                    // Загружаем операции
                    var existingCombats = context.PersonnelCombatParticipation
                                                 .Where(pc => pc.ServicemanID == _person.ServicemanID)
                                                 .Select(pc => pc.CombatOperations)
                                                 .ToList();
                    _selectedCombat.AddRange(existingCombats);
                    ListCombat.ItemsSource = _selectedCombat;

                    _oldRankID = _person.RankID;
                    _oldPosition = _person.Position?.Trim() ?? "";

                    ComboReason.SelectedIndex = 0; // По умолчанию "Присвоение звания"
                }
                else
                {
                    this.Title = "Добавление военнослужащего";
                    DP_BirthDate.SelectedDate = DateTime.Now.AddYears(-20);
                    DP_EnlistmentDate.SelectedDate = DateTime.Now;
                    ComboRank.SelectedIndex = 0;
                    ComboPosition.SelectedIndex = 0;
                    ComboReason.SelectedIndex = 3; // По умолчанию "Призыв"
                }
            }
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

            using (var context = new Military_districtEntities())
            {
                Personnel personToSave = _isNew ? new Personnel() : context.Personnel.Find(_person.ServicemanID);
                if (_isNew) context.Personnel.Add(personToSave);

                personToSave.LastName = TBox_LastName.Text;
                personToSave.FirstName = TBox_FirstName.Text;
                personToSave.MiddleName = TBox_MiddleName.Text;

                string newPosition = ComboPosition.SelectedItem.ToString().Trim();
                personToSave.Position = newPosition;
                personToSave.CompanyID = (int)ComboCompany.SelectedValue;
                personToSave.BirthDate = DP_BirthDate.SelectedDate.Value;
                personToSave.EnlistmentDate = DP_EnlistmentDate.SelectedDate.Value;
                personToSave.RankID = (int)ComboRank.SelectedValue;

                context.SaveChanges();

                // СОХРАНЕНИЕ НАГРАД
                var oldAwards = context.PersonnelAwards.Where(pa => pa.ServicemanID == personToSave.ServicemanID).ToList();
                context.PersonnelAwards.RemoveRange(oldAwards);
                foreach (var award in _selectedAwards)
                {
                    context.PersonnelAwards.Add(new PersonnelAwards
                    {
                        ServicemanID = personToSave.ServicemanID,
                        AwardID = award.AwardID,
                        AwardDate = DateTime.Now,
                        Quantity = 1
                    });
                }

                // СОХРАНЕНИЕ ОПЕРАЦИЙ
                var oldCombats = context.PersonnelCombatParticipation.Where(pc => pc.ServicemanID == personToSave.ServicemanID).ToList();
                context.PersonnelCombatParticipation.RemoveRange(oldCombats);
                foreach (var combat in _selectedCombat)
                {
                    context.PersonnelCombatParticipation.Add(new PersonnelCombatParticipation
                    {
                        ServicemanID = personToSave.ServicemanID,
                        OperationID = combat.OperationID
                    });
                }

                context.SaveChanges();

                // ЛОГИКА ИСТОРИИ (С ПРИЧИНОЙ)
                bool rankChanged = _oldRankID != (int)ComboRank.SelectedValue;
                bool positionChanged = _oldPosition != newPosition;

                string selectedReason = (ComboReason.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "Присвоение звания";

                if (_isNew)
                {
                    AddHistory(context, personToSave, "Призыв");
                }
                else if (rankChanged && positionChanged)
                {
                    AddHistory(context, personToSave, selectedReason);
                    AddHistory(context, personToSave, "Назначение на должность");
                }
                else if (rankChanged)
                {
                    AddHistory(context, personToSave, selectedReason);
                }
                else if (positionChanged)
                {
                    AddHistory(context, personToSave, "Назначение на должность");
                }
            }

            this.DialogResult = true;
        }

        private void AddHistory(Military_districtEntities context, Personnel person, string changeType)
        {
            var historyEntry = new RankHistory
            {
                ServicemanID = person.ServicemanID,
                RankID = person.RankID,
                Position = person.Position,
                ChangeType = changeType,
                OrderNumber = "Приказ №" + new Random().Next(1, 1000).ToString(),
                ChangeDate = DateTime.Now
            };
            context.RankHistory.Add(historyEntry);
            context.SaveChanges();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
        }
    }
}