# 英雄等级外形

每个可用等级必须有不同外形，衣甲、配件、武器或轮廓体现成长，保持身份与风格连续；仅换等级文字、资源键或缩放同图不算新外形。等级范围取CrownHeroProgressionData，当前Validate约束1～5级。

## 等级模型配置

通用默认模型、优先级、VisualId及动作映射仅见[单位模型规则](../edit-unit/implementation.md#模型选择与动作路由)。英雄额外配置：

- 同一UnitId的各级模型使用CrownModelMatch，Blackboard为`MinimumLevel,double,<等级>;MaximumLevel,double,<等级>`；默认级仍沿通用默认行规则。
- 等级模型PortraitKey是外形预览，不替代英雄身份表的独立胸像。
- 等级与升级/装备/召唤状态组合不能出现匹配歧义，或被高优先级规则压成同一外形。

链路：英雄等级和已学升级提供只读事实，模型规则据此选择外形及动作。

关键代码入口：

- `Assets/Scripts/HighLevelWar/Gameplay/CrownUnitModelRules.cs`的Select / TaskOnceCrownModelFacts。
- `Assets/Scripts/HighLevelWar/Gameplay/CrownHeroRules.Progression.cs`的ApplyLevelSource。

## 参考与检查

- 参考：CrownUnitModelCsvData.csv的REP-ELLIOTT-L1～L5；图片与风格见[单位参考](../edit-unit/implementation.md#参考图与风格)。
- [ ] 创建时覆盖所有可用等级；编辑时覆盖受影响等级及直接依赖，不默认重做无关外形。
- [ ] 各级轮廓、装备成长可辨识，身份胸像与等级预览各自正确。
- [ ] 同一英雄不同等级模型的姿态用途、候选条件与事件时序一致；各等级全部姿态与本级待机A对比，并在统一显示尺度下对比跨等级对应姿态，确保身体部位比例一致、体型无跳变。动画制作规则统一引用单位动画规范。
- [ ] 最低/最高/相邻等级和升级组合的模型选择唯一；涉及动画只执行一次[动画检查项](../edit-unit/animation-quality.md)，不再重复逐帧说明。
