using System;
using System.Drawing;
using System.Windows.Forms;

namespace coal_Calorific
{
    public class CoalResultForm : Form
    {
        public CoalResultForm(string id, double q_b_ad, double q_gr_ad, double q_gr_d, double q_net_v_ad, double q_net_v_ar)
        {
            InitializeUI(id, q_b_ad, q_gr_ad, q_gr_d, q_net_v_ad, q_net_v_ar);
        }

        private void InitializeUI(string id, double q_b_ad, double q_gr_ad, double q_gr_d, double q_net_v_ad, double q_net_v_ar)
        {
            this.Text = "发热量测定结果";
            this.Size = new Size(750, 500); // 增加宽度以容纳双单位
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.BackColor = Color.FromArgb(50, 50, 150); // 深蓝色背景

            // 标题
            Label lblTitle = new Label();
            lblTitle.Text = "测定结果";
            lblTitle.Font = new Font("微软雅黑", 20, FontStyle.Bold);
            lblTitle.ForeColor = Color.Yellow;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(240, 20);
            this.Controls.Add(lblTitle);

            // 容器面板
            Panel pnlContent = new Panel();
            pnlContent.Location = new Point(40, 80);
            pnlContent.Size = new Size(650, 300); // 增加宽度
            pnlContent.BackColor = Color.FromArgb(80, 80, 180); // 稍浅的蓝色衬底
            this.Controls.Add(pnlContent);

            int startY = 30;
            int gap = 40;

            // 1. 编号
            AddResultRow(pnlContent, "实验编号:", id, startY, true);
            
            // 分割线
            Label line = new Label();
            line.BorderStyle = BorderStyle.Fixed3D;
            line.Size = new Size(610, 2); // 增加宽度
            line.Location = new Point(20, startY + 35);
            pnlContent.Controls.Add(line);

            startY += 50;

            // 2. 五大指标
            AddResultRow(pnlContent, "弹筒发热量 (Qb,ad):", FormatDualUnit(q_b_ad), startY);
            startY += gap;
            AddResultRow(pnlContent, "空干基高位 (Qgr,ad):", FormatDualUnit(q_gr_ad), startY);
            startY += gap;
            AddResultRow(pnlContent, "干基高位 (Qgr,d):", FormatDualUnit(q_gr_d), startY);
            startY += gap;
            AddResultRow(pnlContent, "空干基低位 (Qnet,v,ad):", FormatDualUnit(q_net_v_ad), startY);
            startY += gap;
            AddResultRow(pnlContent, "收到基低位 (Qnet,v,ar):", FormatDualUnit(q_net_v_ar), startY);

            // 确认按钮
            Button btnOk = new Button();
            btnOk.Text = "确 定";
            btnOk.Font = new Font("微软雅黑", 14, FontStyle.Bold);
            btnOk.Size = new Size(140, 50);
            btnOk.Location = new Point(300, 400); // 居中
            btnOk.BackColor = Color.White;
            btnOk.Click += (s, e) => this.Close();
            this.Controls.Add(btnOk);

            this.AcceptButton = btnOk;
        }

        private string FormatDualUnit(double valueJoule)
        {
            double valueCal = valueJoule / 4.1816;
            return $"{valueJoule:F0} J/g  |  {valueCal:F0} Cal/g";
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
            lblValue.Location = new Point(260, y - 2); // 调整位置
            panel.Controls.Add(lblValue);
        }
    }
}
