# 实例伴随及通用提示音效

## 1. Task图集概览

入口图：CrownChaosOrbCompanion、CrownChaosOrbInject、CrownChaosOrbBurstCompanion、CrownSoundSelect、CrownSoundConfirm、CrownSoundInvalid、CrownSoundArrow、CrownSoundHeal、CrownSoundCapture、CrownSoundTurn、CrownSoundVictory、CrownSoundDefeat、CrownSoundMove、CrownSoundHeavy、CrownSoundMagic、CrownSoundCaptureFlagLand、CrownSoundFullMoon。

配置位于 `Assets/Resources/Crown/Task/<TaskKey>.json`，均绑定 TaskContextCrownAnimationEvent。混沌球、注入及爆炸、普通提示与战斗兜底声音使用同一个已有音效节点，资源和播放选项由图内常量声明。图同步结束，声音继续由实例或调用方声音作用域持有。BGM 使用原音频系统入口。

## 2. 入口图与关联图

以下各图均为独立入口，驱动类型为行为树，节点结构为 Root（BbxCommon.TaskBtRoot）→Play（BbxCommon.TaskOnceFrameAnimationSound）；配置路径均为 `Assets/Resources/Crown/Task/<TaskKey>.json`。字段 Key、Volume、Loop、Pitch、PanStereo、Priority、GroupKey 及旧图的并发字段全部来自 Value；未读取 Blackboard，无关联图。

| 入口 Task 图 | Key 的固定值 | 触发和声音所有权 |
| --- | --- | --- |
| CrownChaosOrbCompanion | Crown_ChaosOrb_ExistLoop | 五级 Loop 动画的 CompanionTaskKey；球体表现创建时循环，销毁、失去可见性或棋盘退出时停止。 |
| CrownChaosOrbInject | Crown_ChaosOrb_Inject | 五级 Loop 动画的 InteractionTaskKey；等待InteractionAnimationKey指向的独立能量序列资源就绪后，与上方注入动画同时启动，每个事件执行一次，句柄归原球体。 |
| CrownChaosOrbBurstCompanion | Crown_ChaosOrb_Burst | 五级 Burst 动画的 CompanionTaskKey；原球销毁后创建独立爆炸实例，非循环声音归爆炸实例。 |
| CrownSoundSelect | Crown_Sfx_Select | 选中反馈，生命周期沿前端声音分组。 |
| CrownSoundConfirm | Crown_Sfx_Confirm | 提交确认反馈，生命周期沿前端声音分组。 |
| CrownSoundInvalid | Crown_Sfx_Invalid | 无效操作反馈，生命周期沿前端声音分组。 |
| CrownSoundArrow | Crown_Sfx_Arrow | 已配置箭矢提示入口，生命周期沿前端声音分组。 |
| CrownSoundHeal | Crown_Sfx_Heal | 保留的声音图。正式治疗结算未在 CrownPresentationData.BattleSounds 绑定此图。 |
| CrownSoundCapture | Crown_Sfx_Capture | 已配置占领提示入口，生命周期沿前端声音分组。 |
| CrownSoundTurn | Crown_Sfx_Turn | 结束回合反馈，生命周期沿前端声音分组。 |
| CrownSoundVictory | Crown_Sfx_Victory | 胜利反馈，生命周期沿前端声音分组。 |
| CrownSoundDefeat | Crown_Sfx_Defeat | 失败反馈，生命周期沿前端声音分组。 |
| CrownSoundMove | footstep_grass_000 | 已配置移动提示入口，生命周期沿前端声音分组。 |
| CrownSoundHeavy | impactWood_heavy_000 | 散射落空兜底，事件映射由 BattleSounds 配置，声音归棋盘反应作用域。 |
| CrownSoundFullMoon | Crown_MoonRise | 全局技能成功命令读取 CastSoundTask 后触发，包含狼嚎、寒风和低鸣。单次居中播放，音高保持原速，音量 0.82，优先级 128，归入 CrownEffects。 |
| CrownSoundMagic | impactGlass_heavy_000 | 指挥能力兜底，事件映射由 BattleSounds 配置，声音归棋盘反应作用域。 |
| CrownSoundCaptureFlagLand | impactWood_heavy_000 | CaptureFlagLandSoundTask 配置的落旗声，声音归旗帜表现作用域。 |
