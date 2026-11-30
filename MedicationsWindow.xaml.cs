using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Collections.Generic;

namespace WpfApp1
{
    public partial class MedicationsWindow : Window
    {
        public MedicationsWindow()
        {
            InitializeComponent();
            LoadData();
        }

        private void LoadData()
        {
            var context = HospitalDataBaseEntities.GetContext();

            // AsQueryable() позволяет строить запрос постепенно. 
            // Мы сначала берем все данные, а потом (в зависимости от выбора пользователя) добавляем сортировку.
            var query = context.Medications.AsQueryable();

            // Проверяем, существует ли ComboBox и выбран ли второй пункт (Я-А)
            if (SortCombo != null && SortCombo.SelectedIndex == 1)
            {
                query = query.OrderByDescending(m => m.Name);
            }
            else
            {
                query = query.OrderBy(m => m.Name);
            }

            // ToList() выполняет запрос к базе данных только в этот момент
            MedicationsListView.ItemsSource = query.ToList();
        }

        private void SortCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Событие SelectionChanged срабатывает еще ДО того, как окно полностью загрузится.
            // Если мы вызовем LoadData() слишком рано, MedicationsListView может быть еще null, и программа вылетит.
            // Проверка IsLoaded гарантирует, что мы обновляем список только когда окно уже готово.
            if (IsLoaded)
            {
                LoadData();
            }
        }

        private void AddBtn_Click(object sender, RoutedEventArgs e)
        {
            // Вызываем наше кастомное окно ввода
            string newName = ShowInputDialog("Введите название нового лекарства:", "Добавление");

            if (string.IsNullOrWhiteSpace(newName)) return;

            var context = HospitalDataBaseEntities.GetContext();

            // Проверка на дубликаты. Приводим к нижнему регистру (ToLower), 
            // чтобы "Аспирин" и "аспирин" считались одинаковыми и не засоряли базу.
            if (context.Medications.Any(m => m.Name.ToLower() == newName.ToLower()))
            {
                MessageBox.Show("Такое лекарство уже есть в справочнике!");
                return;
            }

            context.Medications.Add(new Medications { Name = newName });
            context.SaveChanges();
            LoadData(); // Обновляем список после добавления
        }

        private void EditBtn_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            // Получаем объект лекарства, которое привязано к нажатой кнопке через Tag
            var med = button?.Tag as Medications;
            if (med == null) return;

            // Передаем текущее название как значение по умолчанию
            string newName = ShowInputDialog("Изменить название лекарства:", "Редактирование", med.Name);

            if (string.IsNullOrWhiteSpace(newName) || newName == med.Name) return;

            var context = HospitalDataBaseEntities.GetContext();
            var dbMed = context.Medications.FirstOrDefault(m => m.MedicationID == med.MedicationID);

            if (dbMed != null)
            {
                // Проверка, что новое название не занято другим лекарством
                if (context.Medications.Any(m => m.Name.ToLower() == newName.ToLower() && m.MedicationID != med.MedicationID))
                {
                    MessageBox.Show("Лекарство с таким названием уже существует!");
                    return;
                }

                dbMed.Name = newName;
                context.SaveChanges();
                LoadData();
            }
        }

        private void DeleteBtn_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var med = button?.Tag as Medications;
            if (med == null) return;

            var context = HospitalDataBaseEntities.GetContext();
                        
            // Прежде чем удалить лекарство из справочника, мы проверяем, не назначено ли оно кому-то в листах лечения.
            // Если мы его удалим, в базе возникнет "висячая ссылка" (ошибка Foreign Key), и история болезни пациента сломается.
            bool isUsed = context.TreatmentSheet.Any(t => t.MedicationID == med.MedicationID);

            if (isUsed)
            {
                MessageBox.Show("Невозможно удалить лекарство, так как оно уже назначено пациентам!\n\nСначала удалите или измените записи с этим лекарством.",
                                "Ошибка удаления", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var result = MessageBox.Show($"Вы точно хотите удалить '{med.Name}'?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result != MessageBoxResult.Yes) return;

            try
            {
                var dbMed = context.Medications.FirstOrDefault(m => m.MedicationID == med.MedicationID);
                if (dbMed != null)
                {
                    context.Medications.Remove(dbMed);
                    context.SaveChanges();
                    LoadData();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}");
            }
        }

        private void CloseBtn_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }        
        private string ShowInputDialog(string prompt, string title, string defaultValue = "")
        {
            // мы программно создаем окно, текстовое поле и кнопки прямо в коде, 
            // и применяем к ним стили (цвета, шрифты), чтобы они соответствовали дизайну программы.

            Window inputWindow = new Window
            {
                Title = title,
                Width = 350,
                Height = 160,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = this,
                ResizeMode = ResizeMode.NoResize,
                Background = new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#E8E2D2")),
                WindowStyle = WindowStyle.ToolWindow
            };

            StackPanel panel = new StackPanel { Margin = new Thickness(15) };
            panel.Children.Add(new TextBlock { Text = prompt, Margin = new Thickness(0, 0, 0, 5), FontFamily = new System.Windows.Media.FontFamily("Georgia"), Foreground = new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#5A2A33")) });

            TextBox textBox = new TextBox { Text = defaultValue, Height = 25, Margin = new Thickness(0, 0, 0, 15), VerticalContentAlignment = VerticalAlignment.Center };
            panel.Children.Add(textBox);

            StackPanel btnPanel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            Button okBtn = new Button { Content = "ОК", Width = 70, Height = 25, Margin = new Thickness(0, 0, 10, 0), IsDefault = true };
            Button cancelBtn = new Button { Content = "Отмена", Width = 70, Height = 25, IsCancel = true };

            // Обработчик нажатия ОК: закрывает окно с результатом true
            okBtn.Click += (s, e) => { inputWindow.DialogResult = true; inputWindow.Close(); };

            btnPanel.Children.Add(okBtn);
            btnPanel.Children.Add(cancelBtn);
            panel.Children.Add(btnPanel);

            inputWindow.Content = panel;
            textBox.Focus(); // Ставим курсор в текстовое поле для удобства

            if (inputWindow.ShowDialog() == true)
            {
                return textBox.Text.Trim(); // Возвращаем введенный текст без пробелов по краям
            }
            return null; // Если нажали "Отмена"
        }
    }
}