## 1. 节点声明

类名：TaskOnceRandomNumber。全名：BbxCommon.TaskOnceRandomNumber。

## 2. 节点功能

在指定范围中抽选浮点数并写入目标浮点黑板键。正步长使用范围内的步长整数倍；范围内没有可用步长点时，以中点附近的步长值裁剪到边界。写入完成后成功。

## 3. 字段列表

- `MinValue`，`float`，范围下界；可空，默认 0。
- `MaxValue`，`float`，范围上界；可空，默认 0。
- `Step`，`float`，量化步长；可空，默认 0；大于零时按步长抽选，其余使用连续浮点抽选。
- `WriteToBlackboardKey`，`string`，目标浮点黑板键；不可空，默认 null；null 无法写入，空字符串作为空键写入。
