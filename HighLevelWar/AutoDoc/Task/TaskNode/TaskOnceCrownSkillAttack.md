# TaskOnceCrownSkillAttack

## 1. 节点声明

TaskOnceCrownSkillAttack；HighLevelWar.TaskOnceCrownSkillAttack。

## 2. 节点功能

将技能已经确定的目标格和攻击档案交给共享攻击组或治疗结算；两者按攻击CSV运行纯构建入口，将统一CrownAttackData交由Process结算；攻击表现继续由原事件驱动动画和投射物，区域攻击不再次随机选点。主动与反击完成后，在效果图有效期内派发本次死亡值快照供技能监听回调。成功后标记 Resolved；没有载荷或目标集合时失败。动作、SP、冷却和最终单位回收仍由技能调用方负责。

存在显式链规格时逐目标结算：先保存命中Id/足迹值，再沿公共攻击或治疗结算，完成同步回调及本击新增的技能局部死亡回调后，按当前状态重选下一目标。死亡足迹继续可作起点；无后继正常结束。链事件记录序号及来源，费用不在各跳重复扣除。无链规格保留普通既定目标与区域抽样；定时单格序列将预提交命中时刻和总时长交给公共攻击组，伤害仍只结算一次，原演出按各自时刻应用快照。

## 3. 字段列表

- `HitType`，`CrownHitType`，命中时的受击表现。可空，默认 `Inherit`，沿用攻击载荷。`Physical` 使用物理受击，`FireLight` 和 `FireHeavy` 为火焰轻重击，`FrostLight` 和 `FrostHeavy` 为冰霜轻重击，`LightningLight` 和 `LightningHeavy` 为闪电轻重击。
