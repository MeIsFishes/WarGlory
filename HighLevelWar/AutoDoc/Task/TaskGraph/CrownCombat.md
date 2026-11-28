# 攻击组图集

## 1. Task图集概览

入口图：CrownAttackGroup

入口配置 `Assets/Resources/Crown/Task/CrownAttackGroup.json` 绑定 `HighLevelWar.TaskContextCrownAttack`。同步执行主动、反击、散射或技能攻击载荷的一组结算；技能载荷沿相同科技回调、抽样与事件流程，由技能调用方管理动作消耗及死亡回收。无效组失败；有效组依序派发前事件、逐击及死亡、后事件。反击由外部入口合法性判断后另启一组。

攻击事件按AttackId读取攻击表中的施法叠层、投射物与受击配置。主动攻击或治疗技能的EffectTask留空时使用CrownSkillCatapult，链式伤害逐跳调用同一攻击组。链目标图同时提供正式选目标的初始规格和只读预览。

## 2. 入口图与关联图

### 入口图：CrownAttackGroup

普通魔法攻击可以从科技的 UnitModifiers 获取弹射规格。副目标沿公共链式选敌规则确定，并与首目标一起计入原攻击组。

- json路径：`Assets/Resources/Crown/Task/CrownAttackGroup.json`。
- 驱动类型：行为树。
- 图内职责：一个攻击组。
- 随机区域散射命中可见落点占用者，无视敌我；定向姿态序列仍仅命中敌人。技能射击允许选择空地，落空照常播放投射物并消耗成功施放的行动与冷却。
- 伤害方式：攻击前事件完成后按CSV BuildTask/BuildBlackboard运行独立构建图，Context.AttackData接收统一数据。优劣势、护甲策略和本地化因素来自构建节点，远程持盾条件由基础构建图配置。实际逐击由CrownAttackData.Process执行；优势多两次取高、劣势多两次取低、相同一次，固定伤害不耗随机。先原始抽样再加成/护甲/减伤；层数差不增加抽样或攻击次数，反击资格不变。事件保存本击方式及层数，预览/AI读取同一规则而不抽实战随机。
- 节点摘要：Root为TaskBtRoot；Attack为TaskOnceCrownAttack。
- 字段来源摘要：无节点配置字段，运行输入为TaskContextCrownAttack。
- 技能时序输入：SelectedCells与ImpactTimes一一对应，ActionDuration为包含末尾等待的总时长；命中和落空均记录其时刻。普通攻击不提供该时序，继续使用原攻击方式与动画时钟。
- Blackboard来源摘要：未读取Blackboard。
- 可能打开的关联图：CrownBuffEvents，分别派发AttackStarted和AttackCompleted。

### 关联图：CrownBuffEvents

- json路径：`Assets/Resources/Crown/Task/CrownBuffEvents.json`。
- 驱动类型：行为树。
- 进入条件：攻击组通过验证，或组伤害完成。
- 图内职责：同步监听和派发对应事件。
- 节点摘要：Root、Sequence串行监听攻击前、攻击后及回合事件，随后Dispatch。
- 字段来源摘要：ListenBefore.Event=AttackStarted、EffectTask=CrownBeforeAttack；攻击后监听Event=AttackCompleted、EffectTask=CrownAfterAttack；回合监听Event=OwnTurnStarted、EffectTask=CrownExpireBuffs，均为Value。
- Blackboard来源摘要：未读取Blackboard。
- 后续图：本图集调用进入CrownBeforeAttack或CrownAfterAttack；回合清理路径见CrownReload。

### 关联图：CrownBeforeAttack

- json路径：`Assets/Resources/Crown/Task/CrownBeforeAttack.json`。
- 驱动类型：行为树。
- 进入条件：AttackStarted。
- 图内职责：当前为空序列，不施加额外效果。
- 节点摘要：Root与Effects空Sequence。
- 字段来源摘要：无可配置字段。
- Blackboard来源摘要：未读取Blackboard。
- 后续图：无。

### 关联图：CrownAfterAttack

- json路径：`Assets/Resources/Crown/Task/CrownAfterAttack.json`。
- 驱动类型：行为树。
- 进入条件：AttackCompleted。
- 图内职责：对具有装填权限的存活攻击者施加装填。
- 节点摘要：Root驱动TaskOnceCrownBuff。
- 字段来源摘要：Operation=ApplyReload、Kind=AttackBlocked、Turns=1、UseAttackReloadTurns=true，均为Value；回合数读取Context.AttackId的ReloadTurns。
- Blackboard来源摘要：未读取Blackboard。
- 后续图：无。
