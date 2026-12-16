# TaskOnceCrownTechnology

## 1. 节点声明

TaskOnceCrownTechnology；HighLevelWar.TaskOnceCrownTechnology。

## 2. 节点功能

支持限定和排除当前模型。研究完成时按需为已有受益者补充初始 SP。

登记玩家永久属性来源，可声明按攻击方式及目标标签筛选的优势/劣势伤害抽样层数；来源黑板AttackAllTags/AttackAnyTags/AttackExcludedTags按ECrownAttackTag限定具体攻击的数值与抽样来源；无攻击限制保持原行为。攻击限制不可用于生命、护甲、移动、费用等单位属性或外观。Describe仅生成可检查的来源，SkillId可按受益筛选幂等赋予已有及新出生单位技能；Describe仅描述来源、不赋予技能，Spawn核对归属后应用技能ID。Complete登记时补充新增的生命/护盾上限；无合法运行输入时失败或抛错。

AddedTags可让匹配单位获得永久标签，先按基础定义筛选来源，再合并有效标签及属性；完成与后续出生均使用同一来源。塔盾使用ShieldBearer，不新增专用节点。

SkillId指向被动时，实际模式授予单位被动，Describe读取被动的来源声明；科技优势参数由被动持有，不在科技来源重复登记。描述模式不修改单位或技能集合。若 MountSkillSourceOnly 设为非零，Describe 使用升级自身来源，技能持有的来源由授予时的挂载登记。活圣人使用此配置。

## 3. 字段列表

- InputPrefix，string，属性描述、目标筛选和技能授予输入的统一命名空间前缀；可空，默认空字符串，空保持原行为，非空只使用对应前缀输入且不回退读取无前缀值。三种模式均一致。非空前缀也用于区分来源 ID。描述模式保留各节点的只读来源声明，供组合校验逐项读取。
