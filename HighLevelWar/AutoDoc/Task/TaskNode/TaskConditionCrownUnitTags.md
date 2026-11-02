# TaskConditionCrownUnitTags

## 1. 节点声明

TaskConditionCrownUnitTags；HighLevelWar.TaskConditionCrownUnitTags。

## 2. 节点功能

只读指定单位标签，按任意匹配或全部匹配返回成功/失败；空单位或空标签集合失败，不修改战斗属性。

## 3. 字段列表

- Unit，CrownUnitState，接受标签检查的单位；可空，默认null，空即失败。
- Tags，ECrownUnitTag，待检查的标签位集合；不可空，默认None，None失败。可组合已有单位标签；Armored表示装甲标签，ShieldBearer表示持盾标签，与当前护盾点数无关。
- Match，ECrownTagMatch，集合匹配方式；不可空，默认Any；Any要求至少一个标签命中，All要求全部命中，未定义值无效。
