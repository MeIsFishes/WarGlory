# 熊骑兵

## 1. 基本信息与一句话描述

配置ID：`Northern_BearCavalry`，北境之民二本普通单位。以贡品招募、黄金维护的重型反步兵盟友。

## 2. 单位定位

以贡品招募、黄金维护的重型反步兵盟友。

## 3. 外观与武装

披甲棕熊、头部和胸前钢甲、蓝色鞍毯与披风；骑手戴钢盔，使用木柄、侧装银色新月形刃的月刃斧，斧刃保留内凹轮廓与两端尖角；木柄从柄尾、握点至金属斧眼保持笔直，并穿过斧眼露出短柄端，斧刃固定在柄轴侧面。双待机及移动持斧时，凸起的刃口朝熊头所在的正面；普通攻击双手握柄。坐姿与马镫连接完整。棕熊以成片的暖棕毛层表现肩背和腿部，护额、胸甲和马具用哑光钢铁与深皮革区分。骑手保留短须、几何纹披风和皮靴，披风和鞍毯随阵营染色。

## 4. 攻击与特殊行为

Northern_BearCavalry_Axe沿Primary挥斩/下劈；由骑手月刃斧攻击，步兵加成7。两张攻击均保留侧装月刃和穿眼直柄。PrimaryAttack_01的淡蓝白半透明风痕从上方向下收束到刃缘；PrimaryAttack_02为横向劈砍，斧刃转入水平挥砍平面，风痕从远离镜头的内侧扫向刃口，位于柄轴和刃面后方。单位具有骑兵标签，但完整占地仍1×1。

## 5. 天生技能

盟约维护（ally-upkeep）展示每回合40黄金；统一经济入口扣款，欠薪按现有Arrears状态和最大生命20%处理，不重复执行被动扣费。

## 6. 可获得技能

军营科技授予 `northern-crushing-charge`（碾压冲锋）。沿选定方向冲锋，撞上途经单位时短暂停顿并互相攻击，冲锋者存活则继续。

## 7. 动画清单

正式路径`Assets/Resources/Crown/Data/Animations/Northern_BearCavalry/`；七段动画共用 16 张完整画稿。待机、疲劳、近战各两张，移动四张，轻重受击各一张，专属冲锋四张。

| 动画ID（统一前缀`Northern_BearCavalry_`） | 条件、循环与姿态 |
| --- | --- |
| Idle | CrownAnimationNotMoving；双待机，2～3秒随机停留 |
| Fatigue | CrownAnimationNotMoving；疲劳时独立双帧各0.8 秒 |
| Movement | CrownAnimationMoving；四张不同的完整帧各0.3秒，连续移动保持相位 |
| CrushingCharge | CrownAnimationAlways；技能内循环四张完整奔跑帧 |
| PrimaryAttack_A / PrimaryAttack_B | CrownAnimationNotMoving；同一近战模式两候选姿态 |
| HitReaction_Light / HitReaction_Heavy | CrownAnimationLightHit / CrownAnimationHeavyHit；死亡复用重受击 |

## 8. 动画剧本

碾压冲锋时骑手在熊的近侧双手正反握斧，近手在腰旁正握，远手在胸前反握。柄尾斜向前上方抬起，斧头垂在鞍侧下方。四帧的月刃沿用本单位重受击帧的轮廓，双尖跨度约为刃腹深度的 1.7 倍，刃腹中线与柄轴垂直。四个跑姿都按待机 A 的熊毛亮面、中间色与阴影配色，披风、毛领、肤色、木柄和钢盔也以同一待机帧为准。第三帧承接腾空伸展，熊的近侧前爪向前落地，后腿仍向后舒展并准备下一次蹬地。熊从起步逐渐加速，爪后扬起浅褐色粉尘。撞击时原地定格，双方立即结算伤害。骑手存活时沿当前步态续冲，阵亡时中断并播放死亡表现。技能帧前缀为 `Crown_NOR_BRC_CrushingCharge_`。

疲劳时骑手保持乘熊，低头俯身，一手扶腿、另一手握稳原有竖直月刃斧；熊四爪支撑稳定。头肩胸部微动表达呼吸，每帧0.8秒；服装、毛领圆扣、直柄侧装月刃、马镫及熊头甲与普通A逐张对照。正式偏移按普通待机的爪底与支撑中心配准。 所属阵营回合开始清除疲劳并恢复普通待机；行动或受击结束按当前状态恢复，移动及攻击使用各自原动作。

[全套动作的固定镜头与双色对照](../../../media/art/unit-redraw-20261211/north-bear-cavalry.png)由正式动画控制器在编辑模式采样。斧风使用原稿的浅蓝色，队伍染色作用于披风和鞍毯。[两类骑兵斧风对照](../../../media/art/unit-redraw-20261211/north-cavalry-axe-trails.jpg)


待机在同一角色双姿态间小幅交替。移动 A 的近侧前腿向前迈，远侧前腿在胸下收回，宽厚的腕部和爪掌从腹下露出，和两侧爪掌之间均可见空隙。移动 B 换脚，沿公共移动时钟与脚步事件运行，结束或中断释放旧序列。近战在动作零时刻结算接触，按CrownAnimationActionPresentation的正式Motion/Echo配置表现前探与虚影，不配置远程释放或弹体。受击按轻重条件切换，沿CrownAnimationHitPresentation位移和虚影配置，重受击时骑手俯身，双手握同一斜柄，缰绳垂在熊肩。斜柄的投影长度与待机 A 相当，柄尾露在后手外，前端穿过斧眼。月刃从斧眼侧面垂直伸出。致死复用重受击渐隐。

移动各帧的支撑脚底或蹄底按本外观待机基准配准，换脚保留自然抬脚与屈膝；帧偏移保存在正式动画资产，播放时沿原模型布局及朝向中心应用。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次人类惨叫，资源键为`Crown_Death_Human`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

征募头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Northern_BearCavalry_Transparent`，运行图位于 `Assets/Resources/Crown/Art/Units/Avatars/Crown_Avatar_Northern_BearCavalry_Transparent.png`；以当前普通待机帧为身份参照，采用透明背景、三头身、无五官的像素全身像。

单位、攻击、模型和技能表位于`Assets/Resources/Crown/Data/`的CrownUnitCsvData、CrownAttackCsvData、CrownUnitModelCsvData、CrownSkillCsvData。双语名称/描述键`CROWN_UNIT_NOR_BRC_NAME/DESC`。

运行帧`Assets/Resources/Crown/Art/Units/FlatFrames/Northern_BearCavalry/`，完整原图在`ArtSources/Animations/Originals/`镜像目录；原始姿态表在`ArtSources/Animations/Originals/Crown/Art/Units/Sheets/Northern_BearCavalry/`。独立头像`Crown_NOR_BRC_Portrait`位于Units/Portraits，全身预览`Crown_IdlePreview_Northern_BearCavalry`位于Units/Previews。正式布局由CrownPresentationData维护，原图与运行精度关系由既有导出manifest记录。



疲劳正式配置：[动画资产](../../../../Assets/Resources/Crown/Data/Animations/Northern_BearCavalry/Northern_BearCavalry_Fatigue.asset)。完整源图与运行帧沿Originals/Resources的本外观Fatigue子目录镜像保存。[十四张逐帧画稿与提示词](../../../../ArtSources/Animations/Work/UnitFrameRedraw20261211/Northern_BearCavalry/generation-index.json)，实际动画参数以正式资产为准。
