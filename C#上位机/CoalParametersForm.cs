using System;
using System.Drawing;
using System.Windows.Forms;

namespace coal_Calorific
{
    public class CoalParametersForm : Form
    {
        // Public Properties to retrieve data
        public string SampleId { get; private set; } = "001";
        public double SampleWeight { get; private set; } = 1.0000;
        public double Sulfur { get; private set; } = 0.00;
        public double Hydrogen { get; private set; } = 3.00;
        public double TotalMoisture { get; private set; } = 5.00;
        public double AnalysisMoisture { get; private set; } = 1.00;
        public double AdditiveWeight { get; private set; } = 0.0000;

        // UI Controls
        private TextBox txtId;
        private TextBox txtWeight;
        private TextBox txtSulfur;
        private TextBox txtHydrogen;
        private TextBox txtTotalMoisture;
        private TextBox txtAnalysisMoisture;
        private TextBox txtAdditiveWeight;

        public CoalParametersForm()
        {
            // Load from System Settings
            var s = SystemSettings.Instance;
            this.SampleId = s.CoalSampleId;
            this.SampleWeight = s.CoalSampleWeight;
            this.Sulfur = s.CoalSulfur;
            this.Hydrogen = s.CoalHydrogen;
            this.TotalMoisture = s.CoalTotalMoisture;
            this.AnalysisMoisture = s.CoalAnalysisMoisture;
            this.AdditiveWeight = s.CoalAdditiveWeight;

            InitializeUI();
        }

        private void InitializeUI()
        {
            this.Text = "请输入热量测定相关数据";
            this.Size = new Size(540, 450);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.BackColor = Color.FromArgb(50, 50, 150); // Blue background like the image

            // Panel for inputs
            Panel inputPanel = new Panel();
            inputPanel.Location = new Point(20, 20);
            inputPanel.Size = new Size(480, 360);
            inputPanel.BackColor = Color.FromArgb(80, 80, 180);
            this.Controls.Add(inputPanel);

            // Title
            Label lblTitle = new Label();
            lblTitle.Text = "请输入热量测定相关数据!";
            lblTitle.ForeColor = Color.White;
            lblTitle.Font = new Font("微软雅黑", 12, FontStyle.Bold);
            lblTitle.Location = new Point(20, 10);
            lblTitle.AutoSize = true;
            inputPanel.Controls.Add(lblTitle);

            // Create Rows
            int y = 50;
            int gap = 40;
            
            CreateRow(inputPanel, "编号", ref txtId, SampleId, y); y += gap;
            CreateRow(inputPanel, "样品重量", ref txtWeight, SampleWeight.ToString("F4"), y); y += gap;
            CreateRow(inputPanel, "硫Sad (%)", ref txtSulfur, Sulfur.ToString("F2"), y); y += gap;
            CreateRow(inputPanel, "氢Had (%)", ref txtHydrogen, Hydrogen.ToString("F2"), y); y += gap;
            CreateRow(inputPanel, "全水Mat (%)", ref txtTotalMoisture, TotalMoisture.ToString("F2"), y); y += gap;
            CreateRow(inputPanel, "分析水Mad (%)", ref txtAnalysisMoisture, AnalysisMoisture.ToString("F2"), y); y += gap;
            CreateRow(inputPanel, "添加物重 (g)", ref txtAdditiveWeight, AdditiveWeight.ToString("F4"), y);

            // Buttons
            Button btnOk = new Button();
            btnOk.Text = "确认";
            btnOk.Location = new Point(360, 80);
            btnOk.Size = new Size(100, 60);
            btnOk.BackColor = Color.LightGreen;
            btnOk.Font = new Font("微软雅黑", 12, FontStyle.Bold);
            btnOk.Click += BtnOk_Click;
            inputPanel.Controls.Add(btnOk);

            Button btnCancel = new Button();
            btnCancel.Text = "取消";
            btnCancel.Location = new Point(360, 160);
            btnCancel.Size = new Size(100, 60);
            btnCancel.BackColor = Color.LightPink;
            btnCancel.Font = new Font("微软雅黑", 12, FontStyle.Bold);
            btnCancel.DialogResult = DialogResult.Cancel;
            inputPanel.Controls.Add(btnCancel);

            this.AcceptButton = btnOk;
            this.CancelButton = btnCancel;
        }

        private void CreateRow(Panel panel, string labelText, ref TextBox textBox, string defaultValue, int y)
        {
            Label lbl = new Label();
            lbl.Text = labelText;
            lbl.ForeColor = Color.White;
            lbl.Font = new Font("微软雅黑", 12, FontStyle.Bold);
            lbl.Location = new Point(10, y);
            lbl.AutoSize = true;
            panel.Controls.Add(lbl);

            textBox = new TextBox();
            textBox.Text = defaultValue;
            textBox.Location = new Point(180, y);
            textBox.Width = 150;
            textBox.Font = new Font("Arial", 12);
            panel.Controls.Add(textBox);
        }

        private void BtnOk_Click(object sender, EventArgs e)
        {
            try
            {
                SampleId = txtId.Text;
                SampleWeight = double.Parse(txtWeight.Text);
                Sulfur = double.Parse(txtSulfur.Text);
                Hydrogen = double.Parse(txtHydrogen.Text);
                TotalMoisture = double.Parse(txtTotalMoisture.Text);
                AnalysisMoisture = double.Parse(txtAnalysisMoisture.Text);
                AdditiveWeight = double.Parse(txtAdditiveWeight.Text);

                // Save to System Settings
                var s = SystemSettings.Instance;
                s.CoalSampleId = SampleId;
                s.CoalSampleWeight = SampleWeight;
                s.CoalSulfur = Sulfur;
                s.CoalHydrogen = Hydrogen;
                s.CoalTotalMoisture = TotalMoisture;
                s.CoalAnalysisMoisture = AnalysisMoisture;
                s.CoalAdditiveWeight = AdditiveWeight;
                SystemSettings.Save();

                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("输入数据格式有误，请检查！\n" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
