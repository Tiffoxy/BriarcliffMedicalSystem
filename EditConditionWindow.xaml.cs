using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;

namespace WpfApp1
{
    public partial class EditConditionWindow : Window
    {
        private Patients _patient;
        private TreatmentSheet _treatment; // для редактирования

        public EditConditionWindow(Patients patient)
        {
            InitializeComponent();
            _patient = patient;
            _treatment = null;
            this.Title = "Добавление записи о состоянии";
            DiagnosisPanel.Visibility = Visibility.Visible;

            // Устанавливаем текущую дату
            DPTreatmentDate.SelectedDate = DateTime.Now;

            // Чтоб не могли выбрать задним числом
            DPTreatmentDate.DisplayDateStart = DateTime.Today;

            CBTimeOfDay.SelectedIndex = 0;

            LoadMedications();
        }

        // Конструктор для педактирования
        public EditConditionWindow(TreatmentSheet treatment, Patients patient)
        {
            InitializeComponent();
            _patient = patient;
            _treatment = treatment;
            this.Title = "Редактирование состояния";

            // показываем панель диагноза
            DiagnosisPanel.Visibility = Visibility.Visible;

            // Загружаем текущий диагноз из истории болезни
            var context = HospitalDataBaseEntities.GetContext();
            var history = context.MedicalHistory.FirstOrDefault(h => h.HistoryID == treatment.HistoryID);
            if (history != null)
            {
                TBDiagnosis.Text = history.Diagnosis;
            }

            LoadMedications();

            // Заполняем поля
            DPTreatmentDate.SelectedDate = treatment.TreatmentDate;
            DPTreatmentDate.DisplayDateStart = DateTime.Today;

            CBTimeOfDay.SelectedIndex = (treatment.IsMorning == true) ? 0 : 1; // true = утро, false = вечер

            TBTemperature.Text = treatment.Temperature.ToString();
            TBBloodPressure.Text = treatment.BloodPressure;

            // Устанавливаем лекарство
            if (treatment.MedicationID != null)
            {
                CbMedicines.SelectedValue = treatment.MedicationID;
            }

            // Состояние
            foreach (ComboBoxItem item in CBCondition.Items)
            {
                if (item.Content.ToString() == treatment.Condition)
                {
                    CBCondition.SelectedItem = item;
                    break;
                }
            }
        }

        private void LoadMedications()
        {
            var context = HospitalDataBaseEntities.GetContext();
            var meds = context.Medications.ToList();
            CbMedicines.ItemsSource = meds;
            if (meds.Count > 0)
                CbMedicines.SelectedIndex = 0;
        }

        private void SaveBtn_Click(object sender, RoutedEventArgs e)
        {
            if (DPTreatmentDate.SelectedDate == null)
            {
                MessageBox.Show("Выберите дату осмотра!");
                return;
            }

            if (CbMedicines.SelectedValue == null)
            {
                MessageBox.Show("Выберите лекарство из списка!");
                return;
            }

            // Проверка температуры
            decimal temp;
            string tempStr = TBTemperature.Text.Replace('.', ',');
            if (!decimal.TryParse(tempStr, out temp) || temp < 30 || temp > 45)
            {
                MessageBox.Show("Температура должна быть числом от 30 до 45 (например, 36.6)");
                return;
            }

            // Проверка давления
            string pressure = TBBloodPressure.Text.Trim();
            if (!string.IsNullOrEmpty(pressure) && !Regex.IsMatch(pressure, @"^\d{2,3}/\d{2,3}$"))
            {
                MessageBox.Show("Давление должно быть в формате 120/80");
                return;
            }

            var context = HospitalDataBaseEntities.GetContext();
            string condition = (CBCondition.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "среднее";
            int? medicationId = CbMedicines.SelectedValue as int?;

            // Получаем утро/вечер
            bool isMorning = CBTimeOfDay.SelectedIndex == 0;
            DateTime treatmentDate = DPTreatmentDate.SelectedDate.Value;

            if (_treatment == null) //добавлние записи
            {
                if (string.IsNullOrWhiteSpace(TBDiagnosis.Text))
                {
                    MessageBox.Show("Введите диагноз!");
                    return;
                }

                // Ищем или создаем историю болезни
                var history = context.MedicalHistory.FirstOrDefault(h => h.PatientID == _patient.PatientID);
                if (history == null)
                {
                    int doctorId = 1;
                    if (Manager.CurrentUser != null && Manager.CurrentUser.DoctorID != null)
                        doctorId = Manager.CurrentUser.DoctorID.Value;

                    history = new MedicalHistory
                    {
                        PatientID = _patient.PatientID,
                        DoctorID = doctorId,
                        Diagnosis = TBDiagnosis.Text,
                        IllnessDate = DateTime.Now,
                        TreatmentType = "стационарное"
                    };
                    context.MedicalHistory.Add(history);
                    context.SaveChanges();
                }

                var newTreatment = new TreatmentSheet
                {
                    HistoryID = history.HistoryID,
                    TreatmentDate = treatmentDate,
                    IsMorning = isMorning,
                    MedicationID = medicationId,
                    Temperature = temp,
                    BloodPressure = pressure,
                    Condition = condition,
                    Medicines = "См. справочник" // ЗАГЛУШКА НА ВСЯКИЙ СЛУЧАЙ
                };
                context.TreatmentSheet.Add(newTreatment);

                try
                {
                    context.SaveChanges();
                    MessageBox.Show("Запись добавлена!");
                }
                catch (System.Data.Entity.Validation.DbEntityValidationException ex)
                {
                    foreach (var eve in ex.EntityValidationErrors)
                    {
                        foreach (var ve in eve.ValidationErrors)
                        {
                            MessageBox.Show($"Свойство: {ve.PropertyName}, Ошибка: {ve.ErrorMessage}");
                        }
                    }
                    return;
                }
            }
            else // редактирование
            {
                var dbTreatment = context.TreatmentSheet.FirstOrDefault(t => t.TreatmentID == _treatment.TreatmentID);
                if (dbTreatment != null)
                {
                    dbTreatment.TreatmentDate = treatmentDate;
                    dbTreatment.IsMorning = isMorning;
                    dbTreatment.MedicationID = medicationId;
                    dbTreatment.Temperature = temp;
                    dbTreatment.BloodPressure = pressure;
                    dbTreatment.Condition = condition;
                    dbTreatment.Medicines = "См. справочник"; // ЗАГЛУШКА

                    // обновляем диагноз в истории болезни если он был измнен
                    var history = context.MedicalHistory.FirstOrDefault(h => h.HistoryID == dbTreatment.HistoryID);
                    if (history != null && !string.IsNullOrWhiteSpace(TBDiagnosis.Text))
                    {
                        history.Diagnosis = TBDiagnosis.Text;
                    }

                    try
                    {
                        context.SaveChanges();
                        MessageBox.Show("Запись обновлена!");
                    }
                    catch (System.Data.Entity.Validation.DbEntityValidationException ex)
                    {
                        foreach (var eve in ex.EntityValidationErrors)
                        {
                            foreach (var ve in eve.ValidationErrors)
                            {
                                MessageBox.Show($"Свойство: {ve.PropertyName}, Ошибка: {ve.ErrorMessage}");
                            }
                        }
                        return;
                    }
                }
            }

            DialogResult = true;
            Close();
        }
    }
}