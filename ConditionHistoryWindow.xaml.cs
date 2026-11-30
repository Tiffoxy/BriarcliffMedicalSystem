using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace WpfApp1
{
    public partial class ConditionHistoryWindow : Window
    {
        private Patients _patient;
        private Users _currentUser;

        public ConditionHistoryWindow(Patients patient, Users currentUser)
        {
            InitializeComponent();
            _patient = patient;
            _currentUser = currentUser;
            HeaderText.Text = $"История состояния: {patient.LastName} {patient.FirstName}";

            LoadConditions();
        }

        private void LoadConditions()
        {
            var context = HospitalDataBaseEntities.GetContext();
            var history = context.MedicalHistory.FirstOrDefault(h => h.PatientID == _patient.PatientID);

            if (history == null)
            {
                ConditionListView.ItemsSource = null;
                return;
            }

            // Загружаем записи и подтягиваем лекарства
            var treatments = context.TreatmentSheet
                .Include("Medications")
                .Where(t => t.HistoryID == history.HistoryID)
                .OrderByDescending(t => t.TreatmentDate)
                .ToList()
                .Select(t => new
                {
                    OriginalTreatment = t, // Обязательно кладем сюда сам объект для кнопок
                    TreatmentDate = t.TreatmentDate,
                    TimeOfDay = t.IsMorning == true ? "Утро" : "Вечер",
                    Condition = t.Condition,
                    Temperature = t.Temperature,
                    BloodPressure = t.BloodPressure,
                    MedicationName = t.Medications != null ? t.Medications.Name : "—"
                })
                .ToList();

            ConditionListView.ItemsSource = treatments;
        }

        private void AddBtn_Click(object sender, RoutedEventArgs e)
        {
            var window = new EditConditionWindow(_patient);
            window.Owner = this;
            if (window.ShowDialog() == true)
            {
                LoadConditions();
            }
        }

        private void CloseBtn_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        // обработчик для редактирования пациента
        private void EditTreatmentBtn_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var dataItem = button?.DataContext;
            if (dataItem == null) return;

            // Достаем свойство OriginalTreatment через рефлексию
            var prop = dataItem.GetType().GetProperty("OriginalTreatment");
            var treatment = prop?.GetValue(dataItem) as TreatmentSheet;

            if (treatment == null) return;

            var window = new EditConditionWindow(treatment, _patient);
            window.Owner = this;
            if (window.ShowDialog() == true)
            {
                LoadConditions();
            }
        }        
        private void DeleteTreatmentBtn_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var dataItem = button?.DataContext;
            if (dataItem == null) return;

            var prop = dataItem.GetType().GetProperty("OriginalTreatment");
            var treatment = prop?.GetValue(dataItem) as TreatmentSheet;

            if (treatment == null) return;

            if (_currentUser == null || (_currentUser.RoleID != 1 && _currentUser.RoleID != 2))
            {
                MessageBox.Show("Только Главврач и Врач могут удалять записи о состоянии.");
                return;
            }

            var result = MessageBox.Show($"Удалить запись от {treatment.TreatmentDate:dd.MM.yyyy}?",
                                         "Подтверждение удаления",
                                         MessageBoxButton.YesNo,
                                         MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes) return;

            try
            {
                var context = HospitalDataBaseEntities.GetContext();
                var dbTreatment = context.TreatmentSheet.FirstOrDefault(t => t.TreatmentID == treatment.TreatmentID);

                if (dbTreatment != null)
                {
                    context.TreatmentSheet.Remove(dbTreatment);
                    context.SaveChanges();
                    MessageBox.Show("Запись удалена.");
                    LoadConditions();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка удаления: {ex.Message}");
            }
        }
    }
}