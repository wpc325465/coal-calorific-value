using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;

namespace coal_Calorific
{
    public class CalibrationForm : Form
    {
        // UI Controls
        private Label lblCurrentTemp;
        private Label lblStatus;
        private Label lblBaseTemp;
        private Label lblTime; // Display Experiment Time
        private Chart tempChart;
        private Timer experimentTimer;

        // Experiment Parameters (from Input or Settings)
        private string sampleId = "001";
        private double sampleWeight = 1.0000;
        private double standardCalorific = 26470; // J/g

        // Experiment State
        private enum State { Idle, S1_Inject, S2_Balance, S3_Stabilize, S4_Initial, S5_Main, S6_Final, S7_Drain, Finished }
        private State currentState = State.Idle;
        
        // Timing Variables
        private int stateCounter = 0; // Countdown for S1-S3, S7
        private int experimentSeconds = 0; // Total seconds for S4-S6
        private int totalExperimentDuration = 15 * 60; // Default 15 min
        
        // Data Recording
        private Dictionary<int, double> recordedData = new Dictionary<int, double>();
        private double baselineTemp = 0.0000;
        private bool isIgnited = false;
        private double currentTemp = 0.0;

        public CalibrationForm()
        {
            this.Text = "热容量标定试验";
            this.Size = new Size(1024, 600);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            
            InitializeUI();

            // Timer Setup
            experimentTimer = new Timer();
            experimentTimer.Interval = 1000; // 1s
            experimentTimer.Tick += ExperimentTimer_Tick;

            // Subscribe to Serial Events
            SerialPortManager.TemperatureReceived += OnTemperatureReceived;
        }

        private void InitializeUI()
        {
            // 1. Top Panel
            Panel topPanel = new Panel();
            topPanel.Dock = DockStyle.Top;
            topPanel.Height = 60;
            topPanel.BackColor = Color.Black;
            this.Controls.Add(topPanel);

            lblCurrentTemp = new Label();
            lblCurrentTemp.Text = "当前温度: 0.0000 ℃";
            lblCurrentTemp.Font = new Font("Arial", 24, FontStyle.Bold);
            lblCurrentTemp.ForeColor = Color.Red;
            lblCurrentTemp.Location = new Point(20, 10);
            lblCurrentTemp.AutoSize = true;
            topPanel.Controls.Add(lblCurrentTemp);

            // 2. Right Panel
            Panel rightPanel = new Panel();
            rightPanel.Dock = DockStyle.Right;
            rightPanel.Width = 200;
            rightPanel.BackColor = Color.Gray;
            this.Controls.Add(rightPanel);

            // Status Title
            Label lblStatusTitle = new Label();
            lblStatusTitle.Text = "当前状态";
            lblStatusTitle.ForeColor = Color.White;
            lblStatusTitle.Font = new Font("微软雅黑", 14, FontStyle.Bold);
            lblStatusTitle.Location = new Point(10, 20);
            lblStatusTitle.AutoSize = true;
            rightPanel.Controls.Add(lblStatusTitle);

            // New Layout: Base Temp -> Status -> Time
            
            // Base Temp Display
            lblBaseTemp = new Label();
            lblBaseTemp.Text = "基点: --.--";
            lblBaseTemp.ForeColor = Color.Lime;
            lblBaseTemp.Font = new Font("微软雅黑", 14, FontStyle.Bold);
            lblBaseTemp.Location = new Point(10, 60);
            lblBaseTemp.Size = new Size(180, 30);
            rightPanel.Controls.Add(lblBaseTemp);

            // Status Content
            lblStatus = new Label();
            lblStatus.Text = "待机中...";
            lblStatus.ForeColor = Color.Yellow;
            lblStatus.Font = new Font("微软雅黑", 14, FontStyle.Bold);
            lblStatus.Location = new Point(10, 100);
            lblStatus.Size = new Size(180, 60); // Increased height for multi-line
            lblStatus.TextAlign = ContentAlignment.TopCenter;
            rightPanel.Controls.Add(lblStatus);

            // Time Display
            lblTime = new Label();
            lblTime.Text = "时间: --:--";
            lblTime.ForeColor = Color.Cyan;
            lblTime.Font = new Font("Arial", 14, FontStyle.Bold);
            lblTime.Location = new Point(10, 170);
            lblTime.Size = new Size(180, 30);
            rightPanel.Controls.Add(lblTime);

            // Buttons
            CreateBtn(rightPanel, "标定输入", 200, BtnInput_Click);
            CreateBtn(rightPanel, "开始实验", 300, BtnStart_Click);
            CreateBtn(rightPanel, "返回", 480, (s, e) => this.Close());

            // 3. Chart
            tempChart = new Chart();
            // tempChart.Dock = DockStyle.Fill; // 改为手动设置位置和大小
            tempChart.Location = new Point(0, 60); // 位于顶部面板下方
            tempChart.Size = new Size(824, 540); // 窗口宽度1024 - 右侧面板200 = 824; 窗口高度600 - 顶部面板60 = 540
            tempChart.BackColor = Color.Black;
            
            ChartArea area = new ChartArea();
            area.Name = "MainArea";
            area.BackColor = Color.Black;
            
            area.AxisX.Title = "时间 (s)";
            area.AxisX.TitleForeColor = Color.White;
            area.AxisX.LabelStyle.ForeColor = Color.White;
            area.AxisX.LineColor = Color.White;
            area.AxisX.MajorGrid.LineColor = Color.FromArgb(64, 64, 64);
            area.AxisX.MajorTickMark.LineColor = Color.White;

            area.AxisY.Title = "温度 (℃)";
            area.AxisY.TitleForeColor = Color.White;
            area.AxisY.LabelStyle.ForeColor = Color.White;
            area.AxisY.LineColor = Color.White;
            area.AxisY.MajorGrid.LineColor = Color.FromArgb(64, 64, 64);
            area.AxisY.MajorTickMark.LineColor = Color.White;
            area.AxisY.LabelStyle.Format = "F2";
            area.AxisY.IsStartedFromZero = false;

            tempChart.ChartAreas.Add(area);

            Series series = new Series("TempSeries");
            series.ChartType = SeriesChartType.Line;
            series.Color = Color.Yellow;
            series.BorderWidth = 2;
            tempChart.Series.Add(series);

            Series baseSeries = new Series("BaselineSeries");
            baseSeries.ChartType = SeriesChartType.Line;
            baseSeries.Color = Color.Lime;
            baseSeries.BorderWidth = 2;
            tempChart.Series.Add(baseSeries);

            this.Controls.Add(tempChart);
            tempChart.SendToBack(); // 将图表置于底层，防止遮挡其他面板
        }

        private void CreateBtn(Panel panel, string text, int y, EventHandler onClick)
        {
            Button btn = new Button();
            btn.Text = text;
            btn.Location = new Point(20, y);
            btn.Size = new Size(160, 60);
            btn.Font = new Font("微软雅黑", 14, FontStyle.Bold);
            btn.BackColor = Color.White;
            if (onClick != null) btn.Click += onClick;
            panel.Controls.Add(btn);
        }

        // --- Logic ---

        private void BtnStart_Click(object sender, EventArgs e)
        {
            if (currentState != State.Idle && currentState != State.Finished)
            {
                if (MessageBox.Show("实验正在进行中，确定要重新开始吗？", "警告", MessageBoxButtons.YesNo) == DialogResult.No)
                    return;
            }

            // Load settings
            var s = SystemSettings.Instance;
            
            // Validate Experiment Time (Minimum 10 minutes required for Dickinson method)
            if (s.ExperimentTime < 10)
            {
                MessageBox.Show("实验时间设置过短！\n为了保证计算准确性，实验时间至少需要10分钟。\n请在系统设置中调整实验时间。", "无法开始", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            totalExperimentDuration = s.ExperimentTime * 60;
            standardCalorific = s.StandardCalorificValue; // Sync standard value

            // Reset
            recordedData.Clear();
            tempChart.Series["TempSeries"].Points.Clear();
            tempChart.Series["BaselineSeries"].Points.Clear();
            isIgnited = false;
            baselineTemp = 0;
            lblBaseTemp.Text = "基点: --.--";
            lblStatus.Text = "开始试验";
            lblTime.Text = "";

            // Start S1 after a short delay
            Timer startDelay = new Timer();
            startDelay.Interval = 1000;
            startDelay.Tick += (s_delay, e_delay) => {
                EnterState(State.S1_Inject);
                startDelay.Stop();
            };
            startDelay.Start();
            
            experimentTimer.Start();
        }

        private void EnterState(State nextState)
        {
            currentState = nextState;
            var s = SystemSettings.Instance;

            switch (currentState)
            {
                case State.S1_Inject:
                    stateCounter = s.WaterInjectionTime; // Default 40s
                    lblStatus.Text = "注水中";
                    SendHex("0F AA BB CC DD"); // Start Inject (Updated)
                    break;
                case State.S2_Balance:
                    stateCounter = 30; // Fixed 30s
                    lblStatus.Text = "正在平衡";
                    SendHex("19 AA BB CC DD"); // Stop Inject (Updated)
                    break;
                case State.S3_Stabilize:
                    stateCounter = 4 * 60; // Fixed 4 min
                    lblStatus.Text = "开始搅拌";
                    SendHex("0E AA BB CC DD"); // Start Stir (Updated)
                    break;
                case State.S4_Initial:
                    experimentSeconds = 0;
                    lblStatus.Text = "正在测温";
                    // Record temperature at the beginning of the main period (t=0)
                    recordedData.Add(0, currentTemp);
                    break;
                case State.S5_Main:
                    lblStatus.Text = "点火";
                    SendHex("CA AA BB CC DD"); // Ignite (Updated)
                    isIgnited = true;
                    baselineTemp = currentTemp; // Record baseline temp at ignition
                    lblBaseTemp.Text = $"基点: {baselineTemp:F4}";
                    tempChart.Series["BaselineSeries"].Points.AddXY(experimentSeconds, baselineTemp);

                    // After 3 seconds, stop ignition and change status
                    Timer ignitionTimer = new Timer();
                    ignitionTimer.Interval = 3000;
                    ignitionTimer.Tick += (s_ignite, e_ignite) => {
                        SendHex("15 AA BB CC DD"); // Stop Ignite (Updated)
                        lblStatus.Text = "正在测温";
                        ignitionTimer.Stop();
                        ignitionTimer.Dispose();
                    };
                    ignitionTimer.Start();
                    break;
                case State.S6_Final:
                    lblStatus.Text = "正在测温";
                    break;
                case State.S7_Drain:
                    stateCounter = s.DrainTime; // Default 60s
                    lblStatus.Text = "排水中";
                    SendHex("0C AA BB CC DD"); // Start Drain (Updated)
                    SendHex("18 AA BB CC DD"); // Stop Stir
                    CalculateResult();
                    break;
                case State.Finished:
                    lblStatus.Text = "实验结束";
                    SendHex("16 AA BB CC DD"); // Stop Drain
                    experimentTimer.Stop();
                    break;
            }
        }

        private void ExperimentTimer_Tick(object sender, EventArgs e)
        {
            // Handle Countdowns (S1-S3, S7)
            if (currentState == State.S1_Inject || currentState == State.S2_Balance || 
                currentState == State.S3_Stabilize || currentState == State.S7_Drain)
            {
                stateCounter--;
                lblTime.Text = $"倒计时: {stateCounter}s";

                if (stateCounter <= 0)
                {
                    if (currentState == State.S1_Inject) EnterState(State.S2_Balance);
                    else if (currentState == State.S2_Balance) EnterState(State.S3_Stabilize);
                    else if (currentState == State.S3_Stabilize) EnterState(State.S4_Initial);
                    else if (currentState == State.S7_Drain) EnterState(State.Finished);
                }
                return;
            }

            // Handle Experiment Time (S4-S6)
            if (currentState == State.S4_Initial || currentState == State.S5_Main || currentState == State.S6_Final)
            {
                experimentSeconds++;
                lblTime.Text = $"时间: {experimentSeconds / 60:D2}:{experimentSeconds % 60:D2}";
                
                // Record Data
                if (!recordedData.ContainsKey(experimentSeconds))
                {
                    recordedData.Add(experimentSeconds, currentTemp);
                }

                // Check for Ignition Failure (1 minute after ignition)
                if (currentState == State.S5_Main && experimentSeconds == 180)
                {
                    if (currentTemp - baselineTemp < 0.2)
                    {
                        experimentTimer.Stop();
                        MessageBox.Show("点火后1分钟内温度未明显上升( < 0.2℃)，点火失败！\n请检查点火丝、电路或氧弹充氧情况。", "点火失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        EnterState(State.Finished);
                        return;
                    }
                }

                // State Transitions based on time
                // S4 -> S5 at 2:00 (120s)
                if (currentState == State.S4_Initial && experimentSeconds >= 120)
                {
                    EnterState(State.S5_Main);
                }
                // S5 -> S6 at (Total - 5min)
                // Default 15min (900s) -> S6 at 600s
                int finalPeriodStart = totalExperimentDuration - 300;
                if (currentState == State.S5_Main && experimentSeconds >= finalPeriodStart)
                {
                    EnterState(State.S6_Final);
                }
                // S6 -> S7 at Total
                if (currentState == State.S6_Final && experimentSeconds >= totalExperimentDuration)
                {
                    EnterState(State.S7_Drain);
                }
            }
        }

        private void OnTemperatureReceived(double temp)
        {
            currentTemp = temp;
            if (this.InvokeRequired)
            {
                this.Invoke(new Action<double>(OnTemperatureReceived), temp);
                return;
            }

            lblCurrentTemp.Text = $"当前温度: {temp:F4} ℃";
            
            // Chart Update
            var points = tempChart.Series["TempSeries"].Points;
            double xValue = currentState >= State.S4_Initial ? experimentSeconds : points.Count;
            points.AddXY(xValue, temp);
            
            // 移除数据点限制，显示完整实验过程
            // 如果内存压力大，可以设置一个很大的上限，比如10000个点
            // if (points.Count > 10000) points.RemoveAt(0);

            // Baseline
            if (isIgnited)
            {
                var basePoints = tempChart.Series["BaselineSeries"].Points;
                // Draw horizontal line
                if (basePoints.Count == 0) basePoints.AddXY(0, baselineTemp);
                basePoints.AddXY(xValue, baselineTemp);
                // 移除数据点限制
                // if (basePoints.Count > 10000) basePoints.RemoveAt(0);
            }

            AdjustYAxis(temp);
            AdjustXAxis(); // 添加X轴自动调整
        }

        private void AdjustYAxis(double current)
        {
            if (tempChart.Series["TempSeries"].Points.Count < 2) return;
            var area = tempChart.ChartAreas[0];
            
            double min = current;
            double max = current;
            
            foreach (var p in tempChart.Series["TempSeries"].Points)
            {
                if (p.YValues[0] < min) min = p.YValues[0];
                if (p.YValues[0] > max) max = p.YValues[0];
            }

            if (isIgnited)
            {
                if (baselineTemp < min) min = baselineTemp;
                if (baselineTemp > max) max = baselineTemp;
            }

            double range = max - min;
            if (range < 0.5)
            {
                double mid = (max + min) / 2.0;
                min = mid - 0.25;
                max = mid + 0.25;
            }
            else
            {
                double padding = range * 0.1;
                min -= padding;
                max += padding;
            }

            area.AxisY.Minimum = min;
            area.AxisY.Maximum = max;
        }

        private void AdjustXAxis()
        {
            var points = tempChart.Series["TempSeries"].Points;
            if (points.Count < 2) return;
            
            var area = tempChart.ChartAreas[0];
            
            // 获取X轴的最小值和最大值
            double minX = double.MaxValue;
            double maxX = double.MinValue;
            
            foreach (var p in points)
            {
                if (p.XValue < minX) minX = p.XValue;
                if (p.XValue > maxX) maxX = p.XValue;
            }
            
            // 如果实验正在进行中，确保X轴范围包含当前时间
            if (currentState >= State.S4_Initial && currentState <= State.S6_Final)
            {
                maxX = Math.Max(maxX, experimentSeconds);
            }
            // 如果实验已结束，确保显示完整的实验时间范围
            else if (currentState == State.Finished && totalExperimentDuration > 0)
            {
                maxX = Math.Max(maxX, totalExperimentDuration);
            }
            
            // 添加一些边距，使图表更美观
            double range = maxX - minX;
            if (range < 1) range = 1; // 避免除零
            double padding = Math.Max(range * 0.05, 10); // 至少10秒的边距
            
            area.AxisX.Minimum = Math.Max(0, minX - padding);
            area.AxisX.Maximum = maxX + padding;
            
            // 确保X轴从0开始（如果数据从0开始）
            if (minX <= 0) area.AxisX.Minimum = 0;
        }

        private void CalculateResult()
        {
            try
            {
                // Dickinson Method Calculation (Robust Version)
                
                // 1. Validate Initial Period Data
                if (!recordedData.ContainsKey(0) || !recordedData.ContainsKey(120)) 
                    throw new Exception("缺少主期初(0s或120s)的温度数据。");
                
                double t0 = recordedData.ContainsKey(0) ? recordedData[0] : recordedData.Values.First(); 
                double t120 = recordedData[120];
                double v0 = (t120 - t0) / 120.0; 

                // 2. 末期冷却率 Vn 计算
                int end = totalExperimentDuration;

                // [备用方案] 智能扫描平滑期
                // 如果将来需要自动寻找最平稳段，可启用此函数
                // int startFinal, endFinal;
                // double vn = CalculateVnDynamic(recordedData, totalExperimentDuration, out startFinal, out endFinal);

                // [当前方案] 固定取最后 2 分钟
                // 简单直接，符合标准操作流程
                int finalPeriodDuration = 120; // 固定 120秒
                int endFinal = end;
                int startFinal = end - finalPeriodDuration;
                
                if (!recordedData.ContainsKey(endFinal) || !recordedData.ContainsKey(startFinal)) 
                    throw new Exception($"缺少末期(最后{finalPeriodDuration}秒)的温度数据。");

                double vn = (recordedData[endFinal] - recordedData[startFinal]) / (double)finalPeriodDuration;
                
                // Define variables for debug info
                double tStartFinal = recordedData.ContainsKey(startFinal) ? recordedData[startFinal] : 0;
                double tEnd = recordedData.ContainsKey(endFinal) ? recordedData[endFinal] : 0;

                // Debug info update
                string finalPeriodInfo = $"Fixed Window: {startFinal}s - {endFinal}s (Slope: {vn:F6})";

                // 3. Find Max Temp and Time
                // Improved: Scan until the very end of the experiment, because in some cases (continuously rising curve),
                // the max temp appears in the final period.
                double maxTemp = -999;
                int maxTime = 120;
                for (int t = 120; t <= end; t++) // Changed from startFinal to end
                {
                    if (recordedData.ContainsKey(t) && recordedData[t] > maxTemp) { maxTemp = recordedData[t]; maxTime = t; }
                }

                // 4. Find t0.6 (Dickinson Point)
                double t60 = baselineTemp + 0.6 * (maxTemp - baselineTemp);
                double tx_sec = 120;
                for (int t = 120; t <= maxTime; t++)
                {
                    if (recordedData.ContainsKey(t) && recordedData[t] >= t60) { tx_sec = t; break; }
                }

                // 5. Calculate Cooling Correction (c)
                double c = -1 * (v0 * (tx_sec - 120) + vn * (end - tx_sec));
                double dt = (maxTemp - baselineTemp) + c;

                var s = SystemSettings.Instance;
                double q_total = (standardCalorific * sampleWeight) + s.IgnitionHeat;
                double E = q_total / dt;

                // Print Result to Serial
                PrintResultToSerial(sampleId, sampleWeight, standardCalorific, dt, E);

                // Show Result Form
                ShowResultDialog(sampleId, sampleWeight, standardCalorific, dt, E);

                // Save after dialog is closed
                var result = new CalibrationResult
                {
                    SampleId = sampleId,
                    SampleWeight = sampleWeight,
                    StandardCalorific = standardCalorific,
                    HeatCapacity = E,
                    TemperatureRise = dt,
                    TestTime = DateTime.Now
                };
                CalibrationHistory.Add(result);

                s.HeatCapacity = E;
                SystemSettings.Save();
            }
            catch (Exception ex)
            {
                MessageBox.Show("计算错误: " + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void PrintResultToSerial(string id, double weight, double stdCal, double tempRise, double heatCapacity)
        {
            if (!SerialPortManager.IsOpen) return;

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("");
            sb.AppendLine("========== 热容量标定报告 ==========");
            sb.AppendLine($"时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine("------------------------------------");
            sb.AppendLine("[输入参数]");
            sb.AppendLine($"实验编号: {id}");
            sb.AppendLine($"样品重量: {weight:F4} g");
            sb.AppendLine($"标准热值: {stdCal:F2} J/g");
            sb.AppendLine("------------------------------------");
            sb.AppendLine("[标定结果]");
            sb.AppendLine($"校正温升 (ΔT): {tempRise:F4} K");
            sb.AppendLine($"热容量 (E): {heatCapacity:F2} J/K");
            sb.AppendLine("====================================");
            sb.AppendLine("");
            sb.AppendLine("");

            try
            {
                SerialPortManager.SendCommand(sb.ToString());
            }
            catch { }
        }

        private void ShowResultDialog(string id, double weight, double stdCal, double tempRise, double heatCapacity)
        {
            new CalibrationResultForm(id, weight, stdCal, tempRise, heatCapacity).ShowDialog();
        }

        private void SendHex(string hex)
        {
            // Parse "CA AA BB..." to bytes
            try
            {
                string[] parts = hex.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                byte[] bytes = new byte[parts.Length];
                for (int i = 0; i < parts.Length; i++)
                {
                    bytes[i] = Convert.ToByte(parts[i], 16);
                }
                SerialPortManager.SendBytes(bytes);
            }
            catch { }
        }

        private void BtnInput_Click(object sender, EventArgs e)
        {
            using (Form inputForm = new Form())
            {
                // Load latest standard calorific value from system settings
                this.standardCalorific = SystemSettings.Instance.StandardCalorificValue;

                inputForm.Text = "参数输入";
                inputForm.Size = new Size(400, 300);
                inputForm.StartPosition = FormStartPosition.CenterParent;
                inputForm.FormBorderStyle = FormBorderStyle.FixedDialog;

                // Controls
                Label lblId = new Label() { Text = "样品编号:", Location = new Point(30, 30) };
                TextBox txtId = new TextBox() { Text = this.sampleId, Location = new Point(150, 30), Width = 200 };

                Label lblWeight = new Label() { Text = "样品重量 (g):", Location = new Point(30, 70) };
                TextBox txtWeight = new TextBox() { Text = this.sampleWeight.ToString("F4"), Location = new Point(150, 70), Width = 200 };

                Label lblCalorific = new Label() { Text = "标准热值 (J/g):", Location = new Point(30, 110) };
                TextBox txtCalorific = new TextBox() { Text = this.standardCalorific.ToString("F2"), Location = new Point(150, 110), Width = 200 };

                Button btnOk = new Button() { Text = "确定", Location = new Point(150, 180), Width = 100, Height = 40, DialogResult = DialogResult.OK };

                inputForm.Controls.AddRange(new Control[] { lblId, txtId, lblWeight, txtWeight, lblCalorific, txtCalorific, btnOk });
                inputForm.AcceptButton = btnOk;

                if (inputForm.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        this.sampleId = txtId.Text;
                        this.sampleWeight = double.Parse(txtWeight.Text);
                        this.standardCalorific = double.Parse(txtCalorific.Text);
                        
                        // Also update system settings standard value
                        SystemSettings.Instance.StandardCalorificValue = this.standardCalorific;
                        SystemSettings.Save();
                        MessageBox.Show("参数已更新！");
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("输入无效，请检查数据格式！\n" + ex.Message);
                    }
                }
            }
        }

        
        /// <summary>
        /// 智能扫描平滑期算法 (备用)
        /// 在实验后半段寻找最平稳的2分钟窗口作为末期
        /// </summary>
        private double CalculateVnDynamic(Dictionary<int, double> recordedData, int totalExperimentDuration, out int bestStart, out int bestEnd)
        {
            int end = totalExperimentDuration;
            
            // 扫描起始点：通常从第8分钟开始（避开主期升温段）
            int scanStart = 8 * 60; 
            // 如果实验时间很短（小于10分钟），则从第5分钟开始扫描
            if (totalExperimentDuration < 10 * 60) scanStart = 5 * 60; 
            
            int windowSize = 120; // 窗口大小：2分钟
            double bestVn = 0;
            double minSlope = 9999; // 用于寻找斜率绝对值最小（最平）的段
            bestStart = end - windowSize; // 默认取最后一段
            bestEnd = end;

            // 确保有足够的数据进行扫描
            if (scanStart + windowSize < totalExperimentDuration)
            {
                // 每隔10秒滑动一次窗口进行扫描
                for (int t = scanStart; t <= totalExperimentDuration - windowSize; t += 10) 
                {
                    if (recordedData.ContainsKey(t) && recordedData.ContainsKey(t + windowSize))
                    {
                        // 计算该窗口的斜率 (温度变化率)
                        double slope = (recordedData[t + windowSize] - recordedData[t]) / (double)windowSize;
                        
                        // 我们倾向于找斜率接近0的（平稳）
                        // 比较斜率绝对值，取最小的那个
                        if (Math.Abs(slope) < Math.Abs(minSlope))
                        {
                            minSlope = slope;
                            bestVn = slope;
                            bestStart = t;
                            bestEnd = t + windowSize;
                        }
                    }
                }
            }
            else
            {
                // 数据量不足时的兜底逻辑：直接取最后一段
                if (recordedData.ContainsKey(end) && recordedData.ContainsKey(end - windowSize))
                    bestVn = (recordedData[end] - recordedData[end - windowSize]) / (double)windowSize;
            }

            return bestVn;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            SerialPortManager.TemperatureReceived -= OnTemperatureReceived;
            experimentTimer.Stop();
            base.OnFormClosing(e);
        }
    }
}
