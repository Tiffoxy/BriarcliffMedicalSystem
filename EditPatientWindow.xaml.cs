using Microsoft.Win32;
using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions; // Для проверок
using System.Windows;
using System.Windows.Media.Imaging;

namespace WpfApp1
{
    public partial class EditPatientWindow : Window
    {
        private Patients _patient;
        private string _newPhotoFileName = null;

        // Свойство для передачи ID только что созданного пациента
        public int? NewPatientID { get; private set; }

        public EditPatientWindow(Patients patient)
        {
            InitializeComponent();
            _patient = patient;

            if (patient != null) // редактирование
            {
                this.Title = "Редактирование пациента";

                // Заполняем текстовые поля
                TBLastName.Text = patient.LastName;
                TBFirstName.Text = patient.FirstName;
                TBPatronymic.Text = patient.Patronymic;
                TBCity.Text = patient.City;
                DPBirthDate.SelectedDate = patient.BirthDate;

                // Новые поля
                TBPassportSeries.Text = patient.PassportSeries;
                TBPassportNumber.Text = patient.PassportNumber;
                TBPolicyNumber.Text = patient.PolicyNumber;
                TBINN.Text = patient.INN;
                TBPhone.Text = patient.Phone;

                // Устанавливаем пол
                if (patient.Gender == "М" || patient.Gender == "Мужской")
                    CBGender.SelectedIndex = 0;
                else
                    CBGender.SelectedIndex = 1;

                // Устанавливаем фото (учитывая, что в базе поле называется PhotoPath)
                if (!string.IsNullOrEmpty(patient.PhotoPath))
                {
                    PatientPhoto.Source = new BitmapImage(new Uri(patient.PhotoPath, UriKind.RelativeOrAbsolute));
                }

                // Показываем кнопку удаления только Главврачу
                if (Manager.CurrentUser != null && Manager.CurrentUser.RoleID == 1)
                {
                    DeleteBtn.Visibility = Visibility.Visible;
                }
            }
            else // ДОБАВЛЕНИЕ
            {
                this.Title = "Добавление пациента";
                CBGender.SelectedIndex = 0;
                DPBirthDate.SelectedDate = DateTime.Now.AddYears(-30);
            }
        }

        private void ChangePhotoBtn_Click(object sender, RoutedEventArgs e)
        {
            // Открываем стандартное окно Windows для выбора файла
            OpenFileDialog dialog = new OpenFileDialog();
            dialog.Filter = "Image files (*.png;*.jpg;*.jpeg)|*.png;*.jpg;*.jpeg";

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    // Фото нужно скопировать в папку с программой, 
                    // иначе при переносе проекта на другой компьютер картинки не найдутся.
                    string sourceFile = dialog.FileName;
                    string imagesFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", "Patients");
                    Directory.CreateDirectory(imagesFolder);

                    string fileName = Path.GetFileName(sourceFile);
                    string destPath = Path.Combine(imagesFolder, fileName);

                    // Защита от дубликатов (если файл с таким именем уже есть, добавляем _1, _2 и т.д.)
                    int count = 1;
                    while (File.Exists(destPath))
                    {
                        string nameWithoutExt = Path.GetFileNameWithoutExtension(fileName);
                        string ext = Path.GetExtension(fileName);
                        string newName = $"{nameWithoutExt}_{count}{ext}";
                        destPath = Path.Combine(imagesFolder, newName);
                        count++;
                    }

                    File.Copy(sourceFile, destPath);
                    _newPhotoFileName = Path.GetFileName(destPath);

                    // Отображаем выбранную картинку в окне
                    PatientPhoto.Source = new BitmapImage(new Uri(destPath));
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка копирования фото: {ex.Message}");
                }
            }
        }

        private void SaveBtn_Click(object sender, RoutedEventArgs e)
        {
            
            // 1. Фамилия, Имя (Отчество не обязательно!)
            if (string.IsNullOrWhiteSpace(TBLastName.Text))
            {
                MessageBox.Show("Введите фамилию пациента!");
                return;
            }
            if (string.IsNullOrWhiteSpace(TBFirstName.Text))
            {
                MessageBox.Show("Введите имя пациента!");
                return;
            }

            // 2. Дата рождения
            if (DPBirthDate.SelectedDate == null)
            {
                MessageBox.Show("Выберите дату рождения!");
                return;
            }

            // 3. Город
            if (string.IsNullOrWhiteSpace(TBCity.Text))
            {
                MessageBox.Show("Введите город проживания!");
                return;
            }

            // 4. Паспорт (серия и номер)
            if (string.IsNullOrWhiteSpace(TBPassportSeries.Text) || string.IsNullOrWhiteSpace(TBPassportNumber.Text))
            {
                MessageBox.Show("Введите серию и номер паспорта!");
                return;
            }
            // ЗАМИНКА: Используем регулярные выражения (Regex) для строгой проверки формата
            if (!Regex.IsMatch(TBPassportSeries.Text, @"^\d{4}$"))
            {
                MessageBox.Show("Серия паспорта должна состоять из 4 цифр.");
                return;
            }
            if (!Regex.IsMatch(TBPassportNumber.Text, @"^\d{6}$"))
            {
                MessageBox.Show("Номер паспорта должен состоять из 6 цифр.");
                return;
            }

            // 5. Полис ОМС
            if (string.IsNullOrWhiteSpace(TBPolicyNumber.Text))
            {
                MessageBox.Show("Введите номер полиса ОМС!");
                return;
            }
            if (!Regex.IsMatch(TBPolicyNumber.Text, @"^\d{16}$"))
            {
                MessageBox.Show("Полис ОМС должен состоять из 16 цифр.");
                return;
            }

            // 6. ИНН
            if (string.IsNullOrWhiteSpace(TBINN.Text))
            {
                MessageBox.Show("Введите ИНН!");
                return;
            }
            if (!Regex.IsMatch(TBINN.Text, @"^\d{10}$|^\d{12}$"))
            {
                MessageBox.Show("ИНН должен состоять из 10 или 12 цифр.");
                return;
            }

            // 7. Телефон
            if (string.IsNullOrWhiteSpace(TBPhone.Text))
            {
                MessageBox.Show("Введите номер телефона!");
                return;
            }
            // Очищаем телефон от скобок и дефисов, оставляя только цифры для проверки
            string digitsOnly = new string(TBPhone.Text.Where(char.IsDigit).ToArray());
            if (digitsOnly.Length < 10)
            {
                MessageBox.Show("Телефон должен содержать минимум 10 цифр.");
                return;
            }

            // сохранение в базу
            var context = HospitalDataBaseEntities.GetContext();

            string selectedGender = (CBGender.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Content.ToString();
            string genderDB = selectedGender == "Мужской" ? "М" : "Ж";

            if (_patient == null) // создание нового пациента
            {
                var newPatient = new Patients
                {
                    LastName = TBLastName.Text,
                    FirstName = TBFirstName.Text,
                    Patronymic = string.IsNullOrWhiteSpace(TBPatronymic.Text) ? null : TBPatronymic.Text,
                    City = TBCity.Text,
                    BirthDate = DPBirthDate.SelectedDate.Value,
                    Gender = genderDB,
                    PhotoPath = _newPhotoFileName,
                    PassportSeries = TBPassportSeries.Text,
                    PassportNumber = TBPassportNumber.Text,
                    PolicyNumber = TBPolicyNumber.Text,
                    INN = TBINN.Text,
                    Phone = TBPhone.Text
                };

                context.Patients.Add(newPatient);
                context.SaveChanges();

                // После SaveChanges() база сама присваивает ID новому пациенту.
                // Мы сохраняем его в свойство, чтобы страница PatientPage могла открыть историю болезни.
                NewPatientID = newPatient.PatientID;

                DialogResult = true;
                Close();
            }
            else // редактирование
            {
                // Ищем пациента в базе, чтобы обновить именно его, не задевая других
                var dbPatient = context.Patients.FirstOrDefault(p => p.PatientID == _patient.PatientID);

                if (dbPatient != null)
                {
                    dbPatient.LastName = TBLastName.Text;
                    dbPatient.FirstName = TBFirstName.Text;
                    dbPatient.Patronymic = string.IsNullOrWhiteSpace(TBPatronymic.Text) ? null : TBPatronymic.Text;
                    dbPatient.City = TBCity.Text;
                    dbPatient.BirthDate = DPBirthDate.SelectedDate.Value;
                    dbPatient.Gender = genderDB;
                    dbPatient.PassportSeries = TBPassportSeries.Text;
                    dbPatient.PassportNumber = TBPassportNumber.Text;
                    dbPatient.PolicyNumber = TBPolicyNumber.Text;
                    dbPatient.INN = TBINN.Text;
                    dbPatient.Phone = TBPhone.Text;

                    // Фото меняем только если пользователь выбрал новое
                    if (!string.IsNullOrEmpty(_newPhotoFileName))
                    {
                        dbPatient.PhotoPath = _newPhotoFileName;
                    }

                    context.SaveChanges();
                    DialogResult = true;
                    Close();
                }
            }
        }

        private void DeleteBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_patient == null) return;

            var result = MessageBox.Show(
                $"Вы точно хотите удалить пациента {_patient.LastName} {_patient.FirstName}?\n" +
                "Все его операции и история болезни также будут удалены!",
                "Подтверждение удаления",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes) return;

            try
            {
                var context = HospitalDataBaseEntities.GetContext();
                var dbPatient = context.Patients.FirstOrDefault(p => p.PatientID == _patient.PatientID);
                if (dbPatient == null) return;

                // Ручное каскадное удаление.
                // Так как в базе могут не стоять связи "ON DELETE CASCADE", мы должны сначала
                // удалить все дочерние записи (лечения, истории, операции), и только потом самого пациента.
                // Иначе база выдаст ошибку нарушения внешнего ключа (FK).

                var histories = context.MedicalHistory.Where(h => h.PatientID == _patient.PatientID).ToList();
                foreach (var history in histories)
                {
                    var treatments = context.TreatmentSheet.Where(t => t.HistoryID == history.HistoryID).ToList();
                    foreach (var treatment in treatments)
                        context.TreatmentSheet.Remove(treatment);
                }

                foreach (var history in histories)
                    context.MedicalHistory.Remove(history);

                var operations = context.Operations.Where(o => o.PatientID == _patient.PatientID).ToList();
                foreach (var op in operations)
                    context.Operations.Remove(op);

                // Удаляем самого пациента
                context.Patients.Remove(dbPatient);
                context.SaveChanges();

                MessageBox.Show("Пациент удалён.");
                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка удаления: {ex.Message}\n" +
                                (ex.InnerException != null ? ex.InnerException.Message : ""));
            }
        }
    }
}