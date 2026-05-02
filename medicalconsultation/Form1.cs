
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Npgsql;

namespace medicalconsultation
{
    public partial class Form1 : Form
    {

        private readonly string connStr =
                    "Host=red-elf-25580.j77.aws-ap-southeast-1.cockroachlabs.cloud;" +
                    "Port=26257;" +
                    "Database=medical_db;" +
                    "Username=raphaelpineda548_gma;" +
                    "Password=xoDndLxwUKiqVNy_Bn32DQ;" +
                    "SslMode=VerifyFull";

        TextBox txtName;
        TextBox txtAge;
        TextBox txtTime;

        ComboBox cmbGender;

        CheckBox chkFever;
        CheckBox chkCough;
        CheckBox chkHeadache;
        CheckBox chkFatigue;
        CheckBox chkSoreThroat;

        DateTimePicker dtpDate;

        Button btnSave;

        Label lblAssessment;

        public Form1()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Text = "Patient Consultation Form";
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Size = new Size(540, 560);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;

            Label lblTitle = new Label()
            {
                Text = "Patient Consultation",
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                AutoSize = true,
                Top = 15,
                Left = 170
            };

            Label lblName = new Label() { Text = "Patient Name:", Left = 30, Top = 70 };
            txtName = new TextBox() { Left = 150, Top = 65, Width = 330 };

            Label lblAge = new Label() { Text = "Age:", Left = 30, Top = 110 };
            txtAge = new TextBox() { Left = 150, Top = 105, Width = 80 };

            Label lblGender = new Label() { Text = "Gender:", Left = 30, Top = 150 };
            cmbGender = new ComboBox()
            {
                Left = 150,
                Top = 145,
                Width = 150,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            cmbGender.Items.AddRange(new string[] { "Male", "Female", "Other" });

            Label lblSymptoms = new Label()
            {
                Text = "Symptoms:",
                Left = 30,
                Top = 190,
                Font = new Font("Segoe UI", 9, FontStyle.Bold)
            };

            chkFever = new CheckBox() { Text = "Fever", Left = 150, Top = 190 };
            chkCough = new CheckBox() { Text = "Cough", Left = 250, Top = 190 };
            chkHeadache = new CheckBox() { Text = "Headache", Left = 150, Top = 220 };
            chkFatigue = new CheckBox() { Text = "Fatigue", Left = 250, Top = 220 };
            chkSoreThroat = new CheckBox() { Text = "Sore Throat", Left = 150, Top = 250 };

            Label lblDate = new Label() { Text = "Schedule Date:", Left = 30, Top = 295 };
            dtpDate = new DateTimePicker()
            {
                Left = 150,
                Top = 290,
                Width = 200
            };

            Label lblTime = new Label() { Text = "Time:", Left = 30, Top = 335 };
            txtTime = new TextBox() { Left = 150, Top = 330, Width = 100 };

            btnSave = new Button()
            {
                Text = "Save Consultation",
                Left = 150,
                Top = 380,
                Width = 220,
                Height = 35
            };
            btnSave.Click += btnSave_Click;

            lblAssessment = new Label()
            {
                Left = 30,
                Top = 430,
                Width = 460,
                Height = 40,
                ForeColor = Color.DarkBlue,
                Font = new Font("Segoe UI", 9, FontStyle.Bold)
            };

            this.Controls.AddRange(new Control[]
            {
                lblTitle,
                lblName, txtName,
                lblAge, txtAge,
                lblGender, cmbGender,
                lblSymptoms,
                chkFever, chkCough, chkHeadache, chkFatigue, chkSoreThroat,
                lblDate, dtpDate,
                lblTime, txtTime,
                btnSave,
                lblAssessment
            });
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtName.Text))
            {
                MessageBox.Show("Please enter patient name.");
                return;
            }

            if (!int.TryParse(txtAge.Text, out int age))
            {
                MessageBox.Show("Please enter a valid age.");
                return;
            }

            if (cmbGender.SelectedIndex == -1)
            {
                MessageBox.Show("Please select gender.");
                return;
            }

            try
            {
                using var conn = new NpgsqlConnection(connStr);
                conn.Open();

                // Insert patient
                string patientQuery = @"
                    INSERT INTO patients (name, age, gender)
                    VALUES (@name, @age, @gender)
                    RETURNING id";

                using var patientCmd = new NpgsqlCommand(patientQuery, conn);
                patientCmd.Parameters.AddWithValue("name", txtName.Text);
                patientCmd.Parameters.AddWithValue("age", age);
                patientCmd.Parameters.AddWithValue("gender", cmbGender.Text);

                Guid patientId = (Guid)patientCmd.ExecuteScalar();

                // Build symptoms
                List<string> symptomsList = new();
                if (chkFever.Checked) symptomsList.Add("Fever");
                if (chkCough.Checked) symptomsList.Add("Cough");
                if (chkHeadache.Checked) symptomsList.Add("Headache");
                if (chkFatigue.Checked) symptomsList.Add("Fatigue");
                if (chkSoreThroat.Checked) symptomsList.Add("Sore Throat");

                string symptoms = string.Join(", ", symptomsList);

                // Assessment logic
                string assessment = "Further check-up required";
                if (chkFever.Checked && chkCough.Checked)
                {
                    assessment = "Possible Flu or Infection";
                }

                lblAssessment.Text = "Assessment: " + assessment;

                // Insert consultation
                string consultQuery = @"
                    INSERT INTO consultations
                    (patient_id, symptoms, assessment, schedule_date, schedule_time)
                    VALUES
                    (@pid, @symptoms, @assessment, @date, @time)";

                using var consultCmd = new NpgsqlCommand(consultQuery, conn);
                consultCmd.Parameters.AddWithValue("pid", patientId);
                consultCmd.Parameters.AddWithValue("symptoms", symptoms);
                consultCmd.Parameters.AddWithValue("assessment", assessment);
                consultCmd.Parameters.AddWithValue("date", dtpDate.Value.Date);
                consultCmd.Parameters.AddWithValue("time", txtTime.Text);

                consultCmd.ExecuteNonQuery();

                MessageBox.Show("✅ Saved Successfully!");
                ClearForm();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "❌ Database Error:\n\n" + ex.Message,
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
        }

        // ============================
        // Reset Form
        // ============================
        private void ClearForm()
        {
            txtName.Clear();
            txtAge.Clear();
            txtTime.Clear();
            cmbGender.SelectedIndex = -1;

            chkFever.Checked = false;
            chkCough.Checked = false;
            chkHeadache.Checked = false;
            chkFatigue.Checked = false;
            chkSoreThroat.Checked = false;

            lblAssessment.Text = "";
        }
    }
}
