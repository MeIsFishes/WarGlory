# 范围护盾图集

CrownSkillAreaBarrier 绑定 TaskContextCrownSkill。Root 运行 TaskOnceCrownSkillAreaBarrier。anna-ward 的 EffectBlackboard 提供 Radius、Amount、BarrierModifier、TerritoryHealModifier。节点按阵营及距离筛选受益者并应用护盾和疆域治疗。

施法后 0.18 秒播放一次「霜盾展开」。0.3276 秒后，透视椭圆霜环从施法者脚下向外扩散。节点按霜环触及受益者占地的先后写入演出事件。回放在对应接触时刻更新护盾和疆域治疗，并显示 0.58 秒的蓝光。
