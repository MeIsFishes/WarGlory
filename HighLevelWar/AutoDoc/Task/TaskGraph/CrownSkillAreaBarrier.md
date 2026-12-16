# 区域护盾

## 1. Task图集概览

入口图：CrownSkillAreaBarrier

由技能表 EffectTask 同步调用，绑定 TaskContextCrownSkill。

## 2. 入口图与关联图

### 入口图：CrownSkillAreaBarrier

行为树 `Assets/Resources/Crown/Task/CrownSkillAreaBarrier.json` 由 TaskBtRoot 执行 TaskOnceCrownSkillAreaBarrier，无关联图。CastEffectBlackboard 的 Shape、AreaRadius 控制占地筛选，Amount 指定额度，BarrierType 指定类别，BarrierModifier 和 TerritoryHealModifier 分别提供强化与疆域治疗修正。
- 烈酒壮胆的 DispelOverlay 只在实际解除疲劳时触发。
