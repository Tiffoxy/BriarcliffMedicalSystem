using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace WpfApp1
{
    /// <summary>
    /// Логика взаимодействия для PatientPage.xaml
    /// </summary>
    public partial class PatientPage : Page
    {
        private int PageSize = 10;
        private List<Patients> CurrentPageLIst = new List<Patients>();
        private int currentPage = 1;
        private List<Patients> _filtredProducts;
        private Users _currentUser; // для сохранения текущего юзера
        private int UserRoles;

        public PatientPage(Users user)
        {
            InitializeComponent();
            _currentUser = user;
            UserRoles = user?.RoleID ?? 0;

            var currentPatient = HospitalDataBaseEntities.GetContext().Patients.ToList();
            PatientListView.ItemsSource = currentPatient;

            if (user != null)
            {
                FIOTB.Text = "Вы авторизованы как " + user.FullName;
                switch (user.RoleID)
                {
                    case 1:
                        RoleTB.Text = "Роль: Главврач"; break;
                    case 2:
                        RoleTB.Text = "Роль: Врач"; break;
                    case 3:
                        RoleTB.Text = "Роль: Медсестра"; break;
                }
            }

            ComboCateghory.SelectedIndex = 0;
            ComboBoh.SelectedIndex = 0;

            if (UserRoles == 3)
            {
                EditPatientMenuItem.Visibility = Visibility.Collapsed;
                AddPatientBtn.Visibility = Visibility.Collapsed;
            }
            if (UserRoles != 1)
            {
                AnalyticsBtn.Visibility = Visibility.Collapsed;
                MedicationsBtn.Visibility = Visibility.Collapsed;
            }
            UpdatePatients();
        }

        private void ChangePage()
        {
            PageListBox.Items.Clear();
            int totalPage = (_filtredProducts.Count + PageSize - 1) / PageSize;
            if (totalPage == 0) totalPage = 1;
            for (int i = 1; i <= totalPage; i++)
            {
                PageListBox.Items.Add(i);
            }
            PageListBox.SelectedItem = currentPage;

            var productPage = _filtredProducts
                .Skip((currentPage - 1) * PageSize)
                .Take(PageSize)
                .ToList();
            PatientListView.ItemsSource = productPage;
        }

        private void UpdatePatients()
        {
            var currentProduct = HospitalDataBaseEntities.GetContext().Patients.ToList();

            if (!string.IsNullOrEmpty(TBSearch.Text))
            {
                string searchText = TBSearch.Text.ToLower();
                searchText = searchText.Replace("Ё", "Е").Replace("ё", "е");
                currentProduct = currentProduct.Where(p =>
                (p.FirstName != null && p.FirstName.ToLower().Contains(searchText)) ||
                (p.LastName != null && p.LastName.ToLower().Contains(searchText)) ||
                (p.Patronymic != null && p.Patronymic.ToLower().Contains(searchText)) ||
                (p.Address != null && p.Address.ToLower().Contains(searchText)) ||
                (p.City != null && p.City.ToLower().Contains(searchText))
                ).ToList();

            }

            if (ComboBoh.SelectedIndex > 0)
            {
                string sortType = (ComboBoh.SelectedItem as TextBlock).Text;

                switch (sortType)
                {
                    case "по возрастанию возраста":
                        currentProduct = currentProduct.OrderBy(p => p.BirthDate).ToList();
                        break;
                    case "по убыванию возраста":
                        currentProduct = currentProduct.OrderByDescending(p => p.BirthDate).ToList();
                        break;
                    case "По фамилии от А до Я":
                        currentProduct = currentProduct.OrderBy(p => p.LastName).ToList();
                        break;
                    case "По имени от Я до А":
                        currentProduct = currentProduct.OrderByDescending(p => p.LastName).ToList();
                        break;

                }
            }

            if (ComboCateghory.SelectedIndex == 1)
            {
                currentProduct = currentProduct.Where(p => p.Gender == "Ж").ToList();
            }
            if (ComboCateghory.SelectedIndex == 2)
            {
                currentProduct = currentProduct.Where(p => p.Gender == "М").ToList();
            }


            _filtredProducts = currentProduct;
            currentPage = 1;
            ChangePage();
        }

        private void TBSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            UpdatePatients();
        }

        private void ComboCateghory_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdatePatients();
        }

        private void ComboBoh_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdatePatients();
        }
        private void LeftDirBtn_Click(object sender, RoutedEventArgs e)
        {
            int totalPage = (_filtredProducts.Count - 1) / PageSize;
            if (currentPage > 1)
            {
                currentPage--;
                ChangePage();
            }
        }

        private void RightDirBtn_Click(object sender, RoutedEventArgs e)
        {
            int totalPages = (_filtredProducts.Count + PageSize - 1) / PageSize;
            if (currentPage < totalPages)
            {
                currentPage++;
                ChangePage();
            }
        }

        private void PageListBox_MouseUp(object sender, MouseButtonEventArgs e)
        {
            if (PageListBox.SelectedItem != null)
            {
                int page = (int)PageListBox.SelectedItem;
                if (page != currentPage)
                {
                    currentPage = page;
                    ChangePage();
                }
            }
        }
        private void ViewHistoryMenuItem_Click(object sender, RoutedEventArgs e)
        {
            var patient = PatientListView.SelectedItem as Patients;
            if (patient == null) return;

            Manager.MainFrame.Navigate(new MedicalHistoryPage(patient, _currentUser));
        }

        private void EditPatientMenuItem_Click(object sender, RoutedEventArgs e)
        {
            var patient = PatientListView.SelectedItem as Patients;
            if (patient == null) return;

            if (UserRoles != 1 && UserRoles != 2)
            {
                MessageBox.Show("Редактировать пациента могут только Главврач и Врач.");
                return;
            }

            var window = new EditPatientWindow(patient);
            window.Owner = Window.GetWindow(this);
            if (window.ShowDialog() == true)
            {
                UpdatePatients(); // Обновляем список
            }
        }

        private void ChangeConditionMenuItem_Click(object sender, RoutedEventArgs e)
        {
            var patient = PatientListView.SelectedItem as Patients;
            if (patient == null) return;

            var window = new EditConditionWindow(patient);
            window.Owner = Window.GetWindow(this);
            if (window.ShowDialog() == true)
            {
                // Можно ничего не обновлять, т.к. состояние в другой таблице
            }
        }        
        private void ViewConditionMenuItem_Click(object sender, RoutedEventArgs e)
        {
            var patient = PatientListView.SelectedItem as Patients;
            if (patient == null) return;

            var window = new ConditionHistoryWindow(patient, _currentUser);
            window.Owner = Window.GetWindow(this);
            window.ShowDialog();
        }

        private void AddPatientBtn_Click(object sender, RoutedEventArgs e)
        {
            var window = new EditPatientWindow(null);
            window.Owner = Window.GetWindow(this);

            if (window.ShowDialog() == true)
            {
                UpdatePatients(); // Обновляем список на текущей странице

                // Если пациент был успешно добавлен, открываем его историю болезни
                if (window.NewPatientID != null)
                {
                    var context = HospitalDataBaseEntities.GetContext();
                    var newPatient = context.Patients.FirstOrDefault(p => p.PatientID == window.NewPatientID.Value);

                    if (newPatient != null)
                    {
                        // Переходим на страницу истории болезни
                        Manager.MainFrame.Navigate(new MedicalHistoryPage(newPatient, _currentUser));
                    }
                }
            }
        }

        private void AnalyticsBtn_Click(object sender, RoutedEventArgs e)
        {
            Manager.MainFrame.Navigate(new AnalyticsPage());
        }
        private void MedicationsBtn_Click(object sender, RoutedEventArgs e)
        {
            var window = new MedicationsWindow();
            window.Owner = Window.GetWindow(this);
            window.ShowDialog();
        }

        private void PatientListView_PreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            var item = ItemsControl.ContainerFromElement(PatientListView, e.OriginalSource as DependencyObject) as ListViewItem;
            if (item != null)
            {
                item.IsSelected = true;
            }
        }
    }
}