# 争点模拟采集 Stage

## 1. 该GameStage所代表的逻辑含义

`CrownPointSimulation` 提供独立 Windows 采集进程的数据加载边界。业务以批次、种子与落盘目录为输入，完成后返回进程退出码。

## 2. 系统中与哪些GameStage组合

引擎自动保留 `Game Engine Stage`。`EnterPointSimulationStageGroup` 激活模拟采集 Stage。

## 3. 在何时加载、卸载

带有 `CROWN_POINT_WORKER` 构建标志的入口在引擎唤醒时选择此组合。加载完成回调只启动一次采集；加载失败或批次结束后退出 Player。

同时定义 `CROWN_EXPANSION` 的独立构建改为运行[扩展单位对战](../../Gameplay/expansion-match/expansion-match.md)，共享数据加载与退出时机，输出逐局赛果。

## 4. LoadItem项

由引擎 Stage 初始化资源索引、默认数据和本地化。模拟 Stage 注册 `Crown` 数据组。

## 5. 逻辑项

### 5.1 System列表和简要功能概述

模拟 Stage 的批次入口同步驱动单位决策和正式命令结算。引擎 Stage 提供默认的 InputSystem 和 TaskSystem。

### 5.2 StageListener列表和简要功能概述

当前无。

### 5.3 可能启用的Task流程和简要功能概述

按兵种运行单位行为树、目标及位置评分、行军及行军后评分，攻击和技能由正式规则调用对应 Task。[模拟采集器](../../Gameplay/point-simulator/point-simulator.md)

## 6. 关联UI

当前无。

## 7. 读取的配置数据

读取项目 `Crown` 数据组中的单位、规则、攻击、技能、战术与行军配置，使用正式资源名和 Task 资源。
