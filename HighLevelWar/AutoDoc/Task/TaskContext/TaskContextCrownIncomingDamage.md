# 受击响应上下文

## 1. TaskContext声明
`HighLevelWar.TaskContextCrownIncomingDamage`

## 2. 使用场景
承载一次受击减伤的同步监听查询。实战、预览和 AI 观察快照使用相同语义；不持有战局、单位或玩家的可变引用。

## 3. 字段列表
- `SourceTags`，ECrownAttackTag，本次实际攻击的标签组合；不可空，默认 None，无标签不会匹配来源限制。
- `Reduction`，int，本次累计减伤百分比输出；可空，初始零，限制在零至一百，回收归零。
