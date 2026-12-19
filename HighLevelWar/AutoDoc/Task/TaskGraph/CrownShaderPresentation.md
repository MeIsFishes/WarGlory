# 战斗 Shader 表现

## 1. Task 图集概览

入口图：`CrownShaderFromConfig`、`CrownShaderMageImpact`、`CrownShaderHolyImpact`、`CrownShaderFireReaction`、`CrownShaderHolyReaction`、`CrownShaderPriestHealing`、`CrownMageFireImpactSound`。

各图绑定 `TaskContextCrownAnimationEvent`。Shader 图同步提交一套配置，随后由对应表现层沿既有时钟绘制。音频图在法师触发火焰轻击时提交元素声与受击声。

## 2. 入口图与关联图

运行时配置统一位于 `Assets/Resources/Crown/Task/<TaskKey>.json`，与同名 `.task.setting` 对应。Shader 行为树以 `TaskBtRoot` 连接 `TaskOnceCrownShader`。共用图的 `Config` 读取 `Crown.Shader.Config`，由配置行写入黑板。独立图的 `Config` 是固定字符串。解析结果包含材质、属性 ID 和类型，按原字符串缓存。音频图使用 `TaskNodeSequence` 依次运行两个固定字段的 `TaskOnceFrameAnimationSound`。

| 入口 Task | 配置来源与职责 |
| --- | --- |
| `CrownShaderFromConfig` | 投射物的 `ShaderConfig` 或攻击的 `ReactionShaderConfig`。 |
| `CrownShaderMageImpact`、`CrownShaderHolyImpact` | 相应轻重命中动画的 `ImpactShaderTask`，配置独立居中层。 |
| `CrownShaderFireReaction`、`CrownShaderHolyReaction`、`CrownShaderPriestHealing` | 攻击表的 `ReactionShaderTask`，配置贴身轮廓层。 |
| `CrownMageFireImpactSound` | 法师攻击表的 `ReactionAudioTask`，提交原火焰轻击和受击声。 |

贴身反应的 `width` 和 `height` 控制绘制区域相对于当前帧的扩展，控制器另为粒子预留空间。轮廓始终按本体尺寸取样。运行时属性 `_ReactionLayout` 由控制器提交，不可写入 Task 自定义属性列表。

萨满治疗波通过投射行与攻击行的 JSON 属性分别启用金白光带与金色光粒。攻击的 `ReactionAudioKey` 可直接指定每次命中时播放的音频资源，音频可在本段战斗演出结束后继续播放至片尾。圣光弹设置为「圣光迸裂」，治疗波设置为「水纹回响」。
