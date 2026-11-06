# 北境三本与神话单位资源

沿名册原画的粗深轮廓、紧凑厚重体型和手绘块面，三分之四俯视统一朝右，朝左由正式镜像中心翻转；服饰与武器保持同一角色的形制和透视。详细姿态与剧本分别见`AutoDoc/Project/Units/northern/`的五篇对应单位文档。

| 外观 | 完整帧/正式本体动画 | 可染区域 | 自然材质 |
| --- | --- | --- | --- |
| Northern_Streltsy | 9 / 7 | 衣袍与帽布 | 肤色、毛边、木枪与铁斧 |
| Northern_IceWitch | 9 / 7 | 冬袍 | 肤色、露出金白长发、毛领、中性冰晶、棕木杖 |
| Northern_HalfMammoth | 9 / 7 | 腰布/绑带 | 毛皮、灰皮肤、额前巨角与钢铁 |
| Northern_FrostDragon | 8 / 6 | 蓝色翼膜带 | 淡冰青鳞甲、灰白骨与膜 |
| Northern_PolarBear | 8 / 6 | 蓝色围巾 | 白毛、灰影、黑鼻与爪 |

本体原图镜像位于`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/<外观>/`；运行图位于`Assets/Resources/Crown/Art/Units/FlatFrames/`。正式作者动画在`Crown/Data/Animations/<外观>/`，布局在`CrownPresentationData.asset`，全身Preview沿同一布局生成。移动只有真实反相双帧、每帧0.6秒，死亡复用重受击。

独立头肩头像键为`Crown_NOR_STR/WIT/MAM/FDR/PBR_Portrait`，236²运行图，完整源图归General/Originals（STR/FDR/PBR为512²，WIT/MAM修正版为1254²），地图全身预览不代替头像。技能`Crown_Skill_NorthernFrostBreath`和`Crown_Skill_NorthernHornToss`沿共用深海军蓝铺满背景，无烘焙边框文字；`Crown_Status_Frozen`为透明冰晶靴状态，三者运行76²。

冰霜流十二帧与Impact六帧位于`Crown/Art/Effects/Northern_FrostBreath/`，正式动画为`Northern_FrostBreath_Stream`与`Northern_FrostBreath_Impact`。两者是VisualId="*"的独立Impact序列；普通/主动龙息叠层沿原动画时钟定向，女巫冰矛使用独立`Crown_NOR_IceSpear`投射物及同一冰霜Impact。本体帧没有烘入这些特效。

来源和未选用版本见`ArtSources/Animations/ProductionSheets/NorthernTierThree/source-index.md`。像素处理复用CrownSpriteSheetComponents/CleanSpecks与正式动画精度工具，不使用角色专用参数生成脚本。


巨角抛物使用本体HornToss单独抬角姿态，目标保留自身比例和朝向，弧线与尘土由独立事件表现。落地Northern_HornToss_Impact为6张中性灰褐尘土/碎石，72显示尺寸、运行432²，帧间0.1秒，GroundAnchor(.5,.25)；不以冰霜或魔法光效替代物理落地。完整源表与提示词保留，原图和运行派生分离。确认阶段使用既有右侧卡片，单位详情临时让出完整抓取/目标/落点；技能栏继续可见。
