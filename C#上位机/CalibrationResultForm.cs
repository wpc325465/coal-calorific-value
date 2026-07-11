using System;
using System.Drawing;
using System.Windows.Forms;

namespace coal_Calorific
{
    public class CalibrationResultForm : Form
    {
        public CalibrationResultForm(string id, double weight, double stdCal, double dt, double heatCapacity)
        {
            InitializeUI(id, weight, stdCal, dt, heatCapacity);
        }

        private void InitializeUI(string id, double weight, double stdCal, double dt, double heatCapacity)
        {
            this.Text = "热容量标定结果";
            this.Size = new Size(600, 450);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.BackColor = Color.FromArgb(50, 50, 150); // Same dark blue background

            // Title
            Label lblTitle = new Label();
            lblTitle.Text = "标定结果";
            lblTitle.Font = new Font("微软雅黑", 20, FontStyle.Bold);
            lblTitle.ForeColor = Color.Yellow;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(220, 20);
            this.Controls.Add(lblTitle);

            // Content Panel
            Panel pnlContent = new Panel();
            pnlContent.Location = new Point(40, 80);
            pnlContent.Size = new Size(500, 260);
            pnlContent.BackColor = Color.FromArgb(80, 80, 180);
            this.Controls.Add(pnlContent);

            int startY = 30;
            int gap = 40;

            // 1. ID
            AddResultRow(pnlContent, "实验编号:", id, startY, true);
            
            // Divider
            Label line = new Label();
            line.BorderStyle = BorderStyle.Fixed3D;
            line.Size = new Size(460, 2);
            line.Location = new Point(20, startY + 35);
            pnlContent.Controls.Add(line);

            startY += 50;

            // 2. Data
            AddResultRow(pnlContent, "样品重量:", $"{weight:F4} g", startY);
            startY += gap;
            AddResultRow(pnlContent, "标准热值:", $"{stdCal:F2} J/g", startY);
            startY += gap;
            AddResultRow(pnlContent, "校正温升:", $"{dt:F4} ℃", startY);
            startY += gap;
            AddResultRow(pnlContent, "热容量 (E):", $"{heatCapacity:F2} J/K", startY);

            // OK Button
            Button btnOk = new Button();
            btnOk.Text = "确 定";
            btnOk.Font = new Font("微软雅黑", 14, FontStyle.Bold);
            btnOk.Size = new Size(140, 50);
            btnOk.Location = new Point(220, 360);
            btnOk.BackColor = Color.White;
            btnOk.Click += (s, e) => this.Close();
            this.Controls.Add(btnOk);

            this.AcceptButton = btnOk;
        }

        private void AddResultRow(Panel panel, string label, string value, int y, bool isHighlight = false)
        {
            Label lblName = new Label();
            lblName.Text = label;
            lblName.Font = new Font("微软雅黑", 12, FontStyle.Regular);
            lblName.ForeColor = Color.White;
            lblName.AutoSize = true;
            lblName.Location = new Point(30, y);
            panel.Controls.Add(lblName);

            Label lblValue = new Label();
            lblValue.Text = value;
            lblValue.Font = new Font("Arial", 14, isHighlight ? FontStyle.Bold : FontStyle.Regular);
            lblValue.ForeColor = isHighlight ? Color.Cyan : Color.White;
            lblValue.AutoSize = true;
            lblValue.Location = new Point(250, y - 2);
            panel.Controls.Add(lblValue);
        }
    }
}
