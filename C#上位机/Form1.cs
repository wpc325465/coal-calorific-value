using System;
using System.Drawing;
using System.IO.Ports;
using System.Windows.Forms;

namespace coal_Calorific
{
    public partial class Form1 : Form
    {
        // 顶部温度显示
        private Label lblTopTemperature;
        
        // 串口助手控件
        private ComboBox cboPorts;
        private ComboBox cboBaudRate;
        private Button btnOpenClose;
        private RichTextBox txtReceive;
        private TextBox txtSend;
        private Button btnSend;

        // 模拟数据定时器
        private Timer timerSimulate;

        public Form1()
        {
            InitializeComponent();
            InitializeCustomUI();
            
            // 订阅事件
            SerialPortManager.TemperatureReceived += UpdateTemperature;
            SerialPortManager.DataReceivedRaw += UpdateRawData;
            
            // 确保窗体关闭时释放串口资源
            this.FormClosing += (s, e) => SerialPortManager.Close();
        }

        private void InitializeCustomUI()
        {
            // 1. 窗体基本设置 (10寸屏分辨率通常是 1024x600)
            this.Text = "煤炭发热量测定仪 V2.0";
            this.Size = new Size(1024, 600);
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(240, 240, 240); // 浅灰背景

            // 2. 顶部栏 (显示标题和温度)
            Panel topPanel = new Panel();
            topPanel.Size = new Size(1024, 60);
            topPanel.Location = new Point(0, 0);
            topPanel.BackColor = Color.FromArgb(50, 50, 150); // 深蓝
            this.Controls.Add(topPanel);

            Label lblTitle = new Label();
            lblTitle.Text = "煤炭发热量测定仪";
            lblTitle.ForeColor = Color.White;
            lblTitle.Font = new Font("微软雅黑", 20, FontStyle.Bold);
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(20, 10);
            topPanel.Controls.Add(lblTitle);

            lblTopTemperature = new Label();
            lblTopTemperature.Text = "当前温度: 0.0000 ℃";
            lblTopTemperature.ForeColor = Color.Yellow; // 醒目颜色
            lblTopTemperature.Font = new Font("Arial", 24, FontStyle.Bold);
            lblTopTemperature.AutoSize = true;
            lblTopTemperature.Location = new Point(600, 10);
            topPanel.Controls.Add(lblTopTemperature);

            // 3. 左侧按钮区
            CreateMenuButton("系统设定", 20, 80, BtnSettings_Click);
            CreateMenuButton("数据录入", 20, 180, BtnDataEntry_Click);
            CreateMenuButton("系统测试", 20, 280, BtnSystemTest_Click);
            CreateMenuButton("数据处理", 20, 380, BtnDataProcessing_Click);

            // 4. 右侧按钮区
            int rightX = 1024 - 160; // 1024 - width(140) - margin(20)
            CreateMenuButton("历史查询", rightX, 80, BtnHistoryQuery_Click);
            CreateMenuButton("发热量测定", rightX, 180, BtnAnalysis_Click);
            CreateMenuButton("热容量标定", rightX, 280, BtnCalibration_Click);
            CreateMenuButton("热容量查询", rightX, 380, BtnHeatCapacityQuery_Click);

            // 5. 中间串口助手区域
            GroupBox grpSerial = new GroupBox();
            grpSerial.Text = "简易串口助手";
            grpSerial.Font = new Font("微软雅黑", 12);
            grpSerial.Location = new Point(180, 80);
            grpSerial.Size = new Size(660, 400); // 占据中间大部分区域
            this.Controls.Add(grpSerial);

            // 串口设置行
            Label lblPort = new Label() { Text = "端口:", Location = new Point(20, 40), AutoSize = true };
            grpSerial.Controls.Add(lblPort);

            cboPorts = new ComboBox() { Location = new Point(70, 35), Width = 100, DropDownStyle = ComboBoxStyle.DropDownList };
            grpSerial.Controls.Add(cboPorts);

            Label lblBaud = new Label() { Text = "波特率:", Location = new Point(190, 40), AutoSize = true };
            grpSerial.Controls.Add(lblBaud);

            cboBaudRate = new ComboBox() { Location = new Point(260, 35), Width = 80, DropDownStyle = ComboBoxStyle.DropDownList };
            cboBaudRate.Items.AddRange(new object[] { "9600", "115200", "38400", "19200" });
            cboBaudRate.SelectedIndex = 0; // 默认9600
            grpSerial.Controls.Add(cboBaudRate);

            btnOpenClose = new Button() { Text = "打开串口", Location = new Point(360, 30), Size = new Size(100, 40), BackColor = Color.LightGreen };
            btnOpenClose.Click += BtnOpenClose_Click;
            grpSerial.Controls.Add(btnOpenClose);

            Button btnRefresh = new Button() { Text = "刷新端口", Location = new Point(470, 30), Size = new Size(100, 40) };
            btnRefresh.Click += (s, e) => RefreshPorts();
            grpSerial.Controls.Add(btnRefresh);

            // 接收区
            Label lblRecv = new Label() { Text = "接收数据:", Location = new Point(20, 90), AutoSize = true };
            grpSerial.Controls.Add(lblRecv);

            txtReceive = new RichTextBox();
            txtReceive.Location = new Point(20, 120);
            txtReceive.Size = new Size(620, 180);
            txtReceive.ReadOnly = true;
            txtReceive.BackColor = Color.White;
            txtReceive.ScrollBars = RichTextBoxScrollBars.Vertical;
            grpSerial.Controls.Add(txtReceive);

            // 发送区
            Label lblSend = new Label() { Text = "发送数据:", Location = new Point(20, 310), AutoSize = true };
            grpSerial.Controls.Add(lblSend);

            txtSend = new TextBox();
            txtSend.Location = new Point(20, 340);
            txtSend.Size = new Size(500, 30); // 单行发送
            grpSerial.Controls.Add(txtSend);

            btnSend = new Button() { Text = "发送", Location = new Point(530, 335), Size = new Size(110, 40), BackColor = Color.LightBlue };
            btnSend.Click += BtnSend_Click;
            grpSerial.Controls.Add(btnSend);

            // 6. 底部状态栏
            Label lblStatus = new Label();
            lblStatus.Text = "请选择对应的实验项目";
            lblStatus.Font = new Font("微软雅黑", 14);
            lblStatus.ForeColor = Color.White;
            lblStatus.BackColor = Color.CornflowerBlue;
            lblStatus.TextAlign = ContentAlignment.MiddleCenter;
            lblStatus.Size = new Size(1024, 40);
            lblStatus.Location = new Point(0, 520); // 底部位置
            this.Controls.Add(lblStatus);

            // 初始化端口列表
            RefreshPorts();

            // --- 模拟测试用 ---
            timerSimulate = new Timer();
            timerSimulate.Interval = 1000;
            timerSimulate.Tick += (s, e) => {
                 double randomTemp = 20.0 + new Random().NextDouble() * 10.0;
                 // UpdateTemperature(randomTemp); // 调试时可开启
            };
        }

        private void RefreshPorts()
        {
            cboPorts.Items.Clear();
            string[] ports = SerialPort.GetPortNames();
            cboPorts.Items.AddRange(ports);
            if (cboPorts.Items.Count > 0) cboPorts.SelectedIndex = 0;
        }

        private void CreateMenuButton(string text, int x, int y, EventHandler onClick)
        {
            Button btn = new Button();
            btn.Text = text;
            btn.Location = new Point(x, y);
            btn.Size = new Size(140, 80);
            btn.Font = new Font("微软雅黑", 12, FontStyle.Bold);
            btn.BackColor = Color.White;
            btn.FlatStyle = FlatStyle.Standard;
            if (onClick != null) btn.Click += onClick;
            this.Controls.Add(btn);
        }

        // 跨线程更新温度显示
        private void UpdateTemperature(double temp)
        {
            if (lblTopTemperature.InvokeRequired)
            {
                lblTopTemperature.Invoke(new Action<double>(UpdateTemperature), temp);
            }
            else
            {
                lblTopTemperature.Text = $"当前温度: {temp:F4} ℃";
            }
        }

        // 跨线程更新原始数据接收
        private void UpdateRawData(string data)
        {
            if (txtReceive.InvokeRequired)
            {
                txtReceive.Invoke(new Action<string>(UpdateRawData), data);
            }
            else
            {
                txtReceive.AppendText($"[{DateTime.Now:HH:mm:ss}] RX: {data}\n");
                txtReceive.ScrollToCaret();
            }
        }

        private void BtnOpenClose_Click(object sender, EventArgs e)
        {
            if (SerialPortManager.IsOpen)
            {
                SerialPortManager.Close();
                btnOpenClose.Text = "打开串口";
                btnOpenClose.BackColor = Color.LightGreen;
            }
            else
            {
                if (cboPorts.SelectedItem == null)
                {
                    MessageBox.Show("请选择串口！");
                    return;
                }
                string portName = cboPorts.SelectedItem.ToString();
                int baudRate = int.Parse(cboBaudRate.SelectedItem.ToString());
                
                SerialPortManager.Initialize(portName, baudRate);
                
                if (SerialPortManager.IsOpen)
                {
                    btnOpenClose.Text = "关闭串口";
                    btnOpenClose.BackColor = Color.Salmon;
                }
            }
        }

        private void BtnSend_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtSend.Text)) return;
            
            if (SerialPortManager.IsOpen)
            {
                string cmd = txtSend.Text;
                SerialPortManager.SendCommand(cmd);
                txtReceive.AppendText($"[{DateTime.Now:HH:mm:ss}] TX: {cmd}\n");
                txtReceive.ScrollToCaret();
            }
            else
            {
                MessageBox.Show("请先打开串口！");
            }
        }

        private void BtnSettings_Click(object sender, EventArgs e)
        {
            new SettingsForm().ShowDialog();
        }

        private void BtnSystemTest_Click(object sender, EventArgs e)
        {
            new SystemTestForm().ShowDialog();
        }

        private void BtnDataEntry_Click(object sender, EventArgs e)
        {
            // 使用专门的数据录入界面
            new DataEntryForm().ShowDialog();
        }

        private void BtnDataProcessing_Click(object sender, EventArgs e)
        {
            new DataProcessingForm().ShowDialog();
        }

        private void BtnHistoryQuery_Click(object sender, EventArgs e)
        {
            new HistoryQueryForm().ShowDialog();
        }

        private void BtnAnalysis_Click(object sender, EventArgs e)
        {
            new CoalAnalysisForm().Show();
        }

        private void BtnCalibration_Click(object sender, EventArgs e)
        {
            new CalibrationForm().Show();
        }

        private void BtnHeatCapacityQuery_Click(object sender, EventArgs e)
        {
            new HeatCapacityQueryForm().ShowDialog();
        }
    }
}