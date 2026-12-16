# TaskOnceCrownAttackBuild

## 1. 节点声明

类名：`TaskOnceCrownAttackBuild`；全名：`HighLevelWar.TaskOnceCrownAttackBuild`。

## 2. 节点功能

纯构建攻击基础数值与护甲策略，不抽样、不修改目标盾血或属性。重置数值因素与独立说明。Healing 与攻击定义不一致、Data 为空或忽略比例越界时失败。攻击采用图配置和当前攻击的 ArmorPenetration 属性中较大的比例，完全无视护甲优先。治疗不读取破甲属性。剩余护甲向上取整。属性提高有效比例时构建节点追加比例说明，图配置的说明仍由独立节点提供。

标签加成按攻击的目标标签组匹配：组内任一标签命中即可生效，同组仅贡献一次伤害加成和一条加成因素；不同匹配组可累计。受击目标可由单位属性或城防的构装体标签提供身份。加成因素标注本次命中的目标身份，兼容弓弩别名和大型生物标记。

## 3. 字段列表

- Data，CrownAttackData，不可空，默认null；借用的攻击数据。
- Healing，bool，可空，默认false；true构建治疗，false构建伤害，须与定义一致。
- IgnoreArmor，bool，可空，默认false；true完全忽略护甲，false按IgnoreArmorPercent处理。
- IgnoreArmorPercent，int，可空，默认0；范围0..100，零表示图本身不提供破甲，负数或超过上限失败；IgnoreArmor为true时有效比例为完全忽略。
- BonusLocKey、ArmorLocKey、ReductionLocKey，string，条件可空，默认null；对应加成、护甲、来源减伤因素的本地化模板键，生成对应因素时不可省略。
- DirectionalDepth，int，可选，默认0。启用方向攻击时须为正数，表示从攻击侧向外的深度。横扫沿攻击侧覆盖完整占地边长，两端各延伸一格。
- DirectionalUp、DirectionalDown、DirectionalSide，string，可选，默认null。方向攻击启用时三者均必填，值为模型动作组映射键。
- DirectionalMirrorLeft，bool，可选，默认false。开启后左侧使用侧向组并镜像。

攻击构建黑板可注入 `MuteDefaultHitSound,bool,true`，默认关闭。启用时逐击事件屏蔽默认受击声音，保留攻击行指定的命中音效与死亡声。
