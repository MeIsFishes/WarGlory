# TaskContextCrownModifier

## 1. TaskContext声明

TaskContextCrownModifier；HighLevelWar.TaskContextCrownModifier。

## 2. 使用场景

承载一次单位修正查询，仅返回匹配的参数，不创建属性来源或修改战局。

## 3. 字段列表

- Unit，ICrownUnitStats，目标单位属性；可空，默认null，空时只检查请求种类。
- Requested，string，请求的修正种类；不可空，默认null，不匹配时无结果。
- DisplayName，string，结果显示名称；可空，默认null。
- Result，CrownTechnologyModifier?，查询结果；可空，默认null，未命中时为空；命中后包含显示名、主增量、第二增量、倍率、数量、持续回合和范围。
