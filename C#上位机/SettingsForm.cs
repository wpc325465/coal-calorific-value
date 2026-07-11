using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Xml.Serialization;

namespace coal_Calorific
{
    public class SettingsForm : Form
    {
        // Controls
        private TextBox txtHeatCapacity;
        private TextBox txtStandardCalorific;
        private TextBox txtWaterTime;
        private TextBox txtDrainTime;
        private TextBox txtAdditiveHeat;
        private TextBox txtIgnitionHeat;
        private TextBox txtExperimentTime;

        public SettingsForm()
        {
            this.Text = "系统设定";
            this.Size = new Size(800, 480);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.BackColor = Color.FromArgb(50, 50, 150); // Deep blue background like the image

            InitializeUI();
            LoadSettings();
        }

        private void InitializeUI()
        {
            // Title
            Label lblTitle = new Label();
            lblTitle.Text = "系统设置";
            lblTitle.Font = new Font("微软雅黑", 20, FontStyle.Bold);
            lblTitle.ForeColor = Color.Yellow;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(50, 20);
            this.Controls.Add(lblTitle);

            // Container for settings (Left side)
            int startX = 100;
            int startY = 80;
            int gapY = 50;

            // 1. 热容量
            CreateSettingRow("热容量 (J/K):", ref txtHeatCapacity, startX, startY);
            
            // 2. 标准热值
            CreateSettingRow("标准热值 (J/g):", ref txtStandardCalorific, startX, startY + gapY);

            // 3. 注水时间
            CreateSettingRow("注水时间 (s):", ref txtWaterTime, startX, startY + gapY * 2);

            // 4. 排水时间
            CreateSettingRow("排水时间 (s):", ref txtDrainTime, startX, startY + gapY * 3);

            // 5. 添加物热值
            CreateSettingRow("添加物热值 (J/g):", ref txtAdditiveHeat, startX, startY + gapY * 4);

            // 6. 点火热
            CreateSettingRow("点火热 (J):", ref txtIgnitionHeat, startX, startY + gapY * 5);

            // 7. 试验时间
            CreateSettingRow("试验时间 (min):", ref txtExperimentTime, startX, startY + gapY * 6);

            // Save & Return Button (Top Right)
            Button btnSave = new Button();
            btnSave.Text = "储存 && 返回";
            btnSave.Font = new Font("微软雅黑", 14, FontStyle.Bold);
            btnSave.BackColor = Color.LightBlue;
            btnSave.Size = new Size(150, 50);
            btnSave.Location = new Point(600, 20);
            btnSave.Click += BtnSave_Click;
            this.Controls.Add(btnSave);
        }

        private void CreateSettingRow(string labelText, ref TextBox textBox, int x, int y)
        {
            Label lbl = new Label();
            lbl.Text = labelText;
            lbl.Font = new Font("微软雅黑", 14, FontStyle.Bold);
            lbl.ForeColor = Color.White;
            lbl.AutoSize = false;
            lbl.Size = new Size(180, 30);
            lbl.TextAlign = ContentAlignment.MiddleRight;
            lbl.Location = new Point(x, y);
            this.Controls.Add(lbl);

            textBox = new TextBox();
            textBox.Font = new Font("Arial", 14);
            textBox.Location = new Point(x + 200, y);
            textBox.Size = new Size(150, 30);
            textBox.TextAlign = HorizontalAlignment.Right;
            textBox.KeyPress += TextBox_KeyPress; // Only numbers
            this.Controls.Add(textBox);
        }

        private void TextBox_KeyPress(object sender, KeyPressEventArgs e)
        {
            // Allow numbers, backspace, and one decimal point
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar) && (e.KeyChar != '.'))
            {
                e.Handled = true;
            }

            // Only allow one decimal point
            if ((e.KeyChar == '.') && ((sender as TextBox).Text.IndexOf('.') > -1))
            {
                e.Handled = true;
            }
        }

        private void LoadSettings()
        {
            var s = SystemSettings.Instance;
            txtHeatCapacity.Text = s.HeatCapacity.ToString("F2");
            txtStandardCalorific.Text = s.StandardCalorificValue.ToString("F0");
            txtWaterTime.Text = s.WaterInjectionTime.ToString();
            txtDrainTime.Text = s.DrainTime.ToString();
            txtAdditiveHeat.Text = s.AdditiveHeat.ToString("F0");
            txtIgnitionHeat.Text = s.IgnitionHeat.ToString("F0");
            txtExperimentTime.Text = s.ExperimentTime.ToString();
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            // Validation and Save
            try
            {
                var s = SystemSettings.Instance;

                if (double.TryParse(txtHeatCapacity.Text, out double heatCap)) s.HeatCapacity = heatCap;
                if (double.TryParse(txtStandardCalorific.Text, out double stdCal)) s.StandardCalorificValue = stdCal;
                if (int.TryParse(txtWaterTime.Text, out int water)) s.WaterInjectionTime = water;
                if (int.TryParse(txtDrainTime.Text, out int drain)) s.DrainTime = drain;
                if (double.TryParse(txtAdditiveHeat.Text, out double addHeat)) s.AdditiveHeat = addHeat;
                if (double.TryParse(txtIgnitionHeat.Text, out double ignHeat)) s.IgnitionHeat = ignHeat;
                if (int.TryParse(txtExperimentTime.Text, out int expTime))
                {
                    // Validation: Experiment time must be between 10 and 18 minutes
                    if (expTime < 10 || expTime > 18)
                    {
                        MessageBox.Show("试验时间必须在 10 到 18 分钟之间！\n建议设置为 15 分钟以获得最佳精度。", "参数错误", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return; // Stop saving
                    }
                    s.ExperimentTime = expTime;
                }

                SystemSettings.Save();
                MessageBox.Show("设置已保存！");
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("输入格式有误，请检查！\n" + ex.Message);
            }
        }
    }

    // 系统设置类，支持XML序列化保存
    public class SystemSettings
    {
        private static string ConfigPath = "settings.xml";
        private static SystemSettings _instance;

        public static SystemSettings Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = Load();
                }
                return _instance;
            }
        }

        // 1. 热容量 (Value from calibration)
        public double HeatCapacity { get; set; } = 10434.66;

        // 2. 标准热值 (Default 26470)
        public double StandardCalorificValue { get; set; } = 26470;

        // 3. 注水时间 (s, Default 40)
        public int WaterInjectionTime { get; set; } = 40;

        // 4. 排水时间 (s, Default 60)
        public int DrainTime { get; set; } = 60;

        // 5. 添加物热值 (J/g, Default 16200 for paper)
        // 纸的热值：1克纸实际燃烧产生的热值为16200 J/g
        public double AdditiveHeat { get; set; } = 16200;

        // 6. 点火热 (J, Default 150)
        public double IgnitionHeat { get; set; } = 150;

        // 7. 试验时间 (min, Default 15)
        public int ExperimentTime { get; set; } = 15;

        // --- Coal Analysis Parameters (Persisted) ---
        public string CoalSampleId { get; set; } = "001";
        public double CoalSampleWeight { get; set; } = 1.0000;
        public double CoalSulfur { get; set; } = 0.00;
        public double CoalHydrogen { get; set; } = 3.00;
        public double CoalTotalMoisture { get; set; } = 5.00;
        public double CoalAnalysisMoisture { get; set; } = 1.00;
        public double CoalAdditiveWeight { get; set; } = 0.0000;
        // --------------------------------------------

        public static void Save()
        {
            try
            {
                XmlSerializer serializer = new XmlSerializer(typeof(SystemSettings));
                using (TextWriter writer = new StreamWriter(ConfigPath))
                {
                    serializer.Serialize(writer, Instance);
                }
            }
            catch (Exception ex)
            {
                // Handle save error if needed
                System.Windows.Forms.MessageBox.Show("保存设置失败: " + ex.Message);
            }
        }

        private static SystemSettings Load()
        {
            if (!File.Exists(ConfigPath))
            {
                return new SystemSettings(); // Return default if file doesn't exist
            }

            try
            {
                XmlSerializer serializer = new XmlSerializer(typeof(SystemSettings));
                using (TextReader reader = new StreamReader(ConfigPath))
                {
                    return (SystemSettings)serializer.Deserialize(reader);
                }
            }
            catch
            {
                return new SystemSettings(); // Return default on error
            }
        }
    }
}
