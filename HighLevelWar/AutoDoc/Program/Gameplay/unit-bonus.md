# 单位加成规则

加成关系存放于 BattleState 的建筑状态；来源更新继续使用据点属性 Task，作用到该玩家所选兵种的在场与后续单位。

关键入口：`CrownUnitBonusRules`（容量、待选、可行分配、确认）、`CrownSettlementEffectRules.ReplaceBuildingSources`（来源投影）、`CrownActionRules.Execute`（正式指令）。

`CrownUnitCsvData.BonusCapacity=-1` 按兵种需求 Tier 取默认容量：三本3，其余2；非负值覆盖。BattleLoad 将普通名单与容量冻结到军队的 `BonusCapacities`。英雄与召唤物不参与。

菜单的 `BonusKind=None` 保持原据点效果。其余类别的已完工建筑在 `AssignedBonusUnitId` 为空时不施加属性，待选顺序来自地图建筑顺序。AssignUnitBonus 指令成功后通过原 `CrownAttributeSourceSet` Task 替换该建筑命名空间内的来源，并将来源 UnitId 限定到目标兵种。来源升级仍替换同一命名空间；正式 Clear 移除来源并清空目标。槽位按建筑计数，不按属性条数计数。

开工和确认均调用同一容量流：类别需求连到尚未占用同类别的兵种，类别/兵种边容量1，兵种剩余槽位决定汇点容量。所有在建或已完工待选来源必须同时可分配。确认时先假设目标占用本类别和一格，再判断其余来源；不提前锁定在建来源的目标。临时流图通过既有对象池复用。

待选时正式动作入口拒绝其他动作；调度不会启动普通排队指令，旧普通意图会清理，防止顺序指令挡住确认。AI 返回同一个正式确认指令，沿同一候选规则选择，不另存 AI 专用装配状态。

攻击加成来源排除 Healing/Skill 上下文。`CrownAttackCsvData.EffectiveTags` 在 SkillOnly 时派生 Skill；`CrownAttackProfile` 将技能上下文沿 DamageSourceAttackId 保留，避免技能间接引用普通伤害时获得本来源。原 Tags 仍是配置与玩家可见分类。CrownTaskInputs 的白名单和匹配支持该上下文。其他科技/技能属性继续按已有来源过滤和结算规则执行。

征召费用直接使用原玩家属性预览与支付入口；生命上限更新由 ReplacePermanentSources 的既有钳制实现，不额外治疗。

界面链路：`CrownBoardController.SyncMandatoryUnitBonus` 在本地主人取得操作权、演出/移动与回合条结束后打开强制页；`CrownUnitBonusAssignmentController` 只缓存候选，复验后入 Commands，队列与来源身份防重复；`CrownUnitOverviewController` 沿 Changed 刷新来源和容量。查询浮窗在待选出现时先收起，以免其 blocker 挡住回合条。三页面来自 CrownBattleUI 编辑场景和正式导出，Group/Row/Slot 通过 UiList 和预加载 Prefab 复用。

新增页面/条目均以 ModelWrapper 的 Show 生命周期监听，失效与隐藏配对清理引用、条目、提示和 blocker。Tooltip 悬停/Selectable焦点查询当前阶段，生命上限说明区分即时治疗。界面事件的 CrownFlow 记录来源、候选原因、完整分组、容量及提示当前值；不承担玩法裁决。
