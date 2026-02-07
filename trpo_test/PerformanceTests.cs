using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;

namespace lab_trpo.Tests
{
    [TestClass]
    public class PerformanceTests
    {
        [TestMethod]
        [Timeout(2000)] // Тест должен завершиться за 2 секунды
        public void CreateMultipleObjects_Performance()
        {
            // Проверка создания множества объектов
            var applicants = new List<ApplicantData>();
            var count = 100;

            for (int i = 0; i < count; i++)
            {
                var applicant = new ApplicantData(
                    $"Фамилия_{i}",
                    $"Имя_{i}",
                    null,
                    new DateTime(1990, 1, 1));

                applicants.Add(applicant);
            }

            Assert.AreEqual(count, applicants.Count);
        }

        [TestMethod]
        [Timeout(1500)] // Тест должен завершиться за 1.5 секунды
        public void ProcessApplicationData_Performance()
        {
            // Проверка обработки данных заявлений
            var applications = new List<ApplicationData>();
            var count = 50;

            for (int i = 0; i < count; i++)
            {
                var app = new ApplicationData
                {
                    ApplicationId = i + 1,
                    FirstName = $"Заявление_{i}",
                    Amount = i * 100,
                    Status = "На рассмотрении"
                };

                applications.Add(app);
            }

            // Простая проверка агрегации
            int total = 0;
            foreach (var app in applications)
            {
                total += app.ApplicationId;
            }

            Assert.AreEqual(count, applications.Count);
            Assert.IsTrue(total > 0);
        }

        [TestMethod]
        [Timeout(3000)] // Тест должен завершиться за 3 секунды
        public void MixedOperations_Performance()
        {
            // Комплексная проверка производительности
            var applicants = new List<ApplicantData>();
            var applications = new List<ApplicationData>();
            var count = 30;

            for (int i = 0; i < count; i++)
            {
                // Создаем заявителя
                var applicant = new ApplicantData(
                    $"User_{i}",
                    $"Name_{i}",
                    null,
                    DateTime.Now.AddYears(-30));
                applicants.Add(applicant);

                // Создаем заявление
                var application = new ApplicationData
                {
                    LastName = applicant.LastName,
                    FirstName = applicant.FirstName,
                    Amount = 5000
                };
                applications.Add(application);
            }

            Assert.AreEqual(count, applicants.Count);
            Assert.AreEqual(count, applications.Count);
        }
    }
}