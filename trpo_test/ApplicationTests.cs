using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;

namespace lab_trpo.Tests
{
    [TestClass]
    public class ApplicationTests
    {
        [TestMethod]
        public void ApplicantData_CreateWithConstructor_PropertiesSet()
        {
            // Проверка конструктора ApplicantData
            var applicant = new ApplicantData(
                "Иванов",
                "Иван",
                "Иванович",
                new DateTime(1990, 1, 1));

            Assert.AreEqual("Иванов", applicant.LastName);
            Assert.AreEqual("Иван", applicant.FirstName);
            Assert.AreEqual("Иванович", applicant.MiddleName);
            Assert.AreEqual(new DateTime(1990, 1, 1), applicant.BirthDate);
        }

        [TestMethod]
        public void ApplicantData_ToString_ReturnsFormattedString()
        {
            // Проверка форматирования строки
            var applicant = new ApplicantData("Петров", "Петр", "Петрович", new DateTime(1985, 5, 15));

            var result = applicant.ToString();
            var expected = "Петров Петр Петрович, дата рождения: 15.05.1985";

            Assert.AreEqual(expected, result);
        }

        [TestMethod]
        public void AppSettings_Reset_ClearsAllSettings()
        {
            // Проверка очистки настроек
            AppSettings.CurrentUsername = "testuser";
            AppSettings.CurrentUserId = 123;
            AppSettings.TempSurname = "Иванов";

            AppSettings.Reset();

            Assert.IsNull(AppSettings.CurrentUsername);
            Assert.AreEqual(0, AppSettings.CurrentUserId);
            Assert.IsNull(AppSettings.TempSurname);
        }

        [TestMethod]
        public void Lab_Tpro_StaticProperties_WorkCorrectly()
        {
            // Проверка работы статических свойств
            Lab_Tpro.CurrentUsername = "testuser2";
            Lab_Tpro.CurrentUserId = 456;
            Lab_Tpro.TempEmail = "test@example.com";

            Assert.AreEqual("testuser2", Lab_Tpro.CurrentUsername);
            Assert.AreEqual(456, Lab_Tpro.CurrentUserId);
            Assert.AreEqual("test@example.com", Lab_Tpro.TempEmail);
        }

        [TestMethod]
        public void ApplicationData_DefaultValues_SetCorrectly()
        {
            // Проверка значений по умолчанию
            var appData = new ApplicationData();

            Assert.AreEqual("На рассмотрении", appData.Status);
            Assert.AreEqual(0, appData.Amount);
            Assert.IsNotNull(appData);
        }
    }
}
