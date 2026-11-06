# 持续施法双姿态

## 1. Task图集概览

入口图：CrownChannelAnimation

入口配置：`Assets/Resources/Crown/Task/CrownChannelAnimation.json`，绑定`HighLevelWar.TaskContextCrownChannelAnimation`。持续施法技能通过`CrownSkillCsvData.ChannelTask`声明入口，`ChannelAnimationGroup`通过当前模型ActionGroups选择双姿态；will-build使用Construction请求组，northern-prayer使用PrayerChannel。每个单位在该次施法期间独立持有一张图，在其正式双姿态间轮换，不挂音效或特效。

图由调用方时钟作用域驱动，准备完成才开始计时；暂停与交战遮挡保持相位，取消、施工完成、死亡与战局结束释放。即时建塔效果图只登记状态，不持有或等待此图。

## 2. 入口图与关联图

### 入口图：CrownChannelAnimation

- json路径：`Assets/Resources/Crown/Task/CrownChannelAnimation.json`。
- 驱动类型：行为树。
- 图内职责：按配置间隔输出正式双姿态索引，持续到施法状态结束。
- 节点摘要：Root（`BbxCommon.TaskBtRoot`）连接Animation（`HighLevelWar.TaskNodeCrownChannelAnimation`）。
- 字段来源摘要：Animation.FrameInterval <- Value 1.5；每张姿态停留1.5秒。
- Blackboard来源摘要：未读取Blackboard；Context提供施法者、准备后的双姿态及Frame输出。
- 可能打开的关联图：无。
