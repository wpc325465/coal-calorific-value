#ifndef __AD7190_H_
#define __AD7190_H_

#include <STC15F2K60S2.H>

// SPI引脚定义 (根据你的连接)
#define AD7190_SCLK    P16  // P1.6
#define AD7190_DIN     P17  // P1.7 (MOSI)
#define AD7190_DOUT    P54  // P5.4 (MISO/RDY)

// AD7190寄存器地址
#define AD7190_REG_COMM         0 // 通信寄存器
#define AD7190_REG_STAT         0 // 状态寄存器
#define AD7190_REG_MODE         1 // 模式寄存器
#define AD7190_REG_CONF         2 // 配置寄存器
#define AD7190_REG_DATA         3 // 数据寄存器
#define AD7190_REG_ID           4 // ID寄存器
#define AD7190_REG_GPOCON       5 // GPOCON寄存器
#define AD7190_REG_OFFSET       6 // 偏移寄存器
#define AD7190_REG_FULLSCALE    7 // 满量程寄存器

// 通信寄存器位定义
#define AD7190_COMM_WEN         (0 << 7)
#define AD7190_COMM_WRITE       (0 << 6)
#define AD7190_COMM_READ        (1 << 6)
#define AD7190_COMM_ADDR(x)     (((x) & 0x7) << 3)
#define AD7190_COMM_CREAD       (1 << 2)

// 模式寄存器位定义
#define AD7190_MODE_SEL(x)      (((unsigned long)(x) & 0x7) << 21)
#define AD7190_MODE_DAT_STA     (1UL << 20)
#define AD7190_MODE_CLKSRC(x)   (((unsigned long)(x) & 0x3) << 18)
#define AD7190_MODE_SINC3       (1UL << 15)
#define AD7190_MODE_ENPAR       (1UL << 13)
#define AD7190_MODE_SCYCLE      (1UL << 11)
#define AD7190_MODE_REJ60       (1UL << 10)
#define AD7190_MODE_RATE(x)     ((x) & 0x3FF)

// 模式选择
#define AD7190_MODE_CONT        0 // 连续转换模式
#define AD7190_MODE_SINGLE      1 // 单次转换模式
#define AD7190_MODE_IDLE        2 // 空闲模式
#define AD7190_MODE_PWRDN       3 // 掉电模式

// 时钟源选择
#define AD7190_CLK_EXT_MCLK1_2  0 // 外部晶振
#define AD7190_CLK_EXT_MCLK2    1 // 外部时钟
#define AD7190_CLK_INT          2 // 内部4.92MHz时钟
#define AD7190_CLK_INT_CO       3 // 内部时钟输出

// 配置寄存器位定义
#define AD7190_CONF_CHOP        (1UL << 23)
#define AD7190_CONF_REFSEL0     (0UL << 20)
#define AD7190_CONF_REFSEL1     (1UL << 20)
#define AD7190_CONF_CHAN(x)     (((unsigned long)(x) & 0xFF) << 8)
#define AD7190_CONF_BURN        (1UL << 7)
#define AD7190_CONF_REFDET      (1UL << 6)
#define AD7190_CONF_BUF         (1UL << 4)
#define AD7190_CONF_BIPOLAR     (0UL << 3)
#define AD7190_CONF_UNIPOLAR    (1UL << 3)
#define AD7190_CONF_GAIN(x)     ((x) & 0x7)

// 通道选择
#define AD7190_CH_AIN1P_AIN2M   0x01 // AIN1(+) - AIN2(-)
#define AD7190_CH_AIN3P_AIN4M   0x02 // AIN3(+) - AIN4(-)
#define AD7190_CH_TEMP_SENSOR   0x04 // 温度传感器
#define AD7190_CH_AIN2P_AIN2M   0x08 // AIN2(+) - AIN2(-)
#define AD7190_CH_AIN1P_AINCOM  0x10 // AIN1(+) - AINCOM
#define AD7190_CH_AIN2P_AINCOM  0x20 // AIN2(+) - AINCOM
#define AD7190_CH_AIN3P_AINCOM  0x40 // AIN3(+) - AINCOM
#define AD7190_CH_AIN4P_AINCOM  0x80 // AIN4(+) - AINCOM

// 增益选择
#define AD7190_CONF_GAIN_1      0 // 增益1
#define AD7190_CONF_GAIN_8      3 // 增益8
#define AD7190_CONF_GAIN_16     4 // 增益16
#define AD7190_CONF_GAIN_32     5 // 增益32
#define AD7190_CONF_GAIN_64     6 // 增益64
#define AD7190_CONF_GAIN_128    7 // 增益128

// ID寄存器
#define ID_AD7190               0x04
#define AD7190_ID_MASK          0x0F

// 函数声明
void AD7190_SPI_Init(void);
unsigned char AD7190_SPI_ReadWrite(unsigned char dat);
unsigned char AD7190_SPI_ReadWrite_ContinuousMode(void);
void AD7190_Reset(void);
unsigned char AD7190_Init(void);
void AD7190_SetRegisterValue(unsigned char registerAddress, unsigned long registerValue, unsigned char bytesNumber);
unsigned long AD7190_GetRegisterValue(unsigned char registerAddress, unsigned char bytesNumber);
void AD7190_WaitRdyGoLow(void);
void AD7190_RTD_Config(void);
float AD7190_ConvertToTemperature(float r_pt1000);
float AD7190_ConvertToTemperature_Precise(float r_pt1000);
void AD7190_Continuous_ReadData(unsigned char cread);
unsigned long AD7190_SingleRead(void);
unsigned long AD7190_Get_ADC_Data(void);
float AD7190_CalculateRTDResistance(float diff_voltage);

#endif