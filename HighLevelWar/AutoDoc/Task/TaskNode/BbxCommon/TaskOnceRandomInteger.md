## 1. 节点声明

类名：TaskOnceRandomInteger。全名：BbxCommon.TaskOnceRandomInteger。

## 2. 节点功能

在包含两端的整数范围中随机取值，写入指定整数黑板键并成功。上下界颠倒时交换其数值含义；目标键为空白时失败。开启排除后从区间中除指定值外抽选；指定值不在区间或区间只有一个值时沿原范围抽选。

## 3. 字段列表

- `MinInclusive`，`int`，包含在抽选范围内的下界；可空，默认 0。
- `MaxInclusive`，`int`，包含在抽选范围内的上界；可空，默认 0；与下界相同时固定写入该数值。
- `WriteToBlackboardKey`，`string`，目标整数黑板键；不可空，默认 null；null、空字符串或空白字符串使节点失败。

- `ExcludeEnabled`，`bool`，可空，默认false；true开启单值排除，false保持完整范围。
- `ExcludedValue`，`int`，条件可空，仅开启排除时使用，默认0；允许任意整数，不在区间时不排除，单值范围仍返回唯一值。
