#include "ad7190.h"
// 注意：51单片机通常没有标准math.h库，使用简化计算避免sqrt函数

// 延时函数
void Delay_us(unsigned int us)
{
    unsigned int i;
    while(us--)
    {
        for(i = 0; i < 2; i++); // 减少延时，提高SPI速率 (11.0592MHz)
    }
}

void Delay_ms(unsigned int ms)
{
    unsigned int i;
    while(ms--)
    {
        for(i = 0; i < 1000; i++); // 大约1ms延时
    }
}

// SPI初始化 - 模式3 (CPOL=1, CPHA=1)
void AD7190_SPI_Init(void)
{
    // 设置SPI引脚为推挽输出
    P1M1 &= ~0xC0; // P1.6, P1.7清零
    P1M0 |= 0xC0;  // P1.6, P1.7置1 (推挽输出)
    
    // 设置MISO为输入
    P5M1 |= 0x10;  // P5.4置1
    P5M0 &= ~0x10; // P5.4清零 (高阻输入)
    
    // 初始化SPI引脚状态 (模式3: CPOL=1, CPHA=1)
    AD7190_SCLK = 1; // 空闲时时钟为高电平
    AD7190_DIN = 1;  // 数据线拉高
}

// SPI读写一个字节 - 模式3
unsigned char AD7190_SPI_ReadWrite(unsigned char dat)
{
    unsigned char i;
    unsigned char read_dat = 0;
    
    for(i = 0; i < 8; i++)
    {
        // 模式3: 在时钟下降沿设置数据
        AD7190_SCLK = 0;
        
        // 发送数据 (MSB先行)
        if(dat & 0x80)
            AD7190_DIN = 1;
        else
            AD7190_DIN = 0;
        
        dat <<= 1;
        // 减少延时
        
        // 模式3: 在时钟上升沿读取数据
        AD7190_SCLK = 1;
        
        read_dat <<= 1;
        if(AD7190_DOUT)
            read_dat |= 0x01;
            
        // 减少延时
    }
    
    return read_dat;
}

// 专用于连续读取模式的SPI读取函数 - DIN保持低电平
unsigned char AD7190_SPI_ReadWrite_ContinuousMode(void)
{
    unsigned char i;
    unsigned char read_dat = 0;
    
    // 在连续读取模式下，DIN必须保持低电平
    AD7190_DIN = 0;
    
    for(i = 0; i < 8; i++)
    {
        // 模式3: 时钟下降沿
        AD7190_SCLK = 0;
        // 减少延时
        
        // 模式3: 在时钟上升沿读取数据
        AD7190_SCLK = 1;
        
        read_dat <<= 1;
        if(AD7190_DOUT)
            read_dat |= 0x01;
            
        // 减少延时
    }
    
    return read_dat;
}

// AD7190复位
void AD7190_Reset(void)
{
    unsigned char i;
    
    // 发送40个连续的1来复位AD7190
    // 先发送一个字节的0x01，然后发送6个0xFF (总共49个1)
    AD7190_SPI_ReadWrite(0x01);
    for(i = 0; i < 6; i++)
    {
        AD7190_SPI_ReadWrite(0xFF);
    }
    
    // 复位后等待更长时间
    Delay_ms(50);
}

// 等待RDY信号变低
void AD7190_WaitRdyGoLow(void)
{
    unsigned int timeout = 0xFFFF;
    
    while(AD7190_DOUT && timeout--)
    {
        Delay_us(10);
    }
    
    // 如果超时，可能有问题
    if(timeout == 0)
    {
        // 超时了，RDY信号一直为高
        // 这里可以添加错误处理
    }
}

// 写寄存器 (注意大小端问题)
void AD7190_SetRegisterValue(unsigned char registerAddress, unsigned long registerValue, unsigned char bytesNumber)
{
    unsigned char writeCommand[5] = {0, 0, 0, 0, 0};
    unsigned char i;
    
    writeCommand[0] = AD7190_COMM_WRITE | AD7190_COMM_ADDR(registerAddress);
    
    // 高字节先发送 (大端模式)
    for(i = 0; i < bytesNumber; i++)
    {
        writeCommand[i + 1] = (unsigned char)(registerValue >> ((bytesNumber - 1 - i) * 8));
    }
    
    // 发送命令和数据
    for(i = 0; i <= bytesNumber; i++)
    {
        AD7190_SPI_ReadWrite(writeCommand[i]);
    }
}

// 读寄存器 (注意大小端问题)
unsigned long AD7190_GetRegisterValue(unsigned char registerAddress, unsigned char bytesNumber)
{
    unsigned char address;
    unsigned long buffer = 0;
    unsigned char i;
    unsigned char read_dat;
    
    address = AD7190_COMM_READ | AD7190_COMM_ADDR(registerAddress);
    
    // 发送读命令
    AD7190_SPI_ReadWrite(address);
    
    // 读取数据 (高字节先接收)
    for(i = 0; i < bytesNumber; i++)
    {
        read_dat = AD7190_SPI_ReadWrite(0xFF);
        buffer = (buffer << 8) + read_dat;
    }
    
    return buffer;
}

// AD7190初始化
unsigned char AD7190_Init(void)
{
    unsigned long regVal = 0;
    
    AD7190_SPI_Init();
    AD7190_Reset();
    
    // 等待至少500us
    Delay_ms(10); // 增加延时到10ms
    
    // 读取ID寄存器
    regVal = AD7190_GetRegisterValue(AD7190_REG_ID, 1);
    
    // 添加调试信息
    // 这里可以通过串口输出读取到的ID值进行调试
    
    if((regVal & AD7190_ID_MASK) == ID_AD7190)
    {
        return 1; // 初始化成功
    }
    else
    {
        return 0; // 初始化失败
    }
}

// RTD温度测量配置 - 测量AIN1-AIN2差分电压
void AD7190_RTD_Config(void)
{
    unsigned long mode_reg = 0;
    unsigned long conf_reg = 0;
    
    // 模式寄存器配置 - 连续转换模式
    mode_reg = AD7190_MODE_SEL(AD7190_MODE_CONT) |      // 连续转换模式
               AD7190_MODE_DAT_STA |                    // 包含状态信息
               AD7190_MODE_CLKSRC(AD7190_CLK_INT) |     // 内部时钟
               AD7190_MODE_SINC3 |                      // SINC3滤波器
               AD7190_MODE_RATE(480);                   // 采样率约10Hz
    
    // 配置寄存器设置 - 测量AIN1-AIN2差分电压
    conf_reg = AD7190_CONF_CHOP |                       // 使能斩波，减少噪声
               AD7190_CONF_REFSEL0 |                    // 外部基准REFIN1 (1.25V)
               AD7190_CONF_BIPOLAR |                    // 双极性模式（-1.25V到+1.25V）
               AD7190_CONF_CHAN(AD7190_CH_AIN1P_AIN2M) | // AIN1(+) - AIN2(-)
               AD7190_CONF_GAIN(AD7190_CONF_GAIN_1) |   // 增益1（满量程±1.25V）
               AD7190_CONF_BUF;                         // 使能输入缓冲器
    
    // 写入寄存器
    AD7190_SetRegisterValue(AD7190_REG_MODE, mode_reg, 3);
    AD7190_SetRegisterValue(AD7190_REG_CONF, conf_reg, 3);
    
    // 等待配置生效
    Delay_ms(200);
    
    // 启动连续读取模式
    AD7190_Continuous_ReadData(1);
    
    // 在连续读取模式下，DIN保持低电平
    AD7190_DIN = 0;
}

// 使能连续读取模式
void AD7190_Continuous_ReadData(unsigned char cread)
{
    unsigned char registerWord = 0;
    
    if(cread == 1)
    {
        registerWord = 0x5C; // 连续读取数据寄存器
    }
    else
    {
        AD7190_WaitRdyGoLow();
        registerWord = 0x58; // 单次读取
    }
    
    AD7190_SPI_ReadWrite(registerWord);
}

// 获取ADC数据 (连续读取模式)
unsigned long AD7190_Get_ADC_Data(void)
{
    unsigned char reg_dat[4] = {0};
    unsigned long result = 0;
    unsigned char i;
    
    AD7190_WaitRdyGoLow();
    
    // 连续读取模式下，直接读取4字节数据，不需要发送命令
    // 重要：保持DIN为低电平，只提供时钟信号
    for(i = 0; i < 4; i++)
    {
        reg_dat[i] = AD7190_SPI_ReadWrite_ContinuousMode();
    }
    
    // 组合成32位数据 (大端模式)
    result = ((unsigned long)reg_dat[0] << 24) | 
             ((unsigned long)reg_dat[1] << 16) | 
             ((unsigned long)reg_dat[2] << 8) | 
             reg_dat[3];
    
    return result;
}

// 单次读取ADC数据 (用于调试)
unsigned long AD7190_SingleRead(void)
{
    unsigned char address;
    unsigned char reg_dat[4] = {0};
    unsigned long result = 0;
    unsigned char i;
    
    // 等待转换完成
    AD7190_WaitRdyGoLow();
    
    // 发送读数据寄存器命令
    address = AD7190_COMM_READ | AD7190_COMM_ADDR(AD7190_REG_DATA);
    AD7190_SPI_ReadWrite(address);
    
    // 读取4字节数据
    for(i = 0; i < 4; i++)
    {
        reg_dat[i] = AD7190_SPI_ReadWrite(0xFF);
    }
    
    // 组合成32位数据
    result = ((unsigned long)reg_dat[0] << 24) | 
             ((unsigned long)reg_dat[1] << 16) | 
             ((unsigned long)reg_dat[2] << 8) | 
             reg_dat[3];
    
    return result;
}

// 计算PT1000电阻值（根据惠斯通电桥原理）
// 电路结构：
//   参考臂：R14(1k) + R13(1k) 分压，中点A6=1.25V连接到AIN1
//   测量臂：PT1000 + R12(1k) 分压，中点连接到AIN2
//   激励电压：2.5V和AGND
// 根据电压分配器原理：V_AIN2 = 2.5V × R12 / (R_PT1000 + R12)
// 因此：R_PT1000 = R12 × (2.5V - V_AIN2) / V_AIN2
// 参数：diff_voltage = AIN1 - AIN2 (单位：V)
// 返回：PT1000电阻值（单位：Ω）
float AD7190_CalculateRTDResistance(float diff_voltage)
{
    float v_ain2;           // AIN2的电压
    float v_ain1 = 1.25f;   // AIN1的参考电压（来自分压电路）
    float v_supply = 2.5f;  // 电源电压
    float r12 = 1000.0f;    // 激励电阻R12 (1kΩ)
    float r_pt1000;         // PT1000电阻值
    
    // 计算AIN2的电压
    v_ain2 = v_ain1 - diff_voltage;
    
    // 根据惠斯通电桥的电压分配器原理计算PT1000电阻
    // V_AIN2 = 2.5V × R12 / (R_PT1000 + R12)
    // 变换得到：R_PT1000 = R12 × (2.5V - V_AIN2) / V_AIN2
    if(v_ain2 > 0.001f)  // 避免除零
    {
        r_pt1000 = r12 * (v_supply - v_ain2) / v_ain2;
    }
    else
    {
        r_pt1000 = 1000.0f; // 默认值（0°C时的电阻）
    }
    
    return r_pt1000;
}

// PT1000电阻转温度（简化公式，支持负温度，在-20°C到100°C范围内精度较好）
// 参数：r_pt1000 - PT1000电阻值（单位：Ω）
// 返回：温度值（单位：°C，可为负值）
float AD7190_ConvertToTemperature(float r_pt1000)
{
    float temperature;
    float r0 = 1000.0f;  // PT1000在0°C时的电阻值
    float alpha = 0.00385f; // PT1000的温度系数（简化值）
    
    // 简化公式：R(t) = R0 × (1 + α × t)
    // 因此：t = (R(t) / R0 - 1) / α
    temperature = (r_pt1000 / r0 - 1.0f) / alpha;
    
    return temperature;
}

//// 简单的平方根函数（用于51单片机，避免使用math.h）
//// 使用牛顿迭代法
//static float simple_sqrt(float x)
//{
//    float guess = x / 2.0f;
//    float prev_guess;
//    unsigned char i;
//    
//    if(x <= 0.0f) return 0.0f;
//    
//    // 迭代5次通常足够精确
//    for(i = 0; i < 5; i++)
//    {
//        prev_guess = guess;
//        guess = (guess + x / guess) / 2.0f;
//        // 如果变化很小，提前退出
//        if((guess - prev_guess) < 0.001f && (guess - prev_guess) > -0.001f)
//            break;
//    }
//    
//    return guess;
//}

// 更精确的PT1000温度计算（Callendar-Van Dusen方程，0-850°C）
//// 参数：r_pt1000 - PT1000电阻值（单位：Ω）
//// 返回：温度值（单位：°C）
//float AD7190_ConvertToTemperature_Precise(float r_pt1000)
//{
//    float temperature;
//    float r0 = 1000.0f;  // PT1000在0°C时的电阻值
//    float a = 3.9083e-3f;  // A系数
//    float b = -5.775e-7f;  // B系数
//    float ratio;
//    
//    ratio = r_pt1000 / r0;
//    
//    // 对于0°C到850°C：R(t) = R0 × (1 + A×t + B×t²)
//    // 使用二次方程求解：B×t² + A×t + (1 - ratio) = 0
//    if(ratio >= 1.0f)  // 温度 >= 0°C
//    {
//        // 正温度范围：使用二次方程求解
//        float discriminant = a * a - 4.0f * b * (1.0f - ratio);
//        if(discriminant >= 0)
//        {
//            // 使用正根（因为温度为正）
//            temperature = (-a + simple_sqrt(discriminant)) / (2.0f * b);
//        }
//        else
//        {
//            // 如果判别式小于0，使用简化公式
//            temperature = (ratio - 1.0f) / a;
//        }
//    }
//    else  // 温度 < 0°C（负温度范围）
//    {
//        // 负温度范围需要更复杂的计算
//        // 简化处理：使用线性近似
//        temperature = (ratio - 1.0f) / a;
//    }
//    
//    return temperature;
//}

