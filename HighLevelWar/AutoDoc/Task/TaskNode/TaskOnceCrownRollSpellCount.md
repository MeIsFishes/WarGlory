# TaskOnceCrownRollSpellCount

## 1. 节点声明

`HighLevelWar.TaskOnceCrownRollSpellCount`，TaskOnceBase。

## 2. 节点功能

从 MaxCasts 允许的最高重向下依次判定已获得的英雄修正，首个命中即返回并写入 SpellCastCount。

## 3. 字段列表

效果黑板 MaxCasts 为必需整数，取值从单重到现有四个槽位的容量。DoubleModifier、TripleModifier、QuadrupleModifier 是各重概率的英雄修正键，未启用的重数不消耗随机数。
