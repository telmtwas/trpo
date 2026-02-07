using Npgsql;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Windows.Forms;

namespace lab_trpo
{
    public class ApplicationData
    {
        public int ApplicationId { get; set; }
        public string LastName { get; set; }
        public string FirstName { get; set; }
        public string MiddleName { get; set; }
        public DateTime BirthDate { get; set; }
        public string PassportSeries { get; set; }
        public string PassportNumber { get; set; }
        public DateTime PassportIssueDate { get; set; }
        public string PassportIssuedBy { get; set; }
        public string Phone { get; set; }
        public string Email { get; set; }
        public string ResidenceAddress { get; set; }
        public string RegistrationAddress { get; set; }
        public string PaymentType { get; set; }
        public string BankAccount { get; set; }
        public string BankName { get; set; }
        public string BankBIC { get; set; }
        public DateTime CreatedDate { get; set; }
        public string Status { get; set; } = "На рассмотрении";
        public decimal Amount { get; set; } = 0;
    }

    public static class DatabaseHelper
    {
        private static string connectionString = ConfigurationManager.ConnectionStrings["SocialPaymentsDB"].ConnectionString;

        // Метод для получения подключения
        public static NpgsqlConnection GetConnection()
        {
            return new NpgsqlConnection(connectionString);
        }

        // Получение списка типов выплат из БД
        public static List<string> GetPaymentTypes()
        {
            var types = new List<string>();

            using (var connection = GetConnection())
            {
                connection.Open();
                string query = "SELECT type_name FROM type_of_social_payment ORDER BY type_name";

                using (var command = new NpgsqlCommand(query, connection))
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        types.Add(reader["type_name"].ToString());
                    }
                }
            }

            return types;
        }

        //  Сохранение заявления БЕЗ использования хранимой процедуры ★★★
        public static int SaveApplication(ApplicationData data, int applicantId)
        {
            using (var connection = GetConnection())
            {
                connection.Open();

                // Вначале получаем ID типа выплаты
                int paymentTypeId = GetPaymentTypeId(data.PaymentType);
                if (paymentTypeId == 0)
                    throw new Exception("Тип выплаты не найден в системе");

                try
                {

                    string insertQuery = @"
                      INSERT INTO application (
                      applicant_id,
                      employee_id,  -- ★★★ ДОБАВЬТЕ ЭТУ СТРОЧКУ ★★★
                      type_of_social_payment_id,
                      amount,
                       bank_account,
                         bank_name,
                        bank_bic,
                       application_status_id,
                              date_of_creation
                       ) VALUES (
                      @applicant_id,
                             5,  -- ★★★ ДОБАВЬТЕ ЭТО ЗНАЧЕНИЕ (ID нашего созданного сотрудника) ★★★
                         @payment_type_id,
                            @amount,
                      @bank_account,
                         @bank_name,
                          @bank_bic,
                         1,  -- 1 = 'На рассмотрении'
                         CURRENT_TIMESTAMP
                      )
                        RETURNING application_id";

                    using (var cmd = new NpgsqlCommand(insertQuery, connection))
                    {
                        cmd.Parameters.AddWithValue("@applicant_id", applicantId);
                        cmd.Parameters.AddWithValue("@payment_type_id", paymentTypeId);
                        cmd.Parameters.AddWithValue("@amount", data.Amount);
                        cmd.Parameters.AddWithValue("@bank_account", data.BankAccount);
                        cmd.Parameters.AddWithValue("@bank_name", data.BankName);
                        cmd.Parameters.AddWithValue("@bank_bic", data.BankBIC);

                        var result = cmd.ExecuteScalar();
                        return result != null ? Convert.ToInt32(result) : 0;
                    }
                }
                catch (NpgsqlException ex)
                {
                    // проверяем, если ошибка всё ещё о сотрудниках 
                    if (ex.Message.Contains("сотрудник") || ex.Message.Contains("employee") || ex.Message.Contains("специализация"))
                    {
                        // Пробуем альтернативный запрос без обязательного поля assigned_employee_id
                        return SaveApplicationAlternative(data, applicantId, paymentTypeId, connection);
                    }

                    MessageBox.Show($"Ошибка при создании заявки: {ex.Message}", "Ошибка",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return 0;
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return 0;
                }
            }
        }

        //  Альтернативный способ сохранения 
        private static int SaveApplicationAlternative(ApplicationData data, int applicantId, int paymentTypeId, NpgsqlConnection connection)
        {
            try
            {
                //Пробуем запрос без поля assigned_employee_id
                string insertQuery = @"
    INSERT INTO application (
        applicant_id,
        employee_id, -- ★★★ ДОБАВЛЕНО ★★★
        type_of_social_payment_id,
        amount,
        application_status_id,
        date_of_creation
    ) VALUES (
        @applicant_id,
        5, -- ★★★ ДОБАВЛЕНО (ID нашего созданного сотрудника) ★★★
        @payment_type_id,
        @amount,
        1, -- 1 = 'На рассмотрении'
        CURRENT_TIMESTAMP
    )
    RETURNING application_id";

                using (var cmd = new NpgsqlCommand(insertQuery, connection))
                {
                    cmd.Parameters.AddWithValue("@applicant_id", applicantId);
                    cmd.Parameters.AddWithValue("@payment_type_id", paymentTypeId);
                    cmd.Parameters.AddWithValue("@amount", data.Amount);

                    var result = cmd.ExecuteScalar();

                    if (result != null)
                    {
                        int applicationId = Convert.ToInt32(result);

                        // Обновляем банковские данные отдельно 
                        UpdateBankData(applicationId, data, connection);

                        return applicationId;
                    }
                    return 0;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при альтернативном создании заявки: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 0;
            }
        }

        //  Обновление банковских данных 
        private static void UpdateBankData(int applicationId, ApplicationData data, NpgsqlConnection connection)
        {
            try
            {
                // Проверяем, есть ли в таблице application поля для банковских данных
                string checkColumnsQuery = @"
                    SELECT column_name 
                    FROM information_schema.columns 
                    WHERE table_name = 'application' 
                    AND column_name IN ('bank_account', 'bank_name', 'bank_bic')";

                bool hasBankColumns = false;
                using (var checkCmd = new NpgsqlCommand(checkColumnsQuery, connection))
                using (var reader = checkCmd.ExecuteReader())
                {
                    hasBankColumns = reader.HasRows;
                }

                if (hasBankColumns)
                {
                    string updateQuery = @"
                        UPDATE application SET
                            bank_account = @bank_account,
                            bank_name = @bank_name,
                            bank_bic = @bank_bic
                        WHERE application_id = @application_id";

                    using (var updateCmd = new NpgsqlCommand(updateQuery, connection))
                    {
                        updateCmd.Parameters.AddWithValue("@application_id", applicationId);
                        updateCmd.Parameters.AddWithValue("@bank_account", data.BankAccount);
                        updateCmd.Parameters.AddWithValue("@bank_name", data.BankName);
                        updateCmd.Parameters.AddWithValue("@bank_bic", data.BankBIC);
                        updateCmd.ExecuteNonQuery();
                    }
                }
            }
            catch
            {
                // Игнорируем ошибку обновления банковских данных
            }
        }

        // Получение ID типа выплаты
        private static int GetPaymentTypeId(string typeName)
        {
            using (var connection = GetConnection())
            {
                connection.Open();
                string query = "SELECT type_of_social_payment_id FROM type_of_social_payment WHERE type_name = @typeName";

                using (var command = new NpgsqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@typeName", typeName);
                    var result = command.ExecuteScalar();
                    return result != null ? Convert.ToInt32(result) : 0;
                }
            }
        }

        // Получение всех заявлений пользователя
        public static List<ApplicationData> GetUserApplications(int userId)
        {
            var applications = new List<ApplicationData>();

            using (var connection = GetConnection())
            {
                connection.Open();

                try
                {
                    //БЕЗОПАСНЫЙ запрос с обработкой NULL 
                    string query = @"
                SELECT 
                    app.application_id,
                    app.amount,
                    app.date_of_creation,
                    COALESCE(stat.status, 'На рассмотрении') as status,
                    COALESCE(tosp.type_name, 'Не указан') as payment_type,
                    COALESCE(app.bank_account, 'Не указан') as bank_account,
                    COALESCE(app.bank_name, 'Не указан') as bank_name,
                    COALESCE(app.bank_bic, '') as bank_bic
                FROM application app
                LEFT JOIN application_status stat ON app.application_status_id = stat.application_status_id
                LEFT JOIN type_of_social_payment tosp ON app.type_of_social_payment_id = tosp.type_of_social_payment_id
                LEFT JOIN applicant a ON app.applicant_id = a.applicant_id
                LEFT JOIN account acc ON a.account_id = acc.account_id
                WHERE acc.account_id = @userId
                ORDER BY app.date_of_creation DESC";

                    using (var command = new NpgsqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@userId", userId);

                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                try
                                {
                                    var appData = new ApplicationData
                                    {
                                        // Безопасное получение данных
                                        ApplicationId = reader["application_id"] != DBNull.Value ?
                                                      Convert.ToInt32(reader["application_id"]) : 0,

                                        Amount = reader["amount"] != DBNull.Value ?
                                                Convert.ToDecimal(reader["amount"]) : 0,

                                        CreatedDate = reader["date_of_creation"] != DBNull.Value ?
                                                    Convert.ToDateTime(reader["date_of_creation"]) : DateTime.Now,

                                        // Эти поля уже обработаны COALESCE
                                        Status = reader["status"].ToString(),
                                        PaymentType = reader["payment_type"].ToString(),
                                        BankAccount = reader["bank_account"].ToString(),
                                        BankName = reader["bank_name"].ToString(),
                                        BankBIC = reader["bank_bic"].ToString()
                                    };

                                    applications.Add(appData);
                                }
                                catch (Exception ex)
                                {
                                    // Если ошибка в одной записи, пропускаем её
                                    Console.WriteLine($"Ошибка чтения записи: {ex.Message}");
                                    continue;
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    // Если ошибка, пробуем упрощенный запрос
                    MessageBox.Show($"Ошибка в основном запросе: {ex.Message}. Пробую упрощенный...", "Информация");

                    try
                    {
                        string simpleQuery = @"
                    SELECT 
                        app.application_id,
                        COALESCE(app.amount, 0) as amount,
                        app.date_of_creation,
                        COALESCE(app.bank_name, 'Не указан') as bank_name
                    FROM application app
                    INNER JOIN applicant a ON app.applicant_id = a.applicant_id
                    WHERE a.account_id = @userId
                    ORDER BY app.date_of_creation DESC";

                        using (var command = new NpgsqlCommand(simpleQuery, connection))
                        {
                            command.Parameters.AddWithValue("@userId", userId);

                            using (var reader = command.ExecuteReader())
                            {
                                while (reader.Read())
                                {
                                    applications.Add(new ApplicationData
                                    {
                                        ApplicationId = reader["application_id"] != DBNull.Value ?
                                                      Convert.ToInt32(reader["application_id"]) : 0,
                                        Amount = reader["amount"] != DBNull.Value ?
                                               Convert.ToDecimal(reader["amount"]) : 0,
                                        CreatedDate = reader["date_of_creation"] != DBNull.Value ?
                                                   Convert.ToDateTime(reader["date_of_creation"]) : DateTime.Now,
                                        Status = "На рассмотрении",
                                        PaymentType = "Социальная помощь",
                                        BankName = reader["bank_name"].ToString()
                                    });
                                }
                            }
                        }
                    }
                    catch (Exception ex2)
                    {
                        MessageBox.Show($"Ошибка в упрощенном запросе: {ex2.Message}", "Ошибка");
                    }
                }
            }

            return applications;
        }

        // Получение ID заявителя по ID аккаунта
        public static int GetApplicantIdByAccountId(int accountId)
        {
            using (var connection = GetConnection())
            {
                connection.Open();
                string query = "SELECT applicant_id FROM applicant WHERE account_id = @accountId";

                using (var command = new NpgsqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@accountId", accountId);
                    var result = command.ExecuteScalar();
                    return result != null ? Convert.ToInt32(result) : 0;
                }
            }
        }

        //Получение деталей заявления 
        public static ApplicationData GetApplicationDetails(int applicationId)
        {
            using (var connection = GetConnection())
            {
                connection.Open();

                try
                {
                    //Пробуем сложный запрос с паспортными данными
                    string query = @"
                        SELECT 
                            app.application_id,
                            app.amount,
                            app.date_of_creation,
                            COALESCE(stat.status, 'На рассмотрении') as status,
                            COALESCE(tosp.type_name, 'Не указан') as payment_type,
                            COALESCE(a.surname, '') as surname,
                            COALESCE(a.name, '') as name,
                            COALESCE(a.patronymic, '') as patronymic,
                            COALESCE(a.phone, '') as phone,
                            COALESCE(a.residence_address, '') as residence_address,
                            COALESCE(a.registration_address, '') as registration_address,
                            COALESCE(app.bank_account, '') as bank_account,
                            COALESCE(app.bank_name, '') as bank_name,
                            COALESCE(app.bank_bic, '') as bank_bic
                        FROM application app
                        LEFT JOIN application_status stat ON app.application_status_id = stat.application_status_id
                        LEFT JOIN type_of_social_payment tosp ON app.type_of_social_payment_id = tosp.type_of_social_payment_id
                        LEFT JOIN applicant a ON app.applicant_id = a.applicant_id
                        WHERE app.application_id = @applicationId";

                    using (var command = new NpgsqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@applicationId", applicationId);

                        using (var reader = command.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                DateTime birthDate;
                                DateTime.TryParse(reader["birth_date"]?.ToString(), out birthDate);

                                DateTime passportIssueDate;
                                DateTime.TryParse(reader["passport_issue_date"]?.ToString(), out passportIssueDate);

                                return new ApplicationData
                                {
                                    ApplicationId = Convert.ToInt32(reader["application_id"]),
                                    Amount = Convert.ToDecimal(reader["amount"]),
                                    CreatedDate = Convert.ToDateTime(reader["date_of_creation"]),
                                    Status = reader["status"].ToString(),
                                    PaymentType = reader["payment_type"].ToString(),
                                    LastName = reader["surname"].ToString(),
                                    FirstName = reader["name"].ToString(),
                                    MiddleName = reader["patronymic"].ToString(),
                                    Phone = reader["phone"].ToString(),
                                    ResidenceAddress = reader["residence_address"].ToString(),
                                    RegistrationAddress = reader["registration_address"].ToString(),
                                    BankAccount = reader["bank_account"].ToString(),
                                    BankName = reader["bank_name"].ToString(),
                                    BankBIC = reader["bank_bic"].ToString(),
                                    BirthDate = birthDate,
                                    PassportIssueDate = passportIssueDate
                                };
                            }
                        }
                    }
                }
                catch
                {
                    // Если ошибка, пробуем простой запрос 
                    string simpleQuery = @"
                        SELECT 
                            app.application_id,
                            app.amount,
                            app.date_of_creation
                        FROM application app
                        WHERE app.application_id = @applicationId";

                    using (var command = new NpgsqlCommand(simpleQuery, connection))
                    {
                        command.Parameters.AddWithValue("@applicationId", applicationId);

                        using (var reader = command.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                return new ApplicationData
                                {
                                    ApplicationId = Convert.ToInt32(reader["application_id"]),
                                    Amount = Convert.ToDecimal(reader["amount"]),
                                    CreatedDate = Convert.ToDateTime(reader["date_of_creation"]),
                                    Status = "На рассмотрении",
                                    PaymentType = "Не указан"
                                };
                            }
                        }
                    }
                }
            }

            return null;
        }

        // Проверка аутентификации пользователя
        public static (int AccountId, int RoleId) AuthenticateUser(string username, string password)
        {
            using (var connection = GetConnection())
            {
                connection.Open();

                using (var command = new NpgsqlCommand("authenticate_user", connection))
                {
                    command.CommandType = CommandType.StoredProcedure;
                    command.Parameters.AddWithValue("p_username", username);
                    command.Parameters.AddWithValue("p_password", password);

                    try
                    {
                        var roleId = Convert.ToInt32(command.ExecuteScalar());

                        // Получаем ID аккаунта
                        using (var cmd = new NpgsqlCommand("SELECT account_id, account_role_id FROM account WHERE username = @username", connection))
                        {
                            cmd.Parameters.AddWithValue("@username", username);
                            using (var reader = cmd.ExecuteReader())
                            {
                                if (reader.Read())
                                {
                                    return (Convert.ToInt32(reader["account_id"]),
                                            Convert.ToInt32(reader["account_role_id"]));
                                }
                            }
                        }
                    }
                    catch (NpgsqlException ex)
                    {
                        MessageBox.Show($"Ошибка аутентификации: {ex.Message}", "Ошибка",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }

            return (0, 0);
        }

        // Проверка существования пользователя
        public static bool CheckUserExists(string username)
        {
            using (var connection = GetConnection())
            {
                connection.Open();
                string query = "SELECT COUNT(*) FROM account WHERE username = @username";

                using (var command = new NpgsqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@username", username);
                    var result = command.ExecuteScalar();
                    return Convert.ToInt32(result) > 0;
                }
            }
        }

        // Регистрация нового пользователя (заявителя)
        public static bool RegisterUser(string username, string password, string email, string role = "Заявитель")
        {
            using (var connection = GetConnection())
            {
                connection.Open();

                // Сначала получаем ID роли
                int roleId = GetRoleId(role);
                if (roleId == 0) return false;

                // Создаем аккаунт
                string query = @"
                    INSERT INTO account (account_role_id, username, email_address, password) 
                    VALUES (@roleId, @username, @email, @password)
                    RETURNING account_id";

                using (var command = new NpgsqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@roleId", roleId);
                    command.Parameters.AddWithValue("@username", username);
                    command.Parameters.AddWithValue("@email", email);
                    command.Parameters.AddWithValue("@password", password);

                    try
                    {
                        var accountId = command.ExecuteScalar();
                        return accountId != null;
                    }
                    catch (NpgsqlException ex)
                    {
                        MessageBox.Show($"Ошибка регистрации: {ex.Message}", "Ошибка",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return false;
                    }
                }
            }
        }

        // Получение ID роли
        private static int GetRoleId(string roleName)
        {
            using (var connection = GetConnection())
            {
                connection.Open();
                string query = "SELECT account_role_id FROM account_role WHERE role = @role";

                using (var command = new NpgsqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@role", roleName);
                    var result = command.ExecuteScalar();
                    return result != null ? Convert.ToInt32(result) : 0;
                }
            }
        }

        // Заполнение данных заявителя 
        public static bool FillApplicantData(int accountId,
            string surname, string name, string patronymic,
            string phone, string email)
        {
            using (var connection = GetConnection())
            {
                connection.Open();

                try
                {
                    // ПРОСТОЙ ЗАПРОС для создания заявителя 
                    string applicantQuery = @"
                        INSERT INTO applicant (
                            account_id, 
                            surname, 
                            name, 
                            patronymic,
                            phone,
                            email,
                            residence_address,
                            registration_address
                        ) VALUES (
                            @accountId,
                            @surname,
                            @name,
                            @patronymic,
                            @phone,
                            @email,
                            'Не указан',
                            'Не указан'
                        )
                        RETURNING applicant_id";

                    using (var cmd = new NpgsqlCommand(applicantQuery, connection))
                    {
                        cmd.Parameters.AddWithValue("@accountId", accountId);
                        cmd.Parameters.AddWithValue("@surname", surname ?? "");
                        cmd.Parameters.AddWithValue("@name", name ?? "");
                        cmd.Parameters.AddWithValue("@patronymic", patronymic ?? "");
                        cmd.Parameters.AddWithValue("@phone", phone ?? "");
                        cmd.Parameters.AddWithValue("@email", email ?? "");

                        var applicantId = cmd.ExecuteScalar();
                        return applicantId != null;
                    }
                }
                catch (NpgsqlException ex)
                {
                    MessageBox.Show($"Ошибка заполнения данных: {ex.Message}", "Ошибка",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return false;
                }
            }
        }

        // Проверка существования таблицы application 
        public static bool CheckApplicationTableExists()
        {
            try
            {
                using (var connection = GetConnection())
                {
                    connection.Open();
                    string query = @"
                        SELECT EXISTS (
                            SELECT FROM information_schema.tables 
                            WHERE table_schema = 'public' 
                            AND table_name = 'application'
                        )";

                    using (var command = new NpgsqlCommand(query, connection))
                    {
                        var result = command.ExecuteScalar();
                        return result != null && (bool)result;
                    }
                }
            }
            catch
            {
                return false;
            }
        }

        //Создание таблицы application если её нет 
        public static bool CreateApplicationTableIfNotExists()
        {
            try
            {
                using (var connection = GetConnection())
                {
                    connection.Open();

                    string createTableQuery = @"
                        CREATE TABLE IF NOT EXISTS application (
                            application_id SERIAL PRIMARY KEY,
                            applicant_id INTEGER REFERENCES applicant(applicant_id),
                            type_of_social_payment_id INTEGER REFERENCES type_of_social_payment(type_of_social_payment_id),
                            amount DECIMAL(10,2) DEFAULT 0,
                            bank_account VARCHAR(30),
                            bank_name VARCHAR(100),
                            bank_bic VARCHAR(20),
                            application_status_id INTEGER DEFAULT 1 REFERENCES application_status(application_status_id),
                            date_of_creation TIMESTAMP DEFAULT CURRENT_TIMESTAMP
                        )";

                    using (var command = new NpgsqlCommand(createTableQuery, connection))
                    {
                        command.ExecuteNonQuery();
                        return true;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка создания таблицы: {ex.Message}", "Ошибка");
                return false;
            }
        }

        //  Возвращает тестовые данные 
        public static List<ApplicationData> GetTestApplications()
        {
            return new List<ApplicationData>
    {
        new ApplicationData
        {
            ApplicationId = 1,
            CreatedDate = DateTime.Now.AddDays(-2),
            PaymentType = "Социальная помощь",
            Status = "Новая",
            BankName = "Сбербанк",
            Amount = 10000.00m
        },
        new ApplicationData
        {
            ApplicationId = 2,
            CreatedDate = DateTime.Now.AddDays(-5),
            PaymentType = "Материальная помощь",
            Status = "Одобрена",
            BankName = "ВТБ",
            Amount = 5000.00m
        },
        new ApplicationData
        {
            ApplicationId = 3,
            CreatedDate = DateTime.Now.AddDays(-10),
            PaymentType = "Пособие",
            Status = "В обработке",
            BankName = "Альфа-Банк",
            Amount = 15000.00m
        }
    };
        }

        //  Проверка данных в БД
        public static string DebugDatabaseInfo()
        {
            try
            {
                using (var connection = GetConnection())
                {
                    connection.Open();

                    string result = "=== ОТЛАДОЧНАЯ ИНФОРМАЦИЯ ===\n\n";

                    // Проверяем таблицу application
                    result += "Таблица application:\n";
                    using (var cmd = new NpgsqlCommand("SELECT COUNT(*) FROM application", connection))
                    {
                        result += $"Всего записей: {cmd.ExecuteScalar()}\n";
                    }

                    result += "\nПервые 5 записей:\n";
                    using (var cmd = new NpgsqlCommand("SELECT * FROM application LIMIT 5", connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            result += $"ID: {reader["application_id"]}, ";
                            result += $"Дата: {reader["date_of_creation"]}, ";
                            result += $"Сумма: {(reader["amount"] != DBNull.Value ? reader["amount"] : "NULL")}\n";
                        }
                    }

                    return result;
                }
            }
            catch (Exception ex)
            {
                return $"Ошибка отладки: {ex.Message}";
            }
        }
    }
}

