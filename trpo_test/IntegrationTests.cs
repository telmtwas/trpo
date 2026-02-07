using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;

namespace lab_trpo.Tests
{
    [TestClass]
    public class IntegrationTests
    {
        [TestMethod]
        public void ApplicantAndApplication_DataCompatibility()
        {
            // Проверка совместимости данных между классами
            var applicant = new ApplicantData
            {
                LastName = "Сидоров",
                FirstName = "Сидор",
                Phone = "+79998887766"
            };

            var application = new ApplicationData
            {
                LastName = applicant.LastName,
                FirstName = applicant.FirstName,
                Phone = applicant.Phone,
                PaymentType = "Социальная помощь"
            };

            Assert.AreEqual(applicant.LastName, application.LastName);
            Assert.AreEqual(applicant.FirstName, application.FirstName);
            Assert.AreEqual(applicant.Phone, application.Phone);
            Assert.IsNotNull(application.PaymentType);
        }

        [TestMethod]
        public void AppSettingsAndLabTpro_Synchronization()
        {
            // Проверка синхронизации между статическими классами
            AppSettings.CurrentUsername = "integration_user";
            AppSettings.CurrentUserId = 789;

            Lab_Tpro.CurrentUsername = AppSettings.CurrentUsername;
            Lab_Tpro.CurrentUserId = AppSettings.CurrentUserId;

            Assert.AreEqual(AppSettings.CurrentUsername, Lab_Tpro.CurrentUsername);
            Assert.AreEqual(AppSettings.CurrentUserId, Lab_Tpro.CurrentUserId);
        }

        [TestMethod]
        public void DataClasses_PropertyAssignment_Works()
        {
            // Проверка присвоения и чтения свойств
            var applicant = new ApplicantData();
            var application = new ApplicationData();

            applicant.LastName = "ТестоваяФамилия";
            application.LastName = applicant.LastName;

            applicant.Phone = "+7 (999) 111-22-33";
            application.Phone = applicant.Phone;

            Assert.AreEqual("ТестоваяФамилия", application.LastName);
            Assert.AreEqual("+7 (999) 111-22-33", application.Phone);
        }
    }
}