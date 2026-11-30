using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using iTextSharp.text;
using iTextSharp.text.pdf;
using System.IO;
using System.Collections.Generic;

namespace WpfApp1
{
    public partial class AnalyticsPage : Page
    {
        public AnalyticsPage()
        {
            InitializeComponent();

            // По умолчанию ставим текущий месяц
            DPStart.SelectedDate = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
            DPEnd.SelectedDate = DateTime.Now;

            LoadData(); // Загружаем сразу
        }

        private void SearchBtn_Click(object sender, RoutedEventArgs e)
        {
            LoadData();
        }

        private void LoadData()
        {
            if (DPStart.SelectedDate == null || DPEnd.SelectedDate == null)
            {
                MessageBox.Show("Выберите период.");
                return;
            }

            var start = DPStart.SelectedDate.Value;
            var end = DPEnd.SelectedDate.Value;

            if (start > end)
            {
                MessageBox.Show("Дата начала не может быть позже даты окончания.");
                return;
            }

            var context = HospitalDataBaseEntities.GetContext();

            // Ищем истории болезни за период
            var history = context.MedicalHistory
                .Include("Patients")
                .Include("Doctors")
                .Where(h => h.IllnessDate >= start && h.IllnessDate <= end)
                .OrderBy(h => h.IllnessDate)
                .ToList();

            AnalyticsListView.ItemsSource = history;

            // Расчёт статистики по поступлениям
            TotalCountTB.Text = history.Count.ToString();

            MaleCountTB.Text = history.Count(h => h.Patients != null && (h.Patients.Gender == "М" || h.Patients.Gender == "Мужской")).ToString();

            FemaleCountTB.Text = history.Count(h => h.Patients != null && (h.Patients.Gender == "Ж" || h.Patients.Gender == "Женский")).ToString();

            // Ищем самый частый диагноз (группируем по названию, сортируем по убыванию и берем первый)
            var topDiagnosis = history
                .Where(h => !string.IsNullOrEmpty(h.Diagnosis))
                .GroupBy(h => h.Diagnosis)
                .OrderByDescending(g => g.Count())
                .FirstOrDefault();

            if (topDiagnosis != null)
            {
                TopDiagnosisTB.Text = $"{topDiagnosis.Key} ({topDiagnosis.Count()} чел.)";
            }
            else
            {
                TopDiagnosisTB.Text = "—";
            }
        }

        //экспорт в пдф
        private void ExportPdfBtn_Click(object sender, RoutedEventArgs e)
        {
            var historyData = AnalyticsListView.ItemsSource as List<MedicalHistory>;

            if (historyData == null || historyData.Count == 0)
            {
                MessageBox.Show("Нет данных для экспорта. Сначала найдите записи за период.");
                return;
            }

            var saveFileDialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "PDF files (*.pdf)|*.pdf",
                FileName = $"Отчет_по_поступлениям_{DateTime.Now:dd_MM_yyyy}.pdf"
            };

            if (saveFileDialog.ShowDialog() != true)
                return;

            try
            {
                string fontPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "arial.ttf");
                BaseFont baseFont = BaseFont.CreateFont(fontPath, BaseFont.IDENTITY_H, BaseFont.EMBEDDED);

                Font titleFont = new Font(baseFont, 18, Font.BOLD, new BaseColor(44, 42, 39));
                Font headerFont = new Font(baseFont, 12, Font.BOLD, new BaseColor(140, 43, 52));
                Font textFont = new Font(baseFont, 11, Font.NORMAL, BaseColor.BLACK);

                Document document = new Document(PageSize.A4, 30f, 30f, 30f, 30f);
                PdfWriter.GetInstance(document, new FileStream(saveFileDialog.FileName, FileMode.Create));
                document.Open();

                Paragraph title = new Paragraph("АРХИВ ПОСТУПЛЕНИЙ БОЛЬНИЦЫ БРАЙАРКЛИФФ\n", titleFont);
                title.Alignment = Element.ALIGN_CENTER;
                document.Add(title);

                Paragraph period = new Paragraph($"Период: с {DPStart.SelectedDate:dd.MM.yyyy} по {DPEnd.SelectedDate:dd.MM.yyyy}\n", textFont);
                period.Alignment = Element.ALIGN_CENTER;
                document.Add(period);
                document.Add(new Paragraph("\n"));

                PdfPTable table = new PdfPTable(3);
                table.WidthPercentage = 100;
                table.SetWidths(new float[] { 3f, 4f, 3f });

                table.AddCell(new PdfPCell(new Phrase("ПАЦИЕНТ", headerFont)) { BackgroundColor = new BaseColor(232, 226, 210), Padding = 5 });
                table.AddCell(new PdfPCell(new Phrase("ДИАГНОЗ", headerFont)) { BackgroundColor = new BaseColor(232, 226, 210), Padding = 5 });
                table.AddCell(new PdfPCell(new Phrase("ДАТА ПОСТУПЛЕНИЯ", headerFont)) { BackgroundColor = new BaseColor(232, 226, 210), Padding = 5 });

                foreach (var item in historyData)
                {
                    string patientName = $"{item.Patients?.LastName} {item.Patients?.FirstName}";
                    string diagnosis = item.Diagnosis;
                    string date = item.IllnessDate.ToString("dd.MM.yyyy");

                    table.AddCell(new PdfPCell(new Phrase(patientName, textFont)) { Padding = 5 });
                    table.AddCell(new PdfPCell(new Phrase(diagnosis, textFont)) { Padding = 5 });
                    table.AddCell(new PdfPCell(new Phrase(date, textFont)) { Padding = 5 });
                }

                document.Add(table);
                document.Close();

                MessageBox.Show($"Отчет успешно сохранен!\nПуть: {saveFileDialog.FileName}", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                System.Diagnostics.Process.Start(saveFileDialog.FileName);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при создании PDF: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}