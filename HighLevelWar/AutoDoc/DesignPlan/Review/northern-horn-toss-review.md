## 1. 实现方式

以共享足迹规则计算轴对称落点，复用技能Task、位置通知、伤害载荷和事件表现完成抓取、预览、抛物、落地与施法中断。

## 2. 验收

### 2.1 验收方式

主代理采用流程log与实际资产编排，ART与FUNC分别判定。用户最终确认“非中心对称，轴对称”；上/下保留X，左/右保留Y，完整足迹保持宽高和朝向。原Plan同路径更新，既有审查和修正计数保留。

HORN-PRAYER-01：正式CrownBattleStageEntry经GameStageEntryLauncher→CrownBattleStageGroup，forest-ridges Seed20261114，完整五单位，合并Prayer强制位移。首次加载因HornImpact的MinRange0被非治疗通用校验拒绝；修正1/round2改1并补完整取景后，功能通过，但录像发现原UnitPanel遮挡左侧落点。最后修正2/round3沿既有详情显隐和右侧确认布局修正，正式重新执行，无遮挡ART和必要FUNC回归通过；未开启第三趟。

HORN-PRAYER-02：Seed20261115边界/致死，02b Seed20261116地形；最初边界夹具1,6与建筑重叠被正式入口正确拒绝，仅移到1,10重验，不改生产规则。另Seed20261118补原FUNC02明确的向上2×2例子，以及同场实际暂停/跳过。所有场景只使用入口声明的StartupData，不写运行时HP/SP或伪造结果。原入口恢复到并行提交a1eaaf8b中用户原Goblin场景，git对象72070794119226936be1a9121935933beefaf4cc一致，Editor stopped/Main无脏内容。

最终三段MP4直接归档本篇正式media/review，各8秒实录、80采样帧、encode2慢放，主代理完整解码并抽查预览、起飞、弧线、尘土、受击与清理。早期Temp材料被并行任务清理，本Review保留足以复核的实际事实与原审查/失败历史，不依赖已丢失临时文件。最终原始录像与代表帧仍在正式目录。

### 2.2 美术资产验收

| 本篇编号/case | 资产与实际编排 | 结果 |
| --- | --- | --- |
| ART-01 / HORN-ART-PREVIEW | 原CrownBoard/CrownCellHint动态条目；四向两格抓取、紫色完整目标、绿色完整落点及非法红标/原因。最后版本抛投选择/确认暂隐藏详情、独立技能栏保留，右侧卡片不挡地图；取消恢复详情，确认后清除选择。1×1与2×2实际选格/确认，右抛四格预览原视频第12帧完整可见。 | 通过 |
| ART-02 / HORN-ART-MOTION | 正式Northern_HalfMammoth_HornToss及Pose_09保留巨角发力与持矛身体；目标沿自身正式模型/尺度/朝向飞行，非长矛普通刺击。独立Northern_HornToss_Impact六帧中性尘土碎石，源表3×2、完整源图、通用切帧/散点清理，正式6×0.1秒效果，运行432²按72px×6导出、逐项验证0失败。实际弧线/落地和致死渐隐多帧检查，未烘入人物。 | 通过 |

实际资源：`Assets/Resources/Crown/Data/Animations/Northern_HalfMammoth/Northern_HalfMammoth_HornToss.asset`、`Northern_HornToss_Impact.asset`、`Crown/Art/Effects/Northern_HornToss/Crown_NOR_HornImpact_01～06.png`、`Crown/Art/Skills/Crown_Skill_NorthernHornToss.png`。源位于ArtSources/Animations/Originals对应镜像与ProductionSheets/NorthernTierThree/horn-impact-v1.png；提示词归Prompts，未手改meta或YAML。主代理查看六张清理后运行帧，中心稳定，扩张/消散为有意变化。

[四格完整预览](../media/2026.11.06/northern-horn-toss/review/right-four-cell-preview.png)、[飞行阶段](../media/2026.11.06/northern-horn-toss/review/right-in-flight.png)、[落地尘土](../media/2026.11.06/northern-horn-toss/review/right-landing-dust.png)、[致死清理末帧](../media/2026.11.06/northern-horn-toss/review/fatal-cleared.png)均为正式录像解码帧，不是编辑器伪造场景。

### 2.3 程序功能验收

| 本篇编号/case | 操作与直接事实 | 结果 |
| --- | --- | --- |
| FUNC-01 / 1×1轴反射 | MAM3,9占3～4/8～9，向上选择牧师3,7，真实按钮→方向→目标→确认；落到3,10，X保持3，等价原例(0,2)→(0,-1)。MAM30→10SP/Actedtrue；牧师30→12HP，一次冲击18（护甲后区间10～18），另一抓取格猎人25不变，MAM150不变，无额外普攻/反击。 | 通过 |
| FUNC-02 / 2×2全足迹 | 原例专项实际向上抛友方巨龙3,7→3,11，完整占地3,11/4,11/3,10/4,10，等价(0,2)→(0,-2)；130→122HP，MAM30→10/Actedtrue，位移与冲击各1。 | 通过 |
| FUNC-03 / 原子拒绝 | 牧师正常Move2,9只占四格落点的一格，旧确认立即清除；实际命令拒绝，MAM20SP/未行动、巨龙5,9/130HP、Revision7全部不变。边界MAM1,10抓3,9处巨龙，落点-1,10越界，30SP/未行动/目标130HP/Revision0不变。地形MAM1,1抓猎人0,1，镜像3,1在图内但FootprintCost=-1，命令完成后同样拒绝、30SP/未行动/25HP/Revision0。 | 通过 |
| FUNC-04 / 友军飞行多格 | 友牧师及友大型飞龙均实际受物理冲击；敌大型飞龙5,9→1,9受11，1,9→5,9再受15，完整2×2且朝向保持，施法者HP150不变。HP1友猎人1,11→1,8落地后HP0，随后死亡/回收，逻辑及视图均4→3、Ready/VisualSnapshotfalse，无残留目标。 | 通过 |
| FUNC-05 / 四向与路径 | 上3,7→3,10、下3,10→3,7；右5,9→1,9、左1,9→5,9；四向均真实施放。抛投跨过占路径的MAM而其HP始终150，其他未选猎人未伤；友军正常祷告自疗12→30后可被向下抛30→16。完整落点均重算，不按路径单位追加伤害。 | 通过 |

关键回归：重复命令报“本回合攻击动作已用尽”，Revision28不变/SP0；下一正常己方SP5、未行动时真实命令报“SP不足”，Revision30不变；空抓取报无目标，30SP/未行动不变。五次纯查询随机状态不变。常规长矛仍独立造成45，敌龙104→59、SP5不变；本次巨龙没有合法反击事件，未把“无反击”误称为发生了普通反击。旧近战反击沿原Resolve链，未被冲击入口改写。

与Prayer FUNC03共享：抛投牧师时Position通知使Channel立即清空，SP0→20且原攻击行动不返；伤害在位移之后。AI合法祷告及其它原Prayer主干另见该篇Review，不以本篇结论替代。

生命周期：实际飞行事件到t=0.1563407时打开既有Settings页，PresentationModalBlocked=true，400ms内原时钟与事件索引不变；关闭后调用原CrownPresentation.Tick(skip:true)，最终Ready/目标3,11/SP10/轨道0/VisualSnapshotfalse/UI blockers0。未修改用户偏好或另造计时器。各关键玩法清理边界后Error/Exception0；编译0C#错误，既有警告/Bridge菜单及视频解码色彩primaries回退与玩法分开记录。

## 3. 待决策技术项

AI的通用合法候选入口已复用，但“何时抛友军更有利”的长期战术择优未专门验收；本篇主干支持友军，不能由合法性推定战略最优。隐藏目标不输出给预览、绘制按观察者可见性过滤已代码审查；极端多人观察者组合没有穷举。

## 4. 详细审查意见

最终结论：通过，ART-01/02、FUNC-01～05及必要生命周期/旧功能回归通过。两趟失败修正完整保留：初始MinRange配置错导致载荷未注册；retry1修复后功能通过但HUD遮挡；retry2仅既有UI布局/选择释放，最终完整录像通过，没有第三趟。代码round1的Impact映射与隐藏足迹泄露已修并记录；round2检查载荷及完整取景，round3检查最后HUD修正，均通过。早期round1/2临时报告被并行清理，其结论及成立意见在此摘录，未伪称报告仍存在。

框架边界通过：两最小节点在checker确认旧几何/攻击/视觉节点不足后新增，查询、效果独立黑板，Context与节点回池清理。Other技能保留空AttackId/TargetTask合同；TossImpactAttackId声明载荷能力，UI不按单位或技能Id特判。最小SkillImpact复用CrownAttackData构建/Process及死亡事件，未复制伤害公式或触发普通反击。位移走原位置通知，表现只消费通用事件起止与原时钟，默认旧事件无位移。正式配置经bat转换，图片与SO走Editor序列化/导出/索引，未新建移动模拟器、静态方向页面或平行资源系统。
