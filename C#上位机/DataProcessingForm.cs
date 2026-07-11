using System;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace coal_Calorific
{
    public class DataProcessingForm : Form
    {
        // UI Controls
        private TextBox txtSulfur;
        private TextBox txtHydrogen;
        private TextBox txtTotalMoisture;
        private TextBox txtAnalysisMoisture;
        private TextBox txtQb; // 弹筒热量输入

        private Label lblQgr_ad; // 分析基高位
        private Label lblQnet_v_ad; // 分析基低位
        private Label lblQgr_d; // 干基高位
        private Label lblQnet_v_ar; // 收到基低位

        private Button btnUnitSwitch;
        private bool isCal = false; // 默认为焦耳 (J/g)

        // Calculation Results (Always in J/g)
        private double res_Qgr_ad = 0;
        private double res_Qnet_v_ad = 0;
        private double res_Qgr_d = 0;
        private double res_Qnet_v_ar = 0;

        public DataProcessingForm()
        {
            this.Text = "数据处理";
            this.Size = new Size(1024, 600);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.BackColor = Color.FromArgb(50, 50, 150); // Deep Blue

            InitializeUI();
            LoadDefaultValues();
        }

        private void InitializeUI()
        {
            // 1. Top Panel
            Panel topPanel = new Panel();
            topPanel.Dock = DockStyle.Top;
            topPanel.Height = 60;
            topPanel.BackColor = Color.FromArgb(40, 40, 120);
            this.Controls.Add(topPanel);

            Label lblTitle = new Label();
            lblTitle.Text = "数据处理";
            lblTitle.ForeColor = Color.Yellow;
            lblTitle.Font = new Font("微软雅黑", 20, FontStyle.Bold);
            lblTitle.Location = new Point(20, 10);
            lblTitle.AutoSize = true;
            topPanel.Controls.Add(lblTitle);

            // Clock
            Label lblTime = new Label();
            lblTime.Text = DateTime.Now.ToString("HH:mm:ss");
            lblTime.ForeColor = Color.White;
            lblTime.Font = new Font("Arial", 20);
            lblTime.Location = new Point(400, 10);
            lblTime.AutoSize = true;
            topPanel.Controls.Add(lblTime);
            
            Timer t = new Timer();
            t.Interval = 1000;
            t.Tick += (s, e) => lblTime.Text = DateTime.Now.ToString("HH:mm:ss");
            t.Start();

            // Print Button
            Button btnPrint = new Button();
            btnPrint.Text = "打印";
            btnPrint.BackColor = Color.LightSkyBlue;
            btnPrint.Font = new Font("微软雅黑", 12, FontStyle.Bold);
            btnPrint.Size = new Size(100, 40);
            btnPrint.Location = new Point(750, 10);
            btnPrint.Click += BtnPrint_Click;
            topPanel.Controls.Add(btnPrint);

            // Return Button
            Button btnBack = new Button();
            btnBack.Text = "返回";
            btnBack.BackColor = Color.LightSkyBlue;
            btnBack.Font = new Font("微软雅黑", 12, FontStyle.Bold);
            btnBack.Size = new Size(100, 40);
            btnBack.Location = new Point(880, 10);
            btnBack.Click += (s, e) => this.Close();
            topPanel.Controls.Add(btnBack);


            // 2. Data Input Area (Left Top)
            GroupBox grpInput = new GroupBox();
            grpInput.Text = "数据录入";
            grpInput.ForeColor = Color.White;
            grpInput.Font = new Font("微软雅黑", 12, FontStyle.Bold);
            grpInput.Location = new Point(20, 80);
            grpInput.Size = new Size(600, 180);
            grpInput.BackColor = Color.FromArgb(60, 60, 160);
            this.Controls.Add(grpInput);

            // Row 1
            CreateInput(grpInput, "硫Sad", ref txtSulfur, 20, 30);
            CreateInput(grpInput, "氢Had", ref txtHydrogen, 300, 30);
            
            // Row 2
            CreateInput(grpInput, "全水Mat", ref txtTotalMoisture, 20, 80);
            CreateInput(grpInput, "分析水Mad", ref txtAnalysisMoisture, 300, 80);

            // Row 3 - Qb Input
            Label lblQb = new Label();
            lblQb.Text = "弹筒热量";
            lblQb.ForeColor = Color.White;
            lblQb.Location = new Point(20, 130);
            lblQb.AutoSize = true;
            grpInput.Controls.Add(lblQb);

            txtQb = new TextBox();
            txtQb.Location = new Point(110, 125);
            txtQb.Size = new Size(150, 29);
            txtQb.Font = new Font("Arial", 14);
            grpInput.Controls.Add(txtQb);
            
            // Unit Label for Qb
            Label lblQbUnit = new Label();
            lblQbUnit.Text = "J/g"; // Default
            lblQbUnit.ForeColor = Color.Yellow;
            lblQbUnit.Font = new Font("Arial", 12);
            lblQbUnit.Location = new Point(270, 130);
            lblQbUnit.AutoSize = true;
            lblQbUnit.Name = "lblQbUnit"; // Give it a name to find later
            grpInput.Controls.Add(lblQbUnit);

            // 3. Result Area (Left Bottom)
            GroupBox grpResult = new GroupBox();
            grpResult.Text = "计算结果";
            grpResult.ForeColor = Color.White;
            grpResult.Font = new Font("微软雅黑", 12, FontStyle.Bold);
            grpResult.Location = new Point(20, 280);
            grpResult.Size = new Size(600, 260);
            grpResult.BackColor = Color.FromArgb(60, 60, 160);
            this.Controls.Add(grpResult);

            CreateResultRow(grpResult, "分析基高位", ref lblQgr_ad, 30);
            CreateResultRow(grpResult, "分析基低位", ref lblQnet_v_ad, 80);
            CreateResultRow(grpResult, "干基高位", ref lblQgr_d, 130);
            CreateResultRow(grpResult, "收到基低位", ref lblQnet_v_ar, 180);


            // 4. Right Control Area
            Panel rightPanel = new Panel();
            rightPanel.Location = new Point(640, 80);
            rightPanel.Size = new Size(360, 460);
            rightPanel.BackColor = Color.Transparent;
            this.Controls.Add(rightPanel);

            // Unit Switch
            btnUnitSwitch = new Button();
            btnUnitSwitch.Text = "单位转换";
            btnUnitSwitch.BackColor = Color.LightSkyBlue;
            btnUnitSwitch.Font = new Font("微软雅黑", 14, FontStyle.Bold);
            btnUnitSwitch.Size = new Size(160, 60);
            btnUnitSwitch.Location = new Point(20, 20);
            btnUnitSwitch.Click += BtnUnitSwitch_Click;
            rightPanel.Controls.Add(btnUnitSwitch);

            // Calculate Button
            Button btnCalc = new Button();
            btnCalc.Text = "开始计算";
            btnCalc.BackColor = Color.LightSkyBlue;
            btnCalc.Font = new Font("微软雅黑", 14, FontStyle.Bold);
            btnCalc.Size = new Size(160, 60);
            btnCalc.Location = new Point(20, 100);
            btnCalc.Click += BtnCalc_Click;
            rightPanel.Controls.Add(btnCalc);

            // Keypad Placeholder (Removed)
            /*
            GroupBox grpKeypad = new GroupBox();
            grpKeypad.Text = "小键盘(模拟)";
            grpKeypad.ForeColor = Color.Gray;
            grpKeypad.Location = new Point(20, 180);
            grpKeypad.Size = new Size(320, 260);
            rightPanel.Controls.Add(grpKeypad);
            
            Label lblKeypadHint = new Label();
            lblKeypadHint.Text = "请使用物理键盘输入数值";
            lblKeypadHint.AutoSize = true;
            lblKeypadHint.Location = new Point(80, 120);
            grpKeypad.Controls.Add(lblKeypadHint);
            */
        }

        private void CreateInput(GroupBox grp, string label, ref TextBox txt, int x, int y)
        {
            Label lbl = new Label();
            lbl.Text = label;
            lbl.ForeColor = Color.White;
            lbl.Location = new Point(x, y + 5);
            lbl.AutoSize = true;
            grp.Controls.Add(lbl);

            txt = new TextBox();
            txt.Location = new Point(x + 90, y);
            txt.Size = new Size(100, 29);
            txt.Font = new Font("Arial", 14);
            grp.Controls.Add(txt);
        }

        private void CreateResultRow(GroupBox grp, string label, ref Label lblVal, int y)
        {
            Label lbl = new Label();
            lbl.Text = label;
            lbl.ForeColor = Color.White;
            lbl.Font = new Font("微软雅黑", 14, FontStyle.Bold);
            lbl.Location = new Point(40, y);
            lbl.AutoSize = true;
            grp.Controls.Add(lbl);

            lblVal = new Label();
            lblVal.Text = "0.00 J/g";
            lblVal.ForeColor = Color.Yellow; // Highlight color
            lblVal.BackColor = Color.FromArgb(80, 80, 180); // Input box style background
            lblVal.Font = new Font("Arial", 16, FontStyle.Bold);
            lblVal.Location = new Point(200, y - 5);
            lblVal.Size = new Size(250, 35);
            lblVal.TextAlign = ContentAlignment.MiddleRight;
            lblVal.BorderStyle = BorderStyle.Fixed3D;
            grp.Controls.Add(lblVal);
        }

        private void LoadDefaultValues()
        {
            var s = SystemSettings.Instance;
            txtSulfur.Text = s.CoalSulfur.ToString("F2");
            txtHydrogen.Text = s.CoalHydrogen.ToString("F2");
            txtTotalMoisture.Text = s.CoalTotalMoisture.ToString("F2");
            txtAnalysisMoisture.Text = s.CoalAnalysisMoisture.ToString("F2");
            txtQb.Text = "0";
        }

        private void BtnCalc_Click(object sender, EventArgs e)
        {
            try
            {
                // 1. Get Inputs
                double s_ad = double.Parse(txtSulfur.Text);
                double h_ad = double.Parse(txtHydrogen.Text);
                double m_t = double.Parse(txtTotalMoisture.Text);
                double m_ad = double.Parse(txtAnalysisMoisture.Text);
                
                // Qb input handling: Check if user entered value in J or Cal
                // We assume input is in current unit mode, but calculation is always done in J
                double inputQb = double.Parse(txtQb.Text);
                double q_b_ad = isCal ? inputQb * 4.1816 : inputQb; // Convert to J if input was Cal

                if (q_b_ad <= 0)
                {
                    MessageBox.Show("请输入有效的弹筒热量！");
                    return;
                }

                // 2. Calculate (Using Formulas from Design Doc)
                
                // Alpha selection
                double alpha = 0.0010;
                if (q_b_ad > 16700 && q_b_ad <= 25100) alpha = 0.0012;
                else if (q_b_ad > 25100) alpha = 0.0016;

                // Q_gr_ad
                res_Qgr_ad = q_b_ad - (94.1 * s_ad + alpha * q_b_ad);

                // Q_gr_d
                res_Qgr_d = res_Qgr_ad * 100.0 / (100.0 - m_ad);

                // Q_net_v_ad
                res_Qnet_v_ad = res_Qgr_ad - 206.0 * h_ad - 23.0 * m_ad;

                // Q_net_v_ar
                res_Qnet_v_ar = (res_Qgr_ad - 206.0 * h_ad) * (100.0 - m_t) / (100.0 - m_ad) - 23.0 * m_t;

                // 3. Display Results
                UpdateDisplay();
            }
            catch (Exception ex)
            {
                MessageBox.Show("输入数据格式有误: " + ex.Message);
            }
        }

        private void BtnUnitSwitch_Click(object sender, EventArgs e)
        {
            // 切换单位时，同时转换输入框中的数值，避免数值与单位不匹配
            if (double.TryParse(txtQb.Text, out double currentVal))
            {
                // 如果当前是 Cal (即 isCal 为 true)，说明要切换到 J
                // 此时数值是 Cal，需要 * 4.1816 变为 J
                if (isCal)
                {
                    txtQb.Text = (currentVal * 4.1816).ToString("0.####");
                }
                else
                {
                    // 当前是 J，要切换到 Cal
                    // 此时数值是 J，需要 / 4.1816 变为 Cal
                    txtQb.Text = (currentVal / 4.1816).ToString("0.####");
                }
            }

            isCal = !isCal; // Toggle
            UpdateDisplay();
        }

        private void UpdateDisplay()
        {
            string unit = isCal ? "Cal/g" : "J/g";
            double factor = isCal ? 1.0 / 4.1816 : 1.0;

            lblQgr_ad.Text = $"{(res_Qgr_ad * factor):F2} {unit}";
            lblQnet_v_ad.Text = $"{(res_Qnet_v_ad * factor):F2} {unit}";
            lblQgr_d.Text = $"{(res_Qgr_d * factor):F2} {unit}";
            lblQnet_v_ar.Text = $"{(res_Qnet_v_ar * factor):F2} {unit}";
            
            // Also update input display unit hint
            var lblUnit = this.Controls.Find("lblQbUnit", true);
            if (lblUnit.Length > 0)
            {
                lblUnit[0].Text = unit;
            }
        }

        private void BtnPrint_Click(object sender, EventArgs e)
        {
            if (!SerialPortManager.IsOpen)
            {
                MessageBox.Show("串口未打开，无法打印！\n请先在主界面连接串口。", "错误", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("========== 数据处理报告 ==========");
            sb.AppendLine($"时间: {DateTime.Now}");
            sb.AppendLine("----------------------------------");
            sb.AppendLine("[输入参数]");
            sb.AppendLine($"硫 (Sad): {txtSulfur.Text} %");
            sb.AppendLine($"氢 (Had): {txtHydrogen.Text} %");
            sb.AppendLine($"全水 (Mt): {txtTotalMoisture.Text} %");
            sb.AppendLine($"分析水 (Mad): {txtAnalysisMoisture.Text} %");
            sb.AppendLine($"弹筒热量 (Qb): {txtQb.Text}");
            sb.AppendLine("----------------------------------");
            sb.AppendLine("[计算结果] (J/g)");
            sb.AppendLine($"分析基高位 (Qgr,ad): {res_Qgr_ad:F0}");
            sb.AppendLine($"分析基低位 (Qnet,v,ad): {res_Qnet_v_ad:F0}");
            sb.AppendLine($"干基高位 (Qgr,d): {res_Qgr_d:F0}");
            sb.AppendLine($"收到基低位 (Qnet,v,ar): {res_Qnet_v_ar:F0}");
            sb.AppendLine("==================================");
            sb.AppendLine("");
            sb.AppendLine("");

            try
            {
                SerialPortManager.SendCommand(sb.ToString());
                MessageBox.Show("数据已发送至串口打印！");
            }
            catch (Exception ex)
            {
                MessageBox.Show("打印失败: " + ex.Message);
            }
        }
    }
}
