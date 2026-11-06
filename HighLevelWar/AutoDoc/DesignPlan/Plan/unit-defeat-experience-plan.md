# 单位自定义击败经验实施 Plan

## 1. 需求明确

1. 验收方式为流程log验收。与出生SP及北境经济共享 `CrownBattleStageEntry.asset` 正式 StageGroup 入口和同一日志趟次；保留本篇分类 case。
2. 单位可空非负 KillExperience：空走旧成本公式，0直接返回0，正数是单体值，不除生产数量、不受实付费用影响。
3. 本篇实现通用字段与死亡结算。北境七类覆盖值随相关名册单位落地：一本两维京22/26，本次不提前注册二三本或神话单位；其余五种在名册后续阶段配置，明确记录本篇关联名册尚未齐全，不伪称七单位已全部运行验收。
4. 领取范围、友敌判定、多个英雄获得经验和升级反馈保持既有行为。

## 2. 数据部分

### 2.1 原有数据类新增字段

| 类 | 字段 | 加载与校验 |
| --- | --- | --- |
| CrownUnitCsvData | int? KillExperience | GetStringFromKey 后区分空与0；InvariantCulture严格解析非负整数；非法负值拒绝；CSV增列与对应英文说明，全部旧行留空 |

不新增动态字段，经验仍保存在 CrownUnitState.HeroExperience；无需新数据组、资源字典条目或Stage。

## 3. 游戏逻辑部分

### 3.1 原有逻辑改动

| 类与入口 | 改动 |
| --- | --- |
| CrownHeroRules.DeathExperience | 验证单位后优先返回 KillExperience；无覆盖才读取公共经验系数并使用既有公式 |
| CrownHeroRules.SettleDeathExperience | 保留原单次结算与附近英雄分配，不另建经验系统 |

## 4. 美术部分

### 4.1 美术资产完整性检查

| 资产组 | 候选实际入口 | 结论 | 检视 |
| --- | --- | --- | --- |
| 英雄经验反馈 | Assets/Scripts/HighLevelWar/Ui/Controller/CrownBoardController.Progression.cs、Ui/View/CrownBoardView.cs 的 HeroFeedback/HeroExperience 控件、Assets/Resources/Crown/UI/CrownBoard.prefab | 直接复用，无新图片或布局 | 主代理检查反馈引用、单位经验与升级信息组合，同次死亡不重复提示，文本可读 |

## 5. 实现顺序与 Todo

1. [x] 新增CSV可空字段及加载校验，旧行留空；同批出生SP列迁移保持表头及英文说明逐列对应。
2. [x] 修改经验计算入口，保持死亡范围和分配函数。
3. [x] 官方 refresh 编译、独立代码审查并处理成立意见。
4. [x] 正式StageGroup共享验收：实际死亡、0/空、多单位生产、不同实付成本、多个范围内/外英雄；轻量脚本执行后清理。
5. [x] 同步 AutoDoc/Program/Gameplay/hero-progression/hero-progression.md 和 AutoDoc/Design/northern-foundation-mechanics.md，正式 Review 分开记录通用能力与未出场北境单位覆盖；只有原主干全部可验证才标 Completed。

## 6. 分类验收覆盖

### 6.1 美术资产 case

| 原编号 | case | 主干 | 落点与通过条件 |
| --- | --- | --- | --- |
| ART-01 | XP-ART | 是 | 复用既有经验反馈与升级组合；核对引用、位置、单次死亡反馈编排，无重复遮挡 |

### 6.2 程序功能 case

| 原编号 | case | 主干 | 操作与通过条件 |
| --- | --- | --- | --- |
| FUNC-01 | XP-OVERRIDE | 是 | 正式战斗内轻量内存配置输入22/26/38/48/45/65/90，经真实 AddUnit→攻击致死→原权威死亡结算检查英雄奖励，并最终还原配置；这是通用能力测试，未发布二三本单位不宣称已配置或出场 |
| FUNC-02 | XP-NULL-ZERO | 是 | 空值成本公式、0奖励、生产数量>1的正覆盖，均经上述实际死亡链检查英雄增量；负数加载拒绝；计算入口输出作为辅助证据 |
| FUNC-03 | XP-COST | 是 | 与本批首都/异地盟友招募和缴维护后实际死亡共享日志证据：同类型英雄奖励一致；另改变库存验证定义优先，不读取历次实付支出 |
| FUNC-04 | XP-DEATH | 是 | 正式战斗中实际攻击致死并结算，多名原范围内英雄各按原规则领取，范围外不领取，无第二次发奖 |

框架边界：DataApi CSV加载、原权威死亡结算和对象池不变；不将验证脚本留为生产模块，不修改公共领取规则。跨篇趟次日志以“策划案路径+编号”映射。
