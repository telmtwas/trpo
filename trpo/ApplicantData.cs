using System;

namespace lab_trpo
{
    public class ApplicantData
    {
        public string LastName { get; set; }
        public string FirstName { get; set; }
        public string MiddleName { get; set; }
        public DateTime BirthDate { get; set; }
        public string PassportSeries { get; set; }
        public string PassportNumber { get; set; }
        public DateTime PassportIssueDate { get; set; }
        public string PassportIssuedBy { get; set; }
        public string Phone { get; set; }
        public string Email { get; set; }
        public string ResidenceAddress { get; set; }
        public string RegistrationAddress { get; set; }

        // Конструктор по умолчанию
        public ApplicantData()
        {
        }

        // Конструктор с основными параметрами
        public ApplicantData(string lastName, string firstName, string middleName, DateTime birthDate)
        {
            LastName = lastName;
            FirstName = firstName;
            MiddleName = middleName;
            BirthDate = birthDate;
        }

        // Метод для вывода информации (опционально)
        public override string ToString()
        {
            return $"{LastName} {FirstName} {MiddleName}, дата рождения: {BirthDate:dd.MM.yyyy}";
        }
    }
}