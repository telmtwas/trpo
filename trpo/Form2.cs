using System;
using System.Windows.Forms;
using Npgsql;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace lab_trpo
{
    public partial class Form2 : Form
    {
        public Form2()
        {
            InitializeComponent();
        }

        // Кнопка "Зарегистрироваться"
        private void button1_Click(object sender, EventArgs e)
        {
            // textBox1 - Фамилия
            // textBox2 - Имя  
            // textBox3 - Отчество
            // textBox4 - Логин
            // textBox5 - Пароль

            if (string.IsNullOrEmpty(textBox1.Text) ||
                string.IsNullOrEmpty(textBox2.Text) ||
                string.IsNullOrEmpty(textBox4.Text) ||
                string.IsNullOrEmpty(textBox5.Text))
            {
                MessageBox.Show("Заполните обязательные поля: Фамилия, Имя, Логин, Пароль!");
                return;
            }

            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();

                    // 1. Проверяем, не занят ли логин
                    string checkQuery = "SELECT COUNT(*) FROM account WHERE username = @username";
                    using (var checkCmd = new NpgsqlCommand(checkQuery, conn))
                    {
                        checkCmd.Parameters.AddWithValue("@username", textBox4.Text.Trim().ToLower());
                        int userCount = Convert.ToInt32(checkCmd.ExecuteScalar());

                        if (userCount > 0)
                        {
                            MessageBox.Show("Этот логин уже занят! Выберите другой.");
                            textBox4.Focus();
                            return;
                        }
                    }

                    // 2. Создаем email
                    string email = textBox4.Text.Trim().ToLower() + "@example.com";

                    // 3. Добавляем в account
                    string accountQuery = @"
                INSERT INTO account (account_role_id, username, email_address, password) 
                VALUES (1, @username, @email, @password) 
                RETURNING account_id";

                    int accountId;
                    using (var accountCmd = new NpgsqlCommand(accountQuery, conn))
                    {
                        accountCmd.Parameters.AddWithValue("@username", textBox4.Text.Trim().ToLower());
                        accountCmd.Parameters.AddWithValue("@email", email);
                        accountCmd.Parameters.AddWithValue("@password", textBox5.Text);

                        accountId = Convert.ToInt32(accountCmd.ExecuteScalar());
                    }

                    // 4. Добавляем в applicant 
                    string applicantQuery = @"
                INSERT INTO applicant (
                    account_id,
                    surname,
                    name,
                    patronymic
                ) VALUES (
                    @account_id,
                    @surname,
                    @name,
                    @patronymic
                )";

                    using (var applicantCmd = new NpgsqlCommand(applicantQuery, conn))
                    {
                        applicantCmd.Parameters.AddWithValue("@account_id", accountId);
                        applicantCmd.Parameters.AddWithValue("@surname", textBox1.Text.Trim());
                        applicantCmd.Parameters.AddWithValue("@name", textBox2.Text.Trim());
                        applicantCmd.Parameters.AddWithValue("@patronymic",
                            string.IsNullOrEmpty(textBox3.Text) ? DBNull.Value : (object)textBox3.Text.Trim());

                        int rowsAffected = applicantCmd.ExecuteNonQuery();

                        MessageBox.Show($" Регистрация успешна!\n\n" +
                                      $"ID пользователя: {accountId}\n" +
                                      $"Логин: {textBox4.Text}\n" +
                                      $"ФИО: {textBox1.Text} {textBox2.Text} {textBox3.Text}\n" +
                                      $"Добавлено записей: {rowsAffected}");
                    }

                    // 5. Закрываем форму регистрации и открываем форму входа
                    this.Close();
                    Form1 loginForm = new Form1();
                    loginForm.Show();
                }
            }
            catch (PostgresException ex)
            {
                // Обработка конкретных ошибок PostgreSQL
                switch (ex.SqlState)
                {
                    case "23505": // UNIQUE violation
                        MessageBox.Show($"Ошибка: нарушение уникальности.\n{ex.MessageText}");
                        break;
                    case "23503": // FOREIGN KEY violation
                        MessageBox.Show($"Ошибка внешнего ключа.\n{ex.MessageText}");
                        break;
                    case "23502": // NOT NULL violation
                        MessageBox.Show($"Ошибка: обязательное поле не заполнено.\n{ex.MessageText}");
                        break;
                    default:
                        MessageBox.Show($"Ошибка БД ({ex.SqlState}):\n{ex.MessageText}");
                        break;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"❌ Неожиданная ошибка:\n{ex.Message}");
            }
        }
    }
}