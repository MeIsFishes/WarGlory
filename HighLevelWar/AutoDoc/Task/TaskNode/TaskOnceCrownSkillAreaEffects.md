# TaskOnceCrownSkillAreaEffects

## 1. 节点声明

`HighLevelWar.TaskOnceCrownSkillAreaEffects`

## 2. 节点功能

按施法区域或移动落点筛选单位，可排除中心占用者。对每个单位最多结算一次，可施加物理伤害或真实伤害、治疗、疲劳和限时属性。要求使用移动落点但缺少落点时返回失败。结算完成后返回成功。

## 3. 字段列表

无图字段。施法格模式按 Shape 和非负 AreaRadius 匹配方形或正交距离，移动落点模式按 Radius 匹配正交距离。范围按单位完整占地判断。

- `ExcludeCenter` 为可选布尔值，默认为 false。true 排除占据中心格的单位，false 包含中心格。
- `TrueDamage` 为可选布尔值，默认为 false。true 将伤害按真实伤害结算，跳过护甲和伤害修正，通用护盾仍可吸收。false 沿用物理效果伤害。
- `Damage` 为可选整数，默认 0，正值表示伤害量，0 不造成伤害，负值报错。

其余输入包括 `UseRelocationCell`、`HealingMin`、`HealingMax`、`Fatigue`、`BypassFatigueImmunity`、`DurationOwnTurns`，限时属性字段复用 `CrownTaskInputs.Source`。

使用施法格时，可选字符串 Delivery 选择投掷表现。HealPotion、PowerPotion 和 FatiguePotion 分别对应治疗、力量和疲劳药水。省略时保留原技能动作，空格不影响落点。
