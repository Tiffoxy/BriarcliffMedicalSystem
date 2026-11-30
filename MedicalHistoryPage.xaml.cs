using System;
using System.Data.Entity; // Для Include
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace WpfApp1
{
    public partial class MedicalHistoryPage : Page
    {
        private Patients _patient;
        private Users _currentUser;

        public MedicalHistoryPage(Patients patient, Users user)
        {
            InitializeComponent();
            _patient = patient;
            _currentUser = user;

            // Формируем заголовок с ФИО пациента
            PatientNameText.Text = patient.LastName + " " + patient.FirstName + " " + patient.Patronymic;

            // Разграничение прав. Медсестра (RoleID = 3) не может добавлять историю болезни,
            // поэтому мы физически скрываем кнопку добавления.
            if (_currentUser == null || _currentUser.RoleID == 3)
            {
                AddHistoryBtn.Visibility = Visibility.Collapsed;
            }

            LoadHistory();
        }

        private void LoadHistory()
        {
            var context = HospitalDataBaseEntities.GetContext();

            // Метод Include("Doctors") очень важен. 
            // Он делает JOIN с таблицей врачей, чтобы в ListView мы могли вывести ФИО лечащего врача,
            // а не просто его ID. Без Include свойство `history.Doctors` будет null.
            var history = context.MedicalHistory
                .Include("Doctors")
                .Where(h => h.PatientID == _patient.PatientID)
                .ToList();

            HistoryListView.ItemsSource = history;
        }

        private void EditHistoryBtn_Click(object sender, RoutedEventArgs e)
        {
            // Проверка роли: только Главврач (1) и Врач (2)
            if (_currentUser == null || (_currentUser.RoleID != 1 && _currentUser.RoleID != 2))
            {
                MessageBox.Show("Только Главврач и Врач могут редактировать историю болезни.");
                return;
            }

            //  Получаем запись из Tag кнопки. 
            // В XAML мы привязали Tag="{Binding}", поэтому здесь лежит объект MedicalHistory.
            var button = sender as Button;
            var history = button?.Tag as MedicalHistory;
            if (history == null) return;

            // Передаем существующую историю в окно редактирования
            var window = new EditMedicalHistoryWindow(history);
            window.Owner = Window.GetWindow(this);
            if (window.ShowDialog() == true)
            {
                LoadHistory(); // Обновляем список после закрытия окна, если были изменения
            }
        }

        private void AddHistoryBtn_Click(object sender, RoutedEventArgs e)
        {
            // Проверка роли: только Главврач (1) и Врач (2)
            if (_currentUser == null || (_currentUser.RoleID != 1 && _currentUser.RoleID != 2))
            {
                MessageBox.Show("Только Главврач и Врач могут добавлять записи.");
                return;
            }

            //  Передаем null в качестве первого аргумента. 
            // Это сигнал для конструктора EditMedicalHistoryWindow, что мы создаем НОВУЮ запись, а не редактируем старую.
            var window = new EditMedicalHistoryWindow(null, _patient);
            window.Owner = Window.GetWindow(this);
            if (window.ShowDialog() == true)
            {
                LoadHistory(); // Обновляем список после добавления
            }
        }
    }
}