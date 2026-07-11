using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace coal_Calorific
{
    public class HistoryQueryForm : Form
    {
        private List<CoalTestRecord> records;
        private int currentIndex = -1;

        // UI Controls
        private Label lblId;
        private Label lblTime;
        private Label lblWeight;
        private Label lblQb; // 弹筒热量
        private Label lblSulfur;
        private Label lblHydrogen;
        private Label lblTotalMoisture;
        private Label lblAnalysisMoisture;
        
        private Label lblResQgr_ad;
        private Label lblResQgr_d;
        private Label lblResQnet_ad;
        private Label lblResQnet_ar;

        private Button btnPrev;
        private Button btnNext;

        public HistoryQueryForm()
        {
            this.Text = "历史数据查询";
            this.Size = new Size(1024, 600);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.BackColor = Color.FromArgb(50, 50, 150);

            InitializeUI();
            LoadData();
        }

        private void InitializeUI()
        {
            // Top Bar
            Panel topPanel = new Panel();
            topPanel.Dock = DockStyle.Top;
            topPanel.Height = 50;
            topPanel.BackColor = Color.FromArgb(40, 40, 120);
            this.Controls.Add(topPanel);

            Label lblTitle = new Label();
            lblTitle.Text = "历史数据查询";
            lblTitle.ForeColor = Color.White;
            lblTitle.Font = new Font("微软雅黑", 16, FontStyle.Bold);
            lblTitle.Location = new Point(20, 10);
            lblTitle.AutoSize = true;
            topPanel.Controls.Add(lblTitle);

            Button btnBack = new Button();
            btnBack.Text = "返回";
            btnBack.BackColor = Color.LightSkyBlue;
            btnBack.Location = new Point(900, 10);
            btnBack.Size = new Size(80, 30);
            btnBack.Click += (s, e) => this.Close();
            topPanel.Controls.Add(btnBack);

            // Main Data Area (Based on image layout)
            Panel dataPanel = new Panel();
            dataPanel.Location = new Point(50, 80);
            dataPanel.Size = new Size(800, 450);
            dataPanel.BackColor = Color.Transparent;
            this.Controls.Add(dataPanel);

            // Grid Layout Simulation
            int rowHeight = 60;
            int col1X = 0;
            int col2X = 400;
            
            // Row 1: ID | Time
            lblId = CreateCell(dataPanel, "编号: --", col1X, 0, 400, rowHeight, Color.FromArgb(80, 80, 180));
            lblTime = CreateCell(dataPanel, "时间: --", col2X, 0, 400, rowHeight, Color.FromArgb(80, 80, 180));

            // Row 2: Weight | Qb
            lblWeight = CreateCell(dataPanel, "样品重量: --", col1X, rowHeight, 400, rowHeight, Color.FromArgb(80, 80, 180));
            lblQb = CreateCell(dataPanel, "弹筒: --", col2X, rowHeight, 400, rowHeight, Color.FromArgb(80, 80, 180));

            // Row 3: Sulfur | Hydrogen
            lblSulfur = CreateCell(dataPanel, "硫: --", col1X, rowHeight * 2, 400, rowHeight, Color.FromArgb(80, 80, 180));
            lblHydrogen = CreateCell(dataPanel, "氢: --", col2X, rowHeight * 2, 400, rowHeight, Color.FromArgb(80, 80, 180));

            // Row 4: Total Moisture | Analysis Moisture
            lblTotalMoisture = CreateCell(dataPanel, "全水: --", col1X, rowHeight * 3, 400, rowHeight, Color.FromArgb(80, 80, 180));
            lblAnalysisMoisture = CreateCell(dataPanel, "分析水: --", col2X, rowHeight * 3, 400, rowHeight, Color.FromArgb(80, 80, 180));

            // Results Area (Below Inputs)
            int resY = rowHeight * 4 + 10;
            int resHeight = 180;
            
            // We use a big label or panel for results to mimic the image's dense layout
            // Analysis Base High | Dry Base High
            lblResQgr_ad = CreateCell(dataPanel, "分析基高位: --", col1X, resY, 400, 90, Color.FromArgb(100, 100, 200));
            lblResQgr_d = CreateCell(dataPanel, "干基高位: --", col2X, resY, 400, 90, Color.FromArgb(100, 100, 200));
            
            // Analysis Base Low | Received Base Low
            lblResQnet_ad = CreateCell(dataPanel, "分析基低位: --", col1X, resY + 90, 400, 90, Color.FromArgb(100, 100, 200));
            lblResQnet_ar = CreateCell(dataPanel, "收到基低位: --", col2X, resY + 90, 400, 90, Color.FromArgb(100, 100, 200));


            // Right Controls (Arrows and Print)
            Panel ctrlPanel = new Panel();
            ctrlPanel.Location = new Point(880, 80);
            ctrlPanel.Size = new Size(100, 450);
            this.Controls.Add(ctrlPanel);

            btnPrev = new Button();
            btnPrev.Text = "↑";
            btnPrev.Font = new Font("Arial", 20, FontStyle.Bold);
            btnPrev.BackColor = Color.LightSkyBlue;
            btnPrev.Size = new Size(80, 80);
            btnPrev.Location = new Point(10, 0);
            btnPrev.Click += (s, e) => ShowRecord(currentIndex - 1);
            ctrlPanel.Controls.Add(btnPrev);

            btnNext = new Button();
            btnNext.Text = "↓";
            btnNext.Font = new Font("Arial", 20, FontStyle.Bold);
            btnNext.BackColor = Color.LightSkyBlue;
            btnNext.Size = new Size(80, 80);
            btnNext.Location = new Point(10, 100);
            btnNext.Click += (s, e) => ShowRecord(currentIndex + 1);
            ctrlPanel.Controls.Add(btnNext);

            Button btnDelete = new Button();
            btnDelete.Text = "删除";
            btnDelete.BackColor = Color.IndianRed;
            btnDelete.ForeColor = Color.White;
            btnDelete.Font = new Font("微软雅黑", 12, FontStyle.Bold);
            btnDelete.Size = new Size(80, 80);
            btnDelete.Location = new Point(10, 200);
            btnDelete.Click += BtnDelete_Click;
            ctrlPanel.Controls.Add(btnDelete);

            Button btnPrint = new Button();
            btnPrint.Text = "打印";
            btnPrint.BackColor = Color.LightGreen;
            btnPrint.Font = new Font("微软雅黑", 12, FontStyle.Bold);
            btnPrint.Size = new Size(80, 80);
            btnPrint.Location = new Point(10, 300);
            btnPrint.Click += BtnPrint_Click;
            ctrlPanel.Controls.Add(btnPrint);
        }

        private Label CreateCell(Panel p, string text, int x, int y, int w, int h, Color bg)
        {
            Label lbl = new Label();
            lbl.Text = text;
            lbl.Location = new Point(x, y);
            lbl.Size = new Size(w - 2, h - 2); // Margin
            lbl.BackColor = bg;
            lbl.ForeColor = Color.White; // Yellowish text in image, white here for contrast
            lbl.Font = new Font("微软雅黑", 14, FontStyle.Bold); // Slightly smaller to fit
            lbl.TextAlign = ContentAlignment.MiddleLeft;
            lbl.Padding = new Padding(10, 0, 0, 0);
            lbl.BorderStyle = BorderStyle.FixedSingle;
            p.Controls.Add(lbl);
            return lbl;
        }

        private void LoadData()
        {
            records = HistoryManager.Records;
            if (records != null && records.Count > 0)
            {
                currentIndex = records.Count - 1; // Show latest
                ShowRecord(currentIndex);
            }
            else
            {
                MessageBox.Show("暂无历史记录");
            }
        }

        private void ShowRecord(int index)
        {
            if (records == null || records.Count == 0) return;
            
            // Clamp index
            if (index < 0) index = 0;
            if (index >= records.Count) index = records.Count - 1;
            
            currentIndex = index;
            var r = records[currentIndex];

            // Update UI
            lblId.Text = $"编号: {r.SampleId}";
            lblTime.Text = $"时间: {r.TestTime:yyyy-MM-dd HH:mm}";
            lblWeight.Text = $"样品重量: {r.SampleWeight:F4}";
            lblQb.Text = $"弹筒: {r.Qb_ad:F2}";
            lblSulfur.Text = $"硫: {r.Sulfur:F2}";
            lblHydrogen.Text = $"氢: {r.Hydrogen:F2}";
            lblTotalMoisture.Text = $"全水: {r.TotalMoisture:F2}";
            lblAnalysisMoisture.Text = $"分析水: {r.AnalysisMoisture:F2}";

            // Results with Dual Units
            lblResQgr_ad.Text = FormatDual("分析基: ", r.Qgr_ad);
            lblResQgr_d.Text = FormatDual("干基: ", r.Qgr_d);
            lblResQnet_ad.Text = FormatDual("分析基低位: ", r.Qnet_v_ad);
            lblResQnet_ar.Text = FormatDual("收到基低位: ", r.Qnet_v_ar);

            // Button State
            btnPrev.Enabled = currentIndex > 0;
            btnNext.Enabled = currentIndex < records.Count - 1;
        }

        private string FormatDual(string prefix, double valJ)
        {
            double valCal = valJ / 4.1816;
            return $"{prefix}\n{valJ:F0} J  {valCal:F0} Cal";
        }

        private void BtnDelete_Click(object sender, EventArgs e)
        {
            if (currentIndex < 0 || records == null || records.Count == 0) return;

            var result = MessageBox.Show("确定要删除当前显示的这条记录吗？", "确认删除", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (result == DialogResult.Yes)
            {
                HistoryManager.DeleteRecord(currentIndex);
                records = HistoryManager.Records; // Reload reference
                
                if (records.Count == 0)
                {
                    currentIndex = -1;
                    ClearUI();
                    MessageBox.Show("所有记录已删除。");
                }
                else
                {
                    // Adjust index if needed (e.g. if we deleted the last one)
                    if (currentIndex >= records.Count) currentIndex = records.Count - 1;
                    ShowRecord(currentIndex);
                }
            }
        }

        private void ClearUI()
        {
            lblId.Text = "编号: --";
            lblTime.Text = "时间: --";
            lblWeight.Text = "样品重量: --";
            lblQb.Text = "弹筒: --";
            lblSulfur.Text = "硫: --";
            lblHydrogen.Text = "氢: --";
            lblTotalMoisture.Text = "全水: --";
            lblAnalysisMoisture.Text = "分析水: --";
            lblResQgr_ad.Text = "分析基高位: --";
            lblResQgr_d.Text = "干基高位: --";
            lblResQnet_ad.Text = "分析基低位: --";
            lblResQnet_ar.Text = "收到基低位: --";
            btnPrev.Enabled = false;
            btnNext.Enabled = false;
        }

        private void BtnPrint_Click(object sender, EventArgs e)
        {
            if (currentIndex < 0 || records == null || records.Count == 0) return;
            if (!SerialPortManager.IsOpen)
            {
                MessageBox.Show("串口未打开！");
                return;
            }

            var r = records[currentIndex];
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("========== 历史数据打印 ==========");
            sb.AppendLine($"时间: {r.TestTime:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine($"编号: {r.SampleId}");
            sb.AppendLine($"样品重量: {r.SampleWeight:F4} g");
            sb.AppendLine($"硫: {r.Sulfur:F2} %  氢: {r.Hydrogen:F2} %");
            sb.AppendLine($"全水: {r.TotalMoisture:F2} %  分析水: {r.AnalysisMoisture:F2} %");
            sb.AppendLine("----------------------------------");
            sb.AppendLine($"弹筒热量: {r.Qb_ad:F0} J/g");
            sb.AppendLine($"分析基高位: {r.Qgr_ad:F0} J/g");
            sb.AppendLine($"干基高位: {r.Qgr_d:F0} J/g");
            sb.AppendLine($"分析基低位: {r.Qnet_v_ad:F0} J/g");
            sb.AppendLine($"收到基低位: {r.Qnet_v_ar:F0} J/g");
            sb.AppendLine("==================================");
            sb.AppendLine("");
            sb.AppendLine("");

            try
            {
                SerialPortManager.SendCommand(sb.ToString());
                MessageBox.Show("已发送打印指令");
            }
            catch (Exception ex)
            {
                MessageBox.Show("打印失败: " + ex.Message);
            }
        }
    }
}
