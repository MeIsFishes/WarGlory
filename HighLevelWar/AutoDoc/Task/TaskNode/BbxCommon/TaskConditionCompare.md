## 1. 节点声明

类名：TaskConditionCompare。全名：BbxCommon.TaskConditionCompare。

## 2. 节点功能

比较两个浮点数，满足指定关系返回成功，否则失败。可用于数值阈值与以0/1表达的条件；相等采用精确相等，不含近似误差容限。

## 3. 字段列表

- `LeftValue`，`float`，比较左值；不可空，默认0，允许正数、零和负数，均按普通浮点比较处理。
- `CompareType`，`ECompare`，比较关系；不可空，默认`Equal`；`Equal`相等、`NotEqual`不等、`Greater`大于、`GreaterOrEqual`大于等于、`Less`小于、`LessOrEqual`小于等于。
- `RightValue`，`float`，比较右值；不可空，默认0，允许正数、零和负数，均按普通浮点比较处理。
