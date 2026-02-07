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
    public partial class Form3 : Form
    {
        public Form3()
        {
            InitializeComponent();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            // Создаем и показываем Form4
            Form4 form4 = new Form4();
            form4.Show();
            // Закрываем текущую форму 
            this.Hide();
        }

        private void button2_Click(object sender, EventArgs e)
        {
            // Создаем и показываем Form5
            Form5 form5 = new Form5();
            form5.Show();
            // Закрываем текущую форму 
            this.Hide();
        }

        private void button5_Click(object sender, EventArgs e)
        {
            // Создаем и показываем Form3
            Form1 form1 = new Form1();
            form1.Show();
            // Закрываем текущую форму 
            this.Hide();
        }

        private void button3_Click(object sender, EventArgs e)
        {
            // Создаем и показываем Form3
            Form6 form6 = new Form6();
            form6.Show();
            // Закрываем текущую форму 
            this.Hide();
        }

        private void Form3_Load(object sender, EventArgs e)
        {

        }

        private void label1_Click(object sender, EventArgs e)
        {

        }
    }
}
