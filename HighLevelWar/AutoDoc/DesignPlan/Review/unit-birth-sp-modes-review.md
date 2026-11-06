## 1. 实现方式

单位配置选择零或最终满SP，预置入口使用Default/Zero/Full；出生在全部属性绑定后初始化，存活SP仍保留整数状态。

## 2. 验收

### 2.1 验收方式

流程log验收，与北境其余六篇共享趟次01/02/04。主代理经CrownMenuStageEntry/GameStageEntryLauncher进入正式CrownBattleStageGroup、forest-ridges，真实开局/招募、预置出生、完整状态JSON继续与回合恢复。公开出生汇聚AddUnit；没有另造出生System或保存框架。本篇直接摘录证据，共享归档归属northern-faction-identity。

### 2.2 美术资产验收

ART-01／BIRTH-HUD通过。CrownUnit正式Prefab的SpTrack/SpFill及SkillItem沿原Builder与CrownBattleUI导出。主代理在实际新对局检视三个组合：零SP苦修士轨道可见、Fill宽0；满20苦修士Fill30/30；无SP猎人轨道隐藏、Fill0。技能费用不足时不可用，满值能够施放；实际狂信费用20与右上持续回合分开。未把上限0画成错误满条。

### 2.3 程序功能验收

| 本篇编号/case | 操作与实测 | 结果 |
| --- | --- | --- |
| FUNC-01／BIRTH-MODES | 预置Default/Full/Zero苦修士实为0/20、20/20、0/20；正常招募出生0SP；其他统一出生入口沿AddUnit规则。非法枚举19拒绝 | 通过 |
| FUNC-02／BIRTH-FINAL | 属性来源将最终上限20修正到27，Full出生实为27；没有按基础上限填20 | 通过 |
| FUNC-03／BIRTH-RESUME | 完整BattleState中SP13/27、贡品123往返后仍13/27和123，继续恢复/施法正常；补充实际BeginTurn两次后SP18、23，不重置为出生0或27 | 通过（共享修正1后） |
| FUNC-04／BIRTH-MIGRATE | 37行旧单位与21个旧预置逐项审计：旧定义只有零/满，预置均旧Sp=-1；分别迁移StartWithZeroSp和Default，无任意整数出生设定 | 通过 |

兼容回归：旧普通长矛兵HasSpResource=false、SP0，无新增状态条或被动恢复资格；主动SP技能沿原恢复与扣费。当前存活CrownUnitState.Sp保留整数，复制/继续不重新套出生策略。

## 4. 详细审查意见

结论：通过。初始代码round1通过。补充完整JSON后真实推进回合时发现空研究null转空串导致误Complete；与贡品共享验收修正趟次1，CrownTechnologyRules三个空闲判断改IsNullOrEmpty，round2独立复审通过，主代理重新执行13→18→23及正常empire-serfdom开始/完成、非空未知研究仍拒绝。未吞掉真实配置错误，也未改变出生/恢复规则。只经过一趟修正，未以早期仅字段往返代替完整继续证据。

37行与预置由正式数据/Editor资产入口迁移，非法值明确拒绝；无新保存系统、平行状态或按单位ID特判。相关Program/Design现状文档与旧InitialSp说明已同步。
