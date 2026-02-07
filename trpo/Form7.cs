using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using Npgsql;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace lab_trpo
{
    public partial class Form7 : Form
    {
        public Form7()
        {
            InitializeComponent();

            // Проверка авторизации
            if (Lab_Tpro.CurrentUserId <= 0)
            {
                MessageBox.Show("Вы не авторизованы. Пожалуйста, войдите в систему.",
                    "Ошибка авторизации", MessageBoxButtons.OK, MessageBoxIcon.Error);

                // Вернуться на форму входа
                Form1 loginForm = new Form1();
                loginForm.Show();
                this.Hide();
                return;
            }

            // загружаем сохраненные данные при открытии
            LoadExistingData();
        }

        // метод для загрузки существующих данных из БД
        private void LoadExistingData()
        {
            try
            {
                string query = @"
                    SELECT phone, email, residence_address, registration_address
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
                                string phone = reader["phone"].ToString();
                                if (!string.IsNullOrEmpty(phone) && phone != "+79000000000")
                                    textBox1.Text = phone;

                                string email = reader["email"].ToString();
                                if (!string.IsNullOrEmpty(email) && email != "")
                                    textBox2.Text = email;

                                string address = reader["residence_address"].ToString();
                                if (!string.IsNullOrEmpty(address) && address != "Не указан")
                                    textBox3.Text = address;

                                string regAddress = reader["registration_address"].ToString();
                                if (!string.IsNullOrEmpty(regAddress) && regAddress != "Не указан")
                                    textBox4.Text = regAddress;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка загрузки данных: {ex.Message}");
            }
        }

        private void button5_Click(object sender, EventArgs e)
        {
            //Возврат на форму 5
            Form5 form5 = new Form5();
            form5.Show();
            this.Hide();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            // Проверка обязательных полей
            if (!ValidateForm())
                return;

            // Сохраняем данные в Lab_Tpro
            Lab_Tpro.TempPhone = textBox1.Text;
            Lab_Tpro.TempAddress = textBox3.Text;
            Lab_Tpro.TempRegistrationAddress = textBox4.Text;
            Lab_Tpro.TempEmail = textBox2.Text;

            // Сохраняем данные в БД
            if (UpdateApplicantContactData())
            {
                // сообщение об успешном сохранении
                MessageBox.Show("Контактные данные успешно сохранены! Заполните информацию о выплате далее.", "Успех",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);

                // Переход на форму 8
                Form8 form8 = new Form8();
                form8.Show();
                this.Hide();
            }
        }

        //метод для обновления контактных данных в БД
        private bool UpdateApplicantContactData()
        {
            try
            {
                string updateQuery = @"
                    UPDATE applicant SET
                        phone = @phone,
                        email = @email,
                        residence_address = @residence_address,
                        registration_address = @registration_address
                    WHERE account_id = @account_id";

                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(updateQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@account_id", Lab_Tpro.CurrentUserId);
                        cmd.Parameters.AddWithValue("@phone", textBox1.Text.Trim());
                        cmd.Parameters.AddWithValue("@email",
                            string.IsNullOrEmpty(textBox2.Text) ? DBNull.Value : (object)textBox2.Text.Trim());
                        cmd.Parameters.AddWithValue("@residence_address", textBox3.Text.Trim());
                        cmd.Parameters.AddWithValue("@registration_address", textBox4.Text.Trim());

                        int rowsAffected = cmd.ExecuteNonQuery();

                        if (rowsAffected == 0)
                        {
                            // Если записи нет, создаем ее с данными из Form5
                            return CreateFullApplicantRecord(conn);
                        }

                        return true;
                    }
                }
            }
            catch (NpgsqlException ex)
            {
                // Проверяем код ошибки PostgreSQL (ошибка внешнего ключа 23503)
                if (ex.ErrorCode == 23503 || ex.Message.Contains("23503") || ex.Message.Contains("foreign key"))
                {
                    MessageBox.Show($"Ошибка: Указанный ID пользователя ({Lab_Tpro.CurrentUserId}) не существует в системе. Пожалуйста, войдите в систему.",
                        "Ошибка авторизации", MessageBoxButtons.OK, MessageBoxIcon.Error);

                    // Переход на форму входа
                    Form1 loginForm = new Form1();
                    loginForm.Show();
                    this.Hide();

                    return false;
                }
                else
                {
                    MessageBox.Show($"Ошибка сохранения в БД: {ex.Message}", "Ошибка",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return false;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        // метод для создания полной записи если ее нет
        private bool CreateFullApplicantRecord(NpgsqlConnection conn)
        {
            try
            {
                // Сначала проверяем, существует ли пользователь с таким account_id
                string checkUserQuery = "SELECT COUNT(*) FROM account WHERE account_id = @account_id";
                using (var checkCmd = new NpgsqlCommand(checkUserQuery, conn))
                {
                    checkCmd.Parameters.AddWithValue("@account_id", Lab_Tpro.CurrentUserId);
                    var userCount = Convert.ToInt64(checkCmd.ExecuteScalar());

                    if (userCount == 0)
                    {
                        MessageBox.Show($"Ошибка: Пользователь с ID {Lab_Tpro.CurrentUserId} не найден. Пожалуйста, войдите снова.",
                            "Ошибка пользователя", MessageBoxButtons.OK, MessageBoxIcon.Error);

                        // Переход на форму входа
                        Form1 loginForm = new Form1();
                        loginForm.Show();
                        this.Hide();

                        return false;
                    }
                }

                // Проверяем, есть ли уже данные из Form5
                bool hasForm5Data = !string.IsNullOrEmpty(Lab_Tpro.TempSurname) &&
                                    !string.IsNullOrEmpty(Lab_Tpro.TempName);

                string insertQuery;

                if (hasForm5Data)
                {
                    // Используем данные из Form5
                    insertQuery = @"
                        INSERT INTO applicant (
                            account_id, surname, name, patronymic, birth_date,
                            passport_series, passport_number, passport_issue_date,
                            passport_issued_by, phone, email, 
                            residence_address, registration_address
                        ) VALUES (
                            @account_id, 
                            COALESCE(@surname, 'Не указано'), 
                            COALESCE(@name, 'Не указано'), 
                            @patronymic, 
                            COALESCE(@birth_date, NOW() - INTERVAL '30 years'),
                            COALESCE(@passport_series, '0000'), 
                            COALESCE(@passport_number, '000000'), 
                            COALESCE(@passport_issue_date, NOW() - INTERVAL '10 years'),
                            COALESCE(@passport_issued_by, 'Не указано'), 
                            @phone, 
                            @email, 
                            @residence_address, 
                            @registration_address
                        )";
                }
                else
                {
                    // Создаем минимальную запись
                    insertQuery = @"
                        INSERT INTO applicant (
                            account_id, surname, name, phone, email, 
                            residence_address, registration_address
                        ) VALUES (
                            @account_id, 
                            'Не указано', 
                            'Не указано', 
                            @phone, 
                            @email, 
                            @residence_address, 
                            @registration_address
                        )";
                }

                using (var cmd = new NpgsqlCommand(insertQuery, conn))
                {
                    cmd.Parameters.AddWithValue("@account_id", Lab_Tpro.CurrentUserId);

                    if (hasForm5Data)
                    {
                        // Данные из Lab_Tpro (из Form5)
                        cmd.Parameters.AddWithValue("@surname",
                            string.IsNullOrEmpty(Lab_Tpro.TempSurname) ? DBNull.Value : (object)Lab_Tpro.TempSurname);
                        cmd.Parameters.AddWithValue("@name",
                            string.IsNullOrEmpty(Lab_Tpro.TempName) ? DBNull.Value : (object)Lab_Tpro.TempName);
                        cmd.Parameters.AddWithValue("@patronymic",
                            string.IsNullOrEmpty(Lab_Tpro.TempPatronymic) ? DBNull.Value : (object)Lab_Tpro.TempPatronymic);

                        // Обработка дат с проверкой на null и корректный формат
                        if (!string.IsNullOrEmpty(Lab_Tpro.TempBirthDate) && DateTime.TryParse(Lab_Tpro.TempBirthDate, out DateTime tempBirthDate))
                            cmd.Parameters.AddWithValue("@birth_date", tempBirthDate);
                        else
                            cmd.Parameters.AddWithValue("@birth_date", DBNull.Value);

                        cmd.Parameters.AddWithValue("@passport_series",
                            string.IsNullOrEmpty(Lab_Tpro.TempPassportSeries) ? DBNull.Value : (object)Lab_Tpro.TempPassportSeries);
                        cmd.Parameters.AddWithValue("@passport_number",
                            string.IsNullOrEmpty(Lab_Tpro.TempPassportNumber) ? DBNull.Value : (object)Lab_Tpro.TempPassportNumber);

                        if (!string.IsNullOrEmpty(Lab_Tpro.TempPassportIssueDate) && DateTime.TryParse(Lab_Tpro.TempPassportIssueDate, out DateTime tempPassportIssueDate))
                            cmd.Parameters.AddWithValue("@passport_issue_date", tempPassportIssueDate);
                        else
                            cmd.Parameters.AddWithValue("@passport_issue_date", DBNull.Value);

                        cmd.Parameters.AddWithValue("@passport_issued_by",
                            string.IsNullOrEmpty(Lab_Tpro.TempPassportIssuedBy) ? DBNull.Value : (object)Lab_Tpro.TempPassportIssuedBy);
                    }

                    // Данные из текущей формы
                    cmd.Parameters.AddWithValue("@phone", textBox1.Text.Trim());
                    cmd.Parameters.AddWithValue("@email",
                        string.IsNullOrEmpty(textBox2.Text) ? DBNull.Value : (object)textBox2.Text.Trim());
                    cmd.Parameters.AddWithValue("@residence_address", textBox3.Text.Trim());
                    cmd.Parameters.AddWithValue("@registration_address", textBox4.Text.Trim());

                    int rowsAffected = cmd.ExecuteNonQuery();
                    return rowsAffected > 0;
                }
            }
            catch (NpgsqlException ex)
            {
                // Проверяем код ошибки PostgreSQL (ошибка внешнего ключа 23503)
                if (ex.ErrorCode == 23503 || ex.Message.Contains("23503") || ex.Message.Contains("foreign key"))
                {
                    MessageBox.Show($"Ошибка: Указанный ID пользователя не существует в системе. Пожалуйста, войдите снова.",
                        "Ошибка внешнего ключа", MessageBoxButtons.OK, MessageBoxIcon.Error);

                    // Переход на форму входа
                    Form1 loginForm = new Form1();
                    loginForm.Show();
                    this.Hide();

                    return false;
                }
                else
                {
                    MessageBox.Show($"Ошибка создания записи: {ex.Message}", "Ошибка",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return false;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        // Валидация формы
        private bool ValidateForm()
        {
            // Проверка телефона
            if (string.IsNullOrWhiteSpace(textBox1.Text))
            {
                MessageBox.Show("Пожалуйста, введите телефон", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                textBox1.Focus();
                return false;
            }

            // Простая проверка формата телефона
            string phonePattern = @"^\+7 \(\d{3}\) \d{3}-\d{2}-\d{2}$";
            if (!Regex.IsMatch(textBox1.Text, phonePattern))
            {
                MessageBox.Show("Телефон должен быть в формате: +7 (XXX) XXX-XX-XX", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                textBox1.Focus();
                return false;
            }

            // Проверка адреса проживания
            if (string.IsNullOrWhiteSpace(textBox3.Text))
            {
                MessageBox.Show("Пожалуйста, введите адрес проживания", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                textBox3.Focus();
                return false;
            }

            // Проверка адреса регистрации
            if (string.IsNullOrWhiteSpace(textBox4.Text))
            {
                MessageBox.Show("Пожалуйста, введите адрес регистрации", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                textBox4.Focus();
                return false;
            }

            // Проверка email (если указан)
            if (!string.IsNullOrWhiteSpace(textBox2.Text))
            {
                string emailPattern = @"^[^@\s]+@[^@\s]+\.[^@\s]+$";
                if (!Regex.IsMatch(textBox2.Text, emailPattern))
                {
                    MessageBox.Show("Пожалуйста, введите корректный email", "Ошибка",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    textBox2.Focus();
                    return false;
                }
            }

            return true;
        }

        // Форматирование телефона при уходе с поля
        private void textBox1_Leave(object sender, EventArgs e)
        {
            string phone = textBox1.Text.Replace(" ", "").Replace("(", "").Replace(")", "").Replace("-", "");

            if (phone.Length >= 11)
            {
                phone = phone.Substring(phone.Length - 10);
                textBox1.Text = $"+7 ({phone.Substring(0, 3)}) {phone.Substring(3, 3)}-{phone.Substring(6, 2)}-{phone.Substring(8, 2)}";
            }
        }

        // Очистка placeholder при входе в поле
        private void textBox1_Enter(object sender, EventArgs e)
        {
            if (textBox1.Text == "+7 (___) ___-__-__")
            {
                textBox1.Text = "";
                textBox1.ForeColor = System.Drawing.Color.Black;
            }
        }

        //Загрузка формы
        private void Form7_Load(object sender, EventArgs e)
        {
            // Автозаполнение телефона только если поле пустое
            if (string.IsNullOrEmpty(textBox1.Text))
            {
                textBox1.Text = "+7 (___) ___-__-__";
                textBox1.ForeColor = System.Drawing.Color.Gray;
            }
        }

        private void textBox1_Enter_1(object sender, EventArgs e)
        {
            if (textBox1.Text == "+7 (000) 000-00-00")
            {
                textBox1.Text = "";
                textBox1.ForeColor = SystemColors.WindowText;
            }
        }

        private void textBox1_Leave_1(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(textBox1.Text))
            {
                textBox1.Text = "+7 (000) 000-00-00";
                textBox1.ForeColor = Color.Gray;
            }
        }
    }
}