#include <STC15F2K60S2.H>
#include <stdio.h>
#include "ad7190.h"

// 调试开关：1=开启调试输出，0=关闭调试输出
#define DEBUG_OUTPUT 0

// 串口接收缓冲区
#define RX_BUFFER_SIZE 5
unsigned char rx_buffer[RX_BUFFER_SIZE];
unsigned char rx_index = 0;
bit rx_complete = 0;
unsigned char rx_timeout = 0;  // 接收超时计数器

// P3.6控制相关变量
bit p36_low_flag = 0;
unsigned char p36_timer = 0;



void Uart1_Isr(void) interrupt 4
{
	if (TI)				//检测串口1发送中断
	{
		TI = 0;			//清除串口1发送中断请求位
	}
	if (RI)				//检测串口1接收中断
	{
		RI = 0;			//清除串口1接收中断请求位
		
		// 接收数据处理
		rx_buffer[rx_index] = SBUF;
		rx_index++;
		rx_timeout = 10;  // 重置超时计数器（500ms）
		
		// 检查是否接收到完整命令
		if(rx_index >= 5)
		{
			rx_complete = 1;
			rx_index = 0;
			rx_timeout = 0;
		}
		
		// 防止缓冲区溢出
		if(rx_index >= RX_BUFFER_SIZE)
		{
			rx_index = 0;
			rx_timeout = 0;
		}
	}
}

void Uart1_Init(void)	//9600bps@11.0592MHz
{
	SCON = 0x50;		//8位数据,可变波特率
	AUXR &= 0xBF;		//定时器时钟12T模式
	AUXR &= 0xFE;		//串口1选择定时器1为波特率发生器
	TMOD &= 0x0F;		//设置定时器模式
	TL1 = 0xE8;			//设置定时初始值
	TH1 = 0xFF;			//设置定时初始值
	ET1 = 0;			//禁止定时器中断
	TR1 = 1;			//定时器1开始计时
	ES = 1;				//使能串口1中断
}

// 串口发送字符
void SendChar(char c)
{
    SBUF = c;
    while(!TI);  // 等待发送完成
    TI = 0;      // 清除发送标志
}

// 串口发送字符串
void SendString(char *str)
{
    while(*str)
    {
        SendChar(*str++);
    }
}

// 发送数字 - 方法1：使用sprintf（占用代码空间较大，但使用简单）
/*
void SendNumber(unsigned int num)
{
    char buffer[10];
    sprintf(buffer, "%u", num);  // 将数字格式化为字符串
    SendString(buffer);
}
*/

// 发送数字 - 方法2：手工实现（节省代码空间，推荐用于51单片机）
void SendNumber(unsigned int num)
{
    char buffer[6];  // 最大65535需要5位数字+结束符
    char i = 0;
    
    if(num == 0)
    {
        SendChar('0');
        return;
    }
    
    // 将数字转换为字符串（倒序）
    while(num > 0)
    {
        buffer[i++] = (num % 10) + '0';
        num /= 10;
    }
    
    // 倒序输出
    while(i > 0)
    {
        SendChar(buffer[--i]);
    }
}

// 发送十六进制数字
void SendHex(unsigned char hex)
{
    unsigned char high = (hex >> 4) & 0x0F;
    unsigned char low = hex & 0x0F;
    
    // 发送高4位
    if(high < 10)
        SendChar('0' + high);
    else
        SendChar('A' + high - 10);
        
    // 发送低4位
    if(low < 10)
        SendChar('0' + low);
    else
        SendChar('A' + low - 10);
}

// 定时器0初始化 - 1秒定时
void Timer0_Init(void)
{
    TMOD &= 0xF0;    // 清除定时器0模式位
    TMOD |= 0x01;    // 设置定时器0为16位定时器
    TL0 = 0x00;      // 设置定时初值
    TH0 = 0x4C;      // 定时器0定时50ms (11.0592MHz)
    ET0 = 1;         // 使能定时器0中断
    TR0 = 1;         // 启动定时器0
}

// 全局1秒标志
bit g_1s_flag = 0;

// 处理串口接收到的命令
void ProcessCommand(void)
{
	
	// 检查命令1: CA AA BB CC DD - 继电器吸合3秒 点火
	if(rx_buffer[0] == 0xCA && rx_buffer[1] == 0xAA && 
	   rx_buffer[2] == 0xBB && rx_buffer[3] == 0xCC && rx_buffer[4] == 0xDD)
	{
		P36 = 1;        // P3.6高电平 -> 三极管导通 -> 继电器吸合
		p36_low_flag = 1;
		p36_timer = 60; // 3秒 = 60 * 50ms
	}
	
	// 检查命令2: 15 AA BB CC DD - 继电器释放
	else if(rx_buffer[0] == 0x15 && rx_buffer[1] == 0xAA && 
	        rx_buffer[2] == 0xBB && rx_buffer[3] == 0xCC && rx_buffer[4] == 0xDD)
	{
		P36 = 0;        // P3.6低电平 -> 三极管截止 -> 继电器释放
		p36_low_flag = 0;
		p36_timer = 0;
	}
	
	// 检查命令3: 0E AA BB CC DD - P3.5高电平 搅拌
	else if(rx_buffer[0] == 0x0E && rx_buffer[1] == 0xAA && 
	        rx_buffer[2] == 0xBB && rx_buffer[3] == 0xCC && rx_buffer[4] == 0xDD)
	{
		P35 = 1;        // P3.5高电平
	}
	
	// 检查命令4: 18 AA BB CC DD - P3.5低电平 关闭搅拌
	else if(rx_buffer[0] == 0x18 && rx_buffer[1] == 0xAA && 
	        rx_buffer[2] == 0xBB && rx_buffer[3] == 0xCC && rx_buffer[4] == 0xDD)
	{
		P35 = 0;        // P3.5低电平
	}
	
	// 检查命令5: 0F AA BB CC DD - P3.2高电平   注水
	else if(rx_buffer[0] == 0x0F && rx_buffer[1] == 0xAA && 
	        rx_buffer[2] == 0xBB && rx_buffer[3] == 0xCC && rx_buffer[4] == 0xDD)
	{
		P32 = 1;        // P3.2高电平
	}
	
	// 检查命令6: 19 AA BB CC DD - P3.2低电平   关闭注水
	else if(rx_buffer[0] == 0x19 && rx_buffer[1] == 0xAA && 
	        rx_buffer[2] == 0xBB && rx_buffer[3] == 0xCC && rx_buffer[4] == 0xDD)
	{
		P32 = 0;        // P3.2低电平
	}
	
		// 检查命令5: 0C AA BB CC DD - P3.2高电平   排水
	else if(rx_buffer[0] == 0x0C && rx_buffer[1] == 0xAA && 
	        rx_buffer[2] == 0xBB && rx_buffer[3] == 0xCC && rx_buffer[4] == 0xDD)
	{
		P33 = 1;        
	}
	
	// 检查命令6: 16 AA BB CC DD - P3.2低电平    关闭排水
	else if(rx_buffer[0] == 0x16 && rx_buffer[1] == 0xAA && 
	        rx_buffer[2] == 0xBB && rx_buffer[3] == 0xCC && rx_buffer[4] == 0xDD)
	{
		P33 = 0;        
	}

}

// 定时器0中断服务程序
void Timer0_Isr(void) interrupt 1
{
    static unsigned char count = 0;
    
    TL0 = 0x00;      // 重新装载定时初值
    TH0 = 0x4C;      // 50ms定时
    
    count++;
    if(count >= 20)  // 20 * 50ms = 1000ms = 1s
    {
        count = 0;
        g_1s_flag = 1; // 设置1秒标志
    }
    
    // 继电器3秒定时控制
    if(p36_low_flag && p36_timer > 0)
    {
        p36_timer--;
        if(p36_timer == 0)
        {
            P36 = 0;        // 3秒后继电器释放
            p36_low_flag = 0;
        }
    }
    
    // 串口接收超时处理
    if(rx_timeout > 0)
    {
        rx_timeout--;
        if(rx_timeout == 0 && rx_index > 0)
        {
            rx_index = 0;  // 超时重置接收缓冲区
        }
    }
}

// 发送浮点数 (精度0.0000)
void SendFloat(float num)
{
    long int_part, frac_part;
    
    if(num < 0)
    {
        SendChar('-');
        num = -num;
    }
    
    int_part = (long)num;
    frac_part = (long)((num - int_part) * 10000);
    
    SendNumber(int_part);
    SendChar('.');
    
    // 输出4位小数
    if(frac_part < 1000) SendChar('0');
    if(frac_part < 100) SendChar('0');
    if(frac_part < 10) SendChar('0');
    SendNumber(frac_part);
}

// Send temperature to DWIN screen
void SendTemperature(float temperature)
{
    SendString("T:");
    SendFloat(temperature);
}

void main(void)
{
   
    unsigned int timer_count = 0;
    
    // 配置P3.2, P3.3, P3.4, P3.5, P3.6为推挽输出模式
    P3M1 &= ~0x7C;  // P3.2~P3.6的M1位清0 (bit2,3,4,5,6)
    P3M0 |= 0x7C;   // P3.2~P3.6的M0位置1 (推挽输出)
    
    // 测试：P3.2~P3.6都输出低电平
    P32 = 0;
    P33 = 0;
    P34 = 0;
    P35 = 0;
    P36 = 0;
    
    
    
    Timer0_Init();   // 初始化定时器0
    Uart1_Init();    // 初始化串口1
    EA = 1;          // 开启总中断
    
   
    
    // 初始化AD7190
    while(AD7190_Init() == 0)
    {
        // 等待1秒后重试
        if(g_1s_flag)
        {
            g_1s_flag = 0;
        }
    }
    
    // 配置AD7190用于RTD温度测量（连续转换模式）
    AD7190_RTD_Config();
    
    while(1)
    {
        // 处理串口接收命令
        if(rx_complete)
        {
            rx_complete = 0;
            ProcessCommand();
        }
        
        // 等待1秒定时器标志  
        if(g_1s_flag)
        {
            g_1s_flag = 0;
          
            
            // 读取和处理温度数据
            {
                unsigned long adc_value;
									unsigned long adc_data_24bit;
                float diff_voltage;
                float r_pt1000;
                float temperature;
                
                adc_value = AD7190_Get_ADC_Data();
                adc_data_24bit = (adc_value >> 8) & 0xFFFFFF;
                
                // 双极性模式下的电压计算
                if(adc_data_24bit >= 0x800000)
                {
                    // 正电压
                    diff_voltage = ((float)(adc_data_24bit - 0x800000) / 8388608.0) * 1.25;
                }
                else
                {
                    // 负电压
                    diff_voltage = -((float)(0x800000 - adc_data_24bit) / 8388608.0) * 1.25;
                }
                
                // 计算PT1000电阻
                r_pt1000 = AD7190_CalculateRTDResistance(diff_voltage);
                
                // 计算温度（使用简化公式）
                temperature = AD7190_ConvertToTemperature(r_pt1000);
                
                // 发送温度到C#
                SendTemperature(temperature);
            }
            
        }
    }
}
