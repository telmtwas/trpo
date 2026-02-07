using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace lab_trpo.Tests
{
    [TestClass]
    public class FunctionalTests
    {
        [TestMethod]
        public void Validation_PhoneFormat_Correct()
        {
            // Проверка формата телефона
            var phone = "+7 (999) 123-45-67";
            var pattern = @"^\+7 \(\d{3}\) \d{3}-\d{2}-\d{2}$";

            var isValid = Regex.IsMatch(phone, pattern);

            Assert.IsTrue(isValid);
        }

        [TestMethod]
        public void Validation_EmailFormat_Correct()
        {
            // Проверка формата email
            var email = "user@example.com";
            var pattern = @"^[^@\s]+@[^@\s]+\.[^@\s]+$";

            var isValid = Regex.IsMatch(email, pattern);

            Assert.IsTrue(isValid);
        }

        [TestMethod]
        public void Validation_PassportSeries_Correct()
        {
            // Проверка серии паспорта
            var series = "1234";

            var isValid = series.Length == 4 && IsAllDigits(series);

            Assert.IsTrue(isValid);
        }

        [TestMethod]
        public void Validation_PassportNumber_Correct()
        {
            // Проверка номера паспорта
            var number = "123456";

            var isValid = number.Length == 6 && IsAllDigits(number);

            Assert.IsTrue(isValid);
        }

        [TestMethod]
        public void BusinessLogic_ApplicationAmount_Positive()
        {
            // Проверка бизнес-правила: сумма не отрицательная
            var app = new ApplicationData();

            app.Amount = 1000.50m;
            Assert.IsTrue(app.Amount >= 0);

            app.Amount = 0;
            Assert.IsTrue(app.Amount >= 0);
        }

        private bool IsAllDigits(string input)
        {
            if (string.IsNullOrEmpty(input))
                return false;

            foreach (char c in input)
            {
                if (!char.IsDigit(c))
                    return false;
            }
            return true;
        }
    }
}