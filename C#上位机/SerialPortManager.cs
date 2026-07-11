using System;
using System.IO.Ports;
using System.Windows.Forms;
using System.Text;

namespace coal_Calorific
{
    public class SerialPortManager
    {
        private static SerialPort _serialPort;
        private static StringBuilder _buffer = new StringBuilder(); // 数据缓冲
        
        // 定义一个事件，当收到温度数据时触发
        public static event Action<double> TemperatureReceived;
        
        // 定义一个事件，当收到原始数据时触发 (用于串口助手显示)
        public static event Action<string> DataReceivedRaw;

        public static bool IsOpen => _serialPort != null && _serialPort.IsOpen;

        // 关闭串口
        public static void Close()
        {
            if (_serialPort != null)
            {
                if (_serialPort.IsOpen)
                {
                    try { _serialPort.Close(); } catch { }
                }
                _serialPort.Dispose();
                _serialPort = null;
            }
        }

        // 初始化串口
        public static void Initialize(string portName, int baudRate)
        {
            Close(); // 确保先关闭旧连接

            try
            {
                _serialPort = new SerialPort(portName, baudRate, Parity.None, 8, StopBits.One);
                _serialPort.DataReceived += _serialPort_DataReceived;
                _serialPort.Open();
                _buffer.Clear(); // 清空缓冲
            }
            catch (Exception ex)
            {
                MessageBox.Show("串口打开失败: " + ex.Message + "\n请检查串口设置。");
            }
        }

        // 接收数据处理
        private static void _serialPort_DataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            try
            {
                if (_serialPort == null || !_serialPort.IsOpen) return;

                // 使用 ReadExisting 读取所有可用数据，避免 ReadLine 阻塞
                string data = _serialPort.ReadExisting();
                if (string.IsNullOrEmpty(data)) return;

                // 触发原始数据事件 (直接显示收到的任何内容，解决主页接收不到数据的问题)
                DataReceivedRaw?.Invoke(data);

                // 拼接到缓冲区进行解析
                _buffer.Append(data);
                string bufferStr = _buffer.ToString();

                // 解析逻辑: 检查换行符 (处理粘包/分包)
                while (bufferStr.Contains("\n"))
                {
                    int newlineIndex = bufferStr.IndexOf("\n");
                    // 提取一行
                    string line = bufferStr.Substring(0, newlineIndex).Trim();
                    
                    // 移除已处理的行 (包括换行符)
                    _buffer.Remove(0, newlineIndex + 1);
                    bufferStr = _buffer.ToString(); // 更新本地引用以供下一次循环检查

                    // More robust temperature parsing
                    if (!string.IsNullOrWhiteSpace(line))
                    {
                        int tempPrefixIndex = line.IndexOf("T:", StringComparison.OrdinalIgnoreCase);
                        if (tempPrefixIndex != -1)
                        {
                            // Extract the substring after "T:"
                            string tempStr = line.Substring(tempPrefixIndex + 2).Trim();
                            
                            // Attempt to parse the extracted string
                            if (double.TryParse(tempStr, out double temp))
                            {
                                TemperatureReceived?.Invoke(temp);
                            }
                        }
                    }
                }
            }
            catch (Exception)
            {
                // 忽略读取过程中的异常，防止导致程序崩溃
            }
        }

        // 发送命令
        public static void SendCommand(string cmd)
        {
            if (_serialPort != null && _serialPort.IsOpen)
            {
                try
                {
                    // 使用 GB2312 编码发送中文，防止乱码
                    Encoding gb2312 = Encoding.GetEncoding("GB2312");
                    
                    byte[] data = gb2312.GetBytes(cmd + "\r\n"); // 手动添加换行符
                    _serialPort.Write(data, 0, data.Length);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("发送失败: " + ex.Message);
                }
            }
        }

        // 发送字节数组
        public static void SendBytes(byte[] buffer)
        {
            if (_serialPort != null && _serialPort.IsOpen)
            {
                try
                {
                    _serialPort.Write(buffer, 0, buffer.Length);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("发送数据失败: " + ex.Message);
                }
            }
        }
    }
}
