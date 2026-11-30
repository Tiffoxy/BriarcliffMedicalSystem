using System;

namespace WpfApp1
{
    public class PatientService
    {
        public static bool ValidatePatientData(Patients patient)
        {
            if (patient == null)
            {
                throw new ArgumentNullException(nameof(patient), "Пациент не может быть null.");
            }

            if (patient.PatientID <= 0)
            {
                throw new ArgumentException("PatientID должен быть больше 0.");
            }

            

            if (string.IsNullOrEmpty(patient.LastName) || patient.LastName.Trim().Length == 0)
            {
                throw new ArgumentException("Фамилия не может быть пустой.");
            }

            if (string.IsNullOrEmpty(patient.FirstName) || patient.FirstName.Trim().Length == 0)
            {
                throw new ArgumentException("Имя не может быть пустым.");
            }

            if (patient.Patronymic != null && patient.Patronymic.Trim().Length == 0)
            {
                throw new ArgumentException("Отчество не может состоять только из пробелов.");
            }

            if (string.IsNullOrEmpty(patient.Gender) || (patient.Gender != "М" && patient.Gender != "Ж"))
            {
                throw new ArgumentException("Пол должен быть указан как 'М' или 'Ж'.");
            }

            if (string.IsNullOrEmpty(patient.City) || patient.City.Trim().Length == 0)
            {
                throw new ArgumentException("Город должен быть указан.");
            }

            if (string.IsNullOrEmpty(patient.Address) || patient.Address.Trim().Length == 0)
            {
                throw new ArgumentException("Адрес должен быть указан.");
            }

            return true;
        }
    }
}
