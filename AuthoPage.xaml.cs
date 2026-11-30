using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace WpfApp1
{
    /// <summary>
    /// Логика взаимодействия для AuthoPage.xaml
    /// </summary>
    public partial class AuthoPage : Page
    {
        public AuthoPage()
        {
            InitializeComponent();
        }

        private void LoginBtn_Click(object sender, RoutedEventArgs e)
        {
            string login = TBLogin.Text;
            string password = TBPassword.Text;

            if (login == "" || password == "")
            {
                MessageBox.Show("есть пустые поля");
                return;
            }

            // ТУТ ИЗМЕНЕНО: HospitalDataBaseEntities1 -> HospitalDataBaseEntities
            Users user = HospitalDataBaseEntities.GetContext().Users.ToList().Find(p => p.Login == login && p.Password == password);

            if (user != null)
            {
                Manager.CurrentUser = user;
                Manager.MainFrame.Navigate(new PatientPage(user));
                TBLogin.Text = "";
                TBPassword.Text = "";
                MessageBox.Show("Вы успешно вошли в аkaунт");
            }
            else
            {
                MessageBox.Show("неверно введены данные! проверьте еще раз");
                return;
            }
        }
    }
}