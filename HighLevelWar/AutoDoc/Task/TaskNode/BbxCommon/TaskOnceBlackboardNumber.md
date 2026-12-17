## 1. 节点声明

类名：TaskOnceBlackboardNumber。全名：BbxCommon.TaskOnceBlackboardNumber。

## 2. 节点功能

将 Value 与 Scale 相乘后设置、累加或乘算共享黑板中的浮点数，负增量表示减分。Add 对尚不存在的浮点键从零累加。空键、无效操作、非有限输入或非有限计算结果返回失败且不写入；其余返回成功。使用浮点黑板值，可供 TaskConditionCompare 比较。整数键与浮点键属于不同存储，不互相转换。同步树复用时，节点进入时重新读取黑板操作数，释放时清除输出键与当前上下文的绑定。

## 3. 字段列表

- `Key`，`string`，目标黑板键；不可空，默认 null，空白字符串失败。
- `Operation`，`EBlackboardNumberOperation`，数值操作；不可空，默认 Set；Set 覆盖数值，Add 累加数值，Multiply 读取已有浮点键后乘 Value 与 Scale 的积；缺键时失败。
- `Value`，`double`，写入值、增量或乘数；不可空，默认 0，允许有限正数、零和负数；Set 0 清零，Add 0 保持值，负增量减分。NaN、正负无穷及计算溢出失败。

- `Scale`，`double`，操作数倍率；可空，默认 1；有限正数、零和负数均有效，零使操作数为零，负数反转符号；非有限乘积失败且不写入。
