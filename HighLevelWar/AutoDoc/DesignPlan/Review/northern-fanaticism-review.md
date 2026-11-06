## 1. 实现方式

苦修士狂信沿现有技能Task增加独立同源限时属性，消耗20SP且保留普通攻击，当前与下一己方回合提供1优势。

## 2. 验收

### 2.1 验收方式

流程log验收，主代理经CrownMenuStageEntry及正式BattleStageGroup在forest-ridges操作。与北境一本、出生SP和经济共享趟次01/02，真实技能按钮、普通攻击、回合推进及公共AI Planner；全状态JSON往返后继续施法/攻击。共享证据归属northern-faction-identity。

### 2.2 美术资产验收

ART-01／FAN-ART通过。`Northern_Ascetic_Fanaticism.asset`绑定完整抬杖帧`Crown_NOR_ASC_Fanaticism_A`，沿SkillAction与Echo演出，不位移身体；动作与双手扶杖待机明显不同，长袍、手臂与木杖关系保持。76px图标`Crown_Skill_NorthernFanaticism`经技能CSV接入CrownSkillItem正式Prefab，右上剩余回合与下角SP费用分开；实际录像显示“2回”与20费用，后续己方显示1回。原生同尺度双向姿态及染色已由主代理检视。

[修正后苦修士实际普通攻击录像](../media/2026.11.06/northern-faction-identity/review/northern-ascetic-retry2-final.mp4)中状态角标、雪地轮廓与新攻击帧组合清晰；施法动作另在初次五攻击录像中完成实测。未把独立受击或Echo当成多次技能伤害。

### 2.3 程序功能验收

| 本篇编号/case | 实际操作与输出 | 结果 |
| --- | --- | --- |
| FUNC-01／FAN-COST | 正常招募0SP，四次实际有效己方恢复各5至20；UI施放20→0，费用不足时不可用 | 通过 |
| FUNC-02／FAN-TURNS | N=5施放后Acted=false，可普通攻击，Roll1/0；N+1剩1并实际攻击；N+1结束Buff与同源属性均清除 | 通过 |
| FUNC-03／FAN-REPEAT | 持续中再次执行返回“效果持续中”，不再次扣SP或叠层；活动状态完整JSON保留一次 | 通过 |
| FUNC-04／FAN-ROLL | 增加目标IncomingDisadvantage1，实际Preview的Adv1/Dis1得到Normal；沿原攻击规则，不转为伤害倍增 | 通过 |

AI补验：正式CrownAiPlanner.Next在唯一可行动苦修士SP20且相邻合法目标时选择northern-fanaticism；已行动和无合法近战目标时均不选。修正后两次实际普通攻击伤害14、2，目标2018→2002，仍为每攻击一次结算。

## 4. 详细审查意见

结论：通过。task_checker确认需要最小自身限时属性桥接，Plan审查及代码round1均通过。复用TaskApi、属性SourceId、Buff及己方回合结束事件；`TaskOnceCrownSkillTimedAttributes`只负责挂载既有属性源与期限，未自建计时System。不同技能来源独立到期，状态与属性按同源清除，Context按既有池化生命周期归还。正式Task图、文档及索引已接入，未以单位ID特判狂信。与一本美术修正共享重验，技能逻辑无额外改动。
