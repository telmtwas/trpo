using System;

namespace lab_trpo
{
    public static class Lab_Tpro
    {
        // Статические свойства для хранения данных пользователя
        public static string CurrentUsername { get; set; }
        public static string CurrentUser { get; set; }
        public static int CurrentUserId { get; set; }
        public static string CurrentRole { get; set; }

        // Временные данные для заявления
        public static string TempSurname { get; set; }
        public static string TempName { get; set; }
        public static string TempPatronymic { get; set; }
        public static string TempBirthDate { get; set; }
        public static string TempPassportSeries { get; set; }
        public static string TempPassportNumber { get; set; }
        public static string TempPassportIssueDate { get; set; }
        public static string TempPassportIssuedBy { get; set; }
        public static string TempPhone { get; set; }
        public static string TempAddress { get; set; }
        public static string TempRegistrationAddress { get; set; }
        public static string TempEmail { get; set; }

        // Метод для сброса всех настроек
        public static void Reset()
        {
            CurrentUsername = null;
            CurrentUser = null;
            CurrentUserId = 0;
            CurrentRole = null;

            TempSurname = null;
            TempName = null;
            TempPatronymic = null;
            TempBirthDate = null;
            TempPassportSeries = null;
            TempPassportNumber = null;
            TempPassportIssueDate = null;
            TempPassportIssuedBy = null;
            TempPhone = null;
            TempAddress = null;
            TempRegistrationAddress = null;
            TempEmail = null;
        }
    }
}