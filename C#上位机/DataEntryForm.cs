using System;
using System.Drawing;
using System.Windows.Forms;

namespace coal_Calorific
{
    // 专门用于主界面“数据录入”按钮的界面
    // 继承自 CoalParametersForm 以保持界面和逻辑的一致性
    // 数据同样通过 SystemSettings 共享，实现与其他界面的绑定
    public class DataEntryForm : CoalParametersForm
    {
        public DataEntryForm() : base()
        {
            this.Text = "数据录入";
            // 这里可以添加特定于“数据录入”模式的额外逻辑，如果需要的话
        }
    }
}
