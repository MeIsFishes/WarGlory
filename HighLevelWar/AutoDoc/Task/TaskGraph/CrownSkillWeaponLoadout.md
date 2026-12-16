# 精良武器换装

## 1. Task图集概览

入口图：CrownSkillWeaponLoadout。

配置路径：Assets/Resources/Crown/Task/CrownSkillWeaponLoadout.json。绑定 TaskContextCrownSkill。CrownSkillCsvData.csv 的 werewolf-fine-weapons 通过 EffectTask 引用本图。目标存活且模型映射匹配时写入武装来源，提交含目标快照的施法事件并标记 Resolved。目标无效或未匹配映射时失败。

## 2. 入口图与关联图

### 入口图：CrownSkillWeaponLoadout

- json路径：Assets/Resources/Crown/Task/CrownSkillWeaponLoadout.json。
- 驱动类型：行为树。
- 图内职责：为目标军士换装并提交同步表现。
- 节点摘要：Root（TaskBtRoot）执行 Loadout（TaskOnceCrownSkillWeaponLoadout）。
- 字段来源摘要：AfterOverlay 留空。军士换装快照随技能事件提交，在动画底层的 Delay 到达时应用。
- Blackboard来源摘要：Models 来自技能效果参数，以竖线分隔持剑、持矛和火枪军士的兵种 ID 与模型 ID 映射。
- 关联图：无子图调用。技能动画按 AnimationGroup 选择 FineWeapons，动作资产引用 CrownAnimationPairedOverlayPresentation。落锤时同步播放 Forge_WhiteColumn，首帧触发光柱声。
- 技能效果参数 DurationOwnTurns 指定施法方期限，LoadoutDuration 提供增量。
