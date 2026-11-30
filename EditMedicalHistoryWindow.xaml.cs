using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace WpfApp1
{
    public partial class EditMedicalHistoryWindow : Window
    {
        private MedicalHistory _history;
        private Patients _patient;

        // Редактирование существующей записи
        public EditMedicalHistoryWindow(MedicalHistory history)
        {
            InitializeComponent();
            _history = history;

            // Заполняем поля текущими данными из базы
            TBDiagnosis.Text = history.Diagnosis;
            DPIllnessDate.SelectedDate = history.IllnessDate;
            DPCureDate.SelectedDate = history.CureDate;

            // Преобразуем строку из БД в индекс ComboBox (0 - амбулаторное, 1 - стационарное)
            CBTreatmentType.SelectedIndex = history.TreatmentType == "амбулаторное" ? 0 : 1;

            this.Title = "Редактирование истории";

            // Передаем ID текущего врача, чтобы он выделился в выпадающем списке
            LoadDoctors(history.DoctorID);
        }

        // Добавление новой записи
        public EditMedicalHistoryWindow(MedicalHistory history, Patients patient)
        {
            InitializeComponent();
            _history = history; // здесь передается null, так как это добавление
            _patient = patient;

            // По умолчанию ставим сегодняшнюю дату и "стационарное" лечение
            DPIllnessDate.SelectedDate = DateTime.Now;
            CBTreatmentType.SelectedIndex = 1;
            this.Title = "Добавление записи";

            LoadDoctors(null);
        }

        // Загрузка списка врачей в ComboBox
        private void LoadDoctors(int? selectedDoctorId)
        {
            // Выпадающий список врачей виден ТОЛЬКО Главврачу (RoleID == 1).
            // Обычный врач не может назначать другого врача, он привязан к себе.
            if (Manager.CurrentUser != null && Manager.CurrentUser.RoleID == 1)
            {
                DoctorPanel.Visibility = Visibility.Visible;

                var context = HospitalDataBaseEntities.GetContext();
                var doctors = context.Doctors.ToList();

                // В ComboBox нельзя напрямую засунуть объект Doctor, 
                // так как он выведет непонятное имя класса (WpfApp1.Doctors).
                // Поэтому мы создаем анонимный тип (doctorView) с уже склеенным ФИО.
                var doctorView = doctors.Select(d => new
                {
                    d.DoctorID,
                    FullNameDoctor = d.LastName + " " + d.FirstName + " " + d.Patronymic
                }).ToList();

                CBDoctor.ItemsSource = doctorView;
                CBDoctor.DisplayMemberPath = "FullNameDoctor"; // Что показывать пользователю
                CBDoctor.SelectedValuePath = "DoctorID";       // Что сохранять в базу (скрытый ID)

                // Выделяем нужного врача (если редактируем или если это сам авторизованный врач)
                if (selectedDoctorId.HasValue)
                {
                    CBDoctor.SelectedValue = selectedDoctorId.Value;
                }
                else if (Manager.CurrentUser.DoctorID != null)
                {
                    CBDoctor.SelectedValue = Manager.CurrentUser.DoctorID;
                }
            }
            else
            {
                // Для обычных врачей и медсестер просто скрываем панель выбора
                DoctorPanel.Visibility = Visibility.Collapsed;
            }
        }

        private void SaveBtn_Click(object sender, RoutedEventArgs e)
        {
            
            if (string.IsNullOrWhiteSpace(TBDiagnosis.Text))
            {
                MessageBox.Show("Введите диагноз!");
                return;
            }

            if (DPIllnessDate.SelectedDate == null)
            {
                MessageBox.Show("Выберите дату заболевания!");
                return;
            }

            if (DPCureDate.SelectedDate != null && DPCureDate.SelectedDate < DPIllnessDate.SelectedDate)
            {
                MessageBox.Show("Дата выздоровления не может быть раньше даты заболевания!");
                return;
            }

            var context = HospitalDataBaseEntities.GetContext();
            string treatmentType = (CBTreatmentType.SelectedItem as ComboBoxItem)?.Content.ToString();

            // сохранение
            if (_history == null) // добавление новой записи
            {
                // Определяем, какого врача записать.
                // Если зашел Главврач и выбрал врача в списке — берем его.
                // Если зашел обычный Врач (или Главврач ничего не выбрал) — берем текущего юзера.
                int doctorId = 1; // Значение по умолчанию (на случай сбоя)
                if (Manager.CurrentUser != null && Manager.CurrentUser.RoleID == 1 && CBDoctor.SelectedValue != null)
                    doctorId = (int)CBDoctor.SelectedValue;
                else if (Manager.CurrentUser != null && Manager.CurrentUser.DoctorID != null)
                    doctorId = Manager.CurrentUser.DoctorID.Value;

                var newHistory = new MedicalHistory
                {
                    PatientID = _patient.PatientID,
                    DoctorID = doctorId,
                    Diagnosis = TBDiagnosis.Text,
                    IllnessDate = DPIllnessDate.SelectedDate.Value,
                    CureDate = DPCureDate.SelectedDate,
                    TreatmentType = treatmentType
                };
                context.MedicalHistory.Add(newHistory);
                context.SaveChanges();
            }
            else // редактирование существующией
            {
                // Ищем запись в базе по ID, чтобы не перезаписать чужие данные
                var dbHistory = context.MedicalHistory.FirstOrDefault(h => h.HistoryID == _history.HistoryID);
                if (dbHistory != null)
                {
                    dbHistory.Diagnosis = TBDiagnosis.Text;
                    dbHistory.IllnessDate = DPIllnessDate.SelectedDate.Value;
                    dbHistory.CureDate = DPCureDate.SelectedDate;
                    dbHistory.TreatmentType = treatmentType;

                    // Изменить врача в записи может только Главврач.
                    // Если зашел обычный врач, его ID останется прежним (он не сможет перекинуть пациента на другого).
                    if (Manager.CurrentUser != null && Manager.CurrentUser.RoleID == 1 && CBDoctor.SelectedValue != null)
                    {
                        dbHistory.DoctorID = (int)CBDoctor.SelectedValue;
                    }

                    context.SaveChanges();
                }
            }

            DialogResult = true;
            Close();
        }
    }
}