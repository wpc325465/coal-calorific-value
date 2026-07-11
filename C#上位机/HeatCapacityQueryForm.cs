using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace coal_Calorific
{
    public class HeatCapacityQueryForm : Form
    {
        private DataGridView dgvResults;
        private Label lblResult;
        
        public HeatCapacityQueryForm()
        {
            this.Text = "热容量查询";
            this.Size = new Size(800, 480);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.BackColor = Color.FromArgb(50, 50, 150); // Deep blue theme

            InitializeUI();
            LoadData();
        }

        private void InitializeUI()
        {
            // Title
            Label lblTitle = new Label();
            lblTitle.Text = "标定查询";
            lblTitle.Font = new Font("微软雅黑", 20, FontStyle.Bold);
            lblTitle.ForeColor = Color.Yellow;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(30, 20);
            this.Controls.Add(lblTitle);

            // DataGridView
            dgvResults = new DataGridView();
            dgvResults.Location = new Point(30, 80);
            dgvResults.Size = new Size(550, 280);
            dgvResults.BackgroundColor = Color.White;
            dgvResults.AllowUserToAddRows = false;
            dgvResults.RowHeadersVisible = false;
            dgvResults.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvResults.Font = new Font("Arial", 14);
            dgvResults.RowTemplate.Height = 40;
            
            // Columns
            DataGridViewCheckBoxColumn colCheck = new DataGridViewCheckBoxColumn();
            colCheck.HeaderText = "选择";
            colCheck.Width = 60;
            dgvResults.Columns.Add(colCheck);

            DataGridViewTextBoxColumn colIndex = new DataGridViewTextBoxColumn();
            colIndex.HeaderText = "序号";
            colIndex.Width = 60;
            dgvResults.Columns.Add(colIndex);

            DataGridViewTextBoxColumn colWeight = new DataGridViewTextBoxColumn();
            colWeight.HeaderText = "样品重量";
            colWeight.Width = 150;
            dgvResults.Columns.Add(colWeight);

            DataGridViewTextBoxColumn colHeat = new DataGridViewTextBoxColumn();
            colHeat.HeaderText = "热容量E";
            colHeat.Width = 200;
            dgvResults.Columns.Add(colHeat);

            this.Controls.Add(dgvResults);

            // Right Side Buttons
            int btnX = 620;
            int btnY = 80;
            int gapY = 80;

            Button btnReturn = CreateButton("返回", btnX, 20, Color.DodgerBlue); // Top right
            btnReturn.Click += (s, e) => this.Close();

            Button btnDelete = CreateButton("删除选中", btnX, 150, Color.DodgerBlue);
            btnDelete.Click += BtnDelete_Click;

            Button btnAverage = CreateButton("保存平均值", btnX, 250, Color.DodgerBlue);
            btnAverage.Click += BtnAverage_Click;

            // Bottom Result Display
            Label lblResultTitle = new Label();
            lblResultTitle.Text = "热容量";
            lblResultTitle.Font = new Font("微软雅黑", 16, FontStyle.Bold);
            lblResultTitle.ForeColor = Color.White;
            lblResultTitle.Location = new Point(620, 340);
            lblResultTitle.AutoSize = true;
            this.Controls.Add(lblResultTitle);

            lblResult = new Label();
            lblResult.Text = "0.00";
            lblResult.Font = new Font("Arial", 24, FontStyle.Bold);
            lblResult.ForeColor = Color.Red;
            lblResult.BackColor = Color.White;
            lblResult.TextAlign = ContentAlignment.MiddleCenter;
            lblResult.Location = new Point(600, 380);
            lblResult.Size = new Size(160, 50);
            this.Controls.Add(lblResult);
        }

        private Button CreateButton(string text, int x, int y, Color color)
        {
            Button btn = new Button();
            btn.Text = text;
            btn.Location = new Point(x, y);
            btn.Size = new Size(140, 50);
            btn.Font = new Font("微软雅黑", 12, FontStyle.Bold);
            btn.BackColor = color;
            btn.ForeColor = Color.White;
            this.Controls.Add(btn);
            return btn;
        }

        private void LoadData()
        {
            dgvResults.Rows.Clear();
            var list = CalibrationHistory.Results;
            for (int i = 0; i < list.Count; i++)
            {
                var item = list[i];
                int idx = dgvResults.Rows.Add();
                dgvResults.Rows[idx].Tag = item;
                dgvResults.Rows[idx].Cells[0].Value = false;
                dgvResults.Rows[idx].Cells[1].Value = (i + 1).ToString();
                dgvResults.Rows[idx].Cells[2].Value = item.SampleWeight.ToString("F4");
                dgvResults.Rows[idx].Cells[3].Value = item.HeatCapacity.ToString("F2");
            }
        }

        private void BtnDelete_Click(object sender, EventArgs e)
        {
            var itemsToRemove = dgvResults.Rows.Cast<DataGridViewRow>()
                .Where(row => (bool)row.Cells[0].Value)
                .Select(row => row.Tag as CalibrationResult)
                .ToList();

            if (itemsToRemove.Count == 0)
            {
                MessageBox.Show("请先选择要删除的项目！");
                return;
            }

            if (MessageBox.Show($"确定删除选中的 {itemsToRemove.Count} 条记录吗？", "确认", MessageBoxButtons.YesNo) == DialogResult.Yes)
            {
                foreach (var item in itemsToRemove)
                {
                    CalibrationHistory.Remove(item);
                }
                LoadData();
            }
        }

        private void BtnAverage_Click(object sender, EventArgs e)
        {
            var selectedItems = dgvResults.Rows.Cast<DataGridViewRow>()
                .Where(row => (bool)row.Cells[0].Value)
                .Select(row => row.Tag as CalibrationResult)
                .ToList();

            if (selectedItems.Count == 0)
            {
                MessageBox.Show("请先选择要计算平均值的项目！");
                return;
            }

            double average = selectedItems.Average(x => x.HeatCapacity);
            lblResult.Text = average.ToString("F2");

            if (MessageBox.Show($"计算的平均热容量为 {average:F2} J/K\n是否保存到系统设置？", "保存", MessageBoxButtons.YesNo) == DialogResult.Yes)
            {
                SystemSettings.Instance.HeatCapacity = average;
                SystemSettings.Save();
                MessageBox.Show("系统设置已更新！");
            }
        }
    }
}
