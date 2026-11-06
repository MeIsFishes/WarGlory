## 1. 实现方式

回合收入后按单位Id整笔支付盟友维护，不足直接扣生命且最低留1，持久欠薪状态随足额支付清除并参与预测和UI。

## 2. 验收

### 2.1 验收方式

流程log验收，主代理经CrownMenuStageEntry/GameStageEntryLauncher进入正式BattleStageGroup的forest-ridges。与出生SP、贡品、经验、狂信和阵营共享趟次01/02；实际UI招募与EndTurn，另用会话内25/30/40/60四费率轻量夹具调用生产BeginTurn，定义finally恢复，不发布高阶兵。

### 2.2 美术资产验收

ART-01／UPKEEP-HUD通过。独立被动`Crown_Skill_AllyUpkeep`和状态`Crown_Skill_Arrears`均为76px运行资源，源图在ArtSources/General/Originals/Crown/Art/Skills/。SkillItem正式Builder/Prefab由CrownBattleUI导出；RefreshSkills使用池化列表将天生被动与欠薪状态分别绑定。真实选中欠费维京时两图标均可见，欠薪不可点击、无SP费用、无期限角标；说明读取该单位维护费。Board黄金预测减去维护/修理，未把欠费扣血显示为攻击状态。

### 2.3 程序功能验收

| 本篇编号/case | 操作与实测 | 结果 |
| --- | --- | --- |
| FUNC-01／UPKEEP-PAY | 25/30/40/60各一、现金155，公开BeginTurn后0，四单位均无欠薪，每名一次 | 通过 |
| FUNC-02／UPKEEP-ORDER | 现金50按稳定Id依次25/30/40，先付25、保留25，后两欠薪，无部分支付 | 通过 |
| FUNC-03／UPKEEP-HP | 最终最大65，应损13，剩5降至1；单独验证永久盾8、临时盾5不变，无Combat/Death；仍能行动 | 通过 |
| FUNC-04／UPKEEP-RECOVER | 下次提供足款155，仅扣当前155，欠薪全清；外部无恢复单位仍HP1，无历史债、退款或补血 | 通过 |
| FUNC-05／UPKEEP-BIRTH | 正式招募60/80贡品的盟友时额外黄金0，下一己方维护25+30=55，预测Gold10120等于实际；另一场总部/异地两盟友均经历正常维护 | 通过 |

额外关键回归：65→52欠费→60到期区域治疗8→65村庄恢复5，区域仅执行一次并移除，下一结算无重复；预测Gold0、实际0、RepairGold0。收入与维护先于治疗，欠费不制造战斗死亡；预置盟友仍在第一个己方回合维护。

## 4. 详细审查意见

结论：通过。初始round1指出到期区域治疗时序，round2通过；修正将结算保持在原BeginTurn链，预测沿同一维护顺序并投影恢复后修理。Arrears沿现有Buff及池化UI生命周期清理，未新建维护System或独立债务状态。费率来自CSV、损血率来自Rules，Shield及HP下限经实际验证，无按维京ID特判。现状文档和四单位被动说明已同步。
