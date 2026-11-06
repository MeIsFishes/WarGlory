# 单位出生SP零值与满值规则实施 Plan

## 1. 需求明确

1. 采用流程log验收，经 `Assets/Resources/Editor/CrownBattleStageEntry.asset` 与 `GameStageEntryLauncher.Start` 正式进入战斗。
2. 单位定义仅保留 StartWithZeroSp；预置输入使用 Default/Zero/Full 枚举，不接受任意整数。普通开局、招募、施工召唤均走现有 AddUnit。
3. 最终出生SP在技能、英雄升级出场响应、科技与属性绑定全部完成后设置。战斗中的数值SP、展示快照和继续战斗不重新初始化。
4. 逐单位审计旧表，零值迁移为零、等于上限迁移为满；无SP单位为满。存在中间值时必须明确选择，不能静默换算。仅迁移已有单位，本篇不提前新增二三本北境单位或神话仪式。

## 2. 数据部分

### 2.1 原有数据类新增/删除字段

| 类型 | 改动 | 唯一来源与迁移 |
| --- | --- | --- |
| CrownUnitCsvData | 删除 InitialSp；新增 bool StartWithZeroSp | CSV 原列与逐列英文说明同步替换；保持稳定单位ID |
| CrownUnitStartupData | 删除 int Sp；新增 CrownBirthSpMode BirthSpMode | Default=0、Zero=1、Full=2；所有现有入口资产通过 Editor API 读取旧 Sp 并迁移，再序列化新字段；不手写 YAML |

运行中 CrownUnitState.Sp 保留整数。现有 startup.CreateSnapshot 复制枚举；不得将战斗快照当作出生配置。

## 3. 游戏逻辑部分

### 3.1 原有逻辑类改动

| 入口 | 改动 |
| --- | --- |
| CrownEconomyRules.AddUnit | 延后出生SP赋值到出场修正后；重新获取最终stats；枚举合法性校验；统一0/满入口 |
| CrownBattleStageStartupData.ValidateStructure | 校验枚举，移除任意数值SP校验 |
| CrownSkillRules.HasSpResource | 沿用既有显隐/恢复资格：最终上限大于0且单位默认满值或拥有主动技能；只替换删除字段判断，避免给旧普通兵新增SP恢复与UI |

CrownAttributeRules.Bind、科技/英雄既有公开入口与对象池沿用；不新增 System、StageListener、Stage 或平行SP存储。恢复已有战斗仍沿现有导航保持状态，不添加独立存档系统。

## 4. 美术部分

### 4.1 美术资产完整性检查

| 资产组 | 实际入口 | 复用结论 | 处理及检视 |
| --- | --- | --- | --- |
| SP与施法状态 | Assets/Scripts/HighLevelWar/Ui/Controller/CrownUnitController.cs、Ui/View/CrownUnitView.cs 与 Assets/Resources/Crown/UI/CrownUnit.prefab 的SP轨道/填充；CrownSkillItemController 与 CrownSkillItem.prefab 施法按钮 | 复用现有单位详情、SP条和技能按钮 | 主代理检查引用、零/满/上限0三状态；零上限隐藏资源，避免错误满条；不新增图片或UI结构 |

## 5. 实现顺序与 Todo

1. [x] 记录 CSV 全部单位和 Editor 入口旧SP数值，核对中间值。
2. [x] 修改配置字段、CSV和出生枚举；通过 Editor API 迁移入口资产。
3. [x] 修改 AddUnit 与 HasSpResource、结构校验，审计全部创建调用与展示快照。
4. [x] 官方 refresh 编译、独立代码审查，处理差异；在 AutoDoc/Program/northern-foundation-mechanics.md 记录当前出生接口和恢复兼容性，在 AutoDoc/Design/northern-foundation-mechanics.md 记录实际玩家规则，未完成内容不写成现状。
5. [x] 与击败经验及后续北境经济共享正式战斗入口验收；临时脚本执行后删除，不增测试模块。
6. [x] 写正式 Review 后更新策划案终态、明确路径提交；既有修改不擅自纳入。

## 6. 分类验收覆盖

### 6.1 美术资产 case

| 原编号 | case | 主干 | 落点与检视 |
| --- | --- | --- | --- |
| ART-01 | SP-ART | 是 | 检查现有单位详情SP条、属性字段、技能按钮的引用及零/满/无SP编排；不是仅检查文件存在 |

### 6.2 程序功能 case

| 原编号 | case | 主干 | 操作与通过条件 |
| --- | --- | --- | --- |
| FUNC-01 | SP-BIRTH | 是 | 正式战斗中经开局、招募及既有施工召唤的实际 AddUnit 链，分别 Default/Zero/Full，记录0或最终上限；未实现神话入口注明随统一生成链覆盖而非声称仪式完成 |
| FUNC-02 | SP-FINAL | 是 | 在最终SpMax受属性来源修正的实际生成链创建满SP单位，日志记录最终上限与出生SP相等 |
| FUNC-03 | SP-RESUME | 是 | 将包含中间SP单位的完整 CrownBattleState 经现有 JsonUtility 状态序列化/反序列化，复用已有绑定重建规则继续回合或施法；记录前后SP相等，另回归展示快照。暂停不作为保存证据，不新增存档UI或独立系统 |
| FUNC-04 | SP-MIGRATE | 是 | 完整记录旧CSV与入口值、新零/满选择；运行确认拒绝非法出生枚举；无任意整数出生输入 |

全部 FUNC 经主代理在正式 StageGroup 内实际调用业务入口及记录日志；可跨篇共享同一趟，但 case 分类独立。框架边界、旧单位技能/SP恢复和对象池重置均需回归。最终 Review 自足摘录证据与旧值映射。
# 验收修正趟次1：共享JSON继续回合

补充BeginTurn复验发现无研究ID从null序列化为空串，阻塞完整继续；与贡品篇共享CrownTechnologyRules的StatusLabel/Problems/Advance三个IsNullOrEmpty修正。本篇一次round2差异复审，复验中间SP回合恢复与无研究空值，保留非空未知科技报错；不变更出生语义。
