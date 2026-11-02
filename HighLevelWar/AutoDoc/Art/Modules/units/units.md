# 兵种美术模块文档

## 1. 模块范围

## 2. 模块风格

哥布林阵营以明显深色外轮廓和简洁绘画明暗块表现人物、武器与坐骑，细节程度沿用帝国长矛手；皮肤不画细碎毛孔、血管和肌肉纹理，毛发以整簇分色。小型成年哥布林的头部相对躯干略大、耳尖向上，保持矮小体型。哥布林小子、长矛手、掷矛兵及普通野猪骑士仅穿浅褐干草裙式短裤衩；重装兵与施法者保留职业衣甲和头饰。两种食人魔、野猪和蝙蝠保持各自物种结构与装备。

## 3. UI 资产风格

| UI 资产或资产组 | UI 风格分组 ID | 分组名称 | 适用界面或区域 |
| --- | --- | --- | --- |
| 兵种肖像、卡片前景与属性表现 | UI-STYLE-001 | 深蓝黄铜 | 战场信息卡与生产 |

## 4. 图标规格

## 5. 人物规格

### 主体类型与配准

| 主体类型 | 共用比例与识别特征 | 配准与动作差异 |
| --- | --- | --- |
| 地面人形 | 按物种保持成年体型；小型哥布林头部相对躯干略大，以衣甲、头饰和武器区分职能；盾牌和长柄武器保持固定形制 | 以头部、躯干和站姿支撑区确定尺度，脚底沿共同地面基线；屈膝、前倾和跨步保留自然高度变化 |
| 地面骑乘 | 骑手与坐骑构成完整主体，骑手装备与坐骑体积保持跨动作一致 | 以骑手头部、马身和蹄底配准，长枪尖不决定主体高度；落马与坐骑离场保留各自轨迹 |
| 飞行主体 | 羽翼、骑手与坐骑完整入画，翼拍与悬空屈腿保持轮廓节奏 | 以躯干或坐骑体积确定尺度，不以翼尖和摆动爪尖包围框居中；俯冲、侧倒及离场空间保留 |
| 攻城器械 | 车架、轮组、弦或投臂共同形成识别轮廓，木材与金属比例稳定 | 以车架、轮底和机械支点配准；投臂、弦回弹及碎片移动不改变车架尺寸 |
| 成长型人形 | 同一角色的等级变体保留身份、配色和持械方式，衣甲、护具、工具金属表现成长；披风盾牌型与工装围裙型保持各自轮廓 | 每级动作以该级待机作为装备与体型参照；等级变化不改变脚底基线和朝向中心 |

### 画布、颜色与单帧一致性

各外观的动作帧按待机基准比较头部、躯干、骨盆和支撑区，人物、坐骑与器械保持各自既定体型。源图尺寸校正采用完整PNG等比处理并保留透明安全边，重新导入后以固定镜头和地图尺度检查双待机、攻击、技能、轻重受击及镜像；屈膝、前倾、骑乘摆动与收翼不被拉成同一屏幕高度。共用要求见人物规格 `CHAR-001`。

征召农兵与哥布林步行、施法及野猪骑乘主体的整套姿态共享正式模型尺寸和地面基线，运行帧由完整原图按实际展示尺寸重新导出、导入；人物、武器及坐骑保持同倍率变化，独立投射物从相应的出手位置发出。双待机、独立移动双帧、攻击、技能和轻重受击沿既有身体基准与透明画布配准，移动终点虚影沿同一布局显示。

双手长柄钝器重步兵沿民兵的简洁绘画明暗块和深色轮廓，灰钢采用哑光、低对比亮面与克制边饰，不使用密集写实金属纹理或刺眼白色反光。两手拇指和四指包握直柄，杆身穿过各自虎口并在握点两侧沿同一直轴延续；方块锤头、背刺和金属柄尾跨姿态保持一致。上挑与下劈的细风痕沿身体右侧分别向上或向下收束到当前锤头，下劈不以左上斜穿身体的光带代替锤头轨迹。

持矛持盾人形的单手刺击由持矛手随手臂向前伸出，盾臂弯曲握持盾后把手；上挑仍保持一臂持盾，矛杆从柄尾经过握点至尖端连续笔直。飞行猛禽的啄击采用收翼贴身、收爪、喙尖前伸的流线姿态，与伸爪攻击区分；仅在喙尖前方保留一小段细淡蓝白剑风，沿突刺方向收束，不形成包头光晕。

飞行主体的待机与移动共用原有上下翼姿态及同一套身体配准；闲置时按普通单位节奏停留，移动时按统一帧间隔交替扇翅。连续跨格保持翼拍相位，镜像不改变身体中心或画布尺度，不用整图缩放代替翅膀动作。当前全部普通步行与地面骑乘主体已使用独立移动双帧，器械与封闭运输车体使用轮面相位双帧，施工构架使用局部材质受光微变的双帧；工装型英雄各级采用完整重新生成的低迈步双帧，按原级参考保持头饰、护具、围裙和横持锤；剑盾英雄各级同样整帧重绘，大剑英雄各级使用完整新绘身体并配准原级三维剑。步行双帧检查髋、膝、踝连续路线与遮挡，近远腿交换前后及承重；四足主体前后两组腿分别交换近远侧位置。脚与蹄贴近地面，不高抬脚、不高抬膝，体型和持械不随换帧增减。全部移动外观使用两张不同完整图片，每0.6秒交替，主体保持稳定的落脚线与朝向。

完整透明画布保留武器尖端、盾牌、手脚及风痕安全边。人物按头部、躯干、骨盆和支撑区登记，坐骑按躯干与蹄底登记；武器摆动和画布留白不决定身体大小。持盾长矛上挑以转肩、侧身和自然前伸持矛臂送出握点，保持正常上臂/前臂比例与待机武器尺度，另一手握持盾后把手。近侧杆身后段经抬臂下方的腋下外侧向后露出，不横贴在上臂表面，也不穿入躯干；矛尾、握点和矛头为同一直杆。近战风痕跟随刃尖或棒头的实际运动方向，投掷释放姿态保持两条连续的肩、肘、腕连接，独立投射物从实际出手位置发出。

弓手的握弓手闭握中央皮革握把，拇指与其余手指在把上形成真实遮挡，手腕沿前臂自然延续；满弦抛射的拉弦手锚在面颊，两个弦段汇成明显V形，箭矢随抬弓指向上方。背弓以贴背的肩侧、腰侧固定带承托，中段与箭囊和躯干相互遮挡。持刀近战的空手收拳靠近体侧，弓具和身体不脱离。重甲长弓手的待机、移动和受击均由外侧近手下垂闭握长弓中部并横持，另一手放松或配合平衡；普通长弓为单一平顺弧线，弓梢不反曲。手套完整包覆手指，握点与前臂连续。正常站立与攻击保持同一结实躯干和四肢体积。

受击保持轻重两张姿态，致死直接使用重受击本体与事件并渐隐；原图保持完整透明度，不另绘尸体或烘焙淡出。程序虚影复用当前主体轮廓、材质和镜像，不另绘素材；起止比例控制向外扩大或向内收拢，起止透明度、延迟、时长及缓动由正式表现配置独立决定，禁止把虚影或程序位移烘焙进主体图。

工装围裙型持续施工每级采用举锤、落锤两张完整透明姿态。举锤双手高于头顶、身体仅轻微后仰，锤柄沿同一直线贯穿握点；落锤保留自然前倾和屈膝。两张图使用同级待机的头饰、衣袖、护腕、肩甲、围裙、手套及锤头形制；成长护具不能在动作中缺失，也不额外添加其他级别的金边或腰扣。配准沿共同脚底基线与双脚支撑中心，武器抬升不改变身体尺度；素材不烘焙声音关联、光效、虚影或扬尘。

红衣锁甲至红肩红膝板甲的剑圣外观，每级双待机、普通攻击、轻重受击、举剑技能与八向剑舞都采用同级三维剑完整拼接，剑身与柄轴保持刚性，手指/手腕按真实遮挡回贴；普通挥砍与八向剑舞统一补有淡蓝白剑风，按实际剑刃的下劈或上挑弧线配准并收束至刃尖，置于身体与刚体剑后方；待机、受击和举剑生效姿态没有挥砍剑风。八向剑舞下挥与上挑交替，背向下挥向后偏左下斜劈；正下方采用面朝正前方的下劈，前手靠护手向前伸、后手靠剑首回收，两手前后错开并保留正确的掌指和手腕旋向。三级起为完整包覆脚背、脚踝、后跟和小腿前后的钢战靴；三级无红膝甲，四级保留红膝与布腿，五级保留红膝与全腿甲。

大盾人形移动时通过肩带背负巨盾，盾内侧贴合人物后背，盾面朝外背离镜头。前侧视角以窄侧边和主体遮挡表达盾体，不能为展示纹样把宽阔盾面或内侧木背转向镜头，也不把盾悬挂在身体侧面。持弩双手保持可用，换步时盾与背部关系稳定；站立及攻击沿各自原有持盾姿态。

## 6. 场景规格


## 7. 物件规格

已整理的独立箭矢、法术弹体、飞锤及火枪弹体运行图由完整源图按最高 6× 地图显示需求生成；保留透明画布、原比例、出手位置和已有资源键，连续投射帧采用相同精度。完整原图沿已有动画归档或通用 `ArtSources/General/Originals/` 镜像目录保存，不从缩小后的运行图制作后续版本。

希腊火弹的独立飞行四帧运行图为212方形，精度同时核对投射Task的普通与强效尺寸；通用斩击、刺击、法术和砸击命中特效运行图为332方形，共用箭矢命中特效为336方形。完整透明画布、UV与原时序保持一致，主体人物与器械模型使用各自既有图片。

| 物件或效果类型 | 共用构图、材质与背景 | 动态表现与一致性 |
| --- | --- | --- |
| 持械与盾牌 | 透明母版，完整刃尖、柄端与握持区；木杆、皮革、金属和盾面分材质 | 同主体各动作复用固定形制和比例，围绕握点或机械轴心转动；脱手后独立落定 |
| 石质投射物 | 居中不规则多面灰石，克制深轮廓，四周透明；不烘焙烟尘、光焰或外部投影 | 保持石块原比例，散射使用较小显示尺度；离车后具有上升减速、下降加速的轨迹 |
| 箭矢与弩矢 | 细长透明轮廓，杆身、箭头和尾羽比例一致 | 发射方向与器物朝向匹配，飞行转向不改变长度；释放位置沿主体配准 |
| 法术与治疗效果 | 独立透明逐帧图片，治疗为翠绿/薄荷绿光点与短拖尾，白光束为半透明光芯和流动丝带 | 治疗与白光束分别采用十二张独立绘制帧；治疗上方错时生成、分别下行、闪烁与消散，粒子场不整体平移；白光束保持原模型比例尺寸与固定落地锚点，只改变光流和透明度，不烘焙进人物 |
| 机械附属与碎片 | 与车架一致的木材和金属笔触，独立轮组、投臂与碎片保留形制 | 移动只改变可见木轮面的拼板/纹理或轮辐相位，轮毂、轮缘、车架和武器稳定；其他机械动作围绕固定轴心，散架或离场保留各部件轨迹；完整运行帧包含其遮挡关系 |
| 召唤结构与施工架 | 蓝屋顶、暖木/石墙与金属部件分材质，完整透明主体；升级特征可叠加，整体视角与光照一致 | 旗布顶边挂点和塔体尺度固定；射箭/火枪的主阁楼与瞭望台均方形，希腊火两者均圆形；瞭望台独立位于上层且无武器，射击孔扩大主阁楼；管身从孔内朝外伸出，普通与多装置版本分开绘制。加固将全部承重、交叉支撑和塔身改为石质，保留蓝瓦屋顶；木/石构架各接对应成品，未完成构架退场不出现成品废墟；构架移动路由的双帧只改变局部材质受光，刚性结构与石脚不动，也不产生玩法移动能力 |
| 封闭轮式运输外观 | 蓝篷、木车体与同形双轮组成完整主体，车内不露人物 | 完整车体双帧，双轮各保留八根轮辐并交替半轮辐相位，轮心/轮缘与车篷/车厢固定；双轮沿共同地面基线；整帧镜像生成另一朝向，纵向沿用朝向，移动结束切回当前等级人物，无停放车体 |

## 8. 参考图片

| 参考 | 参考特征 | 范围 |
| --- | --- | --- |
| [1级](../../../media/art/unit-two-frame-movement/karl-level-1-movement.png)、[2级](../../../media/art/unit-two-frame-movement/karl-level-2-movement.png)、[3级](../../../media/art/unit-two-frame-movement/karl-level-3-movement.png)、[4级](../../../media/art/unit-two-frame-movement/karl-level-4-movement.png)、[5级](../../../media/art/unit-two-frame-movement/karl-level-5-movement.png) | 正式移动双帧的生产Controller同尺度双向Edit Mode对照，非游戏截图 | 大剑英雄完整新绘身体与原级三维刚体剑，双手闭握、衣甲成长和低步换脚 |
| [1级](../../../media/art/unit-two-frame-movement/elliott-level-1-movement.png)、[2级](../../../media/art/unit-two-frame-movement/elliott-level-2-movement.png)、[3级](../../../media/art/unit-two-frame-movement/elliott-level-3-movement.png)、[4级](../../../media/art/unit-two-frame-movement/elliott-level-4-movement.png)、[5级](../../../media/art/unit-two-frame-movement/elliott-level-5-movement.png) | 正式移动双帧的生产Controller同尺度双向Edit Mode对照，非游戏截图 | 剑盾英雄整帧重绘，蓝木盾/灰木盾/金属盾及各级护甲、低步换脚 |
| [工装一级](../../../media/art/unit-two-frame-movement/will-level-1-movement.png)、[二级](../../../media/art/unit-two-frame-movement/will-level-2-movement.png)、[三级](../../../media/art/unit-two-frame-movement/will-level-3-movement.png)、[四级](../../../media/art/unit-two-frame-movement/will-level-4-movement.png)、[五级](../../../media/art/unit-two-frame-movement/will-level-5-movement.png) | 正式移动双帧经生产Controller生成的同尺度双向Edit Mode对照，非游戏截图；五级十张整帧重绘并作整图配准，原图只供角色/画风/装备参考 | 工装型成长英雄的真实低迈步、持械稳定、跨级衣甲和脚底配准 |
| [投石车](../../../media/art/unit-two-frame-movement/catapult-movement.png)、[弩车](../../../media/art/unit-two-frame-movement/ballista-movement.png)、[大篷车](../../../media/art/unit-two-frame-movement/caravan-movement.png)、[木构架](../../../media/art/unit-two-frame-movement/wood-site-movement.png)、[石构架](../../../media/art/unit-two-frame-movement/stone-site-movement.png) | 正式移动双帧经生产Controller生成的同尺度双向Edit Mode对照，非游戏截图；原清晰A直接复用，B为新绘局部轮面/材质，结构及采样清晰度保持 | 轮面相位、固定车体、刚性构架与轮底/石脚配准 |
| [骑士](../../../media/art/unit-two-frame-movement/knight-cavalry-movement.png)、[斥候](../../../media/art/unit-two-frame-movement/scout-cavalry-movement.png)、[公民骑兵](../../../media/art/unit-two-frame-movement/citizen-cavalry-movement.png)、[手枪骑兵](../../../media/art/unit-two-frame-movement/pistol-cavalry-movement.png) | 正式移动运行帧经生产Controller生成的同尺度双向Edit Mode对照，非游戏截图；前后两组腿均交换近远侧前后与承重，四蹄低位，骑手/马具/持械体量稳定 | 马匹骑乘主体的低迈步、四肢路线和蹄毛归属 |
| [牧师](../../../media/art/unit-two-frame-movement/priest-movement.png)、[持弩民兵](../../../media/art/unit-two-frame-movement/crossbow-movement.png)、[塔盾外观](../../../media/art/unit-two-frame-movement/tower-shield-movement.png) | 完整新绘源图经正式导入与生产Controller生成的同尺度双向Edit Mode对照，非游戏截图；低位脚步、袍褶承重交换、贴背窄侧视巨盾与完整交叉腿可见 | 长袍与持弩/大盾人形的低迈步、持械及遮挡 |
| [持矛民兵](../../../media/art/unit-two-frame-movement/republic-spear-movement.png)、[持剑民兵](../../../media/art/unit-two-frame-movement/republic-sword-movement.png)、[长戟兵](../../../media/art/unit-two-frame-movement/republic-halberd-movement.png) | 正式移动帧通过生产Controller生成的同尺度双向Edit Mode预览，非游戏截图；开步与交叉步真实交换近远腿，低迈步、完整握点及原衣甲 | 布衣持盾与板甲长柄步兵的低迈步、关节遮挡及脚底配准 |
| [布衣持盾上挑](../../../media/art/spear-upswing/republic-spear-militia-idle-upswing.png)、[甲衣持盾上挑](../../../media/art/spear-upswing/empire-spearman-idle-upswing.png) | 全新完整绘制帧经生产Controller固定镜头生成的双向Edit Mode对照；正常臂长、前伸握点、腋下露出后杆、待机武器尺度，长筒皮手套包覆前臂并与上臂深灰袖层区分，非游戏截图 | 持盾长柄武器人形的上挑姿态、腋下空间关系、原有手套材质与支撑配准 |
| [哥布林持矛](../../../media/art/unit-size-110/goblin-spearman-idle.png)、[野猪骑手](../../../media/art/unit-size-110/boar-rider-idle.png)、[征召农兵](../../../media/art/unit-size-110/peasant-levy-idle.png) | 当前正式运行帧经生产Controller生成的相同镜头、地图尺度与基线双向Edit Mode待机对照，非游戏截图；主体扩大后保留完整武器、坐骑与支撑配准 | 地面人形和野猪骑乘主体的当前展示尺寸与双待机 |
| [剑盾民兵](../../../media/art/unit-body-size/Republic_SwordMilitia.jpg)、[猎鹰](../../../media/art/unit-body-size/Shared_Falcon.jpg) | 正式运行帧经生产Controller生成的统一镜头 Edit Mode 全姿态对照，非游戏截图；同一外观各动作按头部、躯干和支撑区保持主体体量，武器与翼展不决定主体大小 | 人形及飞行主体的跨动作尺寸与脚底配准 |
| [持盾前刺](../../../media/art/militia-falcon-attacks/republic_spearmilitia-primaryattack_light.png)、[持盾上挑](../../../media/art/militia-falcon-attacks/republic_spearmilitia-primaryattack_heavy.png)、[收翼喙刺与剑风](../../../media/art/militia-falcon-attacks/shared_falcon-primaryattack_light.png) | 正式运行帧经生产Controller生成的固定尺度双向 Edit Mode 预览，非游戏截图；前伸矛手、笔直矛杆、盾臂承托与收翼前突的喙尖剑风 | 持盾长柄武器人形及飞行猛禽攻击姿态 |
| [猎鹰](../../../media/art/unit-flight-movement/falcon-movement.png)、[飞马](../../../media/art/unit-flight-movement/pegasus-movement.png)、[飞龙](../../../media/art/unit-flight-movement/wyvern-movement.png)、[蝙蝠](../../../media/art/unit-flight-movement/bat-movement.png) | 正式移动动画通过生产Controller生成的双向Edit Mode帧对照，复用原上下翼姿态与共同配准；非游戏截图 | 飞行主体移动扇翅，左右镜像保持身体中心、装备与画布尺度 |
| [一级八向](../../../media/art/karl-rigid-poses/Empire_Karl_Level1_Windmill-native-frames.png)、[三级八向](../../../media/art/karl-rigid-poses/Empire_Karl_Level3_Windmill-native-frames.png)、[五级八向](../../../media/art/karl-rigid-poses/Empire_Karl_Level5_Windmill-native-frames.png) | 正式帧经生产Controller生成的统一尺度双向Edit Mode预览；刚体剑、闭握、背向斜劈、完整战靴与按剑刃路径补绘的剑风；非游戏截图 | 成长型剑圣的八向姿态及同级衣甲；[绘制输入与合成登记](../../../../ArtSources/Animations/FrameBakeSources/karl-sword-wind-2026-10-31/front-registration.json) |
| [正面下劈](../../../media/art/karl-rigid-poses/front-cleave-level3.png)、[前后手持握](../../../media/art/karl-rigid-poses/front-grip-level3.png)、[高级双护手](../../../media/art/karl-rigid-poses/front-grip-level5.png) | 当前完整原图的局部放大，展示刚体剑与手部前景的遮挡；非游戏截图 | 前手向前伸、后手回收，双手前后错开；剑风沿下劈刃尖弧线收束，头胸正面朝前 |
| [治疗粒子动态预览](../../../media/art/dynamic-skill-effects/healing-rain.gif)、[白光束动态预览](../../../media/art/dynamic-skill-effects/white-column.gif) | 正式十二张独立帧通过生产Controller采样并编码为GIF；上方生成、错时下行闪烁消散，白柱原尺寸半透明流光；末尾收起，非游戏截图 | 治疗及技能独立效果层；[提示词与交付来源](../../../../ArtSources/Animations/FrameBakeSources/skill-effects-12-2026-10-30/prompts.json) |
| [自疗单姿态](../../../media/art/skill-single-poses/karl-second-wind.png)、[行动恢复单姿态](../../../media/art/skill-single-poses/karl-action-surge.png)、[飞锤脱手](../../../media/art/skill-single-poses/will-release.png)、[完整车体](../../../media/art/skill-single-poses/caravan.png) | 技能正式单帧及车体A经生产Controller生成的双向Edit Mode预览；沿同级衣甲、武器与脚底配准，动作如潮的白柱为独立叠层，车轮落地；车体完整双帧见轮式移动对照，非游戏截图 | 技能生效/脱手姿态及移动替换外观 |
| [工装双姿态](../../../media/art/will-channel-task/level-1-poses.png)、[护腕与肩甲](../../../media/art/will-channel-task/level-3-poses.png)、[金边甲与手套](../../../media/art/will-channel-task/level-5-poses.png) | 正式运行帧经生产Controller生成的双向Edit Mode预览；高举直柄、轻微后仰、落锤及同级装备连续性，非游戏截图 | 成长型工装人形的持续施工姿态与配准 |
| [弓箭手握弓斜切](../../../media/art/unit-archers/archer-melee-grip.png)、[满弦抛射](../../../media/art/unit-archers/archer-full-draw.png) | 正式运行图经生产Controller生成的Edit Mode双向预览；前侧握把、刀风路径及抬弓V形弦 | 持弓人形的关节、握点与远程发射 |
| [长弓卫队双待机](../../../media/art/unit-archers/longbow-idle-build.png)、[贴背携弓近战](../../../media/art/unit-archers/longbow-slung-bow.png)、[满弦抛射](../../../media/art/unit-archers/longbow-full-draw.png) | 正式运行图的统一尺度Edit Mode预览；结实体型、闭握中央把、背部绑带与收拳 | 重甲弓手的姿态一致性及携具关系 |
| [全塔合法组合原生预览](../../../media/art/will-tower-upgrades/tower-combinations.png) | 按射箭、火枪、喷火分行，对照未升级、瞭望、射击孔及加固叠加外观；来自正式待机的 Edit Mode 原生预览，不是游戏截图 | 主阁楼形状、无武器瞭望台、装置孔口与全石质加固 |
| [农兵低迈步](../../../media/art/unit-two-frame-movement/peasant-movement.png)、[哥布林交替腿](../../../media/art/unit-two-frame-movement/goblin-spearman-movement.png)、[野猪四足交替](../../../media/art/unit-two-frame-movement/armored-boar-movement.png) | 已导入的正式移动双帧经生产Controller固定镜头生成的双向Edit Mode对照，非游戏截图；真实腿部交替、低脚步、相同装备及身体基准 | 步行和四足骑乘主体的移动姿态 |
| [待机飘旗完整帧对照](../../../media/art/will-tower-upgrades/tower-flag-frames.png) | 同一完成模型的正式待机帧，旗布变化、塔身和脚底保持登记；不是游戏截图 | 结构待机、固定挂点与飘旗 |
| [暖红衣料参考](../../../media/art/reference-examples/spr-approved-cloth.png) | 衣褶高光与暗部、克制暖红色调 | 可染色衣料 |
| [双向握持参考](../../../media/art/reference-examples/halberd-idle-grips.png) | 固定武器尺度、握点与手掌遮挡 | 持械人形 |
| [哥布林小子](../../../../ArtSources/Animations/Originals/Crown/Art/Units/Additional/GOB-BOY/Crown_GOB_BOY_Idle_01.png)、[食人魔](../../../../ArtSources/Animations/Originals/Crown/Art/Units/Additional/GOB-OGR/Crown_GOB_OGR_Idle_01.png)、[蝙蝠](../../../../ArtSources/Animations/Originals/Crown/Art/Units/Additional/GOB-BAT/Crown_GOB_BAT_Idle_01.png) | 当前完整透明原图，明显描边与简洁明暗块；草裙式短裤衩与稍大头部、巨型体量、翼膜与整簇毛发各保留物种识别 | 哥布林阵营人物及动物的画风与材质 |
| [剑盾稍站直待机](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/IMP-SWD/Crown_IMP_SWD_Idle_Flat_24.png) | 当前正式待机完整人物与装备，膝髋略展、肩背抬起，闭握剑柄并保持钢盔、衣甲和冠纹盾配色；属于角色素材，非游戏截图 | 剑盾人形的自然待机与持械连续性 |
| [长弓外侧手横持与低迈步](../../../media/art/unit-archers/longbow-outer-grip-movement.png) | 完整重绘原图重新导入后的生产Controller双向Edit Mode预览；非游戏截图 | 外侧近手闭握中部、普通单弧长弓及三扣靴随整条近腿交换前后 |
| [锤兵双待机](../../../media/art/unit-hammer/hammer-idle-matte.png)、[低迈步](../../../media/art/unit-hammer/hammer-movement-matte.png)、[上挑](../../../media/art/unit-hammer/hammer-attack-up-matte.png)、[下劈](../../../media/art/unit-hammer/hammer-attack-down-matte.png) | 新完整原图重新导入后的生产Controller双向Edit Mode预览，非游戏截图 | 民兵式简洁明暗、哑光钢铁、双手虎口包握和右侧挥锤轨迹 |
