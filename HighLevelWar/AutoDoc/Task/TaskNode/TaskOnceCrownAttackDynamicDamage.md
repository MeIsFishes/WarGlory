# TaskOnceCrownAttackDynamicDamage

## 1. 节点声明

TaskOnceCrownAttackDynamicDamage；HighLevelWar.TaskOnceCrownAttackDynamicDamage。

## 2. 节点功能

在基础攻击及全部优劣势因素构建后，追加目标当前生命比例伤害、最终净优势加伤和本回合首次近战反击加伤，并可按目标完整缺血阶梯缩放普通攻击范围。节点只构建本击数值，不抽随机数、不消费次数；预览与实战共用，后续连击重建时重新读取生命事实。生命比例加伤向下取整，阶梯先整数除法，再沿普通攻击倍率的取整规则缩放范围；固定加伤进入原护甲和反击减伤结算。

攻击数据为空、未初始化、属于治疗或参数非法时失败；合法配置成功。回合次数来自单位投影，消费与重置由攻击组及Buff规则负责。

## 3. 字段列表

- Data，CrownAttackData，本次借用的攻击数据；不可空，默认null。
- MissingHealthStepPercent，int，目标缺失生命的完整阶梯百分比；可空，默认0关闭阶梯，允许0至100；正值时MissingHealthDamagePercent也须正，负值失败。
- MissingHealthDamagePercent，int，每个完整缺血阶梯增加的伤害百分比；条件可空，阶梯关闭时须为0，启用时须正；默认0，负值失败。
