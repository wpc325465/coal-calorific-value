using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;

namespace coal_Calorific
{
    public class CoalAnalysisForm : Form
    {
        // UI Controls
        private Label lblCurrentTemp;
        private Label lblStatus;
        private Label lblBaseTemp;
        private Label lblTime; // Display Experiment Time
        private Chart tempChart;
        private Timer experimentTimer;

        // Experiment Parameters (from SystemSettings)
        // No local variables needed for input, using SystemSettings directly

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

        public CoalAnalysisForm()
        {
            this.Text = "发热量测定试验";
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
            lblStatus.Size = new Size(180, 60);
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
            CreateBtn(rightPanel, "发热量输入", 200, BtnInput_Click);
            CreateBtn(rightPanel, "开始实验", 300, BtnStart_Click);
            CreateBtn(rightPanel, "返回", 480, (s, e) => this.Close());

            // 3. Chart
            tempChart = new Chart();
            tempChart.Location = new Point(0, 60);
            tempChart.Size = new Size(824, 540);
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
            tempChart.SendToBack();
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

        private void BtnInput_Click(object sender, EventArgs e)
        {
            using (var form = new CoalParametersForm())
            {
                if (form.ShowDialog() == DialogResult.OK)
                {
                    MessageBox.Show("参数已更新！");
                }
            }
        }

        private void BtnStart_Click(object sender, EventArgs e)
        {
            if (currentState != State.Idle && currentState != State.Finished)
            {
                if (MessageBox.Show("实验正在进行中，确定要重新开始吗？", "警告", MessageBoxButtons.YesNo) == DialogResult.No)
                    return;
            }

            var s = SystemSettings.Instance;
            
            if (s.ExperimentTime < 10)
            {
                MessageBox.Show("实验时间设置过短！\n为了保证计算准确性，实验时间至少需要10分钟。\n请在系统设置中调整实验时间。", "无法开始", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (s.HeatCapacity <= 0)
            {
                 if (MessageBox.Show("系统热容量尚未标定 (E=0)！\n继续实验将无法计算发热量。\n是否仍要开始？", "警告", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.No)
                    return;
            }

            totalExperimentDuration = s.ExperimentTime * 60;

            // Reset
            recordedData.Clear();
            tempChart.Series["TempSeries"].Points.Clear();
            tempChart.Series["BaselineSeries"].Points.Clear();
            isIgnited = false;
            baselineTemp = 0;
            lblBaseTemp.Text = "基点: --.--";
            lblStatus.Text = "开始试验";
            lblTime.Text = "";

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
                    stateCounter = s.WaterInjectionTime;
                    lblStatus.Text = "注水中";
                    SendHex("0F AA BB CC DD"); // Start Inject (Updated)
                    break;
                case State.S2_Balance:
                    stateCounter = 30;
                    lblStatus.Text = "正在平衡";
                    SendHex("19 AA BB CC DD"); // Stop Inject (Updated)
                    break;
                case State.S3_Stabilize:
                    stateCounter = 4 * 60;
                    lblStatus.Text = "开始搅拌";
                    SendHex("0E AA BB CC DD"); // Start Stir (Updated)
                    break;
                case State.S4_Initial:
                    experimentSeconds = 0;
                    lblStatus.Text = "正在测温";
                    recordedData.Add(0, currentTemp);
                    break;
                case State.S5_Main:
                    lblStatus.Text = "点火";
                    SendHex("CA AA BB CC DD"); // Ignite (Updated)
                    isIgnited = true;
                    baselineTemp = currentTemp;
                    lblBaseTemp.Text = $"基点: {baselineTemp:F4}";
                    tempChart.Series["BaselineSeries"].Points.AddXY(experimentSeconds, baselineTemp);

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
                    stateCounter = s.DrainTime;
                    lblStatus.Text = "排水中";
                    SendHex("0C AA BB CC DD"); // Start Drain (Updated)
                    SendHex("18 AA BB CC DD");
                    CalculateResult();
                    break;
                case State.Finished:
                    lblStatus.Text = "实验结束";
                    SendHex("16 AA BB CC DD");
                    experimentTimer.Stop();
                    break;
            }
        }

        private void ExperimentTimer_Tick(object sender, EventArgs e)
        {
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

            if (currentState == State.S4_Initial || currentState == State.S5_Main || currentState == State.S6_Final)
            {
                experimentSeconds++;
                lblTime.Text = $"时间: {experimentSeconds / 60:D2}:{experimentSeconds % 60:D2}";
                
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

                if (currentState == State.S4_Initial && experimentSeconds >= 120)
                {
                    EnterState(State.S5_Main);
                }
                
                int finalPeriodStart = totalExperimentDuration - 300;
                if (currentState == State.S5_Main && experimentSeconds >= finalPeriodStart)
                {
                    EnterState(State.S6_Final);
                }
                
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
            
            var points = tempChart.Series["TempSeries"].Points;
            double xValue = currentState >= State.S4_Initial ? experimentSeconds : points.Count;
            points.AddXY(xValue, temp);
            
            // 移除数据点限制，显示完整实验过程
            // 如果内存压力大，可以设置一个很大的上限，比如10000个点
            // if (points.Count > 10000) points.RemoveAt(0);

            if (isIgnited)
            {
                var basePoints = tempChart.Series["BaselineSeries"].Points;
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
                // --- Dickinson Method (Same as Calibration) ---
                if (!recordedData.ContainsKey(0) || !recordedData.ContainsKey(120)) 
                    throw new Exception("缺少主期初(0s或120s)的温度数据。");
                
                double t0 = recordedData.ContainsKey(0) ? recordedData[0] : recordedData.Values.First(); 
                double t120 = recordedData[120];
                double v0 = (t120 - t0) / 120.0; 

                int end = totalExperimentDuration;
                
                // --- FIXED LAST 2 MINUTES STRATEGY ---
                int finalPeriodDuration = 120; 
                int endFinal = end;
                int startFinal = end - finalPeriodDuration;
                
                if (!recordedData.ContainsKey(endFinal) || !recordedData.ContainsKey(startFinal)) 
                    throw new Exception($"缺少末期(最后{finalPeriodDuration}秒)的温度数据。");

                double vn = (recordedData[endFinal] - recordedData[startFinal]) / (double)finalPeriodDuration;
                
                double tStartFinal = recordedData.ContainsKey(startFinal) ? recordedData[startFinal] : 0;
                double tEnd = recordedData.ContainsKey(endFinal) ? recordedData[endFinal] : 0;

                // Find Max Temp and Time
                double maxTemp = -999;
                int maxTime = 120;
                for (int t = 120; t <= end; t++)
                {
                    if (recordedData.ContainsKey(t) && recordedData[t] > maxTemp) { maxTemp = recordedData[t]; maxTime = t; }
                }

                // Find t0.6
                double t60 = baselineTemp + 0.6 * (maxTemp - baselineTemp);
                double tx_sec = 120;
                for (int t = 120; t <= maxTime; t++)
                {
                    if (recordedData.ContainsKey(t) && recordedData[t] >= t60) { tx_sec = t; break; }
                }

                // Calculate Cooling Correction (c) and True Rise (dt)
                double c = -1 * (v0 * (tx_sec - 120) + vn * (end - tx_sec));
                double dt = (maxTemp - baselineTemp) + c;
                // ----------------------------------------------

                // --- Coal Calorific Value Calculation ---
                var s = SystemSettings.Instance;
                double E = s.HeatCapacity;
                
                if (E <= 0) throw new Exception("热容量未标定(E=0)，无法计算结果。");

                // Calculate Heat Corrections
                double q_wire = s.IgnitionHeat; // J
                // Calculate Additive Heat (Input Weight * System Additive Heat Value J/g)
                // 注意：添加物重量应该是纸的重量（不包括样品重量）
                double q_additive = (s.CoalAdditiveWeight > 0) ? s.CoalAdditiveWeight * s.AdditiveHeat : 0;
                
                // 验证：如果计算结果可能异常，给出警告
                double totalHeat = E * dt;
                double deductedHeat = q_wire + q_additive;
                if (totalHeat < deductedHeat)
                {
                    string warningMsg = $"警告：计算参数异常！\n\n" +
                        $"总热量 (E×dt) = {totalHeat:F2} J\n" +
                        $"扣除热量 (点火热+添加物热) = {deductedHeat:F2} J\n" +
                        $"其中：点火热 = {q_wire:F1} J\n" +
                        $"      添加物热 = {q_additive:F1} J (添加物重量 {s.CoalAdditiveWeight:F4} g × 热值 {s.AdditiveHeat:F0} J/g)\n\n" +
                        $"如果结果出现负数，请检查：\n" +
                        $"1. 添加物重量是否正确（应该只输入纸的重量，不包括样品重量）\n" +
                        $"2. 添加物热值是否正确（系统设置中应为16200 J/g）\n" +
                        $"3. 温升dt是否正常（实验是否成功）";
                    MessageBox.Show(warningMsg, "计算警告", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                
                // 1. Q_b_ad (Bomb Calorific Value)
                // Q_b_ad = (E * dt - q_wire - q_additive) / m
                double q_b_ad = (E * dt - q_wire - q_additive) / s.CoalSampleWeight; // J/g

                // 2. Q_gr_ad (Gross Calorific Value, Air Dry)
                // Q_gr_ad = Q_b_ad - (94.1 * S_tad + alpha * Q_b_ad)
                // Alpha selection
                double alpha = 0.0010;
                if (q_b_ad > 16700 && q_b_ad <= 25100) alpha = 0.0012;
                else if (q_b_ad > 25100) alpha = 0.0016;

                double q_gr_ad = q_b_ad - (94.1 * s.CoalSulfur + alpha * q_b_ad);

                // 3. Q_gr_d (Gross Calorific Value, Dry)
                // Q_gr_d = Q_gr_ad * 100 / (100 - Mad)
                double q_gr_d = q_gr_ad * 100.0 / (100.0 - s.CoalAnalysisMoisture);

                // 4. Q_net_v_ad (Net Calorific Value, Air Dry)
                // Q_net_v_ad = Q_gr_ad - 206 * H_ad - 23 * Mad
                double q_net_v_ad = q_gr_ad - 206.0 * s.CoalHydrogen - 23.0 * s.CoalAnalysisMoisture;

                // 5. Q_net_v_ar (Net Calorific Value, As Received)
                // Q_net_v_ar = (Q_gr_ad - 206 * H_ad) * (100 - Mt) / (100 - Mad) - 23 * Mt
                double q_net_v_ar = (q_gr_ad - 206.0 * s.CoalHydrogen) * (100.0 - s.CoalTotalMoisture) / (100.0 - s.CoalAnalysisMoisture) - 23.0 * s.CoalTotalMoisture;

                // Prepare Result String
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("=== 计算过程参数 ===");
                sb.AppendLine($"热容量 E = {E:F2} J/K");
                sb.AppendLine($"校正温升 dt = {dt:F4} ℃ (v0={v0:F4}, vn={vn:F4}, c={c:F4})");
                sb.AppendLine($"总热量 (E×dt) = {E * dt:F2} J");
                sb.AppendLine($"点火热 q_wire = {q_wire:F1} J");
                sb.AppendLine($"添加物重量 = {s.CoalAdditiveWeight:F4} g");
                sb.AppendLine($"添加物热值 = {s.AdditiveHeat:F0} J/g");
                sb.AppendLine($"添加物热 q_add = {q_additive:F1} J (={s.CoalAdditiveWeight:F4} × {s.AdditiveHeat:F0})");
                sb.AppendLine($"扣除总热量 = {q_wire + q_additive:F1} J");
                sb.AppendLine($"样品重量 = {s.CoalSampleWeight:F4} g");
                sb.AppendLine($"硝酸校正系数 alpha = {alpha:F4}");
                sb.AppendLine("");
                sb.AppendLine("=== 结果详情 ===");
                sb.AppendLine($"弹筒发热量 Q_b,ad = {q_b_ad:F2} J/g");
                sb.AppendLine($"高位发热量 Q_gr,ad = {q_gr_ad:F2} J/g");
                sb.AppendLine($"干基高位 Q_gr,d = {q_gr_d:F2} J/g");
                sb.AppendLine($"空干基低位 Q_net,v,ad = {q_net_v_ad:F2} J/g");
                sb.AppendLine($"收到基低位 Q_net,v,ar = {q_net_v_ar:F2} J/g");

                // Save Record to History
                var record = new CoalTestRecord
                {
                    SampleId = s.CoalSampleId,
                    TestTime = DateTime.Now,
                    SampleWeight = s.CoalSampleWeight,
                    Sulfur = s.CoalSulfur,
                    Hydrogen = s.CoalHydrogen,
                    TotalMoisture = s.CoalTotalMoisture,
                    AnalysisMoisture = s.CoalAnalysisMoisture,
                    Qb_ad = q_b_ad,
                    Qgr_ad = q_gr_ad,
                    Qgr_d = q_gr_d,
                    Qnet_v_ad = q_net_v_ad,
                    Qnet_v_ar = q_net_v_ar
                };
                HistoryManager.AddRecord(record);

                // Print Result to Serial Port
                PrintResultToSerial(s, dt, q_b_ad, q_gr_ad, q_gr_d, q_net_v_ad, q_net_v_ar);

                // Show Result Dialog
                ShowResultDialog(s.CoalSampleId, q_b_ad, q_gr_ad, q_gr_d, q_net_v_ad, q_net_v_ar);
            }
            catch (Exception ex)
            {
                MessageBox.Show("计算错误: " + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void PrintResultToSerial(SystemSettings s, double dt, double qb, double qgr, double qgrd, double qnet_ad, double qnet_ar)
        {
            if (!SerialPortManager.IsOpen) return;

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("");
            sb.AppendLine("========== 实验结果报告 ==========");
            sb.AppendLine($"时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine("----------------------------------");
            sb.AppendLine("[输入参数]");
            sb.AppendLine($"实验编号: {s.CoalSampleId}");
            sb.AppendLine($"样品重量: {s.CoalSampleWeight:F4} g");
            sb.AppendLine($"全硫 (St,ad): {s.CoalSulfur:F2} %");
            sb.AppendLine($"氢 (Had): {s.CoalHydrogen:F2} %");
            sb.AppendLine($"全水分 (Mt): {s.CoalTotalMoisture:F2} %");
            sb.AppendLine($"分析水 (Mad): {s.CoalAnalysisMoisture:F2} %");
            sb.AppendLine($"添加物重: {s.CoalAdditiveWeight:F4} g");
            sb.AppendLine($"热容量 (E): {s.HeatCapacity:F2} J/K");
            sb.AppendLine($"点火热: {s.IgnitionHeat:F0} J");
            sb.AppendLine("----------------------------------");
            sb.AppendLine("[测定结果]");
            sb.AppendLine($"温升 (ΔT): {dt:F4} K");
            
            sb.AppendLine($"弹筒热量 (Qb,ad): {qb:F0} J/g  |  {(qb/4.1816):F0} Cal/g");
            sb.AppendLine($"高位热量 (Qgr,ad): {qgr:F0} J/g  |  {(qgr/4.1816):F0} Cal/g");
            sb.AppendLine($"干基高位 (Qgr,d): {qgrd:F0} J/g  |  {(qgrd/4.1816):F0} Cal/g");
            sb.AppendLine($"空干基低位 (Qnet,ad): {qnet_ad:F0} J/g  |  {(qnet_ad/4.1816):F0} Cal/g");
            sb.AppendLine($"收到基低位 (Qnet,ar): {qnet_ar:F0} J/g  |  {(qnet_ar/4.1816):F0} Cal/g");
            
            sb.AppendLine("==================================");
            sb.AppendLine("");
            sb.AppendLine("");

            try
            {
                SerialPortManager.SendCommand(sb.ToString());
            }
            catch { }
        }

        private void ShowResultDialog(string id, double qb, double qgr, double qgrd, double qnet_ad, double qnet_ar)
        {
            // 使用专门的结果显示窗口
            new CoalResultForm(id, qb, qgr, qgrd, qnet_ad, qnet_ar).ShowDialog();
        }

        private void SendHex(string hex)
        {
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

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            SerialPortManager.TemperatureReceived -= OnTemperatureReceived;
            experimentTimer.Stop();
            base.OnFormClosing(e);
        }
    }
}
