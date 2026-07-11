# 煤炭发热量测定仪

> 工业仪器仪表类项目，按《GB/T 213-2008煤的发热量测定方法》国标设计的煤炭发热量测量仪。

## 硬件设计

<img width="1280" height="912" alt="image" src="https://github.com/user-attachments/assets/1a08a1f9-964c-4d49-a57a-0de54081fb9d" />
<img width="655" height="391" alt="image" src="https://github.com/user-attachments/assets/6df752e4-43e3-4c49-a1e6-479219e9415f" />


### 核心硬件组件

| 组件 | 型号 | 用途 |
|------|------|------|
| MCU | STC15F2K60S2 | 主控芯片，控制点火、搅拌、注水动作 |
| ADC | AD7190 | 24位高精度模数转换器 |
| 温度传感器 | PT1000 | 铂电阻温度传感器 |
| 通信 | RS232串口 | 下位机与上位机数据传输 |

### 电路设计

- **惠斯通电桥**：用于PT1000电阻测量
- **差分放大电路**：提高温度采集精度
- **继电器控制**：点火、搅拌、注水、排水动作控制

## 项目描述

本项目是一款基于国标《GB/T 213-2008煤的发热量测定方法》设计的煤炭发热量测量仪，主要功能包括：

- **下位机**：以STC15 MCU为核心，控制点火、搅拌、注水动作，通过AD7190 24位ADC与PT1000铂电阻、结合惠斯通电桥、差分电路，实现4位小数精度温度采集，经串口上传数据
- **上位机**：C#开发，具备热容量标定、热损失修正及实验数据记录功能

## 主要负责

本人独立负责该项目：
- 制定设计方案
- 公式计算
- 下位机程序开发
- PCB设计
- 部分上位机C#开发

## 软件架构

### 下位机（单片机程序）

基于STC15F2K60S2单片机开发，主要功能：

1. **温度采集**：通过AD7190 24位ADC实现高精度温度测量
2. **动作控制**：点火（3秒定时）、搅拌、注水、排水控制
3. **数据通信**：RS232串口通信，上传温度数据

### 上位机（C#）

基于Windows Forms开发，主要功能：

1. **热容量标定**：标定仪器热容量
2. **热损失修正**：修正实验过程中的热损失
3. **数据记录**：记录实验数据和历史查询
4. **参数设置**：设置实验参数

### 下位机

1. 使用Keil uVision打开`单片机程序/project.uvproj`
2. 编译生成`project.hex`
3. 通过STC-ISP下载到STC15F2K60S2单片机

###展示
<img width="1080" height="2376" alt="052b8303d15c81206e78653c8f08b018" src="https://github.com/user-attachments/assets/eef30316-122c-4c85-9618-4c55795acbed" />
<img width="1080" height="1920" alt="57dfa1e029f96e5b427359029dc9a0ad" src="https://github.com/user-attachments/assets/dbc90986-9f92-4118-aa34-827536153960" />
<img width="1920" height="1080" alt="1b1b4396d9f7116802c65ea73d7477c7" src="https://github.com/user-attachments/assets/5b05e03e-badd-4cc2-a244-c6e52d97c6bd" />





