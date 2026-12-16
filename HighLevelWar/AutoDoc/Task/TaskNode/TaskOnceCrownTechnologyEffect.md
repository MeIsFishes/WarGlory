# TaskOnceCrownTechnologyEffect

## 1. 节点声明

类名TaskOnceCrownTechnologyEffect，全名HighLevelWar.TaskOnceCrownTechnologyEffect，绑定TaskContextCrownBuff。

## 2. 节点功能

死亡奖励可按击杀方的阵营状态筛选敌军死亡记录，给所属玩家增加食物。

同步执行科技事件效果，操作、事件或必要输入错误失败。RewardDeaths按本组真实死亡结果奖励击杀者，ApplySpawnMovement登记出生移动来源及到期Buff，ConsumeSpawnMovement在首个可行动所属回合末移除来源和Buff。HealingSplash按主治疗原始抽样恢复周围友军、不递归治疗事件；ApplyArmorShred在首击前登记目标护甲削弱，ExpireArmorShred在所属回合末移除到期层。RestoreSp在治疗完成后恢复主目标SP，只影响有技能的存活目标且限制上限，实际恢复才产生反馈。无受益对象的合法操作成功。InstantReload保留旧概率清装填语义，当前重装填科技使用独立主动技能，不配置该操作。

CaptureSpawn 在完成占领后按据点内合法空位生成一个配置候选。TurnEndHeal 在所属回合结束时经标准恢复规则处理范围内友军，在同一次回合事件内按效果来源和目标去重。SkillCompletedAttributes 只在匹配的技能成功完成后施加或刷新临时属性，来源在回合末移除。

## 3. 字段列表

- `Operation`，`ECrownTechnologyEffect`，执行的科技效果；不可空，默认Invalid。Invalid失败；RewardDeaths为击杀奖励；ApplySpawnMovement为出生移动增益；ConsumeSpawnMovement为回合末清理出生增益；InstantReload为攻击完成后的旧随机清装填；HealingSplash为治疗溅射；ApplyArmorShred为攻击开始削甲；ExpireArmorShred为回合末到期清理；RestoreSp为治疗完成后恢复SP。CaptureSpawn 为占领后的本地出生，TurnEndHeal 为回合末范围恢复，SkillCompletedAttributes 为完成技能后授予当回合属性。各操作必须匹配其事件及必要对象。
