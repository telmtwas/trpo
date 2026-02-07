
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;
using Npgsql;

namespace lab_trpo
{
    public partial class Form8 : Form
    {
        private List<string> paymentTypes;

        public Form8()
        {
            InitializeComponent();
            LoadPaymentTypes();

        }

        private void LoadPaymentTypes()
        {
            comboBox1.Items.Clear();
            paymentTypes = DatabaseHelper.GetPaymentTypes();

            foreach (var type in paymentTypes)
            {
                comboBox1.Items.Add(type);
            }

            if (comboBox1.Items.Count > 0)
                comboBox1.SelectedIndex = 0;
        }

        private void button5_Click(object sender, EventArgs e)
        {
            // Возврат на форму 7
            Form7 form7 = new Form7();
            form7.Show();
            this.Hide();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            //  Проверка обязательных полей формы
            if (!ValidateForm())
                return;

            try
            {
                // Получаем данные заявителя из БД
                var applicantData = GetApplicantDataFromDB();
                if (applicantData == null)
                {
                    MessageBox.Show("Данные заявителя не найдены. Заполните данные в предыдущих формах.", "Ошибка");
                    return;
                }

                //  Проверяем, все ли данные заполнены
                if (!IsApplicantDataComplete(applicantData))
                {
                    MessageBox.Show("Не все данные заявителя заполнены. Заполните данные в предыдущих формах.", "Ошибка");
                    return;
                }

                // 3. Создаем объект с данными заявления
                var applicationData = new ApplicationData
                {

                    LastName = applicantData.LastName,
                    FirstName = applicantData.FirstName,
                    MiddleName = applicantData.MiddleName,
                    BirthDate = applicantData.BirthDate,
                    PassportSeries = applicantData.PassportSeries,
                    PassportNumber = applicantData.PassportNumber,
                    PassportIssueDate = applicantData.PassportIssueDate,
                    PassportIssuedBy = applicantData.PassportIssuedBy,
                    Phone = applicantData.Phone,
                    Email = applicantData.Email,
                    ResidenceAddress = applicantData.ResidenceAddress,
                    RegistrationAddress = applicantData.RegistrationAddress,
                    PaymentType = comboBox1.SelectedItem.ToString(),
                    BankAccount = textBox1.Text.Replace(" ", ""),
                    BankName = textBox2.Text,
                    BankBIC = textBox3.Text,
                    CreatedDate = DateTime.Now
                };

                //  4. Получаем ID заявителя из аккаунта
                int applicantId = DatabaseHelper.GetApplicantIdByAccountId(Lab_Tpro.CurrentUserId);

                if (applicantId == 0)
                {
                    MessageBox.Show("Не удалось найти данные заявителя", "Ошибка");
                    return;
                }

                // 5. Сохраняем заявление в БД (таблица applications)
                int applicationId = DatabaseHelper.SaveApplication(applicationData, applicantId);

                if (applicationId > 0)
                {
                    MessageBox.Show($"Заявление успешно создано!\nНомер заявления: {applicationId}", "Успех");

                    // Переходим на форму "Мои заявления" (Form4)
                    Form4 form4 = new Form4();
                    form4.Show();
                    this.Hide();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении заявления: {ex.Message}", "Ошибка");
            }
        }

        // метод для получения данных заявителя из БД
        private ApplicantData GetApplicantDataFromDB()
        {
            try
            {
                string query = @"
                    SELECT surname, name, patronymic, birth_date,
                           passport_series, passport_number, passport_issue_date,
                           passport_issued_by, phone, email,
                           residence_address, registration_address
                    FROM applicant 
                    WHERE account_id = @accountId";

                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@accountId", Lab_Tpro.CurrentUserId);

                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                return new ApplicantData
                                {
                                    LastName = reader["surname"].ToString(),
                                    FirstName = reader["name"].ToString(),
                                    MiddleName = reader["patronymic"].ToString(),
                                    BirthDate = reader["birth_date"] != DBNull.Value ?
                                               Convert.ToDateTime(reader["birth_date"]) : DateTime.MinValue,
                                    PassportSeries = reader["passport_series"].ToString(),
                                    PassportNumber = reader["passport_number"].ToString(),
                                    PassportIssueDate = reader["passport_issue_date"] != DBNull.Value ?
                                                       Convert.ToDateTime(reader["passport_issue_date"]) : DateTime.MinValue,
                                    PassportIssuedBy = reader["passport_issued_by"].ToString(),
                                    Phone = reader["phone"].ToString(),
                                    Email = reader["email"].ToString(),
                                    ResidenceAddress = reader["residence_address"].ToString(),
                                    RegistrationAddress = reader["registration_address"].ToString()
                                };
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных из БД: {ex.Message}", "Ошибка");
            }
            return null;
        }

        // метод для проверки полноты данных
        private bool IsApplicantDataComplete(ApplicantData data)
        {
            return !string.IsNullOrEmpty(data.LastName) &&
                   !string.IsNullOrEmpty(data.FirstName) &&
                   data.BirthDate != DateTime.MinValue &&
                   !string.IsNullOrEmpty(data.PassportSeries) &&
                   !string.IsNullOrEmpty(data.PassportNumber) &&
                   !string.IsNullOrEmpty(data.PassportIssuedBy) &&
                   !string.IsNullOrEmpty(data.Phone) &&
                   !string.IsNullOrEmpty(data.ResidenceAddress) &&
                   !string.IsNullOrEmpty(data.RegistrationAddress);
        }

        private void button2_Click(object sender, EventArgs e)
        {
            //  Проверка обязательных полей формы
            if (!ValidateForm())
                return;

            try
            {
                //  1. Получаем данные заявителя из БД
                var applicantData = GetApplicantDataFromDB();
                if (applicantData == null)
                {
                    MessageBox.Show("Данные заявителя не найдены.", "Ошибка");
                    return;
                }

                //  2. Проверяем, все ли данные заполнены
                if (!IsApplicantDataComplete(applicantData))
                {
                    MessageBox.Show("Не все данные заявителя заполнены.", "Ошибка");
                    return;
                }

                //  3. Создаем SaveFileDialog
                SaveFileDialog saveFileDialog = new SaveFileDialog
                {
                    Filter = "Текстовый файл (*.txt)|*.txt",
                    Title = "Сохранить заявление как TXT",
                    FileName = $"Заявление_{DateTime.Now:yyyyMMdd_HHmmss}.txt"
                };

                if (saveFileDialog.ShowDialog() == DialogResult.OK)
                {
                    //  4. Генерируем содержимое из данных БД
                    string content = GenerateTxtContent(applicantData);

                    //  5. Сохраняем в файл
                    File.WriteAllText(saveFileDialog.FileName, content, System.Text.Encoding.UTF8);

                    MessageBox.Show($"Файл успешно сохранен: {saveFileDialog.FileName}", "Успех");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при экспорте: {ex.Message}", "Ошибка");
            }
        }

        //  метод для генерации TXT с данными из БД
        private string GenerateTxtContent(ApplicantData applicantData)
        {
            return $@"ЗАЯВЛЕНИЕ О ВЫПЛАТЕ
{new string('=', 50)}

ЛИЧНЫЕ ДАННЫЕ:
Фамилия: {applicantData.LastName}
Имя: {applicantData.FirstName}
Отчество: {applicantData.MiddleName}
Дата рождения: {applicantData.BirthDate:dd.MM.yyyy}

ПАСПОРТНЫЕ ДАННЫЕ:
Серия: {applicantData.PassportSeries}
Номер: {applicantData.PassportNumber}
Дата выдачи: {applicantData.PassportIssueDate:dd.MM.yyyy}
Кем выдан: {applicantData.PassportIssuedBy}

КОНТАКТНАЯ ИНФОРМАЦИЯ:
Телефон: {applicantData.Phone}
Email: {applicantData.Email}
Адрес проживания: {applicantData.ResidenceAddress}
Адрес регистрации: {applicantData.RegistrationAddress}

ИНФОРМАЦИЯ О ВЫПЛАТЕ:
Тип выплаты: {comboBox1.SelectedItem}
Банковский счет: {textBox1.Text}
Название банка: {textBox2.Text}
БИК банка: {textBox3.Text}

Дата составления: {DateTime.Now:dd.MM.yyyy HH:mm:ss}
{new string('=', 50)}";
        }

        // Валидация формы 
        private bool ValidateForm()
        {
            // Проверка типа выплаты
            if (comboBox1.SelectedItem == null)
            {
                MessageBox.Show("Пожалуйста, выберите тип выплаты", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                comboBox1.Focus();
                return false;
            }

            // Проверка банковского счета (20 цифр) - textBox1
            string account = textBox1.Text.Replace(" ", "");
            if (string.IsNullOrWhiteSpace(account) || account.Length != 20 || !account.All(char.IsDigit))
            {
                MessageBox.Show("Банковский счет должен содержать ровно 20 цифр", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                textBox1.Focus();
                return false;
            }

            // Проверка названия банка - textBox2
            if (string.IsNullOrWhiteSpace(textBox2.Text))
            {
                MessageBox.Show("Пожалуйста, введите название банка", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                textBox2.Focus();
                return false;
            }

            // Проверка БИК банка (9 цифр) - textBox3
            string bik = textBox3.Text;
            if (string.IsNullOrWhiteSpace(bik) || bik.Length != 9)
            {
                MessageBox.Show("БИК банка должен содержать ровно 9 цифр", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                textBox3.Focus();
                return false;
            }

            // Дополнительная проверка, что БИК состоит только из цифр
            foreach (char c in bik)
            {
                if (!char.IsDigit(c))
                {
                    MessageBox.Show("БИК банка должен содержать только цифры", "Ошибка",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    textBox3.Focus();
                    return false;
                }
            }

            return true;
        }

        //  Форматирование банковского счета
        private void textBox1_Leave(object sender, EventArgs e)
        {
            string account = textBox1.Text.Replace(" ", "");
            if (account.Length == 20 && account.All(char.IsDigit))
            {
                textBox1.Text = $"{account.Substring(0, 4)} {account.Substring(4, 4)} {account.Substring(8, 4)} {account.Substring(12, 4)} {account.Substring(16, 4)}";
            }
        }

        //  Валидация ввода для БИК
        private void textBox3_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
            {
                e.Handled = true;
            }
        }

        // Валидация ввода для банковского счета
        private void textBox1_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar) && e.KeyChar != ' ')
            {
                e.Handled = true;
            }
        }

        //  Валидация ввода для названия банка
        private void textBox2_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !char.IsLetterOrDigit(e.KeyChar) && e.KeyChar != ' ' && e.KeyChar != '.' && e.KeyChar != ',')
            {
                e.Handled = true;
            }
        }

        //  Ограничение длины БИК
        private void textBox3_TextChanged(object sender, EventArgs e)
        {
            string bik = textBox3.Text;
            if (bik.Length > 9)
            {
                textBox3.Text = bik.Substring(0, 9);
                textBox3.SelectionStart = 9;
            }
        }
    }
}