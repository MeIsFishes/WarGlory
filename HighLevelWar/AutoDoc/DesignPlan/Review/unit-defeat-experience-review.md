## 1. 实现方式

单位表增加非负可空击败经验覆盖；死亡回收前沿原范围规则向各存活英雄独立发放，空值沿旧成本公式。

## 2. 验收

### 2.1 验收方式

采用流程log验收，与北境六篇共享趟次01/02：既有CrownMenuStageEntry经GameStageEntryLauncher进入Main及CrownBattleStageGroup，地图forest-ridges。主代理以AddUnit建立轻量战场夹具，普通攻击通过正式QueueUnitIntent与Commands致死。证据归属northern-faction-identity，各项关键值在本篇摘录，原始日志见Temp同名trip流程记录。

### 2.2 美术资产验收

ART-01／XP-HUD通过。沿现有CrownBoard的HeroExperienceRoot、等级/进度/升级点与反馈显示，不新增叠加提示层；CrownBoardUiBuilder.UnitInfo、CrownBoardController.Progression及正式CrownBoard.prefab引用一致。真实死亡结算中每名附近英雄每个死者仅出现一次hero-progress；累计达到3级时实际界面为等级3、40/300，经验条与点数独立，未出现一次死亡的重叠重复反馈。

### 2.3 程序功能验收

| 本篇编号/case | 操作与实测 | 结果 |
| --- | --- | --- |
| FUNC-01／XP-OVERRIDE | 会话内依次设置22/26/38/48/45/65/90，经出生与真实攻击死亡；两名近处不同归属英雄每次均各获对应全额。ProductionCount临时3，覆盖值不被均摊 | 通过 |
| FUNC-02／XP-NULL-ZERO | 显式0真实死亡给0；空值、150食物60黄金、人数3按原系数给6，两附近英雄实得6；负值在公开DeathExperience拒绝 | 通过 |
| FUNC-03／XP-PAID-ORIGIN | V3真实付90、总部真实付60招来的同类维京战士，经过己方回合2及3实际维护后，均经真实攻击死亡，各给附近两个不同归属英雄22 | 通过 |
| FUNC-04／XP-SHARED | 七次及零值死亡中，近处英雄独立获全额、远处英雄获0，死者移除一次；不按最后一击或归属平分 | 通过 |

七档为通用覆盖机制夹具，finally恢复定义；没有发布本次范围外的高阶/神话单位。真实已付款对比使用正式Northern_VikingWarrior定义，未改奖励。

## 4. 详细审查意见

结论：通过。独立代码审查round1通过。覆盖与公式在同一DeathExperience入口，仍由既有CollectDead死亡边界捕获位置/配置并发放，不新增死亡事件订阅或第二份经验状态；0和空有明确不同语义，旧未填写单位兼容。七值、实际付款差异、多英雄与UI均由主代理实测，未用代码审查或数学计算替代死亡链。没有特定北境ID奖励分支。相关现状已同步hero-progression及基础机制文档。
