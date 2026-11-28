# TaskOnceCrownShader

## 1. 节点声明

`HighLevelWar.TaskOnceCrownShader`

## 2. 节点功能

同步提交一套战斗 Shader 表现配置，供投射物、独立命中或目标轮廓层沿各自时钟绘制。重复提交、材质缺失、属性类型或数据错误会被拒绝。

## 3. 字段列表

- `Config`，`string`，Shader 表现的 JSON 字符串，不可空。 `material` 是 Resources 内的材质路径。 `properties` 是 `name` 与 `values` 的数组，浮点及整数属性用一个数值，向量和颜色用四个数值。飞行、受击及纹理采样的逐帧属性由绘制入口设置。

同一字符串可以配置 `width`、`height`、`opacity`。宽高倍率须大于零，透明度为零到一，缺省均为一。 `duration`、`reactionSeconds`、`chargeSeconds`、`afterglowSeconds` 以秒填写，缺省均为零，负值无效。独立命中在 `duration` 为零时沿用动画时长。投射物使用 `chargeSeconds` 和 `afterglowSeconds`，贴身受击使用 `duration` 和可选的 `reactionSeconds`。

`replaceFrames` 为真时以贴身 Shader 替代独立命中帧，为假时保持独立槽的配置。 `useHealingOpacity` 为真时叠乘模型治疗透明度，为假时只沿普通透明度。 `useImpactAudio` 为真时沿命中帧事件播放音效，为假时走攻击已配置的元素受击音效。三个开关缺省均为假。
