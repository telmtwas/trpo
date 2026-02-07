using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace lab_trpo
{
    public partial class Form4 : Form
    {
        public Form4()
        {
            InitializeComponent();
            LoadApplications(); // Загружаем данные при открытии формы
        }

        // Метод загрузки заявлений
        private void LoadApplications()
        {
            try
            {
                // Получаем ID текущего пользователя
                int userId = Lab_Tpro.CurrentUserId; // Замените на ваш способ получения ID пользователя

                if (userId == 0)
                {
                    MessageBox.Show("Пользователь не авторизован", "Ошибка");
                    return;
                }

                // Получаем заявления пользователя из базы
                List<ApplicationData> applications = DatabaseHelper.GetUserApplications(userId);

                // Очищаем DataGridView
                dataGridView1.Rows.Clear(); // dataGridView1 - замените на имя вашего DataGridView

                // Проверяем, есть ли данные
                if (applications == null || applications.Count == 0)
                {
                    // Можно добавить сообщение или оставить пустым
                    return;
                }

                // Заполняем DataGridView данными
                foreach (ApplicationData app in applications)
                {
                    // Добавляем строку с данными
                    // Порядок колонок: №, Дата создания, Тип выплаты, Статус, Банк
                    dataGridView1.Rows.Add(
                        app.ApplicationId,                    // №
                        app.CreatedDate.ToString("dd.MM.yyyy HH:mm"), // Дата создания
                        app.PaymentType,                     // Тип выплаты
                        app.Status,                          // Статус
                        app.BankName                         // Банк
                    );
                }


            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке заявлений: {ex.Message}", "Ошибка");
            }
        }

        // Кнопка "Обновить"
        private void button1_Click(object sender, EventArgs e)
        {
            LoadApplications();
        }

        // Кнопка "Создать новое заявление" - открывает Form5
        private void button2_Click(object sender, EventArgs e)
        {
            Form5 form5 = new Form5();
            form5.Show();
            this.Hide();
        }

        // Кнопка "Назад" - возвращает на Form3
        private void button5_Click(object sender, EventArgs e)
        {
            Form3 form3 = new Form3();
            form3.Show();
            this.Hide();
        }

        // Двойной клик по строке для просмотра деталей заявления
        private void dataGridView1_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                // Получаем ID заявления из первой колонки
                int applicationId = Convert.ToInt32(dataGridView1.Rows[e.RowIndex].Cells[0].Value);

                // Открываем детали заявления
                // Создайте Form9 для отображения деталей или используйте MessageBox
                MessageBox.Show($"Заявление №{applicationId}\nДетальная информация...", "Детали заявления");

                // Или:
                // Form9 detailsForm = new Form9(applicationId);
                // detailsForm.ShowDialog();
            }
        }

        // При загрузке формы
        private void Form4_Load(object sender, EventArgs e)
        {
            LoadApplications();
        }
    }
}