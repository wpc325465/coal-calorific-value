using System;
using System.Drawing;
using System.Windows.Forms;

namespace coal_Calorific
{
    public class SystemTestForm : Form
    {
        public SystemTestForm()
        {
            this.Text = "系统测试";
            this.Size = new Size(1024, 600);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.BackColor = Color.FromArgb(50, 50, 150); // 深蓝色背景

            InitializeUI();
        }

        private void InitializeUI()
        {
            // 1. 顶部标题栏
            Panel topPanel = new Panel();
            topPanel.Dock = DockStyle.Top;
            topPanel.Height = 60;
            topPanel.BackColor = Color.FromArgb(40, 40, 120);
            this.Controls.Add(topPanel);

            Label lblTitle = new Label();
            lblTitle.Text = "系统测试";
            lblTitle.ForeColor = Color.White;
            lblTitle.Font = new Font("微软雅黑", 16, FontStyle.Bold);
            lblTitle.Location = new Point(20, 15);
            lblTitle.AutoSize = true;
            topPanel.Controls.Add(lblTitle);

            Label lblTime = new Label();
            lblTime.Text = DateTime.Now.ToString("HH:mm:ss");
            lblTime.ForeColor = Color.White;
            lblTime.Font = new Font("Arial", 16);
            lblTime.Location = new Point(450, 15);
            lblTime.AutoSize = true;
            topPanel.Controls.Add(lblTime);

            // 时间更新定时器
            Timer timeTimer = new Timer();
            timeTimer.Interval = 1000;
            timeTimer.Tick += (s, e) => lblTime.Text = DateTime.Now.ToString("HH:mm:ss");
            timeTimer.Start();

            Button btnBack = new Button();
            btnBack.Text = "返回";
            btnBack.Font = new Font("微软雅黑", 12);
            btnBack.Size = new Size(80, 40);
            btnBack.Location = new Point(900, 10);
            btnBack.Click += (s, e) => this.Close();
            topPanel.Controls.Add(btnBack);

            // 2. 按钮区域
            Panel btnPanel = new Panel();
            btnPanel.Size = new Size(900, 200);
            btnPanel.Location = new Point(60, 150);
            btnPanel.BackColor = Color.Transparent;
            this.Controls.Add(btnPanel);

            int btnWidth = 140;
            int btnHeight = 140;
            int gap = 30;
            int startX = 30;

            // 创建5个大按钮
            // 点火测试
            CreateTestButton(btnPanel, "点火测试", startX, 0, Color.LightSkyBlue, 
                "CA AA BB CC DD"); 
            
            // 搅拌测试
            CreateTestButton(btnPanel, "搅拌测试", startX + (btnWidth + gap) * 1, 0, Color.LightSkyBlue, 
                "0E AA BB CC DD");

            // 停止测试 (发送所有关闭指令)
            CreateTestButton(btnPanel, "停止测试", startX + (btnWidth + gap) * 2, 0, Color.LightCoral, 
                null, true); // 特殊处理

            // 注水测试
            CreateTestButton(btnPanel, "注水测试", startX + (btnWidth + gap) * 3, 0, Color.LightSkyBlue, 
                "0F AA BB CC DD");

            // 排水测试
            CreateTestButton(btnPanel, "排水测试", startX + (btnWidth + gap) * 4, 0, Color.LightSkyBlue, 
                "0C AA BB CC DD");
        }

        private void CreateTestButton(Panel panel, string text, int x, int y, Color color, string hexCode, bool isStopBtn = false)
        {
            Button btn = new Button();
            btn.Text = text;
            btn.Location = new Point(x, y);
            btn.Size = new Size(140, 140);
            btn.Font = new Font("微软雅黑", 14, FontStyle.Bold);
            btn.BackColor = color;
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            
            // 图标模拟（简单文字布局）
            btn.TextAlign = ContentAlignment.BottomCenter;
            btn.Padding = new Padding(0, 0, 0, 20);

            if (isStopBtn)
            {
                btn.Click += (s, e) => StopAll();
            }
            else
            {
                btn.Click += (s, e) => SendHex(hexCode);
            }

            panel.Controls.Add(btn);
        }

        private void SendHex(string hex)
        {
            try
            {
                if (string.IsNullOrEmpty(hex)) return;
                string[] parts = hex.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                byte[] bytes = new byte[parts.Length];
                for (int i = 0; i < parts.Length; i++)
                {
                    bytes[i] = Convert.ToByte(parts[i], 16);
                }
                SerialPortManager.SendBytes(bytes);
            }
            catch
            {
                // 静默处理错误，不显示提示
            }
        }

        private void StopAll()
        {
            // 发送四个关闭指令
            // 停止点火: 15 AA BB CC DD
            // 停止搅拌: 18 AA BB CC DD
            // 停止注水: 19 AA BB CC DD
            // 停止排水: 16 AA BB CC DD
            
            try
            {
                SendHex("15 AA BB CC DD"); // Stop Ignite
                System.Threading.Thread.Sleep(100);
                SendHex("18 AA BB CC DD"); // Stop Stir
                System.Threading.Thread.Sleep(100);
                SendHex("19 AA BB CC DD"); // Stop Inject
                System.Threading.Thread.Sleep(100);
                SendHex("16 AA BB CC DD"); // Stop Drain
            }
            catch
            {
                // 静默处理错误，不显示提示
            }
        }
    }
}
