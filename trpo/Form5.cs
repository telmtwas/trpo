using System;
using System.Windows.Forms;
using Npgsql;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace lab_trpo
{
    public partial class Form5 : Form
    {
        public Form5()
        {
            InitializeComponent();
            InitializeDatePickers();

            // Проверяем авторизацию
            if (Lab_Tpro.CurrentUserId <= 0)
            {
                MessageBox.Show("Вы не авторизованы. Пожалуйста, войдите в систему.",
                    "Ошибка авторизации", MessageBoxButtons.OK, MessageBoxIcon.Error);

                Form1 loginForm = new Form1();
                loginForm.Show();
                this.Hide();
                return;
            }

            LoadExistingData();
        }

        private void InitializeDatePickers()
        {
            dateTimePicker1.Format = DateTimePickerFormat.Short;
            dateTimePicker2.Format = DateTimePickerFormat.Short;
            dateTimePicker1.Value = DateTime.Now.AddYears(-30);
            dateTimePicker2.Value = DateTime.Now.AddYears(-5);
        }

        private void LoadExistingData()
        {
            try
            {
                string query = @"
                    SELECT surname, name, patronymic, birth_date,
                           passport_series, passport_number, passport_issue_date,
                           passport_issued_by
                    FROM applicant 
                    WHERE account_id = @accountId";

                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(query, conn))
                    {
                        // Используем CurrentUserId (ID пользователя, а не роли)
                        cmd.Parameters.AddWithValue("@accountId", Lab_Tpro.CurrentUserId);

                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                // Заполняем поля
                                textBox1.Text = reader["surname"].ToString();
                                textBox2.Text = reader["name"].ToString();
                                textBox3.Text = reader["patronymic"].ToString();

                                if (reader["birth_date"] != DBNull.Value)
                                    dateTimePicker1.Value = Convert.ToDateTime(reader["birth_date"]);

                                textBox4.Text = reader["passport_series"].ToString();
                                textBox5.Text = reader["passport_number"].ToString();

                                if (reader["passport_issue_date"] != DBNull.Value)
                                    dateTimePicker2.Value = Convert.ToDateTime(reader["passport_issue_date"]);

                                textBox6.Text = reader["passport_issued_by"].ToString();
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // Просто игнорируем ошибку загрузки (если данных еще нет)
                Console.WriteLine($"Загрузка данных: {ex.Message}");
            }
        }

        private void button5_Click(object sender, EventArgs e)
        {
            // Возврат в главное меню
            Form3 form3 = new Form3();
            form3.Show();
            this.Hide();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            // Проверка обязательных полей
            if (!ValidateForm())
                return;

            // Сохраняем данные в Lab_Tpro для передачи в Form7
            Lab_Tpro.TempSurname = textBox1.Text.Trim();
            Lab_Tpro.TempName = textBox2.Text.Trim();
            Lab_Tpro.TempPatronymic = textBox3.Text.Trim();
            Lab_Tpro.TempBirthDate = dateTimePicker1.Value.ToString("yyyy-MM-dd");
            Lab_Tpro.TempPassportSeries = textBox4.Text.Trim();
            Lab_Tpro.TempPassportNumber = textBox5.Text.Trim();
            Lab_Tpro.TempPassportIssueDate = dateTimePicker2.Value.ToString("yyyy-MM-dd");
            Lab_Tpro.TempPassportIssuedBy = textBox6.Text.Trim();

            // Сохраняем данные в БД
            if (SaveOrUpdateApplicantData())
            {
                MessageBox.Show("Данные успешно сохранены!", "Успех",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);

                // Переход на форму 7
                Form7 form7 = new Form7();
                form7.Show();
                this.Hide();
            }
        }

        private bool SaveOrUpdateApplicantData()
        {
            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();

                    // Проверяем есть ли уже запись
                    string checkQuery = "SELECT COUNT(*) FROM applicant WHERE account_id = @accountId";
                    bool recordExists;

                    using (var checkCmd = new NpgsqlCommand(checkQuery, conn))
                    {
                        checkCmd.Parameters.AddWithValue("@accountId", Lab_Tpro.CurrentUserId);
                        recordExists = Convert.ToInt32(checkCmd.ExecuteScalar()) > 0;
                    }

                    if (recordExists)
                    {
                        // ОБНОВЛЯЕМ существующую запись
                        return UpdateApplicantData(conn);
                    }
                    else
                    {
                        // СОЗДАЕМ новую запись
                        return CreateApplicantData(conn);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка сохранения: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        private bool UpdateApplicantData(NpgsqlConnection conn)
        {
            string updateQuery = @"
                UPDATE applicant SET
                    surname = @surname,
                    name = @name,
                    patronymic = @patronymic,
                    birth_date = @birth_date,
                    passport_series = @passport_series,
                    passport_number = @passport_number,
                    passport_issue_date = @passport_issue_date,
                    passport_issued_by = @passport_issued_by
                WHERE account_id = @account_id";

            using (var cmd = new NpgsqlCommand(updateQuery, conn))
            {
                SetCommonParameters(cmd);
                int rowsAffected = cmd.ExecuteNonQuery();
                return rowsAffected > 0;
            }
        }

        private bool CreateApplicantData(NpgsqlConnection conn)
        {
            string insertQuery = @"
                INSERT INTO applicant (
                    account_id, surname, name, patronymic, birth_date,
                    passport_series, passport_number, passport_issue_date,
                    passport_issued_by, phone
                ) VALUES (
                    @account_id, @surname, @name, @patronymic, @birth_date,
                    @passport_series, @passport_number, @passport_issue_date,
                    @passport_issued_by, '+79000000000'
                )";

            using (var cmd = new NpgsqlCommand(insertQuery, conn))
            {
                SetCommonParameters(cmd);
                int rowsAffected = cmd.ExecuteNonQuery();
                return rowsAffected > 0;
            }
        }

        private void SetCommonParameters(NpgsqlCommand cmd)
        {
            // Используем CurrentUserId (ID пользователя)
            cmd.Parameters.AddWithValue("@account_id", Lab_Tpro.CurrentUserId);
            cmd.Parameters.AddWithValue("@surname", textBox1.Text.Trim());
            cmd.Parameters.AddWithValue("@name", textBox2.Text.Trim());
            cmd.Parameters.AddWithValue("@patronymic",
                string.IsNullOrEmpty(textBox3.Text) ? DBNull.Value : (object)textBox3.Text.Trim());
            cmd.Parameters.AddWithValue("@birth_date", dateTimePicker1.Value);
            cmd.Parameters.AddWithValue("@passport_series", textBox4.Text.Trim());
            cmd.Parameters.AddWithValue("@passport_number", textBox5.Text.Trim());
            cmd.Parameters.AddWithValue("@passport_issue_date", dateTimePicker2.Value);
            cmd.Parameters.AddWithValue("@passport_issued_by", textBox6.Text.Trim());
        }

        private bool ValidateForm()
        {
            // Проверка Фамилии
            if (string.IsNullOrWhiteSpace(textBox1.Text))
            {
                MessageBox.Show("Введите фамилию", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                textBox1.Focus();
                return false;
            }

            // Проверка Имени
            if (string.IsNullOrWhiteSpace(textBox2.Text))
            {
                MessageBox.Show("Введите имя", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                textBox2.Focus();
                return false;
            }

            // Проверка серии паспорта (4 цифры)
            if (string.IsNullOrWhiteSpace(textBox4.Text) || textBox4.Text.Length != 4)
            {
                MessageBox.Show("Серия паспорта: 4 цифры", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                textBox4.Focus();
                return false;
            }

            // Проверка номера паспорта (6 цифр)
            if (string.IsNullOrWhiteSpace(textBox5.Text) || textBox5.Text.Length != 6)
            {
                MessageBox.Show("Номер паспорта: 6 цифр", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                textBox5.Focus();
                return false;
            }

            // Проверка кем выдан
            if (string.IsNullOrWhiteSpace(textBox6.Text))
            {
                MessageBox.Show("Введите кем выдан паспорт", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                textBox6.Focus();
                return false;
            }

            // Проверка даты рождения
            if (dateTimePicker1.Value > DateTime.Now)
            {
                MessageBox.Show("Дата рождения не может быть в будущем", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                dateTimePicker1.Focus();
                return false;
            }

            // Проверка даты выдачи
            if (dateTimePicker2.Value > DateTime.Now)
            {
                MessageBox.Show("Дата выдачи не может быть в будущем", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                dateTimePicker2.Focus();
                return false;
            }

            return true;
        }

        // Валидация ввода цифр
        private void textBox4_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
                e.Handled = true;
        }

        private void textBox5_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
                e.Handled = true;
        }
    }
}