## 1. 实现方式

复用足迹查询与散射结算实现四向冰息，真实命中附加唯一冻结状态，沿回合清理并限制行动；独立定向特效与状态UI共用原表现时钟。

## 2. 验收

### 2.1 验收方式

采用流程log验收，主代理通过既有CrownBattleStageEntry和GameStageEntryLauncher进入正式CrownBattleStageGroup。forest-ridges，Seed20261106、完整17单位的战斗组，以及Seed20261107、完整9单位的祷告/仪式组共享操作；原ART与FUNC分别判定。

首次开局因动画数据组注册缺失未进入场景；修正1公开导出后又发现Root多出口和夹具无效占地，仍未通过。修正2经代码round4通过，完整载入后实际执行方向查询、施法、受击、移动拒绝、回合推进和祷告中断，本篇主干全部通过。旧失败记录未覆盖，未开启第三趟修正。

共享日志为AutoDoc/Temp/northern-frost-breath-retry-2-flow-log.md及同前缀实际结果/Console；下文摘录可独立复核的关键事实。视频归属本篇：[右向吐息](../media/2026.11.06/northern-frost-breath/review/frost-right.mp4)、[向下吐息与祷告中断](../media/2026.11.06/northern-frost-breath/review/frost-down-interrupts-prayer.mp4)。后者供祷告、名册、仪式的相关编号复用，其他篇仍须独立结论。

### 2.2 美术资产验收

| 本篇编号/case | 直接资产及编排证据 | 结果 |
| --- | --- | --- |
| northern-frost-breath.md ART-01 / FROST-ART | Crown/Art/Effects/Northern_FrostBreath的12流帧和6命中帧；Data/Animations/Northern_FrostBreath_Stream、Impact及Northern_FrostDragon_FrostBreath；Crown/Art/Skills/Crown_Skill_NorthernFrostBreath与Crown_Status_Frozen。正式本体、嘴部独立流、命中及状态分别编排，不把特效烘入角色。四侧预览由SideRectangle固定2×2及池化CellHint组成。 | 通过 |

主代理检查源帧与正式动画引用、透明边界、深轮廓冰霜块面、独立玩家翼膜色和自然冰霜躯干。技能图标76px深蓝底，状态图标76px透明冰晶靴；地图槽按原Footer尺寸。右向与向下两段实际MP4各50帧已解码为过程帧并检视：冰流出现、沿嘴部朝指定方向流动、命中消退、本体恢复；向下片完整显示巨龙、两个人形目标、冰冻图标和禁用祷告条，状态与受击可区分。飞行与多格目标均实际读回Frozen=true，多格敌军与牧师的实际子View另证实图标enabled及SpriteKey；巨兽部分位于视口外，其完整主体另以正式原生姿态编排检视，未据此误判源图裁切。无游戏内截图要求，未用功能数值代替资产品质。

### 2.3 程序功能验收

| 本篇编号/case | 实际操作与直接结果 | 结果 |
| --- | --- | --- |
| FUNC-01 / FROST-AREA | 巨龙40SP实际向右施法：40→10、Acted=true；多格半猛犸一次25伤，飞行双足飞龙一次26伤，友军Hunter HP25不变；两敌Frozen。四格事件仅两次真实伤害，另外两格落空。 | 通过 |
| FUNC-02 / FROST-AREA | Anchor9,5的2×2巨龙：上方9/10列、2/3行，右方11/12列、4/5行；下/左亦固定侧邻矩形。项目Y向下转换为原稿Y向上后与(0,2)～(1,3)/(2,0)～(3,1)吻合，不自由平移。 | 通过 |
| FUNC-03 / FROST-CONTROL | 目标己方开始仍冻结，MovementRemaining0、普通与counter攻击均不可用；实际移动拒绝且Cell/Revision不变，真正拥有祷告的目标主动技能返回冻结限制。受击后仍冻；重复共享入口仅1状态、expiry1→1。目标己方结束后Frozen=false且同源Incoming0。另一次实际向下吐息触发prayer-cancel reason=frozen、存活牧师退20SP且行动不退。 | 通过 |
| FUNC-04 / FROST-CONTROL | 猎人实际斧击被冻结半猛犸：Advantage1/Disadvantage0、ModeAdvantage、伤害7仍在正常减甲后5～11内，无额外翻倍；目标没有反击。实际Incoming与既有一层劣势合并为1/1、ModeNormal。 | 通过 |
| FUNC-05 / FROST-COST | 三个空侧确认入口拒绝，查询后SP40、Acted=false、随机不变；20/25SP均返回SP不足。真实PreviewTargets的最小边界输入只保留9,0/10,0及23,4/23,5，各2格，不生成额外格，也未移动真实对局单位。 | 通过 |
| FUNC-06 / FROST-COST | 施法后10，经真实OwnTurn2/3/4/5分别15/20/25/30；不足时拒绝，30时同目标可确认。后续第二次真实施法正常再扣30。 | 通过 |

跨分类关联：FROST-AREA/COST证明范围和代价；FROST-CONTROL证明状态行为；FROST-ART独立判断资源与UI组合。与祷告共享的实际向下施法中，目标牧师HP30→10、SP0→20、Channel=false、Frozen=true；另一目标HP40/Shield8→HP24/Shield0，巨龙SP40→10。Console成功日志包含`execute action=Skill ... result=accepted`和`prayer-cancel caster=4 reason=frozen alive=True sp=20`。

## 3. 待决策技术项

中立单位Round结束到期、冻结与装填同时存在、保存后重载冻结来源未单独执行本轮完整流程；代码审查已核对对应生命周期与复制路径，转属重基准另有真实生产入口结果。它们不属于原FUNC-01～06主干场景，未冒充运行通过；后续修改中立回合或存档协议时，应补实际续局回归。本篇不改变既有存档格式契约。

## 4. 详细审查意见

最终结论：通过。本篇主干ART-01和FUNC-01～06均有主代理实际证据。

独立Plan审查意见已在原Plan处理。代码round1发现旧Overlay新增必填黑板破坏兼容、中立到期提前、来源ID未本地化；修复后round2通过。首次入口揭露Editor目录校验直接Load掩盖正式数据组缺项，使用公开BbxScriptableObject.ExportAssetPath幂等导出35动画，实际新增18、删除0，round3通过。修正1开局揭露两个Root多出口，修正2复用既有TaskNodeSequence，正式转换并由TaskApi.ValidateImmediateDefinition校验三图，round4通过后实际重验。

框架增量限定为通用侧邻矩形、全格确定性目标、真实命中事件游标、Frozen及其行动/Incoming生命周期、纯值瞄准信息与通用定向叠层。原四字段Overlay入口保持契约，新七字段Aimed入口承载定向样式；五级ActionSurge及两种龙息的实际Task解析7/7通过。无新战斗系统、独立计时器、单位专属参数生成器或手写Unity序列化资产；UI复用原状态槽、Skills UiList与池化CellHint，不以特定单位名分支替代配置。

编译无error CS；正式图刷新0error/0warning，实际操作清理Console后无生产error/exception。Editor域重载既有Bridge菜单插入错误和开局VisualStudio安装检测JSON错误单列，未擅自重启编辑器。全部验收为官方工具内联，没有新增落盘验收C#或测试专用运行资源；临时录像/结果有明确归属。

Git当前不可用且任务前存在大量混合改动，本篇尚未提交/推送；未擅自暂存或丢弃。Completed只表示本篇验收结论，整个用户目标仍需完成其他篇及提交处理。正式入口原参数在整组合并验收结束后恢复，当前其他篇仍使用代理验收会话。
