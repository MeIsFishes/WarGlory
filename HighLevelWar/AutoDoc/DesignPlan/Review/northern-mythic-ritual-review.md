## 1. 实现方式

复用首都发展订单、经济人口与本地占地查询实现神话仪式，统一玩家与AI的付款、唯一限制、暂停、取消和永久单位出生。

## 2. 验收

### 2.1 验收方式

主代理采用流程log验收，通过CrownBattleStageEntry与GameStageEntryLauncher进入正式StageGroup，forest-ridges、Seed20261107，完整9单位开局。与名册、祷告、冰息和总部升级共享实际操作。首次验收的等待文案重复，修正趟次1经round4代码复审后，用Seed20261108、完整7单位入口重新验收等待和封锁UI；主干通过，未进入第二趟修正。两次入口原参数均已通过Editor恢复，无落盘临时验收C#。

共享证据归属本篇：AutoDoc/Temp/northern-ritual-preview-lifecycle-result.txt、northern-ritual-cancel-refund-restart.txt、northern-mammoth-wait-space-release-birth.txt、northern-mammoth-death-ritual-unlock.txt、northern-dragon-ritual-capital-loss-birth.txt、northern-ritual-prayer-history.json及retry1结果。关键事实在下表完整摘录，不依赖临时文件单独存在。祷告/名册只复用相关证据，各自仍独立验收。

### 2.2 美术资产验收

| 本篇编号/case | 直接资产与编排检查 | 结果 |
| --- | --- | --- |
| ART-01 / RITUAL-UI | Assets/Resources/Crown/UI/CrownBoard.prefab、CrownProduction.prefab；三种正式Preview与Portrait，工具第七行、候选卡、费用/人口/等级、确认与取消、进度/封锁/等待组合 | 通过 |

实际工具菜单高度512，第七行y=-190位于面板内。二本首都三卡可见，北极熊可选，半猛犸/巨龙显示等级不足；悬停半猛犸费用600→800，退出恢复600，关闭后预览归零、地图提示清除；普通招募只列11项。原生头像/全身Preview由主代理检视，正式模型使用独立染色及完整2×2占地提示。0/2、1/2、封锁与取消状态均实际打开生产UI。实际暂停录像50帧解码并查看第20帧，候选、属性、费用与取消按钮可见。

首次无空间等待重复文本已修正。retry1实际Reasons.text为“神话单位召唤 · 半猛犸 · 等待部署：首都附近没有完整合法占地。”，等待说明出现1次；封锁后追加“敌军封锁：仪式进度与部署暂停。”，保持不同原因可辨。两段实际录像各50帧解码，末帧可见生产面板；等待片末段有回合横幅遮挡部分内容，文案结论同时由真实UI字段和正式资产编排支持，不把录像称作完整静态截图。原稿左上入口实施为沿既有右上工具菜单，偏差已记入Plan。

### 2.3 程序功能验收

| 本篇编号/case | 实际操作与直接结果 | 结果 |
| --- | --- | --- |
| FUNC-01 / RITUAL-COST | 二本北境V1实际菜单确认北极熊，Food10000→9400，人口22→30，Remaining2；三本半猛犸扣800/10，巨龙扣1200/15。非首都V3拒绝CapitalOnly，普通Recruit神话拒绝RitualOnly。 | 通过 |
| FUNC-02 / RITUAL-TURN | 发起回合Remaining2，其他玩家开始仍2，下己方开始1，再下己方开始出生北极熊。费用只扣一次，出生当次FoodDelta170等于当次收入170；北极熊110HP、SP0、已行动、永久、无盟友维护费，预留人口原位转换。 | 通过 |
| FUNC-03 / RITUAL-UNIQUE | 进行中仪式与出生存活北极熊均拒绝其他神话；取消后立即允许重开。普通猎人招募扣140、出生已行动，与仪式Remaining2/Paid600并存且计入预留后人口。 | 通过 |
| FUNC-04 / RITUAL-SPACE | 六个友方单位封住全部首都本地2×2出口，Remain1→0但Order仍Ritual、Paid800、人口32、唯一保留，无半猛犸或远方出生；移开猎人后半猛犸在1,6出生，完整占地接触首都，150HP/30SP、已行动且永久，人口32不变、额外食物扣费0。 | 通过 |
| FUNC-05 / RITUAL-BLOCK | 实际移动与公开转属入口形成首都敌军封锁、己方守军防止被夺；连续四次己方开始Remaining保持2，Owner0，PauseReason封锁；解除后推进至1再至0，原费用与进度未丢失。 | 通过 |
| FUNC-06 / RITUAL-CANCEL | UI主动取消北极熊退300、人口33→25、OrderNone/唯一释放。巨龙付1200后调用真实CrownSettlementChanges.Set提交首都转属：Owner1、OrderNone、Paid0、FoodDelta0、人口34→19、原主唯一释放；恢复首都后重新付费可开始，不把API提交称作玩家攻占。 | 通过 |
| FUNC-07 / RITUAL-DEATH | 北极熊经实际巨龙攻击死亡后唯一False并允许半猛犸；半猛犸经巨龙普通吐息129→102→71→44→20→0，唯一False、人口19；再付1200巨龙仪式N+1Remain1/N+2出生2,5，130HP/40SP、已行动、永久，人口34。 | 通过 |

跨分类关联：UI候选与进度支持ART-01；费用、回合、占地与出生以上表实际动作日志判断。每批危险操作clear→act→read，实际玩法复验Error/Exception0。编译无C#错误；启动存在既有Bridge原生菜单插入错误及VS安装检测问题，与玩法日志分开记录。

## 3. 待决策技术项

AI自主仪式已补正式StageGroup实测：forest-ridges Seed20261111，北境督军、三级首都、六射击军共24人口，初始食物10000。AI自行选择巨龙，第一己方回合付1200、Remaining2、人口39；第二己方开始Remain1、Paid1200，第三己方开始OrderNone/Paid0，巨龙在1,4出生130HP/40SP、已行动、永久、人口39。主代理只提交人类EndTurn，没有代AI发起仪式；第四己方回合AI自行移动巨龙1,4→4,4。证据northern-ai-ritual-first-turn.txt、northern-ai-ritual-complete.txt和history，Error/Exception0。完整长期战略胜负与AI冰息决策未在这组覆盖，不由此推断。

首都转属通过生产公开提交入口验证，未单独演示敌军完整攻占或摧毁动画；后续改占领流程时需补端到端回归。Git不可用且存在历史混合改动，提交/推送未完成，整批任务保持未完成。

## 4. 详细审查意见

最终结论：通过，ART-01、FUNC-01～07主干通过。Plan独立审查已处理；代码round1/2指出预览及刷新问题，round3最终通过，实际悬停/关闭/普通招募切换证据补齐。首次实际验收发现OrderLabel重复等待说明，修正趟次1只在PauseReason等于progress时省略重复拼接；round4通过，主代理真实无空间与封锁UI复验通过，停止失败回路。

实现复用既有订单、资源Batch、AddUnit与本地完整占地查询；新增Ritual订单类型和三行CSV为本篇必要整合，普通招募仍保持既有即时出生规则。预览使用现有资源预览与池化CellHint，生命周期清理使用既有页面刷新/隐藏；未发现平行系统、框架外资产导出或特定需求trick。正式动画注册缺口曾沿公开ExportAssetPath修复，未改资源格式。取消、出生与订单清理共用资源通知，已有普通招募和总部升级在共享会话实际回归。
