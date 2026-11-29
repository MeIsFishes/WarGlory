# 单位属性与攻击组

`CrownUnitCsvData` 实现只读接口 `ICrownUnitStats`；玩法通过 `CrownUnitStats` 读取有效值。兵种身份标签由 CSV 配置。占地任一边超过一格时额外挂载 Giant 标签，原有 Large 标签仍由原 CSV 字段或显式标签提供。基础反标签伤害由CrownAttackCsvData的BonusTags/BonusValues对应数组提供，不再存于兵种表；每种攻击单独配置。

玩家永久来源在 `CrownArmyState.Progression.AttributeSources`，单位实例来源在 `CrownUnitState.AttributeSources`，包括限时状态、英雄升级和持续授勋。`CrownAttributeRules` 按来源ID替换并重建非序列化缓存。基础加固定项后倍率连乘，最终四舍五入；正固定值的微小净倍率变化遵守最小变化规则，零值保持零，最后遵守合法下限。属性不授予攻击或治疗权限。

`SetPermanent` 补充生命和护盾上限正差，不改变行动状态；重复来源不额外补充。临时来源移除只截断超限值。生产按玩家有效值收费，新兵绑定永久来源，已支付订单保留原费用。预览与表现快照复制有效值，回池清理借用引用。

`CrownAttackGroup` 执行一组主动攻击或合法反击，组前、逐击死亡、组后依序处理。散射使用不重复格，同一单位至多命中一次；战锤攻击按配置忽略部分输入护甲，不再对装甲标签追加基础伤害；破甲锤科技通过目标身份规则赋予优势。CrownAttackProfile逐攻击组合数组基础值与现有科技反标签属性修正，征召等单位面板仅展示AttackIds首个默认攻击及其有效标签加成，AI保存逐攻击有效值快照。预览不派发实际事件或消费随机数。吸血蝙蝠研究完成后授予蝙蝠单位被动。TaskOnceCrownAttackLifesteal 借用正式命中记录，将实际扣除的生命、护盾与临时护盾按配置比例向下取整，交由 CrownHealingRules.ApplySingle 回复攻击者。

生产、战场与详情显示有效属性。`CrownAttributeTooltip` 位于战斗UI的Modal组，默认隐藏，悬停显示基础、固定、倍率、期限和最终值。面板避让边缘，长正文滚动；使用现有蓝金面板与中文字体，通过Builder、编辑场景和UiSceneExporter落地，ModelWrapper监听Show生命周期。

战力估值在生命与护盾求和前转为double，恢复量乘2也使用double；两项都为int.MaxValue时不会发生中间整数溢出。AI据点施工威胁的移动力乘回合数使用long，传入现有寻路的int预算前限制到其表示范围。单位累计MovementSpent使用long，保留基础移动力和临时移动力共同作用下超过int.MaxValue的已消耗值；剩余移动力仍由CrownBoardRules统一计算。移动到达时的累计费用也使用long，表现快照与回池沿用原生命周期。

治疗预览先将治疗量限制到目标缺失生命，再计算治疗后生命。HealingSplash任务响应使用原始治疗骰子，不使用主目标实际回复量；倍率在执行入口限定为(0,1]，当前科技配置为0.3。溅射不重复治疗主目标，也不重新派发HealCompleted；次级治疗事件记录经倍率取整的原始量和实际回复量，超出生命上限部分被截断。

`CounterDamageReduction`是统一的自身反击减伤百分比属性，CSV基础单位为0，被动可通过既有属性来源声明；属性名称、FinalValue、重置与快照沿通用属性链。真实反击在DamagePreparing之后、护盾吸收之前由`CrownCombatRules.CounterAmount`处理一次，再沿原规则向下取整；主动攻击不应用，0与不足1点的输入不会因最低值保护而增伤。预览的反击分支把同一比例交给ExpectedDamage，AI反击成本继续消费该预览。关键入口为`CrownAttackData.Process`、`CrownCombatRules.AppendPreviewStrikes`及`CrownAttributeRules.FinalValue`。
