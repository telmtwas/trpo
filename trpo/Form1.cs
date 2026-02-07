using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Npgsql;
using System.Configuration;

namespace lab_trpo
{
    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();

            // Проверяем подключение к БД при запуске формы
            CheckDatabaseConnection();
        }

        // Метод для проверки подключения к БД
        private void CheckDatabaseConnection()
        {
            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    // Проверяем, есть ли таблицы
                    string checkQuery = "SELECT COUNT(*) FROM account";
                    using (var cmd = new NpgsqlCommand(checkQuery, conn))
                    {
                        var result = cmd.ExecuteScalar();
                        Console.WriteLine($"База данных подключена успешно. Пользователей: {result}");
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Внимание! Ошибка подключения к базе данных:\n\n{ex.Message}\n\n" +
                              "Приложение продолжит работу, но функции авторизации недоступны.",
                              "Предупреждение",
                              MessageBoxButtons.OK,
                              MessageBoxIcon.Warning);
            }
        }

        private void button1_Click(object sender, EventArgs e) // Кнопка "Войти"
        {
            // Получаем данные из полей ввода
            string username = textBox1.Text.Trim(); //textBox1 - это логин
            string password = textBox2.Text;        //textBox2 - это пароль

            // Проверяем, что поля не пустые
            if (string.IsNullOrEmpty(username))
            {
                MessageBox.Show("Введите логин!", "Ошибка",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                textBox1.Focus();
                return;
            }

            if (string.IsNullOrEmpty(password))
            {
                MessageBox.Show("Введите пароль!", "Ошибка",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                textBox2.Focus();
                return;
            }

            try
            {
                // Пытаемся аутентифицировать пользователя через функцию из БД
                string query = "SELECT authenticate_user(@username, @password)";

                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@username", username);
                        cmd.Parameters.AddWithValue("@password", password);

                        var result = cmd.ExecuteScalar();

                        if (result != null)
                        {
                            int roleId = Convert.ToInt32(result);

                            // ПРОВЕРЯЕМ результат функции authenticate_user
                            if (roleId > 0) // Если функция вернула ID роли (1 или 2)
                            {
                                // Получаем ID пользователя
                                int userId = GetUserId(username);

                                if (userId <= 0)
                                {
                                    MessageBox.Show("Пользователь не найден в системе!", "Ошибка",
                                                  MessageBoxButtons.OK, MessageBoxIcon.Error);
                                    return;
                                }

                                // СОХРАНЯЕМ ПРАВИЛЬНЫЙ ID ПОЛЬЗОВАТЕЛЯ
                                Lab_Tpro.CurrentUserId = userId; // ← ВАЖНО: ID пользователя, а не роли!

                                // Получаем название роли
                                string roleName = GetRoleName(roleId);

                                // Сохраняем информацию о пользователе в настройках
                                AppSettings.CurrentUsername = username;
                                AppSettings.CurrentUserId = userId;
                                AppSettings.CurrentRole = roleName;

                                // Также сохраняем в Lab_Tpro
                                Lab_Tpro.CurrentUsername = username;
                                Lab_Tpro.CurrentRole = roleName;

                               

                                MessageBox.Show($"Добро пожаловать, {username}!\nВаша роль: {roleName}\nID пользователя: {userId}",
                                              "Успешный вход",
                                              MessageBoxButtons.OK,
                                              MessageBoxIcon.Information);

                                // Открываем главную форму
                                this.Hide();
                                Form3 form3 = new Form3();
                                form3.Show();
                            }
                            else if (roleId == 0)
                            {
                                MessageBox.Show("Неверный логин или пароль!", "Ошибка входа",
                                              MessageBoxButtons.OK, MessageBoxIcon.Error);
                            }
                            else
                            {
                                MessageBox.Show("Ошибка аутентификации!", "Ошибка входа",
                                              MessageBoxButtons.OK, MessageBoxIcon.Error);
                            }
                        }
                        else
                        {
                            MessageBox.Show("Неверный логин или пароль!", "Ошибка входа",
                                          MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }
                }
            }
            catch (NpgsqlException ex) when (ex.Message.Contains("authenticate_user"))
            {
                // Если функция authenticate_user не найдена, используем упрощенную проверку
                MessageBox.Show("Функция authenticate_user не найдена в БД. Используем упрощенную проверку.",
                              "Информация",
                              MessageBoxButtons.OK,
                              MessageBoxIcon.Information);

                // Упрощенная проверка (если функция еще не создана в БД)
                SimpleLoginCheck(username, password);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при входе: {ex.Message}", "Ошибка",
                              MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Упрощенная проверка логина/пароля (если функция authenticate_user еще не создана)
        private void SimpleLoginCheck(string username, string password)
        {
            try
            {
                string query = "SELECT account_id, account_role_id FROM account WHERE username = @username AND password = @password";

                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@username", username);
                        cmd.Parameters.AddWithValue("@password", password);

                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                int userId = reader.GetInt32(0);
                                int roleId = reader.GetInt32(1);
                                string roleName = GetRoleName(roleId);

                                // СОХРАНЯЕМ ПРАВИЛЬНЫЙ ID ПОЛЬЗОВАТЕЛЯ
                                Lab_Tpro.CurrentUserId = userId; // ← ВАЖНО: ID пользователя, а не роли!

                                // Сохраняем информацию
                                AppSettings.CurrentUsername = username;
                                AppSettings.CurrentUserId = userId;
                                AppSettings.CurrentRole = roleName;

                                // Также сохраняем в Lab_Tpro
                                Lab_Tpro.CurrentUsername = username;
                                Lab_Tpro.CurrentRole = roleName;

                                

                                MessageBox.Show($"Добро пожаловать, {username}!\nВаша роль: {roleName}\nID пользователя: {userId}",
                                              "Успешный вход",
                                              MessageBoxButtons.OK,
                                              MessageBoxIcon.Information);

                                this.Hide();
                                Form3 form3 = new Form3();
                                form3.Show();
                            }
                            else
                            {
                                MessageBox.Show("Неверный логин или пароль!", "Ошибка входа",
                                              MessageBoxButtons.OK, MessageBoxIcon.Error);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при упрощенной проверке: {ex.Message}", "Ошибка",
                              MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Получаем название роли по ID
        private string GetRoleName(int roleId)
        {
            try
            {
                string query = "SELECT role FROM account_role WHERE account_role_id = @roleId";

                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@roleId", roleId);
                        var result = cmd.ExecuteScalar();
                        return result != null ? result.ToString() : "Неизвестная роль";
                    }
                }
            }
            catch
            {
                return roleId == 1 ? "Заявитель" : "Сотрудник";
            }
        }

        // Получаем ID пользователя
        private int GetUserId(string username)
        {
            try
            {
                string query = "SELECT account_id FROM account WHERE username = @username";

                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@username", username);
                        var result = cmd.ExecuteScalar();
                        return result != null ? Convert.ToInt32(result) : -1;
                    }
                }
            }
            catch
            {
                return -1;
            }
        }

        private void button2_Click(object sender, EventArgs e) // Кнопка "Зарегистрироваться"
        {
            // Создаем новую форму
            Form2 registrationForm = new Form2();

            // Показываем новую форму
            registrationForm.Show();

            this.Hide();
        }

        // Дополнительно: обработчик для нажатия Enter в поле пароля
        private void textBox2_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                button1_Click(sender, e); // Вызываем обработчик кнопки "Войти"
            }
        }
    }
}