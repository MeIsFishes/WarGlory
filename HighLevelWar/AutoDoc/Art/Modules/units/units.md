# 兵种美术模块文档

共和国英雄马丁的五级学袍用帽形、袍长、垂襟与金边区分等级。青绿色集中在肩披与学术兜帽，供玩家阵营染色。各级的四帧步行以低步交替落脚，头肩与圣经保持稳定。贴身高踢、低踢均双手护书。施法一手托住圣经，另一手伸向斜前方，二级圣经保留白书签。五级疲劳帧沿用金边扁帽。各级独立待机预览与五级招募胸像、像素头像见[马丁配置索引](../../../Project/Units/republic/rep-martin.md)。

## 1. 模块范围

单位移动以 1.2 秒为一圈。步行、骑乘与载具使用四张完整姿态，每张 0.3 秒。检查步行时对照两侧接触、经过和末帧回到首帧的换脚；骑乘检查前后蹄、骑手和鞍具，轮式载具检查轮相与载荷。飞行外观可直接使用本外观的两张待机翼姿，每张 0.6 秒。投石车的两张待机图和四张移动图都保留斗中的灰石，起步和停车时载荷一致。[投石车四帧双向预览](../../../media/art/unit-four-frame-movement/empire-catapult.png)

移动中的阵营色延续本外观的待机配色。罗宾汉的衣袖和下摆、格里兹克的领巾在过步和跨步时都随玩家换色，格里兹克的红眼保留本色。普通冰女的袖口与裙摆保持同一玩家色，白毛领和浅色衣边保留原色。[罗宾汉二级四步与镜像](../../../media/art/unit-redraw-20261213/robinhood-2.png) · [格里兹克一级蓝方四帧](../../../media/art/unit-four-frame-movement/grizzik-l1-blue.webp)

摩根飞龙骑乘模型按五个等级绘制，覆盖待机、移动、疲劳、普攻、轻重受击、举杖、持续汲取和飞龙啃咬。低平头颈、橄榄鳞、暖棕翼膜与鞍具在动作间保持，主体有黑色描边，翼膜以硬边大色块表现。二级以低兜帽、紫晶叉杖和一级同款短肩饰识别。三、四级分别使用开放式紫晶叉杖与椭圆环悬晶杖。五级沿用四级的软尖宽檐帽，加绯红立领、单片披风、细金边骑袍、黄铜书角和带细箍的窄环紫晶杖。阵营染色作用于绯红肩饰、衣料与鞍具挂旗，飞龙保留暖棕翼膜。移动复用本级两张普通待机翼姿，骑手和鞍具沿待机配准；重受击时骑手后仰、飞龙头颈继续朝前。绿色汲取光丝从目标汇入杖头，各级两张伸杖帧分别标注杖头，连线随当前帧及朝向更新。火苗与电流共用本级的举杖表现挂点。全身像素头像参照当前五级待机；招募身份肖像为独立手绘胸像。详见[摩根单位文档](../../../Project/Units/empire/imp-morgan.md)。

单位主体、武装、动作帧及召唤结构的当前美术表现。模型布局的CanTurn控制是否随目标镜像转向；关闭时，动作、待机和虚影保持原画初始朝向。24个完成塔及木、石施工架均关闭转向且没有移动动画。

## 2. 模块风格

飞行近战的起飞段复用双待机振翅，俯冲姿态将翼尖向后收拢，主体重心下压。骑乘主体在动作切换时保留骑手的持物侧别和前后遮挡，朝向镜像时整幅翻转。

战场主体的外缘参照狼人阵营人形修女。浅头巾的受光面以细暖褐线收边，蓝袖和裙摆保留较深的外沿，衣褶内部用明暗表现。沙漠弓箭手的头巾和长袍、北境猎人的毛领以及哥布林的裸臂在动画原图和全身预览中沿轮廓内侧加深，透明边界不变。骑乘主体保留鬃毛、细杆和弧光的亮部。

[狼人、哥布林与英雄的同尺度对照](../../../media/art/unit-redraw-20261213/styles.png)中，外轮廓用暖暗线，衣料与皮肤以成组明暗表现体积。皮革保留缝线，金属高光集中在受光面与边缘。[逐帧制作记录](../../../../ArtSources/Animations/FrameBakeSources/UnitFrameRedraw20261213/generation-index.json)

屠夫、食人魔长棒手、掷弹猎手、食人魔掷弹手和野猪王骑兵的骑手以[食人魔猎手待机 A](../../../media/art/unit-redraw-20261213/olive.png)为肤色参照。皮肤中间色为灰橄榄绿，受光处略偏暖，暗部保留绿色。肌肉转折以宽色面和柔和笔触衔接，熏黑的手保留局部深色。

共和国、哥布林、北境与沙漠游牧民的正式单位外观用成组明暗和哑光材质统一处理。共和国皮具和铸铁压低亮边，哥布林皮肤由鲜黄绿收为橄榄绿、木盾用宽木纹表现，北境羊毛、毛皮与皮靴减少碎亮点，沙漠游牧民以灰米色亚麻、赭皮和局部钝金属区分材质。每套外观的待机、移动、攻击、受击、疲劳和特殊动作在既有透明画布上配准，英雄等级与融合形态也使用对应材质，染色布料沿用原源色。招募绘画肖像与地图预览跟随主体，像素头像沿用自身表现规格。[各阵营材质原稿参考](../../../../ArtSources/Animations/Work/OtherFactionsStyle20261210/)

帝国与共和国的人形和骑乘棋子以深棕轮廓、克制的金属高光和成块布褶表现装备。帝国保留绯红衣甲和冠盾，艾略特的披风、盾面和甲片按等级区分，威尔用皮围裙、肩甲和方锤辨识等级。北境苦修士的破布和僧侣战士的马衣使用同样的清楚材质分界，半猛犸的浅奶油色毛皮按大毛束分层，冰霜巨龙以冷浅色鳞片和深蓝翼膜区分受光面。

长矛兵的正式待机、移动、疲劳、前刺、上挑和受击以同一暗砖红羊毛、象牙旧布、深灰钢和棕皮体系绘制。外缘用深棕线，布面在肩、腰和膝处分组建形，钢盔与矛头只在弧面边缘保留短高光。盾面冠徽与衣边保持象牙本色。斥候骑兵的骑装和法师的长袍采用同一砖红布料体系，以分襟、马具接缝或交叠肩襟及袍摆褶皱维持不同轮廓。[红方全姿态](../../../media/art/desert-style-18/empire-spearman-red.png) · [蓝方全姿态](../../../media/art/desert-style-18/empire-spearman-blue.png)。

帝国和共和国本轮统一的 18 套单位与外观共有 26 个战场模型、289 张独立主体帧。暗砖红、象牙衣边、哑光钢、棕皮和清楚的材质分界沿用沙漠阵营处理。共和国蓝布、帝国冠纹与英雄十字保留染色区域。普通骑士冲锋的披风下缘、长枪与前后马腿用深棕轮廓区分；乔治和约翰每一级的武装、布甲与马具按同级原图和同级待机绘制。图板上红方待机，下蓝方动作。[帝国单位](../../../media/art/desert-style-18/empire-units.png) · [共和国与共用单位](../../../media/art/desert-style-18/republic-shared-units.png) · [乔治与授勋](../../../media/art/desert-style-18/george-ranks-and-honors.png) · [约翰](../../../media/art/desert-style-18/john-ranks.png)。

持弩民兵通过深棕细轮廓、米白布褶和皮革的大块明暗与沙漠轻装人形保持一致。普通和塔盾的待机均双脚落地，塔盾置于侧前方，保留清楚的靴子轮廓。兜帽、无袖罩衣和盾面蓝木随阵营换色，米白袖面和塔徽保留本色。[双待机红蓝对照](../../../media/art/crossbow-militia-style/idle-player-colors.png)。

格奥里的火焰爆轰从受击者轮廓的几何中心扩散，近白的亮核叠在橙色光晕内，薄环和飞火从亮核向外展开。轻火着色贴合受击轮廓，细小的琥珀色火花沿目标身体向上飘散。深橙热浪铺在占格内并由内向外消散。

火焰、冰霜、闪电、圣光和受疗的贴身光层对齐当前姿态的完整剪影，包括武器、骑手和坐骑。镜像和换帧时，火星、碎冰、电弧与绿叶从对应位置飘出，粒子各自保持比例。嗜血术的足底光环和甘露涟漪随地面透视压扁，升起的光点和水珠保持独立形状。

格奥里造成的眩晕金圈跟随受术者当前姿势的头顶，未标注头部的姿势沿用轮廓上缘定位，金色掠过身体时，少量四角星从轮廓内升起。引燃的暖橙火团从各级施法姿势的杖头沿上抛弧线飞出，目标着火期间轮廓保留轻火着色与细小飞火。嗜血术的玫红底环以占格宽深决定透视形状，贴着脚底基线，几道断续的暖色环和粒子从底环向上升起。

融合部队的连环爆炸以橙白火芯、暗橙烟团、稀疏飞火和贴地冲击环构成。相邻小爆点沿地格错开，近战锤孔喷焰仍属于武器动作图，格上爆点由 Shader 独立绘制。短促的重爆响使用 [工作台定稿音源说明](../../../../Tools/GrizzikAnimationWorkbench/audio/SOURCES.md) 中的素材。

方锤圣骑士的五级外形沿同一战场比例和支撑脚基线配准，步态、攻击、受击和举锤使用各自的完整画布。洗礼金光以锤面十字为挂点。

双手持大剑的卡尔按各级头盔顶到支撑靴底的高度配准两张待机，支撑脚共用基线。头部、双手与完整剑体沿原姿态一并等比调整，保留呼吸节奏和握持关系。

约翰以维京步兵的清楚结构线与手绘布褶为基准，宽阔钢甲采用波耶铁骑式的大明暗块和明确接缝。一级为锁甲、十字罩袍和皮靴，二级加入镶边肩胸甲和护胫，三级以短肩披、单片腰甲与钢护腕区分，四级采用带细镶边的宽板甲、铁战靴和半披风，五级采用金边宽板甲、铁战靴和象牙里衬长披风。各级方锤都采用浅钢锤面、两端深铁箍和居中的暖金四向十字嵌线。十字的四个直尖端在中心相接，随锤面透视转动。金色集中在锤面十字、箍边及铆钉。胸口十字、袖布和红披风随玩家染色，象牙布底、锤头金属和木柄保留各自材质。步行动作交替换脚，疲劳动作以短柄支撑与扶腿表现俯身喘息。近战风痕以细弧线表现下砸和平扫的锤头路径。洗礼切换至本级双手举锤的独立帧，复用金色圣光序列，在锤面四向十字上播放。目标侧以浅金光柱照亮躯干，八帧在 1.2 秒内逐步收束。底缘贴近脚底，落地薄光沿左右展开。[约翰单位与动画索引](../../../Project/Units/empire/imp-john.md)。

帝国骑乘设计源图以威尔、格里兹克的简洁明暗块和深色轮廓为细节密度参照，采用绯红、象牙白与冷钢色。乔治1～4级均露灰发短须，1～2级采用象牙白衣底与绯红披风，身甲从锁甲、半胸甲、重胸甲逐级增加至成套板甲，短披肩逐渐变成长披风；坐骑从轻甲逐级增加至包覆胸肩、躯干及后臀的完整马铠。五级才佩戴封闭桶盔配上弯片状翼冠的大翼盔。扈从源图采用包头钢盔、短肩巾、绗缝骑装与局部胸甲，保留原年轻面孔、浅棕黑鬃马，持直刃长剑且无十字纹章；骑士团骑士戴无翼条顿式桶盔，左臂持钢边白底阵营色十字盾，右手持从圆护手到枪尖连续收细的纯木骑枪。象牙白马罩从躯干覆盖整段马颈与眼周，眼孔、耳朵和口鼻外露。披风、罩袍滚边和十字随阵营换色。七种外观已接入正式模型。每种包含双待机、双移动、两张近战姿态、轻重受击及双疲劳帧，致死沿现有重受击表现。乔治的五级完整动作帧沿用本角色的深色轮廓与明暗块。右手握圆护手后的窄柄，左臂承托钢边白盾，马缰松垂。盾面绯红十字由角色染色材质显示为所属玩家色，白底保留本色。扈从的双待机、双移动和双疲劳姿态参照斥候的人马比例绘制。十张扈从动作各自设置显示比例与位置，剑尖、剑风和伸展的四肢不计入马躯长度。乔治的帧显示比例按同级普通待机 A 的骑手和马躯配准，普通与疲劳待机的双帧以鞍座、后腿与蹄底对齐。乔治各级地图外形以普通骑士的待机蹄底为共同地面基线，各自的动作共用该级纵向偏移。骑枪原画参照一级普通待机 A 的长度和连续锥形，枪尖、圆护手、握柄与柄尾共轴，三级尖端的铁覆层沿同一锥度收尖。前刺的短风痕沿枪轴向前，上挑的风痕从下方收至枪尖，三级和四级呈象牙白月牙形，中段较宽，尾端渐淡。乔治和骑士团骑士具有独立的低姿态平举冲锋帧。乔治另有独立英雄胸像、透明头像和以器物为主的升级图标。[乔治三级双阵营色与双向姿态](../../../media/art/george-shield-20261119/george-level-3-poses.png) · [乔治五级双阵营色与双向姿态](../../../media/art/george-shield-20261119/george-level-5-poses.png) · [斥候、扈从与骑士团骑士逐帧对照](../../../media/art/squire-20261119/cavalry-poses.jpg) · [普通骑士与骑士团骑士逐帧对照（双阵营、含冲锋）](../../../media/art/order-knight-20261120/poses.jpg) · [原生尺寸图标](../../../media/art/george-redraw-20261118/icons-native.png)。

使用普通攻击表现的远程姿态保持主体原位，同姿态虚影放大并淡出；手枪等没有独立投射物的射击也遵循此规则。虚影复用完整人物帧，不烘焙进原画；近战位移保留。

普通火枪射击沿用手枪骑兵的橙白枪口短闪和灰烟，火光贴住枪管末端，灰烟向前上方飘散。霰弹射击在开火瞬间展开一束连续的烟线。各方向的烟线都汇于枪口，随射击姿态左右镜像。烟线在整个扇面内自然聚散，允许局部重叠或留白。烟线起点灰白，沿弹道逐渐转为金黄，接近落点时外沿透出橙红。颜色随烟雾纹理变化，末端柔和收束。烟线留在原处，暖色退去后灰烟散尽。

格里兹克的八个步弓单位以独立射击帧表现抬弓开弦，抛射从箭杆搭弓处发出。四个骑射单位使用鞍上持弓帧，出手点与原画握弓位置配准，弹道沿直线到达目标。

巨弓射手是当前食人魔硬弓/粗箭范例，外观键Goblin_GrizzikFusion_OgreArcher，十一完整源/运行、七预备动画/一布局齐备，已绑定召唤单位、模型与攻击。四铁箍大木弓、指宽粗木箭/铁尖白羽、三备用箭及背带袋，与橄榄绿食人魔、浅毛领补缀皮衣/两木X铁胸片、蓝围巾腰布、绳腰带方扣、棕裤腕踝带裸足保持。[全蓝](../../../media/art/grizzik-ogre-archer-20261113/all-poses-blue.png)、[全红](../../../media/art/grizzik-ogre-archer-20261113/all-poses-red.png)含双普通/疲劳、真实换腿双步各0.6秒、粗箭前刺/低踢、拉弓及轻重受击。前刺厚白楔沿当前箭尖，踢击/射弓无风；[原尺寸握点](../../../media/art/grizzik-ogre-archer-20261113/grips-native-3.png)及[修后外侧搭箭](../../../media/art/grizzik-ogre-archer-20261113/ranged-arrow-bow-native.png)确认箭在弓身前连续可见、V弦接真实箭尾，低踢时弓弦与弓一同被前景腿遮住。[13次内置完整单帧请求与11采用源](../../../../ArtSources/Animations/FrameBakeSources/grizzik-ogre-archer-completion-20261113/generation-index.json)保留错误搭箭替代稿和一次拒绝/同请求重试成功记录。

巨弓射手[同倍率食人魔对照](../../../media/art/grizzik-ogre-archer-20261113/low-same-scale-ogres.png)使用普通食人魔、军阀矛手/战士；A主体约102.1178、十一实际支撑足−43.55651，武器/箭羽/风不计身体。MapSize161.704056/MapOffset(−2.210798,9.29208)，远射帧以承重足为轴做独立比例配准，箭的发射位置随弓上出手点同步调整。保留俯身、后仰和屈膝。完整源图为1536×1024，远射运行图为1032×688并保留完整透明画布，其余姿态沿各自目标尺寸导出。完整UV/中心pivot、Maximum6、Kaiser/Trilinear/bias−0.5；十一hash/GUID/脚底与七Validate/Crown登记通过。固定viewport280、1.2/最大6像素每地图单位的88当前色向样本、21板及22原尺寸握点已查看，详见[导入与逐帧报告](../../../Temp/2026-11-13-Grizzik-OgreArcher-Import-Report.md)。现行粗箭采用下述插地命中贴图；未进入Play验证跨格虚影和死亡。

爆破弓手在靠持箭手一侧的腰带上，用麻绳并排绑着两根粗红纸炸药棒，棒顶各露出一截浅色弯引线。引线未点燃，箭上的火星沿原造型保留。橄榄绿皮肤、棕毛领、铁护片、蓝围巾与腰布、木弓和裸足保持同一规格。两张待机、四张移动、两张疲劳、两张近战、一张拉弓和轻重受击各有完整透明帧，死亡用重受击帧。移动 B 以近脚平踩承重，远脚低抬向前，两足朝行进方向。沿用正式模型的统一尺度，移动 B 单独配准支撑脚底。[全姿态同尺度预览](../../../media/art/grizzik-explosive-archer-dynamite-20261123/all-poses.png)和[四帧步态左右对照](../../../media/art/grizzik-explosive-archer-dynamite-20261123/movement-both-directions.png)取自团结编辑模式的正式动画资源。完整画布与运行图沿用原图导入和采样规范。

三项前十的当前库存为十套预备外观、64份正式动画和104张独立完整姿态源/运行图，已绑定召唤单位、模型与攻击。2026-11-12统一复核已覆盖武士弓手、神机侍卫旧版、战火游侠的32姿态：32个中性右向、256个红蓝左右两尺度样本及8个同类待机样本已逐张查看；固定180视口、6/2.4像素每地图单位，没有逐图适配镜头。[身体同尺度对照](../../../media/art/grizzik-triple-first10-final-audit-20261112/goblin-body-comparison.png)依次小子、重装哥布林、武士弓手、神机侍卫旧版、战火游侠，仅裁出共同身体区域，武器未用于定高。三个新A裸露皮肤跨度约47.83～48.17，同镜头小子约47.83；此为不含轮廓的采样诊断，完整源主体仍约48.42/48.58/48.42。32帧支撑足轮廓沿−19，爆裂上挑约−19.05864；旧小子足略高，重装哥布林及新帧对齐通用参考线。全姿态色材、双步关节、握持、上挑/下劈风及弓弦/投石绳已复核，爆裂下劈低刀尖在完整采样中保留。屠夫（稳定键ArmoredOgre）移动默认间隔补正为0.6秒，锤骑兵及屠夫清理12条重复相对路径登记，64动画现均只有一条规范完整路径、实际加载身份一致。104图版本/精度/采样及64动画校验通过；其余六套62姿态的统一视觉终检也已完成：620目标采样及20同类参照逐张查看，当前104资源与64动画再次校验通过，未Play。三套普通骑兵主体约46.7～46.8、蹄底−19.99441，站立食人魔主体约102.1、实际2×2足底−43.55651；猪王保留巨大坐骑设定。参见[骑乘同尺度](../../../media/art/grizzik-triple-first10-remaining-audit-20261112/mounted-body-comparison.png)、[食人魔同尺度](../../../media/art/grizzik-triple-first10-remaining-audit-20261112/ogre-body-comparison.png)、[猪王与普通猪](../../../media/art/grizzik-triple-first10-remaining-audit-20261112/king-mounted-comparison.png)及[剩余六套报告](../../../Temp/2026-11-12-Grizzik-TripleFirst10-RemainingAudit-Report.md)。详见[本轮报告](../../../Temp/2026-11-12-Grizzik-TripleFirst10-FinalAudit-Report.md)。屠夫按最新反握纠正重设正手双攻击，并通过新112当前样本复核，前十104姿态现在均有当前版本视觉证据；最新64动画/104资源终审通过，见[屠夫正握修订与当前验收](../../../Temp/2026-11-12-Grizzik-Butcher-AttackGrip02-Report.md)。

屠夫是当前身挂大肉片、单手屠宰大菜刀的无甲食人魔外观，内部稳定键Goblin_GrizzikFusion_ArmoredOgre。十二张完整姿态与六份正式动画，已绑定召唤单位、模型与攻击。[全身姿态](../../../media/art/unit-redraw-20261213/armored-ogre.png)保持成年光头橄榄绿食人魔、宽胸腹粗短四肢、米色卷袖粗布衬衣、灰蓝工作围裙、棕腰带/裤和浅踝绑带裸足，无胸甲/肩甲/护臂/腿甲。完整红肉由宽斜肩带及双短挂带/金属环承托于身侧后腰；大菜刀为厚矩形灰铁刀身、方钝前端/单挂孔/直亮刃、短木柄双铆钉。

屠夫移动时卷袖和围裙随重心摆动，前腿屈膝承重，后脚提踵收回。横剁与下劈保留各自的转腰幅度和风痕走向。轻重受击向后仰，死亡复用重受击姿态。

屠夫以头顶至承重脚底配准，手中刀具、挂肉和风痕不计入主体高度。[食人魔体型与肤色对照](../../../media/art/unit-redraw-20261213/olive.png)

本轮正式Controller重新查看112当前样本：100全姿态中性/红蓝左右两尺度、8最大缩放攻击、4同类待机，详见[正握双攻击报告](../../../Temp/2026-11-12-Grizzik-Butcher-AttackGrip02-Report.md)。皮肤、衬衣、肉片和刀身保色，围裙沿现有Profile7换队色；新两源alpha>10不触边，透明区原RGB叠底后不显示，没有代码改色、局部拼贴或缩放刀身。前轮反握攻击及其“握持已通过”结论已撤回，不能用旧攻击图作当前证据。当前64动画/104资源技术校验通过；仍仅EditMode预备，未Play或验收真实战斗、跨格终点虚影、伤害及完整死亡生命周期。

爆炸锤骑兵保留光头橄榄绿骑手、三层灰铁肩甲与三排交叉系带，配完整金棕野猪、缰绳和双腹带鞍具。锤头沿用步兵版的加厚圆鼓、灰钢侧壁、双箍与七孔面，木柄由双手前后握住。 [待机原图](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_ExplosiveHammerCavalry/Crown_GOB_GrizzikFusion_ExplosiveHammerCavalry_Idle_A.png)

横挥为向前的短束喷焰。下砸时锤面斜向地面，火焰以黄白亮芯和橙边从七个孔分别喷出，柄尾仅露金属尾帽。 [下砸原图](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_ExplosiveHammerCavalry/Crown_GOB_GrizzikFusion_ExplosiveHammerCavalry_Attack_02.png)

骑乘姿态以骑手头顶、猪躯和实际支撑蹄配准，保留过步的抬蹄及击退时的倾斜。四相移动和待机、受击、双攻击均使用完整透明画稿。

食人魔战锚手以成年食人魔的宽肩、橄榄绿皮肤、粗铆铁甲和赭色裙片表现重躯。四指由柄下回扣，拇指从上方对握；静止时锚冠朝上略向前。四帧移动保留低步换脚，近战分别横扫和下砸。投锚帧按战锚手待机的浅橄榄肤色、暖灰铁甲、蓝巾和浅赭皮片重绘。参照哥布林阵营可征召食人魔的宽明暗块和深色勾边，减少细碎高光，保留衣甲的哑光笔触。前腿承重、肩胯前送，空着的投掷手向下收势，另一手只握一个圆铁环。战锚在命中格斜插入地，动态锁链从手中铁环沿线连接至锚尾环。轻重受击保留持锚，致死复用重受击。

游骑兵是当前轻甲弓刀骑乘范例，外观键Goblin_GrizzikFusion_RovingCavalry，使用四帧换步及完整的待机、疲劳、近战、射击和受击姿态，已绑定召唤单位、模型与攻击。[待机A](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_RovingCavalry/Crown_GOB_GrizzikFusion_RovingCavalry_Idle_A.png)采用光头橄榄绿哥布林、毛边赭骑衣/局部灰铁甲、蓝布、棕裤皮具和普通低矮金棕野猪；骨盆坐鞍、近腿跨出猪身，双腹带/鞍扣/缰绳连续。常态持弓握缰、普通箭袋背负，弧刀双挂鞘收在鞍后；近战取刀、弓斜收背且鞘空，射弓双手开弓、松缰搭鞍前。[双近战](../../../media/art/grizzik-roving-cavalry-20261112/melee-blue.png)上挑/下劈姿势与白弧方向不同，风收当前尖，浅曲刃长及根部握柄切线保持；[全中性色](../../../media/art/grizzik-roving-cavalry-20261112/all-poses-neutral.png)逐帧回对A的体型与分面色材，下劈已回校过亮毛/裤/皮革。双疲劳前俯喘息、双低步真实换腿各0.6秒、轻重后仰可辨，死亡素材复用重受击。[全蓝](../../../media/art/grizzik-roving-cavalry-20261112/all-poses-blue.png)、[全红](../../../media/art/grizzik-roving-cavalry-20261112/all-poses-red.png)和[同类骑兵](../../../media/art/grizzik-roving-cavalry-20261112/mounted-idle-comparison.png)来自正式运行图固定镜头；中性22、红蓝两向两尺度88及24参照格已查看，主体配准以支撑蹄底为准，排除弓刀、鬃牙及风痕。[17次内置单姿态请求索引](../../../../ArtSources/Animations/FrameBakeSources/grizzik-roving-cavalry-20261112/generation-index.json)记录精确提示词与采用来源。当前只完成EditMode美术预备，未Play或验实际箭飞行、跨格虚影、完整死亡生命周期。

战火游侠保留光头、橄榄绿皮肤、赭黄猎装、粗铆铁护具、蓝围巾和腰布。两枚圆形炸弹用挂环固定在腰带上，两截弯引信各有独立的橙黄火苗，红蓝队色下仍可辨。双待机、四步移动、疲劳、近战、远程和轻重受击都有完整透明人物帧，致死沿用重受击。上挑与下劈保留对应剑风，下劈以克制的灰白弧线收至剑尖。远程姿态采用三分之四侧背视角，肩髋同向转向，头看向投掷方向。持绳手举过头顶，画面定格于释弹瞬间，远侧手拉住一根绳，另一根绳随空皮兜翻开，近侧手在腰间握住直剑，剑尖斜向前上。转身后腰挂炸药、剑鞘和绑带均藏在身体前侧，背甲直接与裙摆交叠。远程帧采用独立的主体倍率，脚底按原地面线配准。背甲为低反光的灰铁，采用哥布林步兵常见的深线和大块明暗。独立弹体从兜口飞出。 [同阵营同尺度对照](../../../media/art/grizzik-warfire-ranger-20261123/faction-style-comparison.png) · [远程左右对照](../../../media/art/grizzik-warfire-ranger-20261123/throw-release-scale-final.png)

哥布林的常规野猪骑士与格里兹克的骑乘召唤单位均以镜像中心和支撑蹄底配准。野猪王按双格占地的蹄底基线落地，其余骑兵按单格基线落地。骑射单位的离弓点和掷弹骑兵的投掷点与各自模型使用同一比例和锚点。 刀骑兵与枪骑兵的待机 A 从头顶至支撑蹄底均约 55 地图单位，武器和风痕不计入主体高度。

野猪王骑兵的[完整待机基准](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_BoarKingCavalry/Crown_GOB_GrizzikFusion_BoarKingCavalry_Idle_A.png)使用十二张独立姿态及六份正式动画，外观键Goblin_GrizzikFusion_BoarKingCavalry，已绑定召唤单位、模型与攻击。秃头橄榄绿食人魔保留宽胸、厚颈和粗臂，补缀棕皮衣外覆粗铆分层肩胸/腰甲，护臂护胫、蓝围巾腰布和裸足与皮鞍连接清楚；巨大金棕猪王保留深腹、四腿分瓣蹄、双獠牙和鬃尾，额颊铁甲、三段背甲/两排侧甲及双腹带随躯干贴合。双手横持巨型直柄木狼牙棒，三铁箍密布粗钉，杆头同轴、握点自然。移动时四蹄交替支撑，骑手贴合鞍座。蹄底按 2×2 占地配准。[红蓝双向动作](../../../media/art/unit-redraw-20261213/boar-king-cavalry.png)

巡林骑兵已有[十一张独立完整源图](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_ForestCavalry/)为角色和武装参考。正式外观键为`Goblin_GrizzikFusion_ForestCavalry`，使用四帧换步和独立射击姿态，已绑定召唤单位。成年橄榄绿哥布林跨坐棕毛野猪，蓝围巾/腰布、毛边补缀骑衣、肩胸铁甲、棕裤与护胫裸足保持同类材质；双手前后分握接近站立身高的完整直矛，缰绳松搭鞍前。直杆窄叶尖参照[哥布林长矛兵](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_Spearman/Crown_GOB_GrizzikFusion_Spearman_Idle_A.png)，简洁连续木弧参照[哥布林弓箭手](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_Archer/Crown_GOB_GrizzikFusion_Archer_Idle_A.png)。闲置弓从近侧腰后斜至对侧肩后，以骑手背带承重、中段受躯干遮挡，高背普通箭袋独立，背法参照[北境边防军](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Northern_BorderGuard/Crown_NOR_BDG_Idle_A.png)。用户指出的两张疲劳背弓弦已整帧重绘，检查扩展至六图：只有连接两弓梢的细直弦，头身遮挡前后弦段共线，木弓两臂处于弦的同侧；见[疲劳前后对照](../../../media/art/grizzik-forest-cavalry-frames02-20261112/fatigue-string-before-after.png)。没有鞍侧武器架，旧短矛、多曲弓、握缰或近直立背弓稿不作现行资源。

巡林骑兵[原色基础姿态](../../../media/art/grizzik-forest-cavalry-frames02-20261112/all-poses-blue.png)与[红色基础姿态](../../../media/art/grizzik-forest-cavalry-frames02-20261112/all-poses-red.png)来自EditMode生产Controller固定ortho64采样；六姿态红蓝左右共24高精度样本已全部查看，复用既有SourceProfile2，未改染色代码。双移动为前后腿真实交替低步，各0.6秒，时间边界采样为0,0,1,1,0。[野猪骑乘待机同尺度对照](../../../media/art/grizzik-forest-cavalry-frames02-20261112/boar-idle-comparison.png)依次普通野猪骑兵、持矛骑兵、持刀骑兵和巡林骑兵，武器不计主体：坐骑体量接近，巡林骑手较挺拔。地图比例统一按鞍腹银扣与支撑蹄配准。六基础源图均为 1388×1133，运行图沿当前布局按原比例导出；源与运行hash、GUID和基础三动画Validate/资源登记已回读。每次内置image_gen独立完整绘制，未程序拼线或补画；[精确请求与49次输出追溯](../../../../ArtSources/Animations/FrameBakeSources/grizzik-triple-last-ten-20261112/forest-cavalry/generation-index.json)标明当前十一图及拒稿。已补近战、射击及受击预备图；未实机验证跨格虚影、箭飞行或死亡渐隐。

巡林骑兵[原色战斗姿态与待机对照](../../../media/art/grizzik-fire-lance-cavalry-frames02-20261112/forest-combat-blue.png)及[红色战斗姿态](../../../media/art/grizzik-fire-lance-cavalry-frames02-20261112/forest-combat-red.png)已补齐双手水平前刺、斜上前刺、普通箭射击和轻重受击；短中性风痕沿各自刺出杆轴向后拖尾，收于当前矛尖，远程没有风痕。[射箭红蓝左右](../../../media/art/grizzik-fire-lance-cavalry-frames02-20261112/forest-ranged-facings.png)使用加高透明画布保留完整背负长矛，肩腰背带承重，木弓自然木梢、上下两段拉弦在脸侧箭尾汇合，普通细箭高于握柄；未把矛当箭射出。七动画已Validate/资源登记，射击使用 `Projectile_Grizzik_MountedArrow`，发射点与模型同以支撑蹄底为基准配准，两受击保留既有声音事件，致死所需重受击图已具备。战斗姿态独立绘制。前刺和射击保留各自画布配准，以坐骑、腹带扣和头胸为参照。新增20高精度色向已逐张查看，基础24样本像素hash保持，合计覆盖44静态样本；[49次完整绘制输出与11采用源](../../../../ArtSources/Animations/FrameBakeSources/grizzik-triple-last-ten-20261112/forest-cavalry/generation-index.json)完整追溯。已绑定正式召唤单位。

梨花枪骑兵当前有[十张独立完整燃烧姿态源](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_FireLanceCavalry/)为角色和武装参考。正式外观键为`Goblin_GrizzikFusion_FireLanceCavalry`，已绑定召唤单位并使用四帧换步。皮衬铆铁盔、挡烟布/腰布、有袖赭色毛边皮铁衣、烟熏围裙、棕裤护胫裸足骑普通棕毛野猪，坐骑仅增加简单铁护面；双手持腋侧长枪，鞍前浅铁托承杆，缰绳松搭。枪尖根部加粗短药筒配两道铁箍，焦黑短引线带黄白亮芯、橙色火舌和明显自然飞散金色火星，全部随单位整帧重绘；外露叶尖仍突出，短筒口沿枪轴向前侧视，无远程发射器。[蓝色基础六姿态](../../../media/art/grizzik-fire-lance-cavalry-frames02-20261112/basic-blue.png)及[红色基础六姿态](../../../media/art/grizzik-fire-lance-cavalry-frames02-20261112/basic-red.png)包含双普通、双疲劳与近远前后腿真实交换的双低步。[蓝色双刺击](../../../media/art/grizzik-fire-lance-cavalry-frames02-20261112/melee-blue.png)及[红色双刺击](../../../media/art/grizzik-fire-lance-cavalry-frames02-20261112/melee-red.png)分别水平前刺与斜上刺，短中性风痕沿枪轴向后拖尾、收于当前枪尖，火药燃烧位于枪尖根部；斜上刺时枪暂离固定鞍托。[蓝色轻重受击](../../../media/art/grizzik-fire-lance-cavalry-frames02-20261112/hit-blue.png)及[红色轻重受击](../../../media/art/grizzik-fire-lance-cavalry-frames02-20261112/hit-red.png)保留装备与握持，重受击明显后仰、坐骑屈腿；重受击图已具备，死亡行为尚未实机验证。

梨花枪骑兵40高精度与40常规红蓝左右静态样本已逐张查看，皮肤/甲/火焰不误染，火星在常规尺寸可辨。[同尺度骑兵参照](../../../media/art/grizzik-fire-lance-cavalry-20261112/boar-idle-comparison.png)保留普通野猪、矛骑兵、刀骑兵；排除长枪、药筒及火星后，以坐骑头胸、腹带和支撑蹄核对主体比例。水平前刺保留原俯身配准。运行帧按各姿态画布和实际显示需求导出；源/运行hash、OutputSourceHash/GUID/Complete、六动画Validate/登记与资源双索引通过。双移动各.6秒，采样0/.599/.6/1.199/1.2秒得到0/0/1/1/0。[16个完成输出及10个当前采用源溯源](../../../../ArtSources/Animations/FrameBakeSources/grizzik-triple-last-ten-20261112/fire-lance-cavalry/generation-index.json)保留拒稿和终止旧请求；本阶段11输出采用8，未采用后腿不清、坐骑过长或缺明确风痕稿。预览工具显示的部分底色经RGBA实测为alpha0，未程序抠图。仍是EditMode预备美术，真实跨格/终点虚影、伤害/死亡未验。

本次按正式Controller将Offset仅乘MapSize/46、与Frame.Scale分开的实际契约，修正巡林骑兵水平刺/射击和梨花枪普通B共三个作者偏移字段；未改源图、布局、代码或其他作者。巡林受影响8色向重出查看，其余36样本像素hash保持；梨花枪普通A四样本保持。上述现行媒体使用修正后的正式资产，历史配准结论以[本次实际回读与报告](../../../Temp/2026-11-12-Grizzik-FireLanceCavalry-Frames02-Report.md)补正。

长戟骑兵已有10张独立完整姿态、6份正式预备动画和运行PNG及布局，外观键为Goblin_GrizzikFusion_HalberdCavalry，已绑定正式召唤单位。人物以[光头完整待机A原图](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_HalberdCavalry/Crown_GOB_GrizzikFusion_HalberdCavalry_Idle_A.png)统一黄橄榄皮肤、灰铁/赭黄补缀袖衣/棕裤和局部蓝布；三层旧肩甲/胸甲/腰札及三处X系带、粗绳绑缚保持，跨坐兽皮鞍布与粗皮鞍，普通棕毛野猪保持四腿分瓣蹄。双手分握完整长直木杆，戟头轴向尖刃、单侧宽曲刃/反向小喙及套筒双箍连续连接。前刺采用短厚尖端风，下斩为[单一平滑下挥弧线](../../../media/art/grizzik-halberd-cavalry-20261112/melee-blue.png)，末端收在当前右下戟尖；[红色对应图](../../../media/art/grizzik-halberd-cavalry-20261112/melee-red.png)保留白风。双步实际交换近远腿，每帧0.6秒；[全部原色](../../../media/art/grizzik-halberd-cavalry-20261112/all-poses-blue.png)、[全部红色](../../../media/art/grizzik-halberd-cavalry-20261112/all-poses-red.png)已按同一镜头/尺度核对各姿态与左右镜像，[普通野猪骑兵同类对照](../../../media/art/grizzik-halberd-cavalry-20261112/mounted-idle-comparison.png)排除长戟/鬃尖/獠牙测主体及蹄底。完整源主要为 1568×1003，前刺为 1672×941。待机 A 兼作静态展示，保留完整源图精度。人物、武器及坐骑逐张保持配色与体量，先前带发、重复步相、小体量前刺及折曲风稿均未采用；[19次内置单姿态生成索引](../../../../ArtSources/Animations/FrameBakeSources/grizzik-halberd-cavalry-20261112/generation-index.json)保留精确提示词与来源。当前验收限EditMode生产Controller，未进入Play。

旗本武士的十三张姿态沿用哥布林武士的裸头、银灰层甲、蓝围巾和赭色衣料。双旗按同一图样向外略分岔，以前旗遮住部分后旗，白色野猪徽记保留本色。背弓贴近肩背，人物遮住弓弦中段。旗本武士和哥布林武士的近战保留弓步与前倾，以各姿态原支撑脚配准。两者上挑的头顶至支撑脚约为各自待机 A 的九成。上挑与下劈的剑风沿挥动方向收至刀尖，下劈为连续的灰白弧；刀根沿刀柄方向出镡，刃身自然起弧。射箭时加高画布，太刀以完整直柄与长弧刃插在画面左侧。格里兹克召唤的四十一种外观均用接触 A、过步 A、接触 B、过步 B 的完整透明图循环，基本食人魔共用普通同外观的四帧。

法外狂徒保持宽檐棕帽、蓝布面巾、破边皮衣和绳腰带。常态双手持梨花枪，箭袋旁的反曲背弓复用旗本武士的独立原图，按各姿态挂点置于人物与箭袋后。近战分别为水平刺和斜上刺，枪杆与虎口衔接。射击时抽弓抛射，梨花枪斜背肩后，可辨同款叶形钢尖和短药筒。 [待机原图](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_Outlaw/Crown_GOB_GrizzikFusion_Outlaw_Idle_A.png) · [射击原图](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_Outlaw/Crown_GOB_GrizzikFusion_Outlaw_Ranged_01.png)

背弓源保持独立，合成从各张完整底图重建。使用正式待机图生成全身预览，远程复用独立的细杆爆破箭。 [背弓原图](../../../../ArtSources/Animations/FrameBakeSources/grizzik-four-phase-2026-11-22/components/hatamoto/BackBow.png) · [逐帧挂点](../../../../ArtSources/Animations/FrameBakeSources/grizzik-hammer-outlaw-2026-11-22/outlaw-layout.json)

武士已按[1584×993宽横基准](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_Samurai/Crown_GOB_GrizzikFusion_Samurai_Idle_A.png)整体替换10帧及正式配准：保持首宽稿刀刃，柄缩短约15%，刀柄与刀根轴线连续、刀身浅弧。三层铆铁肩/腰甲、三段胸甲/三处浅色交叉系带、蓝围巾和无条纹蓝腰布、补缀袖衣/棕裤护胫保持。初批3×3旧短刃武士仅留材质溯源；当前动作与同类主体证据见下文。[基准修订记录](../../../../ArtSources/Animations/FrameBakeSources/grizzik-samurai-revision-20261111/prompts.json)与[全帧提示词](../../../../ArtSources/Animations/FrameBakeSources/grizzik-samurai-revision-20261111/wide-frames-prompts.json)保留制作来源。

格里兹克合成单位现有一组[七张风格修订基准](../../../../ArtSources/Animations/FrameBakeSources/grizzik-style-revision-20261111/candidates/)，直接参照重装哥布林、哥布林萨满的完整待机原图：补缀有袖皮布、层叠破边衣摆、棕裤/护胫、粗铆分片铁甲和厚实木皮武装，蓝色集中在围巾和局部腰布。战士保持宽刃短剑，长矛手加粗直杆和绑带，弓箭手、爆破手采用较轻的皮布装；掷弹兵增加胸肩层甲和短刀。武士改为按现实持用比例的双手野太刀，游侠改为加长弓与腰侧悬挂的长单手剑，直剑鞘由两个吊点连接腰带，下段与腿部有透明间隙。[红蓝固定尺度对照](../../../media/art/grizzik-style-revision-20261111/baseline-blue-3x3.png)、[红色对照](../../../media/art/grizzik-style-revision-20261111/baseline-red-3x3.png)每行依次为重装/萨满/战士、长矛/弓箭/爆破、武士/游侠/掷弹兵；围巾腰布随玩家色变化，皮肤、皮布和铁甲保持。武士借用战士布局、掷弹兵借用爆破手布局作基准预览，均不代表其最终配准。

这七张最初均为Assets外的候选源图：六张1254方形，游侠1199×1312，完整透明画布保留；[制作提示词与来源](../../../../ArtSources/Animations/FrameBakeSources/grizzik-style-revision-20261111/prompts.json)可追溯。战士、武士、游侠、基础爆破手和基础弓箭手现已整套替换正式动作，武士以当前宽稿、游侠以加长弓/长直剑为准，详见下文；其余外观描述仍对应旧库存，不能作为新风格验收结论。旧掷弹兵11张源稿和后续托弹基准均未导入，托可投圆壳的武装也因近战刀具要求失效，仅保留编辑溯源；当前爆炸锤兵以长柄七孔钢锤为武装。食人魔复用和裸野猪保持原游戏物种风格；战锚、巨弩与火箭等分支的现行美术见对应分支后文；装药拳套爆裂拳手已配齐预备资源，见下文。

波耶铁骑参照共和国手枪骑兵的简洁绘画风格：深色外轮廓、银灰铁甲、奶油色毛领、低饱和蓝布与棕马。保留大块明暗和材质区分，以轮廓表达精良装备，避免细碎装饰。

共和国手枪骑兵的射击帧保留抬枪与举刀的剪影。枪口点亮后形成紧凑的橙白火团，随后灰褐色烟团翻卷。骑兵虚影退场后，余烟继续向前上方漂浮并淡出。火焰轮廓、烟团密度和边缘扰动由独立 Shader 随时间绘制。

哥布林阵营以明显深色外轮廓和简洁绘画明暗块表现人物、武器与坐骑，细节程度沿用帝国长矛手；皮肤不画细碎毛孔、血管和肌肉纹理，毛发以整簇分色。小型成年哥布林的头部相对躯干略大、耳尖向上，保持矮小体型。哥布林小子、掷矛兵及普通野猪骑士仅穿浅褐干草裙式短裤衩；重装兵与施法者保留职业衣甲和头饰。两种食人魔、野猪和蝙蝠保持各自物种结构与装备。

哥布林小子的全身动作使用暖橄榄绿皮肤、褪色草叶和哑光木面。木棒与方盾画出粗木纹、缺口和绑绳，裸露皮肤用成组的宽笔触。待机、行进、疲劳、下砸、上挑和轻重受击均为独立全身原图。[待机 A](../../../../ArtSources/Animations/Originals/Crown/Art/Units/Additional/GOB-BOY/Crown_GOB_BOY_Idle_01.png)

哥布林军阀的[等级原画](../../../../ArtSources/Animations/Originals/Crown/Art/Units/Concepts/Grizzik/)采用同一背手站姿、歪斜王冠和身体尺度，以大面积皮肤色块、布料褶面及少量金属明暗区分材质，减少细碎写实纹理。1～5级各以已审原画作为待机A，独立绘制待机B、背手低迈步双帧、扶腿喘息双帧、直拳和前踢两种无武器接触姿态、轻重受击及单臂摊掌指挥，累计55张已导入姿态，均为已绑定正式玩法的外观。1级保留布衣前补丁，2级保留双肩铁片、腰带铆钉与无补丁裙摆，3级增加胸甲、胫甲，手臂与脚部保持裸露；4级为双层肩甲、双层腰甲、双护臂与完整米白镶边红战袍；5级改为金冠，增加米白毛领、三层肩甲和长红披风，仍为双层腰甲、钢护臂及裸足。

各姿态沿同级头部、胸腰与四肢体量绘制，闭嘴时下獠牙仍保留。源图完整透明，运行图由既有导出器按正式布局生成，不按逐帧包围框缩放。近腿、远腿通过前后承重与遮挡交换表现步态；3～5级的胫甲随各自小腿转动，脚部不变成金属靴；疲劳时双手自然支撑大腿，钢胸甲作为完整甲片随上身前倾，重受击为后仰踉跄。5级长披风位于手臂和腿部后方，保留支撑足、踢击脚和手部的轮廓，毛领使用整簇色块。两种徒手接触姿态均无武器和剑风，人物未烘焙程序虚影或位移。五级55帧现已采用既有红布来源染色，围巾、战袍和披风随队色变化；[当前五级红蓝待机](../../../media/art/grizzik-hero-dye-20261112/five-levels-red-blue.png)上蓝下红，来自正式Controller固定镜头EditMode采样。五级55帧现已配置82处眼口/耳内保护区域，[正式红蓝待机](../../../media/art/grizzik-hero-face-protection-20261112/five-levels-red-blue.png)与[张嘴重受击对照](../../../media/art/grizzik-hero-face-protection-20261112/five-levels-heavy-red-blue.png)上蓝下红；正式Controller全姿态双向及两尺度复查通过，眼口保留原色而衣料随队色变化。绿皮、棕皮布、钢甲、金冠及毛领保持可辨。前一版红蓝媒体属于仅来源匹配阶段，眼口现状以上述新媒体为准。

固定镜头生产Controller的[当前同类主体对照](../../../media/art/grizzik-hero-review-20261112/goblin-idle-comparison.png)九列依次为哥布林小子、萨满、融合战士、融合矛手及军阀1～5级，上下为左右镜像；人物体量与支撑脚底按同物种比较，冠尖和持械不计入身高。[五级双向待机](../../../media/art/grizzik-hero-review-20261112/five-levels-idle.png)保持已审原画像素与装备递进。[当前双步](../../../media/art/grizzik-hero-review-20261112/five-levels-movement.png)从上到下为A右/左、B右/左；五级第二步仅修正横向Offset，使同级双步腰扣X一致，脚底、Scale和衣装原图保持。[五级徒手与指挥](../../../media/art/grizzik-hero-review-20261112/five-levels-actions.png)依次为直拳、低踢、摊掌与重受击。这些媒体使用原色，队色表现以上述新增红蓝媒体及其已知选区问题为准。各级七份正式动画已完整登记Crown数据组，但没有新增玩法模型绑定。

相邻等级其余完整对应动作使用统一尺度原生单元，保留自然屈膝和前倾变化，上排为较低等级；移动与近战以以上当前媒体为准：

| 等级 | 疲劳与待机 | 指挥与受击 |
| --- | --- | --- |
| 1/2 | [对照](../../../media/art/grizzik-l1-l2-20261111/corresponding-00.png) | [对照](../../../media/art/grizzik-l1-l2-20261111/corresponding-08.png) |
| 2/3 | [对照](../../../media/art/grizzik-l3-l4-20261111/l2-l3-corresponding-00.png) | [对照](../../../media/art/grizzik-l3-l4-20261111/l2-l3-corresponding-08.png) |
| 3/4 | [对照](../../../media/art/grizzik-l4-l5-20261111/l3-l4-corresponding-00.png) | [对照](../../../media/art/grizzik-l4-l5-20261111/l3-l4-corresponding-08.png) |
| 4/5 | [对照](../../../media/art/grizzik-l4-l5-20261111/l4-l5-corresponding-00.png) | [对照](../../../media/art/grizzik-l4-l5-20261111/l4-l5-corresponding-08.png) |

原画制作记录见[提示词与参照](../../../../ArtSources/Animations/FrameBakeSources/grizzik-level-concepts-2026-11-11/prompts.json)，动作制作记录见[首批](../../../../ArtSources/Animations/FrameBakeSources/grizzik-development-2026-11-11/prompts.json)、[第二轮](../../../../ArtSources/Animations/FrameBakeSources/grizzik-development-2026-11-11/second-round-prompts.json)、[第三轮](../../../../ArtSources/Animations/FrameBakeSources/grizzik-development-2026-11-11/third-round-prompts.json)和[第四轮单帧提示词](../../../../ArtSources/Animations/FrameBakeSources/grizzik-development-2026-11-11/fourth-round-prompts.json)。

格里兹克合成单位中的哥布林战士现有[10张新风格独立姿态源图](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_Warrior/)，已整体替换原简化衣甲，为已绑定正式玩法的外观。参照重装哥布林/萨满，保留成年绿皮、尖耳、下獠牙和裸足，改为补缀米黄短袖、层叠皮衣摆/浅色缝补片、棕裤、皮腕带与铁护胫；胸前两部分粗铆铁片以两个浅色搭扣连接，双肩各两层铁片，棕腰带用方形铁扣。蓝围巾和带两道米白斜纹的蓝腰布随玩家色变化，皮肤、棕皮布及铁甲保持；单手宽刃短剑配短直护手、棕缠柄和扁铁柄首，不带盾盔。

战士双普通/疲劳待机、双低步行、双近战和轻重受击均为新衣甲。疲劳空手五指支撑大腿，持剑朝身体外上方，不带呼气白雾；移动近远腿真正交换前后/承重，每帧0.6秒。重受击后仰跨步、仍握剑，死亡复用重受击配置。[双向攻击](../../../media/art/grizzik-warrior-wind-20261112/attacks-blue.png)为上挑与下劈：刀尖分别向上、向下，中性白宽风分别沿低→高、高→低收束当前刀尖；下劈风带位于身体前方右侧，不再绕过后肩与持械臂。红色阵营的风带仍为白色，见[红色双攻击](../../../media/art/grizzik-warrior-wind-20261112/attacks-red.png)，其他姿态无风痕。制作时多余胸甲搭扣、呼气白雾/白底小孔、移动相位及风痕碎点均有复查/修正记录；地图运行采样未见风痕碎点。

战士[同类待机及染色](../../../media/art/grizzik-warrior-revision-20261111/goblin-idle-comparison.png)按哥布林小子、重装兵、新战士排列，上蓝下红。[疲劳/待机](../../../media/art/grizzik-warrior-revision-20261111/body-reference-00.png)、[重/轻受击](../../../media/art/grizzik-warrior-revision-20261111/body-reference-08.png)上排为哥布林小子对应动作、下排新战士，均用相同原生单元与固定相机。待机A主体约48.42地图单位，支撑足底−19；其余帧按实际人体/足底和完整画布配准，保留俯身/屈膝，不按剑风包围框归一。7张源图1254方形，上挑/重受击1388×1133、下劈1313×1198；运行图为6张320方形、2张352×287、1张336×307，待机A因共用预览保留1254原精度。完整透明画布和原GUID保持，[17次内置image_gen绘制/修正历史](../../../../ArtSources/Animations/FrameBakeSources/grizzik-warrior-revision-20261111/prompts.json)与[双白风三次编辑及采用hash](../../../../ArtSources/Animations/FrameBakeSources/grizzik-warrior-wind-20261112/prompts.json)可追溯；本轮只替换两攻击，其他八图及全部动画和布局参数保持。[全姿态](../../../media/art/grizzik-warrior-wind-20261112/warrior-all-poses.png)40色向与六组20高精度蓝色/双攻击4高精度红色原时钟帧已查看；[当前同尺度对照](../../../media/art/grizzik-warrior-wind-20261112/goblin-same-scale-comparison.png)上中下为小子、重装哥布林和新战士，固定160视口/每地图单位2.4像素。均为Edit Mode生产Controller证据，未做真实融合/移动/死亡实机验收。

格里兹克长矛手现有[10张完整源图](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_Spearman/)，包括双普通/疲劳待机、双移动、前刺/上挑及轻重受击，形成6项预备动画，已绑定正式玩法单位。三横扣棕皮胸甲、双侧单片单铆钉皮肩甲、蓝腰布、棕护腕与裸足保持；双手分开闭握连续直木杆，套筒与叶形钢头共轴。前刺改短厚中性白楔，沿枪轴向前；新上挑宽白风从低处收至当前右上矛尖。旧弯杆稿与被拒绝修订保留历史，本次仅内置工具重新安排肘腕/双握而生成合格稿。[十帧逐项复查报告](../../../Temp/2026-11-13-Grizzik-SpearmanCompletion-Report.md)已查看10完整源图、80正式红蓝双向远近样本和12板，未见新明显持握/关节/柄杆/遮挡穿帮。

长矛手身体参照[同类待机对照](../../../media/art/grizzik-spearman-ogre-20261111/goblin-idle-comparison.png)中的哥布林小子，排除矛尖后基准头顶至支撑足为48.42地图单位，足底−19。原九帧采用固定身体缩放；前刺为容纳长杆而移动了原图人物位置，使用腰带扣地标校正帧偏移。[疲劳/待机](../../../media/art/grizzik-spearman-ogre-20261111/spearman-body-00.png)、[移动/前刺/重受击](../../../media/art/grizzik-spearman-ogre-20261111/spearman-body-04.png)、[轻受击](../../../media/art/grizzik-spearman-ogre-20261111/spearman-body-08.png)均为上排现有哥布林小子待机A、下排长矛手；[原生前刺采样](../../../media/art/grizzik-spearman-ogre-20261111/spearman-attacks.png)保留双向完整长杆。原九源图1254方形，运行372方形；新增上挑源1536×1024、运行472×315，Scale1.2738756与Offset(6.1494737,−2.8920571)补偿横画布并按腰扣/承重足配准，保留屈膝；MapSize61.3938866/MapOffset(0,10.5219402)保持。排除棕杆尾后十帧足底−19.1468773～−19.0000019。蓝腰布随玩家色变化。制作记录见[第六轮提示词与修正](../../../../ArtSources/Animations/FrameBakeSources/grizzik-development-2026-11-11/sixth-round-prompts.json)。

格里兹克基础食人魔预备外观现用九张原食人魔共享图及一张专用宽白下挥，保持宽大胸肩、绿皮肤、象牙獠牙、皮腕带、缠腿、染色肩带/腰布与粗木棒。独立动画配置选用双普通/疲劳待机、移动A/B、双近战和轻重受击；移动各0.6秒，十帧按2×2实际不透明支撑足−43.55651配准，疲劳排除接地棒头，原普通食人魔配置/共享PNG保持原样。[疲劳/待机](../../../media/art/grizzik-spearman-ogre-20261111/ogre-body-00.png)、[移动/近战](../../../media/art/grizzik-spearman-ogre-20261111/ogre-body-04.png)、[重/轻受击](../../../media/art/grizzik-spearman-ogre-20261111/ogre-body-08.png)上排原食人魔、下排预备外观，保留相同主体大小。木棒和风痕允许超出固定单元，完整原图均保留透明安全边；[完整攻击采样](../../../media/art/grizzik-spearman-ogre-20261111/ogre-attacks.png)依次为上挑与下劈双向，风痕沿下→上及上→下收束到当前棒头。该采样横线是通用单格参考线，不是2×2脚底边界。此预备外观已绑定正式融合单位。

格里兹克基础弓箭手已有[11张新风格独立完整源图](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_Archer/)，已整体替换旧无袖蓝衣套，为已绑定正式玩法的外观。成年绿皮、尖耳、下獠牙和裸足保持，穿胸前三横木搭扣的棕皮衣、补缀米黄短袖、棕短兽皮领、层叠破边下摆/浅色缝补片、棕裤/皮护腕与铁护胫。斜箭袋背带和腰带各有一个方铁扣；背部棕色圆筒箭袋露出三支浅色羽箭，手中另持一支完整木杆箭，持箭手带皮指护片。木弓为弯曲厚木臂、圆端帽和缠握柄，松弦连接两梢；木杆箭保留浅色尾羽和三角钢头。蓝围巾与无条纹尖腰布随玩家色改变，绿皮、棕皮木和钢铁保持。

弓箭手双普通/疲劳待机、双低步移动、双近战、单远程及轻重受击均沿新基准绘制。疲劳俯身屈膝，持箭前臂靠大腿休整，另一手仍握完整木弓，两张以抬头及张闭嘴区分；[移动双帧](../../../media/art/grizzik-archer-revision-20261111/Goblin_GrizzikFusion_Archer_Movement-native-frames.png)真实交换近远腿，各0.6秒，箭横持腰前且箭尖避开腿部。[近战双向](../../../media/art/grizzik-archer-revision-20261111/Goblin_GrizzikFusion_Archer_MeleeAttack-native-frames.png)为箭杆向前短刺及低位前踢：前刺只有尖端附近向前短直灰风痕，前踢无风痕且仍持弓箭。轻受击小幅后仰，重受击明显后仰屈膝，装备均保留，死亡复用重受击。[射击双向](../../../media/art/grizzik-archer-revision-20261111/Goblin_GrizzikFusion_Archer_PrimaryAttack-native-frames.png)箭杆平直朝目标，箭尖伸出弓身，箭尾在拉弦手旁，两段弦汇到同一箭尾；前臂微屈配合较短拉距，无剑风或弹道烘焙。

弓箭手[同类待机及染色](../../../media/art/grizzik-archer-revision-20261111/goblin-idle-comparison.png)依次哥布林小子、重装哥布林、新弓箭手，上蓝下红；[疲劳/待机](../../../media/art/grizzik-archer-revision-20261111/body-reference-00.png)、[移动/近战](../../../media/art/grizzik-archer-revision-20261111/body-reference-04.png)、[射击/重轻受击](../../../media/art/grizzik-archer-revision-20261111/body-reference-08.png)上排同类对应动作、下排新动作，射击使用小子待机作主体参照，均为固定相机/等大原生单元。A头顶63至足底1208，含端点主体跨度1146源像素，对应48.42地图单位，支撑足−19；排除弓箭、箭袋、风痕和留白，保留俯身/屈膝/离地脚。矩形画布按最长边补偿，局部人物大小校正在正式帧参数记录；疲劳双帧按胸腿对照采用相同源像素尺度，未用倾头后的皮肤包围框强行归一。源图长边1254～1536，运行长边320～464，11原GUID/完整Mip保持。[全姿态红蓝镜像](../../../media/art/grizzik-archer-revision-20261111/archer-all-poses.png)和7组22原时钟均为Edit Mode生产Controller证据，未验真实射箭飞行、融合、移动虚影或死亡。[本轮13次单帧绘制/修订及旧图归档](../../../../ArtSources/Animations/FrameBakeSources/grizzik-archer-revision-20261111/prompts.json)可追溯。

格里兹克基础爆破手已有[11张新风格独立完整源图](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_Bomber/)，已整体替换旧无袖短衣套，为已绑定正式玩法的外观。成年绿皮、尖耳/獠牙与裸足保持，穿补缀有袖皮衣、层叠破边肩衣/下摆与米黄缝补片、棕裤/皮腕带/铁护胫；棕斜带配方铁扣，腰侧一个束口小袋以浅绳扎口。两片棕皮圆框/暗灰镜片歪戴额头，棕带绕耳后，眼睛可见；蓝围巾和无条纹分叉腰布随玩家色变化，皮肤、皮布、护胫和圆壳保持。持弹手从下托灰色圆壳，指腹沿下侧弯曲，短颈/未燃右弯浅棕引信完整，无烟火爆炸。

爆破手的普通与疲劳待机、移动、直拳与低踢、投掷和轻重受击沿同一造型基准。疲劳时空手扶腿，另一手托弹。[徒手近战](../../../media/art/grizzik-bomber-revision-20261111/Goblin_GrizzikFusion_Bomber_MeleeAttack-native-frames.png)为向前直拳及低位前踢，另一手仍托弹。[脱手投掷原图](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_Bomber/Crown_GOB_GrizzikFusion_Bomber_Ranged_01.png)呈现前腿承重、投掷臂在肩高前挥、掌心朝下的后随姿态。弹体是独立图层，从前手略上方离开。轻受击小幅后仰，重受击明显后仰屈膝并继续托圆壳，死亡复用重受击。

爆破手[同类待机及染色](../../../media/art/grizzik-bomber-revision-20261111/goblin-idle-comparison.png)依次为哥布林小子、重装哥布林和爆破手，上蓝下红。[疲劳与待机](../../../media/art/grizzik-bomber-revision-20261111/body-reference-00.png)、[移动与近战](../../../media/art/grizzik-bomber-revision-20261111/body-reference-04.png)按固定相机和等大单元对照。基准 A 裸头至支撑足底的测量排除护目镜和炸弹，人物高度保留俯身、屈膝和抬脚变化。脱手投掷复用原正式 Sprite 键，按支撑脚配准。[正式投射物](../../../../Assets/Resources/Crown/Art/Projectiles/Crown_GOB_GrizzikFusion_Bomb_Projectile.png)使用灰色圆壳与弯引信。[早期源图及制作记录](../../../../ArtSources/Animations/FrameBakeSources/grizzik-bomber-revision-20261111/prompts.json)保留首次换装的绘制来源。

爆炸锤兵保留额头铜护目镜、银灰铆甲、蓝围巾、棕裤与裸足。厚圆鼓钢锤以深灰侧壁、两道钢箍与七孔打击面辨识，长木柄贯穿双手握点。 [待机原图](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_BurstBlade/Crown_GOB_GrizzikFusion_BurstBlade_Idle_A.png)

两张攻击分别表现上挥和下砸，白色风痕沿锤头经过的位置收束。上挥时短焰从锤面孔口沿锤头轴线水平喷向前方，亮芯和橙色轮廓沿用爆炸锤骑兵横挥的表现。四相步行中保持木柄与手部接触，过步脚收在身体下。轻重受击分别后缩和后倾。下砸姿态锤面斜向地面，后盖的短焰斜朝后上方。

每个姿态保留完整透明画布，以原动作支撑足和人物尺度配准。武器、服色和轮廓统一由完整新帧绘制。

爆裂袭击者保留蓝色缝线兜帽、深色面罩与原锤身造型。上挥时圆鼓锤打击面向前喷出短焰。下砸时七孔打击面贴近脚底基线，白黄焰芯从锤底朝地喷出，落地后卷成层叠的橙色火舌，沿攻击方向扩散并带出少量火星。两张近战图的白色风痕分别沿上挥和下砸轨迹收在锤头。

格里兹克双项“战＋猪”的刀骑兵有[十三张完整独立原图](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_BoarSwordsman/)与七项正式动画，外观键为 `Goblin_GrizzikFusion_BoarSwordsman`。橄榄绿骑手穿补缀米黄袖衣、两段铁胸甲和双层肩甲，蓝围巾及尖腰布承担玩家染色。浅弧单刃军刀与缰绳分别由双手掌握，暖棕野猪的鬃毛、獠牙、皮鞍和分瓣蹄用有层次的哑光色块区分。

动作包含双普通待机、双疲劳待机、四相换步、上挑和下劈、轻重受击以及召唤出场。两次斩击的明亮窄风痕分别沿上挑和下劈轨迹收向刀尖。死亡复用重受击。按骑手头部与支撑蹄配准，正式控制器以统一尺度核对左右朝向。[待机模型预览](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_GOB_GrizzikFusion_BoarSwordsman_Idle_A_Preview.png)由完整原图生成。

格里兹克无骑手野猪已有[10张独立完整源图](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_Boar/)，为已绑定正式玩法的外观。基准沿现有野猪骑兵的坐骑躯干移除骑手与武器，露出的背部补成连续毛皮与鬃毛，保持圆桶躯干、粗颈肩、短壮四腿、分瓣灰蹄、暖棕成块毛皮、深灰棕高鬃、短毛尾、灰粉鼻吻与外翻象牙色獠牙；不带鞍具、缰绳、盔甲或布料。资源沿同种野猪的GOB_BOAR命名和源色板，棕色躯干毛皮保持，鼻口少量高饱和边缘沿现有玩家色规则变化，不额外增加染色行装。

裸猪双普通/疲劳待机、双移动、双近战及轻重受击完整。疲劳以屈腿、头颈下沉、张闭嘴呼吸表达，獠牙根部和鼻吻不随张嘴增减；[双移动原生图](../../../media/art/grizzik-boar-20261111/Movement.png)近前/远后与远前/近后腿交换相位，各0.6秒，四只蹄保持低位。[双近战原生图](../../../media/art/grizzik-boar-20261111/PrimaryAttack.png)依次为后腿推动的前上顶撞与前膝屈曲的前下咬击，嘴形、颈肩和支撑区分动作，均无武器剑风。轻受击缩颈抬头，重受击向髋部后撤承重、一前蹄低抬，致死预备沿重受击。

裸猪[同类双待机](../../../media/art/grizzik-boar-20261111/mount-idle-comparison.png)依次为原野猪骑兵及裸猪A/B，上蓝下红；只比较坐骑躯干与蹄底。全部姿态保持原坐骑的源像素尺度与约−20.04蹄底：[疲劳/待机](../../../media/art/grizzik-boar-20261111/body-reference-00.png)、[移动/近战](../../../media/art/grizzik-boar-20261111/body-reference-04.png)、[重轻受击](../../../media/art/grizzik-boar-20261111/body-reference-08.png)上排原骑兵待机A，下排裸猪对应帧，固定镜头/等大原生单元；骑手与剑尖不决定裸猪身高。制作记录见[第九轮提示词](../../../../ArtSources/Animations/FrameBakeSources/grizzik-development-2026-11-11/ninth-round-prompts.json)。

格里兹克双项“战＋矛”的哥布林武士已有[10张新风格独立完整源图](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_Samurai/)，已整套替换旧稿，为已绑定正式玩法的外观。成年绿皮、尖耳、下獠牙及裸足保持，穿补缀有袖皮衣、层叠破边下摆、棕裤/护胫、三层粗铆肩腰铁片与三段胸甲/三处X系带；蓝围巾及无条纹蓝腰布随玩家色染色，皮肤、棕皮布和钢甲保持。双手握同一棕缠柄，柄、护手与浅弧单刃刀根连续；按当前宽基准保持刀刃、缩柄约15%，后手随柄调整。基准刃长约0.9站立主体高、柄约0.43，完整长刀可超占格，身体不随武器包围框缩小。

武士双普通/疲劳待机、双低步移动、两种近战和轻重受击沿当前宽基准。疲劳俯身低持刀于腿前，以头胸起伏区分呼吸，无白雾。移动A近腿前、第二步近腿后撤且遮挡前迈远腿，各0.6秒；第二步已独立重绘恢复普通连续刀背，并按腰扣/实际足底消除约1.06389地图单位横差，当前[蓝色修前修后](../../../media/art/grizzik-samurai-movement-20261112/movement-before-after-blue.png)、[红色对照](../../../media/art/grizzik-samurai-movement-20261112/movement-before-after-red.png)四行依次修前A/B、修后A/B，左右镜像。[第二步内置单帧请求与来源](../../../../ArtSources/Animations/FrameBakeSources/grizzik-samurai-movement-20261112/generation-index.json)可追溯。当前[蓝色双近战](../../../media/art/grizzik-samurai-wind-20261112/melee-blue.png)、[红色双近战](../../../media/art/grizzik-samurai-wind-20261112/melee-red.png)两完整源保持，上挑低→高收右上刀尖、下劈高→低收右下刀尖，宽白芯/中性浅灰风不误染。

武士[同类待机与玩家色](../../../media/art/grizzik-samurai-wide-20261111/goblin-idle-comparison.png)依次小子、重装哥布林及武士，上蓝下红，待机图片和完整布局未变。当前[全姿态蓝色](../../../media/art/grizzik-samurai-movement-20261112/all-poses-blue.png)、[红色](../../../media/art/grizzik-samurai-movement-20261112/all-poses-red.png)采用固定160视口、等大384原生单元；本次40低精度/40高精度及8修前移动色向全查，其他九源/运行字节保持。待机主体约48.42、支撑足−19，主体尺度按头部与实际支撑足配准，排除刀具与风痕。两张近战的头顶到支撑脚约为待机 A 的九成。移动B Offset改为(−2.352272,−0.1742425)，A不变，两步腰扣横向均4.190683地图单位、足−19。完整源七张1584×993，另1586×992、1608×978、1493×1054；运行图按当前布局和各帧正式比例导出。上挑运行图 624×380，下斩 496×350，保留原 SpriteKey、GUID 及 Mipmap。全部为EditMode生产Controller证据，真实融合、战斗、跨格虚影和死亡尚未验收。

格里兹克双项“战＋弓”的游侠已有[11张新风格独立完整源图](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_Ranger/)，已整体替换旧短弓/弧刀套，为已绑定正式玩法的外观。成年橄榄绿皮、尖耳、下獠牙和裸足保持，穿补缀袖衣、层叠破边皮下摆/米黄缝补片、棕裤护胫、分片粗铆铁胸甲、近侧两层肩甲与短浅色毛领，棕斜胸带/方扣连接三支备用箭的圆筒箭袋。蓝围巾与无条纹分叉腰布随玩家色变化，皮肤、棕皮木与铁甲保持。加长反曲木弓约为站立主体高度0.8倍；配长单手直剑，棕交叉缠柄、直铁护手及小圆柄首，匹配长直鞘以两个皮吊带/铁环连接腰带，下段与腿部有透明间隙。

游侠双普通/疲劳待机、双移动、两种直剑近战、单射箭及轻重受击均按新武装独立绘制。疲劳空手五指扶腿、另一手持完整长弓，剑留鞘，无呼气白雾；[双移动](../../../media/art/grizzik-ranger-revision-20261111/Goblin_GrizzikFusion_Ranger_Movement-native-frames.png)各0.6秒，第二帧近侧大腿跨过远腿，剑鞘随双吊带摆动并离腿。当前[蓝色双近战](../../../media/art/grizzik-ranger-wind-20261112/melee-blue.png)、[红色双近战](../../../media/art/grizzik-ranger-wind-20261112/melee-red.png)为右上挑斩与右下劈斩，直剑尖端分别在前上/前下，宽白芯/中性浅灰层次沿低→高/高→低收向当前剑尖；风痕不随阵营染成红边，下劈外弧保留透明余量。另一手仍握完整长弓，鞘口空且无第二剑柄，剑柄/护手/刀根连贯，两个正常握点及身体姿势保留。[满弦射箭](../../../media/art/grizzik-ranger-revision-20261111/Goblin_GrizzikFusion_Ranger_PrimaryAttack-native-frames.png)弦从上下弓梢汇到拉弦手/箭尾，直箭朝目标，剑入鞘，无剑风。轻受击小幅后仰，重受击明显后仰屈膝，仍持弓且剑在鞘内；死亡沿重受击复用。

游侠[同类待机与玩家色](../../../media/art/grizzik-ranger-revision-20261111/goblin-idle-comparison.png)依次哥布林小子、重装哥布林及游侠，上蓝下红，普通待机图未变。[当前全姿态蓝色](../../../media/art/grizzik-ranger-wind-20261112/all-poses-blue.png)、[红色](../../../media/art/grizzik-ranger-wind-20261112/all-poses-red.png)使用固定160视口、等大384原生单元，双向主体/足底与同类对应动作复查；另44高精度色向已查看。待机主体约48.42、支撑足−19，排除弓剑、箭袋与风痕；矩形画布只补偿长宽，射箭按局部人物尺寸校正1.15，不按各帧总alpha身高归一。两近战新源仍1448×1086，运行344×258；其他九源/运行与全部动画参数、布局不变，11GUID及完整Mip保持。所有证据为Edit Mode生产Controller采样，尚无真实箭飞行、融合、虚影或死亡实机验收。[原武装整套提示词](../../../../ArtSources/Animations/FrameBakeSources/grizzik-ranger-revision-20261111/prompts.json)和[宽风6次单帧修订来源](../../../../ArtSources/Animations/FrameBakeSources/grizzik-ranger-wind-20261112/generation-index.json)可追溯；四个替代稿包含触边和染色问题，仅当前两中性白风采用。

格里兹克双项“战＋魔”的食人魔战士已有[10张独立完整源图](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_OgreSwordsman/)，外观键为`Goblin_GrizzikFusion_OgreSwordsman`，为已绑定正式玩法的外观。普通食人魔提供绿皮、秃头尖耳、两根下獠牙、宽胸腹和粗壮短腿/裸足；原游戏黄皮狼牙棒食人魔战士提供粗铁和皮革风格，其现有身份及资源保持。新套穿补缀棕色无袖皮衣、胸前两木扣、每肩两层无刺铆铁片、绳腰带/方铁扣、破边皮裙与棕短裤，皮腕各有一道铁箍，踝部浅皮带包缠、脚掌保持裸绿。双手握一把厚宽浅弧单刃大刀，角尖、短直铁护手、棕缠直柄和扁铁柄首完整，柄上两拳分开且中间只露小段缠柄；初稿过长空握柄已缩短。围巾与带一个小孔的无条纹腰布采用可被现有源色板识别的蓝色，随玩家色变化，皮肤、皮衣和铁甲保持。

食人魔战士双普通/疲劳待机、双低步移动、上挑/下劈与轻重受击齐全。疲劳俯身屈膝、双手低握刀在腿前，以抬头和张闭嘴区别呼吸，无呼气白雾；[移动双向](../../../media/art/grizzik-ogre-swordsman-20261111/Goblin_GrizzikFusion_OgreSwordsman_Movement-native-frames.png)各0.6秒，实际A近腿后/远腿前，B近侧大腿跨到前方、遮挡远腿，脚与膝保持低位。[近战双向](../../../media/art/grizzik-downstroke-structure-20261112/OgreSwordsman-attacks-blue.png)先沿低→高上挑、尖前上，再沿高→低下劈、尖前下，上挑白芯极淡冰青宽带、下劈中性白宽带分别沿轨迹收向当前刀尖；[当前下劈红蓝双向](../../../media/art/grizzik-ogre-grip-repair-20261112/formal-attack02.png)已保留用户图2认可的前手掌侧/拇指及相对握法，并将直柄贯穿两拳，护手与刀根连接平顺；[正式握点细节](../../../media/art/grizzik-ogre-grip-repair-20261112/formal-grip-detail.png)可见两手腕向自然。新稿完整源1536×1024、运行936×624/10Mip，原GUID与全部配准参数保留，其余九图不变；新旧足缘均第990行。[同尺度身体复核](../../../media/art/grizzik-ogre-grip-repair-20261112/same-scale-ogres.png)及全十姿态红蓝左右已查，见[正式修复报告](../../../Temp/2026-11-12-Grizzik-OgreGrip-Import-Report.md)；非攻击没有风痕。轻受击小幅后仰，重受击明显后仰屈膝并张嘴，两手不丢刀，死亡沿重受击配置复用。初期灰蓝布染色不完整，已逐帧改源色；改色产生的两攻击实际底雾、上挑偏黄/偏亮和白色孔内均分别修订。

食人魔战士[同类待机/染色](../../../media/art/grizzik-ogre-swordsman-20261111/ogre-idle-comparison.png)依次普通食人魔、原黄皮披甲食人魔战士、新大刀食人魔，上蓝下红。主体按普通食人魔头顶/胸肩和支撑脚登记，排除大刀、肩甲突出、风痕与留白；新A头部独立区域顶53至支撑足1062、含端点1010源像素，对应约102.22地图单位，2×2实际足底−43.55651。矩形画布补偿最长边；双疲劳局部体量0.92、上挑1.18，其余1，按头胸/四肢核对并保留俯身/屈膝，不按总alpha归一。[疲劳/待机](../../../media/art/grizzik-ogre-swordsman-20261111/body-reference-00.png)、[重轻受击](../../../media/art/grizzik-ogre-swordsman-20261111/body-reference-08.png)上下为普通同类/新动作，均为固定240视口的等大原生单元，横线是通用单格−19参考线，并非2×2足底。完整源为1448×1086、1482×1062及8张1536×1024，运行长边860～1104；初导GUID、完整Mip及透明画布保持。[全姿态红蓝镜像](../../../media/art/grizzik-downstroke-structure-20261112/OgreSwordsman-all-poses.png)当前40新色向和双攻击8高精度原时钟色向已查看，其他八张非攻击图源/运行字节保持；均为EditMode生产Controller证据，未验真实融合、战斗、虚影或死亡实机表现。[27次单帧绘制/编辑历史](../../../../ArtSources/Animations/FrameBakeSources/grizzik-ogre-swordsman-20261111/prompts.json)与[最新刀柄/握手单图修订](../../../../ArtSources/Animations/FrameBakeSources/grizzik-downstroke-structure-20261112/prompts.json)可追溯；[当前同尺度对照](../../../media/art/grizzik-downstroke-structure-20261112/same-scale-ogre-comparison.png)上中下为普通食人魔、大刀食人魔、快乐食人魔。

2026-11-13持械终检：十帧完整握点与80当前正式红蓝/左右/远近样本已复核，直柄、认可掌侧手型与上下挥风保持。下劈旧足底配准单独上移0.303619385地图单位，仅PrimaryAttack第二帧Offset.y改为−1.3024866580963135，Scale/横向及所有图像字节保持；此前“全部配准参数保留”仅指当时图片导入，当前以本次修正为准。[当前双攻击](../../../media/art/grizzik-ogre-grips-20261113/OgreSwordsman-low-5.png)、[同尺度主体](../../../media/art/grizzik-ogre-grips-20261113/high-body-comparison.png)、[31帧审计报告](../../../Temp/2026-11-13-Grizzik-OgreGrip-FinalReview-Report.md)。

格里兹克双项“猪＋魔”的快乐的食人魔已有[10张独立完整源图](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_HappyOgre/)，外观键为`Goblin_GrizzikFusion_HappyOgre`，为已绑定正式玩法的外观。成年橄榄绿皮、秃头尖耳、两根下獠牙、宽胸腹与粗壮短腿/裸足保持，眉眼嘴角平和。补缀棕皮短袖衣配两枚木搭扣、浅棕毛领与软皮肩片、绳腰带/方铁扣、破边皮裙与棕短裤、皮腕带与浅踝带；没有铁肩甲或坐骑。固定一侧单手正握短骨柄，拇指与食指靠肉端、小指靠骨尾，另一手自然配合。大块熟肉完整未食用，肉块长轴与骨柄同轴、无折角或折垂，肉切面中央骨环与两道纵向烤纹保持；骨柄只容纳单拳。蓝围巾与单孔无条纹腰布随玩家色变化，绿皮、棕皮毛领、肉棒和白色风带保持原色。

快乐的食人魔[双普通待机](../../../media/art/grizzik-happy-ogre-pose-wind-20261112/Goblin_GrizzikFusion_HappyOgre_Idle-native-frames.png)屈肘自然将肉棒握在胸前，肘部贴近身体、手腕自然，不刻意横持；双帧保持站距并变化头胸与眼口。[双疲劳](../../../media/art/grizzik-happy-ogre-pose-wind-20261112/Goblin_GrizzikFusion_HappyOgre_Fatigue-native-frames.png)俯身屈膝、空手扶自己的大腿，正手持棒降至胸腹前自然前斜，以头胸起伏与张闭嘴表现喘息。[双移动](../../../media/art/grizzik-happy-ogre-pose-wind-20261112/Goblin_GrizzikFusion_HappyOgre_Movement-native-frames.png)各0.6秒，A近腿后/远腿前，B近侧大腿跨到前方并遮挡远腿，空手前后摆，持棒保持胸前正握、随行动自然前斜。[双近战](../../../media/art/grizzik-downstroke-structure-20261112/HappyOgre-attacks-blue.png)分别低→高上挥、高→低下砸；下砸以左手掌侧斜向可见的正常握法，四指从柄下卷握，拇指弯曲对压骨柄与食指、虎口闭合，骨尾从小指侧露出；腕和前臂一起自然旋转，见[握点放大](../../../media/art/grizzik-downstroke-structure-20261112/HappyOgre-grip.png)与[红色阵营攻击](../../../media/art/grizzik-downstroke-structure-20261112/HappyOgre-attacks-red.png)。整件肉棒与骨柄一起转向，上挥白芯极淡冰青边、下砸中性白的宽弧带沿棒头轨迹收束当前端部，参照已有普通食人魔风痕；其他姿态没有风痕。[轻受击](../../../media/art/grizzik-happy-ogre-pose-wind-20261112/Goblin_GrizzikFusion_HappyOgre_HitReaction_Light-native-frames.png)小幅后仰、空手抬掌防护，[重受击](../../../media/art/grizzik-happy-ogre-pose-wind-20261112/Goblin_GrizzikFusion_HappyOgre_HitReaction_Heavy-native-frames.png)明显后仰屈膝、空手外展，肉棒仍正手握牢并随身体自然斜持，死亡复用重受击。

快乐的食人魔[同类待机/染色](../../../media/art/grizzik-happy-ogre-pose-wind-20261112/ogre-idle-comparison.png)依次普通食人魔、原黄皮披甲食人魔战士和新肉棒食人魔，上蓝下红。[疲劳/待机](../../../media/art/grizzik-happy-ogre-pose-wind-20261112/body-reference-00.png)、[重轻受击](../../../media/art/grizzik-happy-ogre-pose-wind-20261112/body-reference-08.png)上排普通同类、下排新动作，固定240视口、等大原生单元；横线为通用单格−19参考线，并非2×2足底。A头部独立区域顶25至实际支撑足991、含端点967源像素，对应约102.22地图单位，实际2×2足底−43.55651。全套同一源像素倍率、Frame.Scale=1，保留自然俯身/屈膝与抬头，不按肉棒、风痕或各帧总alpha归一。完整源均1536×1024，运行均976×651，按地图Maximum6导出并保留透明画布、原GUID及完整Mip。[全姿态红蓝镜像](../../../media/art/grizzik-downstroke-structure-20261112/HappyOgre-all-poses.png)本次40新色向和双攻击8张高精度红蓝原时钟帧已查看，其他九帧与配置保持，仅为EditMode生产Controller证据，未验真实融合、战斗、跨格虚影与死亡实机表现。[本次20次内置单帧绘制/编辑及采用状态](../../../../ArtSources/Animations/FrameBakeSources/grizzik-happy-ogre-pose-wind-20261112/prompts.json)保留前轮10采用/10替代历史；当前下砸手型经用户再次复核重画，见[最新两单位下击结构修订及采用hash](../../../../ArtSources/Animations/FrameBakeSources/grizzik-downstroke-structure-20261112/prompts.json)。强行横持、同相位移动与反手下砸旧稿均为历史；正式asset为参数事实源。

格里兹克“矛＋魔”的食人魔矛手已有[10张完整独立源图](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_OgreSpearman/)，外观键为`Goblin_GrizzikFusion_OgreSpearman`，已绑定正式玩法。绿皮秃头、尖耳两下獠牙、宽胸腹粗壮短腿裸足，补缀棕皮短袖/软肩皮与浅毛领、四块粗铁胸片2×2/四外角铆钉/两中央X带、绳腰带方扣、破边皮裙棕裤、腕部各一铁带及浅踝带保持。蓝围巾和单孔腰布随玩家色变化。粗直铁长矛配宽叶形钢头、中脊/短套筒、中央棕皮握区和铁尾鐏，前后杆、握点、矛头沿同一直轴；无盾、头盔或坐骑。

食人魔矛手[双待机](../../../media/art/grizzik-ogre-spearman-20261112/Goblin_GrizzikFusion_OgreSpearman_Idle-native-frames.png)沉稳站立、单手撑矛于身侧，保持站距，头胸眼口微变；[双疲劳](../../../media/art/grizzik-ogre-spearman-20261112/Goblin_GrizzikFusion_OgreSpearman_Fatigue-native-frames.png)俯身屈膝、空手扶腿、另一手撑矛，张闭嘴喘息。[双移动](../../../media/art/grizzik-ogre-spearman-20261112/Goblin_GrizzikFusion_OgreSpearman_Movement-native-frames.png)双手低胸前斜携，A近腿后/远腿前，B近腿前跨并遮挡后腿，各0.6秒，完整杆/叶头/尾鐏保留。[双近战](../../../media/art/grizzik-ogre-spearman-20261112/Goblin_GrizzikFusion_OgreSpearman_PrimaryAttack-native-frames.png)分别双手前刺与低→高上挑：前刺压低跨步，矛尖前方短厚楔风；上挑较直立、矛尖前上，宽弧风沿尖端下→上轨迹收束。风带白芯极淡冰青边，红蓝阵营不误染；非攻击无风。[轻受击](../../../media/art/grizzik-ogre-spearman-20261112/Goblin_GrizzikFusion_OgreSpearman_HitReaction_Light-native-frames.png)小幅后仰、双手保留斜持，[重受击](../../../media/art/grizzik-ogre-spearman-20261112/Goblin_GrizzikFusion_OgreSpearman_HitReaction_Heavy-native-frames.png)明显后仰屈膝并降低枪杆角度，死亡复用重受击。

食人魔矛手[同类待机/红蓝对照](../../../media/art/grizzik-ogre-spearman-20261112/ogre-idle-comparison.png)为普通食人魔、原黄皮披甲食人魔战士、新矛手；[疲劳/待机](../../../media/art/grizzik-ogre-spearman-20261112/body-reference-00.png)、[移动/近战](../../../media/art/grizzik-ogre-spearman-20261112/body-reference-04.png)、[重轻受击](../../../media/art/grizzik-ogre-spearman-20261112/body-reference-08.png)固定320视口与统一锚点。A头顶758至支撑足1725、含端点968源像素，对应主体约102.219地图单位及实际2×2足底−43.55651，排除长矛和风痕；通用横线−19并非本单位足底。MapSize187.33101/MapOffset(4.06553,44.93469)，按画布尺寸保留同源像素倍率，疲劳B与重受击分别作1.05/1.10局部体量校正，保留自然俯身/屈膝而非每帧高度归一。运行图按Maximum6从完整源生成，保留原Alpha、初导GUID及完整Mip。[全姿态红蓝镜像](../../../media/art/grizzik-ogre-spearman-20261112/ogre-spearman-all-poses.png)40色向、6组20高精度原时钟帧和同类对应动作已查看，属于EditMode生产Controller验证，未验真实融合、战斗、跨格虚影与死亡实机。[19次内置单帧绘制/编辑记录](../../../../ArtSources/Animations/FrameBakeSources/grizzik-ogre-spearman-20261112/prompts.json)为10采用/9替代，正式asset为参数唯一事实源，制作描述仅作溯源。

梨花枪手已有[十张完整原图](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_FireLancer/)及六份正式动画和布局，外观键Goblin_GrizzikFusion_FireLancer，为已绑定正式玩法的预备外观；本项EditMode美术复核通过。橄榄绿皮、尖耳下獠牙与裸足，圆顶铆铁盔、每侧两层肩片与双胸片/两X带、补缀赭色短袖衣、棕裤护胫和烟熏皮围裙延续重装哥布林的粗铁皮布风格。粗直木杆与钢叶枪尖根下侧以双铁箍固定烟熏棕火药筒，封闭后端和引信完整。九张旧口沿已修正，当前十姿态枪口均沿筒轴朝枪尖一侧，以侧视窄口沿显示，不再是正对观众的大圆洞。

普通/疲劳双待机已分别进入正式动画，普通脚位稳定/头胸眼口微变，疲劳俯身低握近水平枪、张闭嘴喘息。移动A近腿后/远腿前，B近大腿跨前遮挡远腿，两帧各0.6秒；骨盆方扣的既有横向配准修复保持，九图修订后再次核对，未重新出现腰部横跳。PrimaryAttack沿既有动作表现Task单次选择水平前刺或低→高上挑完整单帧：[两攻击红蓝镜像](../../../media/art/grizzik-fire-lancer-repair-20261112/high-poses-5.png)的短厚中性白楔向前、上挑宽白弧由低向高收当前钢尖，无投射物。重受击重新画足头部、胸肩和上臂局部体量，[左待机/中旧重受击/右新重受击](../../../media/art/grizzik-fire-lancer-repair-20261112/heavy-before-after.png)保留后仰、屈膝、骨盆和支撑脚；没有整体加大Scale。[待机/轻重受击头胸](../../../media/art/grizzik-fire-lancer-repair-20261112/head-chest-scale.png)复核同套比例。非攻击无风，死亡仍沿共享重受击配置，尚未验证真实召唤或死亡演出。

完整原图均1536×1024，总17,548,086 PNG字节；运行均448×299、RGBA32、完整9级Mip、不可读，总1,258,259 PNG字节，经现有公开Maximum6导出/索引校验，十GUID保持。主体基准约48.42地图单位，布局MapSize74.37312/MapOffset(7.76361,5.11316)与全部Scale/Offset保持；不计长枪、火药筒、白风和留白。九新源支撑足缘较原稿最多差1源像素，约0.04842地图单位，常规2.4尺度不足半像素；保留真实换腿、俯身与屈膝，不按全alpha框定高。[同尺度小子/重装哥布林/萨满与新兵](../../../media/art/grizzik-fire-lancer-repair-20261112/high-same-scale-goblins.png)为固定180视口及统一倍率，武器允许超出身体比较裁口。

当前[蓝色全姿态](../../../media/art/grizzik-fire-lancer-repair-20261112/all-poses-blue.png)与[红色全姿态](../../../media/art/grizzik-fire-lancer-repair-20261112/all-poses-red.png)来自正式Controller固定180视口，十姿态×红蓝×左右×2.4/6共80样本全部实际查看；肤色、衣甲、关节、握持、脚底、枪口与风向通过本轮复核。另生成24同类待机样本，其中六个用于实际同尺度A比较，不将其余未查看输出计入通过。八张首稿因非零Alpha底雾被拒用，经内置背景提取后最终新源背景采样均0、边缘最大Alpha0～1，正式叠底无可见雾光。[17次单帧输出/9采用/8底雾替代索引](../../../../ArtSources/Animations/FrameBakeSources/grizzik-fire-lancer-repair-20261112/generation-index.json)保留实际请求、输入快照与完整输出，另复用既有待机A。全部1272动画字段、完整表现配置与待机A源/运行保持，十图资源校验0问题，仅九manifest条目改变。见[正式修复报告](../../../Temp/2026-11-12-Grizzik-FireLancer-Repair-Report.md)；本项为EditMode美术验证，未扩大为真实融合、战斗、跨格虚影或死亡生命周期完成。

### 巨弓射手与食人魔猎手的平射

战斗和网页工作台共用三张插地贴图。巨弓射手使用浅羽粗木箭，食人魔猎手使用带浅色羽片、深棕木杆和灰铁尖的细箭，食人魔巨弩兵使用木杆铁尖弩矛。贴图按对应攻击帧的箭长配准，箭尾无风迹。落点沿射击方向偏入目标格的一侧，尖端由水平裁切表现入地。

两者平伸弓手，弓身竖起，拉弦手贴在脸侧。两张平射帧均画出水平搭箭，箭尾扣在 V 形弦的交点，箭杆跨过弓握。放箭时在命中格显示独立的插地箭。 [巨弓射手](../../../media/art/grizzik-ogre-nocked-shot-20261123/ogre-archer.png) · [食人魔猎手](../../../media/art/grizzik-ogre-nocked-shot-20261123/ogre-hunter.png)

### 格里兹克召唤单位的阵营画风对照

格里兹克的持弓、持弩与近战召唤外观使用哑光皮布与暗部成块的铁甲。巨弓和弩矛近战的短痕收束在矛尖附近，重型锚的近战风痕分别沿前扫和下砸的路径。旗本武士的两道冷白长弧沿太刀尖的原轨迹，游骑兵在上挑和下劈时仍由另一手控制缰绳。[攻击原稿对照](../../../media/art/unit-redraw-20261211/grizzik-archers-raiders-compare.jpg) · [正式队色采样](../../../media/art/unit-redraw-20261211/grizzik-archers-raiders-attack-trails.jpg)

合成召唤单位的皮革、灰钢与野猪鬃毛用克制的棕灰明暗分层，蓝色围巾与腰布承担队色。短刺风痕沿箭尖或枪尖收束。下挥时，步兵长矛用宽弧表现由高到低的扫动，骑乘长戟用窄长弧收至戟尖。喷焰贴着武器的原出口，射击帧的火星收在箭尖。[攻击姿态前后对照](../../../media/art/unit-redraw-20261211/grizzik-forest-siege-compare.jpg) · [红青队色采样](../../../media/art/unit-redraw-20261211/grizzik-forest-siege-attack-trails.jpg)

屠夫、野猪王骑兵、火箭食人魔、食人魔掷弹手、食人魔猎手和掷弹猎手沿用可招募食人魔与重装野猪骑兵的宽明暗块、清晰暗色描边和哑光皮布铁件。战火游侠的背身远程姿态使用与该单位其他帧一致的腰背和腿部明暗分层。下文的早期对照图记录相应日期的版本。 [画风前后对照](../../../media/art/grizzik-style-redraw-20261123/before-after.png)

- 屠夫的12张当前姿态。围裙和衬衣用大块布褶，挂肉用少量粗白纹，菜刀以宽灰色面表现哑光钢铁。 [红蓝双向动作](../../../media/art/unit-redraw-20261213/armored-ogre.png)
- 野猪王骑兵的骑手和坐骑甲片使用宽钢面与简洁的铆钉线，猪王外毛以大块鬃毛和棕色分面表现。双待机沿用同一坐骑躯干、低位支撑蹄和骑手头身比。 [红蓝双向动作](../../../media/art/unit-redraw-20261213/boar-king-cavalry.png)
- 火箭食人魔的筒身使用大块深灰与少量亮边。远程姿态延续待机的筒身长度、粗筒口和双手握点，放平炮口，保留背部红尖火箭的完整轮廓。[当前远程帧](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_RocketOgre/Crown_GOB_GrizzikFusion_RocketOgre_Ranged_01.png)
- 食人魔掷弹手的14张当前姿态。肩毛归并为较大的毛簇，胸甲与弹壳用哑光大色面，绿手投掷和远侧熏黑手明确可辨。 [红蓝双向动作](../../../media/art/unit-redraw-20261213/ogre-bomber.png)
- 战火游侠的1张当前姿态。远程背身姿态的皮甲背片、裤腿和短裙使用与其他动作一致的明暗分层。 [图片](../../../media/art/grizzik-style-redraw-20261123/WarfireRanger.png)
- 食人魔猎手的十四张主体姿态。肩上搭有厚长猪肉，肥脂边和肉纹沿切面延续，衣领的浅色毛簇和猪肉各有独立轮廓。红、青两个玩家色均只改变染色衣饰，出场把箭收在背后箭袋。[正式原图](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_OgreHunter/)
- 掷弹猎手有 13 张独立姿态。厚切肉条的红色肌理和浅色脂肪纹延伸到切面，与领口的浅色毛簇分开。领巾与腰布随队伍换色，肉条保留原色。双手托住的深灰圆球用连续的弧面明暗表现。 [红蓝双向动作](../../../media/art/unit-redraw-20261213/grenadier-hunter.png)

五种远程候选均以原弹体和出手点在网页复核，左右按既有规则镜像。 [远程离手瞬间](../../../media/art/grizzik-style-redraw-20261123/projectile-release.png)

普通和疲劳待机各自以首帧的头身、支撑脚或蹄底和装备尺度配准，交替帧以视线、握持和呼吸表达变化。游骑兵的过步帧沿前后接地帧的坐骑体量绘制，支撑蹄落在同一基线。

### 爆裂拳手与神机侍卫

爆裂拳手（战＋爆＋魔）是双格食人魔。黑铁单口炮管从前手手腕开始，前臂外露，手指完全藏在筒内。肤色、轮廓和材质明暗参考可招募食人魔，使用偏暖的橄榄绿和较大的哑光色块。两个攻击候选为水平前喷和屈身朝地喷射，前者拉长火焰，后者使火焰贴地扇开。 [阵营画风对照](../../../media/art/grizzik-blastfist-wrist-20261123/recruit-style-comparison.png) · [本单位全帧](../../../media/art/grizzik-blastfist-wrist-20261123/all-frames.png) [攻击姿态](../../../media/art/grizzik-blastfist-wrist-20261123/attacks.png) · [正式原图](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_BlastFist/)

神机侍卫（战＋矛＋爆）穿三层肩甲与系带胸甲，以双手持木杆十文字梨花枪，枪头由直刃和两侧横刃组成，枪头下方的黑铁火药管沿枪杆布置，侧视时管口只露一条窄边。平刺与斜上刺的短焰与火星沿管轴喷向枪尖。 [攻击姿态](../../../media/art/grizzik-cuff-shenji-20261123/shenji-guard-attacks.png) · [正式原图](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_BurstSamurai/)

每个外观有 12 张完整源图和 6 个正式动画，包含双待机、双疲劳、四相移动、轻重受击与双攻击候选。移动沿接触 A、过步 A、接触 B、过步 B 循环，每相 0.3 秒，死亡复用重受击。足底按支撑足配准，捶地保留屈身高度差。Unity 编辑模式采样与网页绘制均核对左右朝向。 [神机侍卫全帧](../../../media/art/grizzik-cuff-shenji-20261123/shenji-perspective.png) · [爆裂拳手本轮验收](../../../Archive/20261220-references/2026-11-23-BlastFist-Forearm-Flame-Report.md)

格里兹克双项“矛＋猪”的枪骑兵有[十三张完整独立原图](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_BoarLancer/)与七项正式动画，外观键为 `Goblin_GrizzikFusion_BoarLancer`。橄榄绿骑手穿补缀骑衣、三片窄叠胸甲、双层肩甲、棕裤护胫和蓝围巾腰布。暖棕野猪以明暗色块塑造深鬃、两大獠牙、皮鞍和分瓣蹄。骑手前倾跨坐，长枪从铁尾经腋下、握点到小叶尖共轴，另一手握缰。

枪骑兵的正式姿态包含双普通待机、双疲劳待机、四相换步、轻重受击、水平与斜上刺击以及召唤出场。死亡复用重受击。长枪、骑手与坐骑共用一张完整透明画布。[待机模型预览](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_GOB_GrizzikFusion_BoarLancer_Idle_A_Preview.png)由完整原图生成。

枪骑兵各姿态按骑手头部和实际支撑蹄配准。正式控制器以统一镜头和尺度核对七项动画的左右朝向，检查长枪留边、贴地位置和头部标记。

格里兹克双项“矛＋弓”的巡林客已有[十一张独立完整原图](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_ForestRanger/)、七正式预备动画与一布局，外观键`Goblin_GrizzikFusion_ForestRanger`，已绑定融合玩法。参照北境边防军的武装关系：常态双手持完整直杆长矛，猎弓斜背身后，上弓臂露肩后、下弓臂落向对侧腰后，中段由躯干遮挡并以背带承托；普通箭袋独立。橄榄绿哥布林穿补缀有袖浅棕毛领皮衣、层叠下摆、粗铁胸甲/双层近肩甲、棕裤护胫裸足与蓝围巾尖腰布，保留哥布林体型与材质。

巡林客[原色全姿态](../../../media/art/grizzik-forest-ranger-20261112/all-poses-blue.png)与[红色全姿态](../../../media/art/grizzik-forest-ranger-20261112/all-poses-red.png)含双普通、双疲劳、真实交替支撑的双移动及轻重受击，两步各0.6秒。[原色近战](../../../media/art/grizzik-forest-ranger-20261112/melee-blue.png)与[红色近战](../../../media/art/grizzik-forest-ranger-20261112/melee-red.png)上行为水平前刺，参照已上线帝国/共和国矛兵，以双侧中性白风包覆叶尖、后缘拖尾；下行为向下挥矛，宽白弧从上方旧轨迹落至当前右下矛尖，末端在下，已移除前刺风。[射箭双色镜像](../../../media/art/grizzik-forest-ranger-20261112/ranged-blue-red.png)暂背同一长矛，手持长弓射普通细箭，V弦汇于脸侧拉弦手/箭尾；没有发射长矛。死亡沿现有重受击复用。[十八次内置完整单姿态请求及采用记录](../../../../ArtSources/Animations/FrameBakeSources/grizzik-forest-ranger-held-spear-20261112/generation-index.json)含十一采用、七拒稿/替代；此前两版过时武装候选未导入。

巡林客[同类主体待机对照](../../../media/art/grizzik-forest-ranger-20261112/goblin-idle-comparison.png)依次小子、重装哥布林、新巡林客，上原色/下红色，固定镜头/统一尺度；该裁口仅比主体与足底，不量武器。MapSize66.41692/MapOffset(−0.48338,7.07855)，待机A不透明头顶120至足底1112、含端点993源像素，对应主体48地图单位。按头胸胯与腰扣核对局部体量，武器、箭羽和风痕均不计入大小；疲劳俯身与近战屈膝保留自然高度变化。其余帧补偿各完整画布差异，实际支撑足约−19至−19.055，换步腰扣X相齐。十一源长边1275～1683，运行长边328～508/完整9Mip，透明画布未裁；140同类低精度与44新兵高精度色向已全部查看，风痕修订后六变更板重新核对，其余34板像素hash保持。以上为EditMode生产Controller采样，真实融合、跨格虚影、箭飞行与死亡渐隐未实机验证。

格里兹克双项“弓＋猪”的骑射手已有[十一张独立完整原图](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_BoarArcher/)、七正式预备动画与一布局，外观键`Goblin_GrizzikFusion_BoarArcher`，已绑定融合玩法。骑手自然跨坐轻鞍、上身侧转持普通木弓与细箭；弓已按用户要求较首版加长约15%，不以缩小主体容纳武器。橄榄绿骑手保留两片胸甲/两木扣、各两片肩甲、补缀骑衣、棕裤护胫裸足与蓝围巾腰布；暖棕野猪保留深鬃尾、四腿分瓣蹄、两大獠牙、皮鞍与单宽腹带方扣。鞍后箭袋由两条带固定，三支备用箭尾可见；双手占用弓箭时，缰绳连续连接笼头并松搭鞍前。

骑射手[原色全姿态](../../../media/art/grizzik-boar-archer-20261112/all-poses-blue.png)与[红色全姿态](../../../media/art/grizzik-boar-archer-20261112/all-poses-red.png)含双普通/疲劳待机、真实近远腿交换支撑的双步及轻重受击，每步0.6秒。[原色近战](../../../media/art/grizzik-boar-archer-20261112/melee-blue.png)与[红色近战](../../../media/art/grizzik-boar-archer-20261112/melee-red.png)上行为野猪低头向右顶撞，短厚中性白楔尾留在后方、收当前牙尖；下行为抬头上挑，宽白弧从低位升至当前抬起牙尖。弓箭不承担挥刀动作，也不带风痕。[射箭双色镜像](../../../media/art/grizzik-boar-archer-20261112/ranged-blue-red.png)保留V弦与箭尾扣/指尖汇合，射普通细箭；沿用现有普通箭投射物配置。未另画死亡图，保留既有重受击复用。[内置单姿态请求与追溯](../../../../ArtSources/Animations/FrameBakeSources/grizzik-boar-archer-20261112/generation-index.json)有29成功输出、11正式采用和18替代；检查排版图不作为游戏帧图集。

骑射手[固定尺度待机对照](../../../media/art/grizzik-boar-archer-20261112/boar-idle-comparison.png)依次普通野猪骑兵、重装野猪骑兵、新骑射手，上原色/下红色；普通骑兵作主体尺度和蹄底参照，重装仅作衣甲风格参照。以鞍扣对齐横向、实际承重蹄底对齐纵向。挺直与前倾的姿势差异保留，弓箭、獠牙、鬃尾和风痕不计入身高。运行帧沿当前正式布局导入，弓尖不透明轮廓未触边；上挑图边界有最大14/255的低透明采样尾，完整弓尖已另行复核。140个同类低精度与44个新兵最高缩放色向样本、40检查板已全部查看。以上是EditMode生产Controller对正式运行图的采样，真实融合、跨格虚影、箭飞行与死亡渐隐未实机验证。

格里兹克双项“爆＋猪”的掷弹骑兵已有[十一张独立完整原图](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_BoarBomber/)、七正式预备动画与一布局，外观键`Goblin_GrizzikFusion_BoarBomber`，已绑定融合与投射玩法。橄榄绿骑手戴简易铆钉铁盔，三片窄胸甲/三木扣、各肩两片铁甲、补缀骑衣和棕裤护胫裸足，浅褐斜布带及蓝围巾腰布保持。近手掌托灰圆壳/短颈/未燃弯引信，远手握连续接笼头的缰绳；暖棕野猪保留深鬃尾、四腿分瓣蹄、两大獠牙、粗皮鞍和单腹带方扣，鞍后两个布袋分格各存一弹，由两短带连接鞍体。

掷弹骑兵[原色全姿态](../../../media/art/grizzik-boar-bomber-20261112/all-poses-blue.png)与[红色全姿态](../../../media/art/grizzik-boar-bomber-20261112/all-poses-red.png)包含双待机/双疲劳、真实交换近远腿与承重的双步、轻重受击、两近战及投掷，每步0.6秒，死亡复用重受击。[原色近战](../../../media/art/grizzik-boar-bomber-20261112/melee-blue.png)和[红色近战](../../../media/art/grizzik-boar-bomber-20261112/melee-red.png)上行为野猪低头向前顶撞，短厚白楔从脸颊后方收向当前牙尖；下行为抬头上挑，宽白弧从低位升至抬起的牙尖。骑手保持掌托圆弹，不以弹体敲击。[投掷双色镜像](../../../media/art/grizzik-boar-bomber-20261112/ranged-blue-red.png)前伸托弹手停在脱手前接触瞬间，另一手握缰，无剑风、烘焙弹道或烟火。[内置完整单姿态请求追溯](../../../../ArtSources/Animations/FrameBakeSources/grizzik-boar-bomber-20261112/generation-index.json)记录13成功输出/11正式采用/2问题替代，检查排版图不作为游戏图集。

掷弹骑兵[固定尺度待机对照](../../../media/art/grizzik-boar-bomber-20261112/boar-idle-comparison.png)依次普通野猪骑兵、重装野猪骑兵、新掷弹骑兵，上原色/下红色；普通骑兵作主体与蹄底参照，重装作衣甲风格参照。横向按鞍扣、纵向按实际支撑蹄底配准，保留俯身、后仰和抬头的自然高度变化。主体以盔体顶部至蹄底为度量，排除弹体、风痕和留白。运行帧按正式布局导入，不透明轮廓不触边。140同类低尺度与44最高缩放色向样本、40检查板已实际查看，使用EditMode生产Controller与正式运行图；真实融合、投掷物飞行、伤害及死亡渐隐未实机验证。

格里兹克双项“爆＋魔”的食人魔掷弹手已有[十四张独立完整原图](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_OgreBomber/)、七正式预备动画与一布局，外观键`Goblin_GrizzikFusion_OgreBomber`，已绑定融合与投射玩法。橄榄绿宽胸腹、粗臂短腿食人魔穿补缀棕皮短袖、浅毛领、两层铆钉铁胸片/两木X扣、层叠皮裙和棕裤；蓝围巾/尖腰布、绳腰带方扣、腕带各一道铁环、踝带裸足保持。近侧绿手把大灰铁球托在肩头，侧面可见短颈的一根粗未燃引信穿过指缝向外弯出；远侧手保留熏黑的深色。

食人魔掷弹手近侧手持球，出手后手腕顺势下压，远侧手维持平衡。移动时肩头的球体随重心移动，摆动腿提踵通过支撑腿。[红蓝双向动作](../../../media/art/unit-redraw-20261213/ogre-bomber.png)

食人魔掷弹手以头顶和承重脚底校准体量，圆球和引信不计入身高，保留登场、受击、提膝与前倾的高度变化。

巨型梨花枪手使用`Goblin_GrizzikFusion_GiantFireLancer`，当前十张独立完整源、十运行帧、六预备动画及一布局。成年绿皮宽胸腹/粗四肢食人魔，毛边补缀棕皮短袖、四片铆铁胸甲/双X系带、蓝围巾/单片腰布、方扣腰带、棕裤/腕箍/浅踝带和裸足保持；双手分握粗直长杆、宽外露叶尖，枪尖根部短粗双箍装药套筒与焦黑燃烧引线、亮芯火舌和自然金色火星整帧绘制，不采用长炮筒或远程发射器。[全部中性姿态](../../../media/art/grizzik-giant-fire-lancer-20261112/all-poses-neutral.png)、[蓝色姿态](../../../media/art/grizzik-giant-fire-lancer-20261112/all-poses-blue.png)及[红色姿态](../../../media/art/grizzik-giant-fire-lancer-20261112/all-poses-red.png)包含双普通、双疲劳、真实换脚双低步、双刺击和轻重受击。[基础六姿态](../../../media/art/grizzik-giant-fire-lancer-20261112/basic-blue.png)保持低脚与自然膝关节；[双近战](../../../media/art/grizzik-giant-fire-lancer-20261112/melee-blue.png)分别水平屈膝前刺和斜上前刺，短白风沿各自枪轴向后拖尾、收当前尖端；[轻重受击](../../../media/art/grizzik-giant-fire-lancer-20261112/hit-blue.png)后仰/屈膝程度可辨、双手不失握持。火药/火星和风痕分别可读，无独立远程动作。

巨型梨花枪手[同尺度食人魔对照](../../../media/art/grizzik-giant-fire-lancer-20261112/ogre-idle-comparison.png)采用实际普通食人魔/食人魔战士及预备持剑食人魔；排除枪、药筒、火星与风后A主体102.1178地图单位，与普通食人魔约102.1接近，保留重甲战士约109.7的差异。MapSize128.01994、MapOffset(13.975976,8.387535)，按完整画布相同物理高度保持每帧局部身体密度，保留自然俯身/屈膝；实际十帧支撑脚底均−43.55651，横锚取双足支撑中心，不按武器包围框居中。双步各.6秒，十源长边1374或1536，运行772×643/964×643、完整10Mip、Trilinear/Kaiser/−.5、不可读；全hash/OutputSourceHash/GUID/Complete、六Validate/Crown登记通过。[十二完成输出与十采用源溯源](../../../../ArtSources/Animations/FrameBakeSources/grizzik-triple-last-ten-20261112/giant-fire-lancer/generation-index.json)保留有实际雾光和风过淡两稿；均通过整帧重绘修正，无拼接。固定viewport280、中心(0,20)，3/1.2像素每地图单位的红蓝左右及中性/同类共124静态样本已逐张查看，常规尺寸火药火星和枪尖风可辨。当前仅EditMode预备美术，无Unit/Model/Attack/召唤绑定，跨格/终点虚影/伤害死亡尚未实机验证。

食人魔长棒手采用`Goblin_GrizzikFusion_OgreLongClub`。绿皮宽胸腹、补缀皮背心、简易铁护胸、蓝巾腰布及裸足保持同一造型。完整厚肉由带扣束在近肩。粗直木柄末端的棒头包两道铆铁箍和粗铁钉。[直刺](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_OgreLongClub/Crown_GOB_GrizzikFusion_OgreLongClub_Attack_01.png)前手握柄中段，后手握柄后段，双手沿同一棒轴平直前送。短白风贴着棒头一侧水平后掠。[下砸](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_OgreLongClub/Crown_GOB_GrizzikFusion_OgreLongClub_Attack_02.png)双手持棒并屈膝前压，弧风自高向低收在棒头。

食人魔长棒手的[待机 A](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_OgreLongClub/Crown_GOB_GrizzikFusion_OgreLongClub_Idle_A.png)与[待机 B](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_OgreLongClub/Crown_GOB_GrizzikFusion_OgreLongClub_Idle_B.png)分别保留两种斜持角度。尾帽、两侧握点、棒颈与棒头沿各自同一条直轴。双待机以头胸、体量和支撑脚配准，保留疲劳与挥击的自然俯身。[轻重受击](../../../media/art/unit-redraw-20261213/ogre-long-club.png)保留肩肉、绑带、双握点和衣甲。

爆破骑射手使用`Goblin_GrizzikFusion_ExplosiveMountedArcher`，使用四帧换步、独立射击帧及完整待机、疲劳、近战和受击姿态。成年橄榄绿哥布林、补缀赭棕皮猎衣/双短铁胸片/肩甲/蓝巾腰布保持，普通棕毛野猪仅配轻鞍、腹带方扣和笼头松缰；加宽箭袋由骑手背带高背肩后。大木长弓采用连续自然弧，未拉弓时单一直弦连两梢，长细硬箭尖后固定小药筒、焦黑燃烧引线及亮芯火舌/自然金火星，均随完整单位重绘。[全中性姿态](../../../media/art/grizzik-explosive-mounted-archer-20261112/all-poses-neutral.png)、[蓝色姿态](../../../media/art/grizzik-explosive-mounted-archer-20261112/all-poses-blue.png)与[红色姿态](../../../media/art/grizzik-explosive-mounted-archer-20261112/all-poses-red.png)覆盖双普通、双疲劳、真实近远前后腿交换的双低步、双细箭刺击、一拉弓及轻重受击。[基础六姿态](../../../media/art/grizzik-explosive-mounted-archer-20261112/basic-blue.png)保持完整大弓与自然疲态；[战斗姿态](../../../media/art/grizzik-explosive-mounted-archer-20261112/combat-blue.png)近战大弓斜背骑手肩腰，弦的上下可见段共线，另一手张开平衡，短白楔分别从左/左上收向当前水平/斜下箭尖；射击两段V弦汇合脸侧箭尾，箭杆在握柄上方，无剑风。[轻重受击](../../../media/art/grizzik-explosive-mounted-archer-20261112/hit-blue.png)回缩/后仰程度可辨，双手不丢武器。

爆破骑射手[固定尺度骑兵主体对照](../../../media/art/grizzik-explosive-mounted-archer-20261112/boar-body-comparison.png)使用实际普通野猪骑兵/重甲野猪骑兵和预备骑射手；对照裁图只比较主体，重甲参照剑尖超出诊断裁边。排除弓箭、箭袋外缘、燃烧和风痕后核对骑手和坐骑体型。两张横画布刺击保留各自画布补偿与俯身差异。运行图按当前布局与取样要求导出；十一hash/GUID/OutputSourceHash/Complete、七Validate/Crown登记与双步.6秒时钟通过。[十五完整输出/十一采用源追溯](../../../../ArtSources/Animations/FrameBakeSources/grizzik-triple-last-ten-20261112/explosive-mounted-archer/generation-index.json)保留短弓、步相不清、风在尖前与缺风四拒稿，均整帧修订，无拼接。正式Controller直接读取导入运行图，统一viewport160/中心(0,20)、6/2.4像素每地图单位的中性/两尺度红蓝左右及同类134静态样本全部查看，细箭/火药燃烧在小尺寸可辨。已绑定正式召唤单位与独立爆破箭投射物。

火箭食人魔使用稳定外观ID「Goblin_GrizzikFusion_RocketOgre」，当前十一独立完整筒式人物源/运行、七正式预备作者及原布局。完整封闭大铁筒有厚管口、深暗空膛、三道铁箍；双手握前后下把、吊带接筒身双吊点，背部同款红锥头/纸木身/铁环/木尾翼备用火箭由独立双扣带固定。成年宽胸腹绿皮、赭色短袖/双层铁肩甲、烟熏皮围裙、蓝巾腰布/裸足保持。双普通/双疲劳和相反承重双低步各.6秒保持；[近战参照蓝](../../../media/art/grizzik-rocket-ogre-combat-20261113/combat-high-blue.png)/[红](../../../media/art/grizzik-rocket-ogre-combat-20261113/combat-high-red.png)中A单足前上踢、风从后下收踢脚前缘下，B前压下踩、风从上左收低脚；双手始终保筒。射击时双脚踏实、轻屈膝并收肩，筒长及双握点与普通待机相近。平炮口空膛中心登记烟雾锚点，灰褐色烟随炮口后坐并向前上方扩散。击中时目标模型中心出现闪爆、火花和余烟。轻收肩与重后仰可辨，致死复用重受击配置。

火箭食人魔十一源均1536×1024，当前平炮口远程帧运行尺寸为944×629。此前同批次运行样本为940×627/完整10Mip/Trilinear/Kaiser/−.5/非可读未压缩，hash/GUID/Complete及22源运行外边最大Alpha5通过。普通A主体102.1178、共同q约.10160975/Scale1.21134067，十一实际足底−43.55651与腰横锚11.81528；屈膝俯身保留自然降低，不计武器定身高。126固定相机生产Controller样本覆盖中性/最高6与低1.2红蓝左右及实际同类，原76逐hash保持、新50在五战斗板直接查看。[实际同类蓝](../../../media/art/grizzik-rocket-ogre-tube-20261113/reference-high-blue.png)/[红](../../../media/art/grizzik-rocket-ogre-tube-20261113/reference-high-red.png)及[小尺寸蓝](../../../media/art/grizzik-rocket-ogre-combat-20261113/combat-low-blue.png)/[红](../../../media/art/grizzik-rocket-ogre-combat-20261113/combat-low-red.png)展示同类体型、阵营色及脚底基线。

独立火箭与正式投射行「Projectile_GOB_GrizzikFusion_Rocket」保持：红锥向前、纸木筒身/铁环/完整木尾翼/尾喷口和向后尾焰，源1774×887、运行600×300/完整10Mip/Trilinear/Kaiser/Bias0，显示长边100。射击正式离筒点(78.16645,23.91237)，当前[左右两尺度放置诊断](../../../media/art/grizzik-rocket-ogre-combat-20261113/projectile-placement.png)按正式点位和显示尺度叠放独立火箭，人工约11度轴向/向外25单位样本只作静态艺术核对，不是游戏飞行截图。新五内口斜向长轴约28.04～29.47，完整尾翼约25.54；这是2D透视检查。十一图/796²正式预览/原行和离筒点已齐，[五新输出提示词与追溯](../../../../ArtSources/Animations/FrameBakeSources/grizzik-triple-last-ten-20261112/rocket-ogre/tube-combat03/generation-index.json)和[本轮报告](../../../Temp/2026-11-13-Grizzik-RocketOgre-TubeCombat03-Report.md)记录当前状态。仍为EditMode美术预备，Unit/Model/Attack/召唤已正式登记，未验证真实飞行或伤害。

食人魔猎手的外观键为 `Goblin_GrizzikFusion_OgreHunter`。十四张独立原图覆盖双待机、双疲劳、四相移动、轻重受击、两次木棒近战、搭箭远射和召唤出场。厚长猪肉在肩头自然弯折，沿身体前后直垂，切面和脂肪边清晰。闲置木棒和箭袋由独立带具承托，带具避开猪肉。射击时箭尾扣在弓弦汇点，箭杆跨过弓握。出场时一手举拳、一手持弓，腰间无散箭。两种玩家色的八项主体动画均以正式控制器核对左右朝向。 [正式模型预览](../../../../Assets/Resources/Crown/Art/Units/Previews/Goblin_GrizzikFusion_OgreHunter_Preview.png)

猎手远程预备作者现引用普通箭行`Projectile_GOB_GrizzikFusion_OgreHunterArrow`，复用`Crown_FX_Arrow`，显示全画布长边144；原投射物行保持。共享箭源/运行均1254方图，源像素与GUID不变，规范导出补全原未完成manifest的OutputHash/字节/Complete。旧Importer上限512已修到2048，实际纹理1254×1254、完整11Mip/RGBA32、Kaiser/Trilinear/Bias0、非可读未压缩；144画布按最大6倍需求864有足够精度。共享箭本轮保持；当前射击姿态与离弓点只在静态配置范围验收，实际飞行尚未验收；当前没有普通箭24组件采样。[阶段报告](../../../Temp/2026-11-12-Grizzik-OgreHunter-Report.md)记录候选、撤回与保护边界。

掷弹猎手的外观键为 `Goblin_GrizzikFusion_GrenadierHunter`。13 张独立姿态共用双木扣猎衣、毛领、腰布和单侧皮包。厚切肉条从肩头垂下，投出后保留完整肉条与切面，双手顺势张开。[红蓝双向动作](../../../media/art/unit-redraw-20261213/grenadier-hunter.png) · [逐帧制作记录](../../../../ArtSources/Animations/FrameBakeSources/UnitFrameRedraw20261213/generation-index.json)

当前十套后十融合美术使用独立待机预览，从完整人物源渲染并以正式Preview倍率/偏移还原原地图身体尺度。前七套512～780像素预览及112原待机/预览对照保持：[七套概览](../../../media/art/grizzik-last-ten-previews-20261113/overview.png)、[猎手](../../../media/art/grizzik-last-ten-previews-20261113/ogrehunter-comparison.png)、[骑乘](../../../media/art/grizzik-last-ten-previews-20261113/forestcavalry-comparison.png)和[小尺寸](../../../media/art/grizzik-last-ten-previews-20261113/low-comparisons.png)。法外狂徒的全身预览由持梨花枪、背弓的正常待机生成。火箭食人魔另有796²预览、16待机/预览固定尺度对照，[蓝色](../../../media/art/grizzik-rocket-ogre-combat-20261113/preview-high-blue.png)/[红色](../../../media/art/grizzik-rocket-ogre-combat-20261113/preview-high-red.png)保持完整大筒、背火箭及色板2；足底差≤1渲染像素。巨弩兵另有936²完整预览，[蓝色对照](../../../media/art/grizzik-ogre-crossbow-projectile-20261113/preview-high-blue.png)/[红色对照](../../../media/art/grizzik-ogre-crossbow-projectile-20261113/preview-high-red.png)覆盖16高低红蓝左右样本，足底差0渲染像素。这些是EditMode静态验证，不代表真实移动终点虚影时序。

巨弩兵当前十一独立完整人物源/十一运行、七正式预备动画/Crown登记与原布局齐。[当前全姿态](../../../media/art/grizzik-ogre-crossbow-combat-20261113/overview.png)保持成年橄榄绿宽胸腹/厚四肢/裸足、毛领补缀棕衣/双X绳铁护胸与蓝围巾腰布。双近战取同一整矛双手水平或斜上刺出，短白风沿枪轴后拖，空木铁巨弩由人物肩带斜背，弦眼间单一直空弦可辨；射击肩托/前掌托弩、整矛沿槽与共点V弦，无剑风。轻收肩与重后仰受击保持武装，原双普通/双疲劳/真实换步不变。十一源1536×1024、运行948×632/完整10Mip、Scale1及原布局保持，实际支撑足底均−43.55651，俯身后仰保留自然主体高度。当前126有效Controller样本含原76逐hash保持与新50直接查看，[中性镜像](../../../media/art/grizzik-ogre-crossbow-combat-20261113/combat-neutral.png)、[小尺寸蓝](../../../media/art/grizzik-ogre-crossbow-combat-20261113/combat-low-blue.png)/[红](../../../media/art/grizzik-ogre-crossbow-combat-20261113/combat-low-red.png)展示持械、体型、色向与足线。射击作者引用正式行`Projectile_GOB_GrizzikFusion_OgreCrossbowSpear`，独立同款裸木杆/银钢宽叶头/短套筒/金属尾鐏长矛由完整2172×724源导出为768×256/10Mip、显示全画布长边128；沿原离弩点(74.91093,31.92633)显示。新[高尺度战斗](../../../media/art/grizzik-ogre-crossbow-projectile-20261113/combat-high-blue.png)、[低尺度](../../../media/art/grizzik-ogre-crossbow-projectile-20261113/combat-low-blue.png)、[同类](../../../media/art/grizzik-ogre-crossbow-projectile-20261113/reference-high-blue.png)已实际查看126当前样本；[四静态离弩放置](../../../media/art/grizzik-ogre-crossbow-projectile-20261113/projectile-placement.png)仅用于尺寸和方向诊断，不是实际飞行。原十一人物图/Scale1/配准不变，独立936²预览及七作者登记齐；[当前最终报告](../../../Temp/2026-11-13-Grizzik-OgreCrossbow-Projectile05-Report.md)保留制作来源、历史拒绝及验证边界。

爆破骑射手远程预备作者已引用独立正式行`Projectile_GOB_GrizzikFusion_ExplosiveMountedArcherArrow`，复用与其细杆、白羽、双绑带纸药筒及燃烧短引线一致的独立爆破箭原图。爆破箭大小沿正式投射物配置，离弓点随骑射模型配准；共享图从原始2172×724导出为208×69/8Mip/Trilinear/Kaiser/Bias0，满足本骑射手6倍显示需求，同时保留法外狂徒原Size27.65与所有人物帧。[两消费者高尺度](../../../media/art/grizzik-ogre-crossbow-projectile-20261113/mounted-arrow-high-blue.png)/[小尺寸](../../../media/art/grizzik-ogre-crossbow-projectile-20261113/mounted-arrow-low-blue.png)为正式运行人物图与独立箭的静态放置诊断，不是飞行或命中验证。普通共享箭1254²/11Mip保持原像素和GUID，公开完整导入入口补齐遗留未完成记录。七远程外观均有实际图与正式行，完整107人物帧/67作者/十独立预览已通过当前美术总核对；玩法已完成正式接入。

### 沙漠人形、骑乘与动物

移动采用四张独立姿态，在两张原支撑姿态之间各有一张过渡。步兵以低位过步交接重心，骆驼与披甲战马补出蹄步中段，蛇身横波与毒蝎足组依次推进，秃鹫在上下拍之间经过两张不同翼姿。地面单位沿各自待机支撑基线配准，秃鹫沿待机悬空高度配准。骆驼骑射手的腰间使用布腰封与袍褶，保留弓、箭袋、鞍包和近战手持弯刀。[沙漠游牧民双向移动对照](../../../media/desert-nomads-faction/movement-comparison.png) · [骆驼骑射手全姿态](../../../media/desert-nomads-faction/camel-archer-frames.png)

沙漠部队沿用右向全身构图和深色描边。蒙面步兵和骆驼骑乘使用手绘块面与哑光明暗，白布仅露眼睛，披布用平织边收口。轻骑的长吻、小眼和窄腿塑造成年单峰骆驼体型，重装护甲集中在胸颈的分段护片。两类远程仰射帧可见近镜侧的两段弓弦与箭尾相接。弯刀风痕沿用部落民下劈的浅象牙色、中段饱满和两端收尖，按战场显示比例协调粗细。步兵用上下两道短风痕表现前刺，用下坠长弧表现下劈，用侧向弧线表现横劈。部落民和古拉姆的下劈弯刃沿用各自待机的比例与刀弧。古拉姆的持刀手降至腰下，刀尖下探至前腿胫部。骆驼骑兵和重装骆驼骑兵的近战由短直风痕的前刺和下坠弧线的下劈组成。骆驼骑射手近战使用单张下劈姿态。沙漠弓箭手的箭筒沿近镜侧配准。待机、走动、疲劳和受击时，近镜侧的握点和持弓倾角随动作变化。弓把清楚可见，弓弦从握拳外侧直连两梢。前刺和下劈沿用待机的暖米白布料、低饱和靛蓝与哑光棕色皮木材质。反曲木弓斜跨近镜侧肩背，皮带扣住中部握把。箭筒位于可见的同一侧，筒身从肩背延伸至腰封下方。两张近战使用同款棕皮箭筒，筒口包边、圆底与单行缝线一致。衣料和箭筒遮住腰封布尾、腰间小袋和腰带扣。马穆鲁克的乘骑和步战形态共用冷灰钢甲、素面圆盾、棱头锤和暖白披布，战马保留分层钢甲。骑乘马穆鲁克在待机、移动和疲惫时于腰前斜持长柄棱头锤，锤头朝向前上方。前刺时两道浅象牙色剑风在锤头上方沿前送方向收尖。下挥的弧形风痕沿锤头下落轨迹收尖。钢甲、米白布、靛蓝腰封与罩布及皮木材质以待机外观为基准。毒蝎甲壳与眼镜王蛇鳞片使用自然土色、连贯的深色描边和成组明暗。部落民、古拉姆和下马马穆鲁克在盾击时前推各自的圆盾，浅象牙色细弧贴着盾牌外缘，战锤或弯刀收在身侧。下马马穆鲁克的下砸用长弧跟随锤头落到胫部附近，前刺用短直风痕表现长锤平送。钢甲、圆盾与暖白蓝边长披风沿用其待机造型。队伍色在腰带、鞍毯、鳞纹、背甲或短羽带上切换，白衣、铁甲与刀刃保留原有材质色。两色和镜像沿共用单位材质显示。[沙漠游牧民动作图](../../../desert-nomads-faction.md)

骑驼持杖的先知以白须、象牙色布袍、蓝紫衣饰和绿宝石杖统一各级轮廓。动作和待机预览采用部落民的蓝布染色，蓝紫头巾、外衣和鞍毯随队色变化。亚麻布使用柔和的哑光亮面，赭皮与驼毛保留暖色明暗，金边和杖头宝石保留本色。早期用围巾、水囊和铺卷区分，随后增加双旗垂幅、菱纹鞍毯和月牙杖，最高级用金冠、刺绣和驼颈护片。行走时四蹄小幅交替，杖尾靠近脚蹬。推击时双手分握横杖，下挥时近手握住斜杖，远手控缰。袖口与手背顺着前臂衔接，虎口两侧的杖杆沿同一直线延伸。攻击原画只画实体，Shader 在杖尾绘出短直风痕或向下收拢的浅金弧线。受击后仰时抓缰的手和持杖手分开，轻击保持四蹄落地，重击前腿抬起。金砂在杖头聚集，飞出时拖着细沙，命中时向外散开。治疗和主动技能共用伸掌姿态。

穆萨的施法光纹单独由 Shader 绘制。甘露赐福以青绿杖光起势，选中格上方浮现一株双叶嫩芽。橄榄绿叶片从同一处向两侧舒展，左低右高，浅色叶脉随叶面弯曲，叶面无露珠。叶心保持固定，边缘柔和晕开。青白色雾气在细茎下半段交叠流动，茎尾渐隐。叶缘与雾中的茎略有折射感，呈现海市蜃楼般的悬空效果，无泥土或地面投影。嫩芽淡去后，受疗者头顶同步凝出水珠，落地时各自泛起涟漪。涌泉的光纹向上升起，分甘的细光回到施法者。预知以暖金色杖光呼应脚下逆转的星盘，按受术者当前剪影生成两道逐渐收拢的残影。避祸加上盾形轮廓。前定论用金色眼纹标记保护，圣战施加疲劳时闪出金芒，封印的先知以青金色眼纹表现免伤。

### 狼人形态与器械

被投出的狼人蜷成近圆形的[灰度毛球](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/Werewolf_Trebuchet/Crown_Werewolf_FurBall.png)。狼吻贴近膝头，爪子收在胸前，亮色尾尖沿外缘向上卷起。背毛与尾巴的明暗差能让玩家看出旋转方向。毛球按狼形的毛色着色，保留深浅毛束，不叠加队色。落地时切换为各外观的全身单帧，毛色、布料和装备沿用各自待机造型。脚底先扬起一层薄尘，随后两股浅土色尘团夹着少量尘粒向外翻起，中心留出撑地手的位置。烟尘独立绘制，随落地姿态结束淡出。[农民](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/Werewolf_Farmer/farmer-wolf-toss-landing.png)屈膝以拳撑地，[猎人](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/Werewolf_Hunter/hunter-wolf-toss-landing.png)腾出一爪支地，[矛兵](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/Werewolf_SpearSergeant/spear-sergeant-wolf-toss-landing.png)则在膝前横握长矛。

牵引式投石机发射时，整根直木梁竖在铁轴后方，短臂落在两侧斜撑之间。两张单帧共用相同的车架轮廓和轮组位置，靠吊索的走势区分动作。[抛射石弹](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/Werewolf_Trebuchet/traction-trebuchet-assembled-stone.png)的小皮兜向前伸出，松开的绳头在上方扬起。[狼人投射](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/Werewolf_Trebuchet/traction-trebuchet-assembled-throw.png)的大皮兜向斜上方张开，绳尾在下方卷成弧形。

狼人阵营普通步兵以沙漠游牧民四种步兵的待机主体高度中位数为基准。脚底到头顶的高度计入贴头帽饰，排除羽毛、武器和风痕。人形与精良武器形态约为基准的 108%，狼形与摆摊形态约为 115%，脚底对齐同一支撑线。布莱克保留英雄体量，随行灰狼与独行时分离的灰狼保持相对比例。信鸽与恐蝠按飞行单位的躯干比较，投石机的运输与组装形态共用底盘比例。

追猎者的标枪沿出手帧的矛杆中心飞出。火枪军士的烟效和霰弹分别对齐直管枪口与喇叭枪口，铁匠火花从锤头接触砧面处迸出。厨师颠锅与抛送共用锅心，摊主投药从前伸的爪尖外侧出手。

狼人阵营近战用象牙白风痕表现发力方向。剑、矛前刺时，短线收向尖端。上挑和下劈时，弧光顺着剑尖的轨迹收窄，剑身保留独立轮廓。摊主前击时一手压柄、一手托杆，帚头伸过前脚。狼形厨师左爪抬至胸前，右手放平菜刀横劈，刃口朝里，浅弧沿着刀刃扫过的方向展开。换装火枪军士下劈时，火枪斜背，前腿承重，持剑臂随上身前倾向下压，腰侧露出空鞘口。挥爪时，三道长短错开的弧线分别收向爪尖。人形农夫前倾握锄，后手靠近柄尾，前手托在中点偏后处。下砸时肩背下压，上挑时锄刃翻向上方，弧形风痕与锄头之间留出空隙。狼形农夫横劈时，爪风在前臂下方横向展开。下劈时，近侧肩臂斜压至前膝外侧，远侧爪收在胸前，爪风沿陡弧向下收尖。市场摊主在药桌后伸爪仍有爪风，投药时手边和药瓶上都没有爪风。参见[狼形下劈](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/Werewolf_SwordSergeant/sword-sergeant-wolf-sweep-down.png)、[摆摊近战](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/Werewolf_MarketVendor/market-vendor-stall-primary-b.png)与[投药](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/Werewolf_MarketVendor/market-vendor-stall-potion.png)。

带同伴的猎人将持弓主体和犬科动物分别绘制，前景同伴与后方猎人使用共同接地线。人形与狼形共享各级衣甲、肩饰和猎弓的辨识特征。布带保留阵营蓝色，木弓、毛发、皮革及金属保留本色。灰狼离身后，地图模型使用同一套狼人动作的独行版本，独立灰狼使用单独配准的四足姿态。

布莱克的[分层校对页](../../../../ArtSources/Animations/FrameBakeSources/blake/Index.html)按等级对照本体与伙伴。各级以同形态待机 A 对照猎弓的长度、包角、缠线与材质分段。四个低位步相交替承重，弓随手腕转动，手指遮住握把。射击时两梢弯向拉弦侧，两段弓弦收在指间。

弓身近战只画下挥命中的一帧。布莱克在弓的后段分开双手，后手从上方正握，前手从下方反握。后肘提起，转肩下压，弓梢落向前脚外侧，浅色弧形风痕从上方收在弓梢。[猎犬与灰狼](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/Werewolf_Blake_Modules/)保持各自的随行落脚点。弓击时本体绘制在伙伴前面，伙伴继续呼吸。伙伴扑咬时，布莱克一手压低弓身，另一手抬至肩高，用食指或狼爪指向前方。人形和狼形每级各有一张[指挥原画](../../../../ArtSources/Animations/FrameBakeSources/blake/Layers/)，双脚与同级待机位置对齐。指挥姿势沿用同级待机弓长，人形保留两侧反曲，狼形为连续长弧。掌心对齐缠线握柄中央，护腕遮住后方弓弦。只有伙伴前移，残影只取扑咬轮廓。随行和独行共用相同位置、相同大小的狼人图层。

[猎手特效](../../../../Assets/Resources/Crown/Art/Effects/Blake/)沿用战场透明材质。淡金的哨箭波纹沿箭矢切线展开，银蓝破风痕区分巨弓重箭。标记用深色轮廓托住骨白和暗灰的獠牙。灰狼跃出时残影跟随当帧轮廓，着地时沙尘贴地散开。恢复用绿色亮点，避开大面积染色。

静态木制构装体以粗木柱、交叉支撑和亮边勾勒受力结构。高架岗楼用顶部月旗承担队色，底部石础保持同一落点。待机时仅旗面摆动，受击用木屑数量和横梁破损区分轻重。全身图保留透明轮廓，像素头像简化瓦片和木纹，参见[岗楼待机](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/Werewolf_Outpost/Crown_Werewolf_Outpost_IdleA.png)。

军士换装后保留人形的头盔或羽帽、衣甲和队色。阔剑的宽刃、长矛的菱形银刃和加长浅木杆、粗管猎枪的喇叭口在待机、行进和疲劳时都可辨认。持矛军士俯身扶膝时，普通和换装人形都把矛竖在身体外侧，矛杆只在握拳处被手指遮住。换装阔剑上挑和下劈的浅色弧光沿剑尖轨迹收细。铁匠举锤与敲下时始终俯视砧面，木墩、砧面、双脚与扶住锻件的手保持原位。金锤在军士身前向下转动，落点靠近胸甲下沿，回弹后淡出。两处锤面同时迸出橙金火星，火星错开飞出，拖尾随下落变细变暗。敲击瞬间，军士身上亮起白光柱。它沿用出生光柱的展开帧，从脚底等比例放大至原尺寸的两倍，覆盖头盔、肩甲和双脚。金锤与火星位于光柱前方。

月圆变身沿用单位当帧的外轮廓，白色剪影保持原朝向，轮廓逐渐收放，过渡到目标姿态的黑色剪影。深色毛束与少量银白亮毛从身体轮廓内升起，轮廓稳定后恢复原画色彩与队色。月落时先显示当前形态的疲劳姿态。月色收回时，狼人与恐蝠从当帧的疲劳剪影开始反向变化，轮廓稳定后显出原形的疲劳姿态。

狼人以细深色外描边和成组的手绘明暗表现常态与狼形。每种外观以第一张待机姿态为体型和材质参照，蓝布随战场队色变化，毛皮、皮革和金属保留各自的明暗层次。狼形修女用远侧手持杖，近侧的破袖随伸爪动作掠过胸前，遮住领巾中央的部分十字。厨师的领巾结与围裙随胸腰转动，市场摊主转身时腰间的药瓶随围裙偏向侧面，摆摊后以空桌待机 A 对齐木纹、桌钉和台面高度。投药时近侧爪压住桌角，远侧上臂从口鼻后方抬起，肘与眼睛齐高，手腕向前下扣。头巾向后飘，胸前皮背心的系带始终露出。桌上的红、绿、蓝药瓶独立显示，投出后原位留空。药水的加减号沿用瓶身的玻璃切面和深棕细描边。笔画两端略宽，亮面朝左上，加号交点有菱形切面。符号保持大小向上淡出。苹果与香蕉飞行时绕自身中心翻转，果梗与蕉尖随之转动，尾迹沿弹道弯曲。苹果命中以暖光过渡到青绿色光带和翻飞的叶片，香蕉命中以两侧错时上升的金弧和细长火星表现强化。持剑军士转背时露出后腰和尾根。白鸽与恐蝠在待机和移动时交替上举和下拍双翼。牵引式投石机以展开的长臂与收拢的底车区分组装和拆卸状态，两种形态的车轮在移动中均保留圆形木纹，抛射时车轮与底架保持原有尺度。待机、行走、攻击与轻重受击由独立透明姿态表现，单位详情全身预览采用待机姿态。主动和被动技能图标分别使用深蓝与浅蓝图集。

人形厨师的「上等佳肴」将收锅、沉腕、上挑、扬锅四张姿态编成两轮，共八帧。两次扬锅时烤肉都沿短弧线升起再落回锅中。第二次接住时，厨师屈肘将锅收回围裙前，目光落向锅中。短暂停稳后抬头伸臂，把锅口扬向友军。两脚始终落在原地，持柄手从腰前抬到肩上方，另一只手在下压时向后伸开。米白厨帽、蓝色队色领巾和围裙沿用待机的明暗分组。每轮前三张将带焦纹的烤肉画在锅中或锅沿，末张留空，把独立肉块接在上扬的铁锅口。

## 3. UI 资产风格

| UI 资产或资产组 | UI 风格分组 ID | 分组名称 | 适用界面或区域 |
| --- | --- | --- | --- |
| 兵种肖像、卡片前景、能力符号与属性表现 | UI-STYLE-001 | 深蓝黄铜 | 战场信息卡与生产 |

## 4. 图标规格

格里兹克41种合法组合已接入正式单位、攻击、模型和召唤目录。当前头像与投射核验见[当前透明头像总览](../../../media/art/transparent-unit-avatars/all-avatars-native.png)、[升级锁定预览](../../../media/art/grizzik-integration-20261116/upgrades-preview.png)及[正式飞行采样](../../../media/art/grizzik-integration-20261116/flight-sequence.png)，均为EditMode证据；未进入Play。[本次生成记录](../../../../ArtSources/General/GenerationRecords/grizzik-2026-11-16.json)与完整源图一同归档。

格里兹克当前合法召唤部队的普通头像以各自正常待机模型为身份参考，使用透明背景、粗像素、无五官、三头身全身像；骑乘主体保留完整骑手与坐骑，裸野猪仅画动物。单位AvatarKey引用独立透明版，按征募列表最大显示尺寸导出68方形；透明版以主体轮廓填充圆形安全区。游荡者及其融合单位用整块面巾、短衣与武器轮廓区分身份。野猪王骑兵、爆炸锤骑兵、梨花枪骑兵和爆破骑射手采用同样的简化比例。阵营色集中在围巾、腰布或罩袍，绿皮、叶盾、野猪与武器保留自身颜色。见[26 张头像的重绘与阵营色对照](../../../media/art/iron-crown-avatars/portrait-comparison.png)。主动召唤IconKey使用独立深蓝底像素图，游荡者系召唤图标等比填入方形安全区，保留装备和坐骑的完整边缘。运行图使用 Point、无压缩、无 Mip、Clamp、Single/FullRect。英雄原独立胸像保持。完整源在ArtSources/General/Originals/Crown/Art/Units/Avatars，运行图在同相对Resources目录。首版透明头像的逐张正式待机参照、完整源图与提示词见[独立生成记录](../../../../ArtSources/General/GenerationRecords/transparent-unit-avatars-2026-11-16.json)。



普通兵种的征募头像与地图主体分开：以当前普通待机帧核对身份，使用透明背景、约三头身、无五官、装备符号化的像素全身像；骑乘、飞行与器械保留各自整体轮廓。英雄同时具有以当前5级正常待机为参考的同风格简版和原手绘招募胸像，分别由单位表AvatarKey与英雄表PortraitKey配置。所有单位行均有关联简版头像，模型PortraitKey与各外形Idle预览独立；展示、圆框和精度共用[生产界面规格](../../UI/production/production.md)。[乔治的简版头像](../../../../Assets/Resources/Crown/Art/Units/Avatars/Crown_Avatar_Empire_George_Pixel_Transparent.png)以五级普通待机为参照，像素全身像保留翼盔、十字盾、骑枪和披甲白马。


召唤与类型升级符号沿UI-STYLE-001使用深海军蓝满底、中央器物或紧凑出现形体，钢铁、暖木、绿肤与米白分别成块，轮廓明确；不烘焙槽号、文字、数值、边框或锁。武器符号保留直柄/护手/刃轴、木杆/套筒/矛尖及弓梢直弦的连接，箭杆独立遮挡弓弦，不画无扣点V弦；兽面以头颌/獠牙与木棒区分，召唤环仅作为能力意象。格里兹克当前八图以类型共享和原溅射/防守不周复用构成美术预备，完整1254源保留，运行68/76方形；[技能条、升级卡及灰态原像素对照](../../../media/art/grizzik-ability-icons-20261113/native-ui-comparison.png)已按实际组件查看，已绑定召唤单位、模型与攻击。[提示词及采用源](../../../../ArtSources/General/Production/grizzik-ability-icons-20261113/generation-index.json)记录内置逐张生成与弓弦修正。

波耶铁骑的精良防护采用三把剑从不同方向刺向铁甲，坚韧采用数个漂浮绿色十字。图形紧凑、无文字，沿既有深色底与技能图标的明暗语言。

器械轰击图标以局部短粗炮口和简洁爆裂火光形成紧凑轮廓，省略炮架、车轮、炮手与其他附件，深海军蓝满底与暖棕木、锈铁分材质，沿UI-STYLE-001；不绘制额外边框或文字。

混沌能量球沿透明紫罗兰能量材质表现五个递增强度：低阶为平稳圆球和稀疏光丝，高阶增加明亮裂纹、外逸触须与非对称波动；注能使用独立绘制的单束紫色细线插入球体，祭司动作、细线与声音同起；光束压凹球顶，紫色尾迹绕球面两圈，球体沿覆盖前缘长成下一等级。五种形态各有8张独立绘制帧，每帧0.2秒、1.6秒循环；球内光丝与裂纹变化保持中心与基本尺度一致，最高阶保留外逸触须的不稳定轮廓。战场镜头移入后，球体原地压缩并回弹开裂。多股弧形液流从完整球面抽出，根部圆厚，尾端渐收进滴头。独立雨滴落在对应格心，水花与晕圈顺次扩开。低阶集中简洁，高阶增加裂纹、环纹和外逸能量，按强度保持清晰差异。固定球心与画布，透明安全区保留外逸能量；人物姿态不烘焙该效果。地图特效与人物姿态分开采样。范围冲击类技能图标采用深海军蓝满底、象牙色亮心、橙金放射冲击与少量暖灰碎石，粗深轮廓和简化明暗确保小尺寸识别。格里兹克的两种爆破共用[爆裂图标](../../../../Assets/Resources/Crown/Art/Skills/Crown_Skill_Explosion.png)，沿UI-STYLE-001且不烘焙外边框或文字；完整源图保留在ArtSources/General/Originals/Crown/Art/Skills/，运行图按技能条实际显示尺寸导入。半猛犸横扫使用独立的[长矛横扫图标](../../../../Assets/Resources/Crown/Art/Skills/Crown_Skill_MammothSweep.png)，上、下、右三个长矛动作帧使用各自完整源图，左侧复用右帧镜像。

## 5. 人物规格

艾略特强力攻击与北境强力一击共用金色蓄力放射光。金光在施放者身上展开并消散，随后播放对应的近战攻击帧，目标同刻出现红白交错的细冲击线。人物与特效分层，未重画或烘焙攻击姿态；两套光线分别为八张完整透明帧，保留留白与独立时间采样。形态参考[经典强力攻击动画展示](https://meowdb.com/msclassic/skills/warrior/power-strike)，播放时序以本项目配置为准。[正式Controller分段采样](../../../media/art/elliott-power-strike-20261118/native-sequence.png)为Edit Mode证据，非游戏截图。

地面单位共用棋盘柔边接触影，纵向对齐地图脚底基线。轮式器械的接触影覆盖前、后轮形成的地面范围，随车架转向。「单位帧预览」的「脚底标注」用青色线段连接接地跨度的左右端点，端点可分别贴合远、近轮缘或蹄底。白点单独显示支撑中心。画面中可见的鞋底、轮缘和支脚决定地面接触线，飞行姿态的脚底标注对准可见爪或蹄。

可转向单位按战斗朝向左右镜像，固定塔楼保留模型方向。投石车、大篷车和受影响的火枪/希腊火塔外观已将完整原图与全部正式姿态统一校正为朝右；颜色、透明边和脚底配准保留。当前原生红蓝配色对照见[投石车](../../../media/art/unit-native-orientation/empire-catapult.png)、[大篷车](../../../media/art/unit-native-orientation/republic-will-caravan.png)与[武装塔楼](../../../media/art/unit-native-orientation/republic-will-watchtower-musket01.png)。镜像预览用于核对左右朝向的主体、脚底和发射点配准。

英雄身份胸像与各级全身预览分别维护。格里兹克的[招募胸像](../../../../Assets/Resources/Crown/Art/Heroes/Grizzik/Crown_Grizzik_Portrait.png)保留一级形象的绿皮、长耳、獠牙、铁冠、砖红围巾与棕色无袖皮甲。胸像的共用视觉规格见[战斗界面美术](../../UI/battle/battle.md)。格里兹克的五级模型与该英雄身份关联，可在哥布林征募目录查看。

全身预览由完整普通A源经现有生产Controller生成，保留整件武器与身体比例，并以独立Preview字段保存裁口变换；裁口不改变地图主体布局。格里兹克英雄、基础及双项26外观现均有独立预览，512～1136方形，按正式裁口的最大地图显示需求保留完整Mip；预览名称继承源色板，英雄面部保护沿裁口换算，避免预览丢失衣料换色或把眼口染成队色。[英雄、长刀与肉棒的当前待机/虚影对照](../../../Temp/2026-11-13-Grizzik-PreviewCompletion-Report.md)覆盖红蓝、左右与两尺度，身体、武器及脚底一致；这些外观仍是无玩法绑定的EditMode美术。

地面人形的横向落点按双脚实际支撑中心登记，左右朝向围绕单元格中心镜像；整套姿态与移动终点虚影沿同一布局校正。剑盾维京、巨斧维京与正教牧师当前地图模型均已放大10%，按脚底基线重算偏移；全部32张运行帧从完整Originals按新显示需求重导出、导入，三张全身预览同步重建，原图、帧键、GUID与动作配置保持。当前完整姿态对照：[剑盾维京](../../../media/art/northern-scale-20261110/Northern_VikingWarrior-native-poses.png)、[巨斧维京](../../../media/art/northern-scale-20261110/Northern_VikingAxeman-native-poses.png)、[正教牧师](../../../media/art/northern-scale-20261110/Northern_OrthodoxPriest-native-poses.png)，采用固定镜头与生产Controller，覆盖普通及疲劳待机、移动、攻击、轻重受击、左右朝向和红蓝染色，牧师还含祷告姿态，均为Edit Mode预览。

红衣大剑人形按本级原版待机保持头胸腰胯与衣甲体量，移动的接触、过步及对侧支撑采用整个人物连续绘制。深色轮廓与克制的绘画明暗延续同类英雄画风，高等级银甲干净、红肩红膝清楚，四级保留开放盔和棕布大腿，五级为闭面盔、钢护颈及全腿板甲。屈膝、转肩与侧倾保留发力律动。

同级三维剑沿各帧握轴完整配准，柄刃共轴；短柄外观容纳相邻双手，德国双手大剑外观保留完整长柄、主护手及刃侧额外剑格，并添加黑色剑体外轮廓；人物原位手指遮挡剑柄，杆轴经过虎口，腕口连续。八向剑舞的正上朝远处、正下朝镜头、左右下以正面略偏侧，身体不以正直站立代替旋转发力。淡蓝白剑风从实际刃尖回溯挥击轨迹；左下及正下上挑在剑尖左侧向下回溯，右下上挑在右侧向下回溯。

深色长衣双持人形佩戴遮面面具，仅眼部露出；双刀反手握持，刀刃从小指侧出、柄尾在拇指侧。采用成年修长比例、适度半蹲和前后分置的双匕首；风衣延伸至靴口，以开衩保留迈步、转身与踢腿轮廓。衣料采用深描边与简洁明暗块，减少细碎写实纹理；蓝色腰带独立承担阵营染色，皮革与金属保持材质本色。姿态以同类人类步兵的身体高度和共同脚底基线对照，不以放大头部或压短四肢表达蹲姿。

轮式炮兵将操作者与炮管、木板及轮组绘制为完整主体。当前破旧轻型炮车使用草裙哥布林推车；操作者的普通、移动、发射与受击全部姿态使用与哥布林小子一致的草绿色皮肤、深橄榄绿阴影和简洁大块明暗，耳内为暖桃色，头像与全身预览同步配色。绳索绑缚短粗铁臼炮，补丁铁片与裂木交代磨损。圆管炮尾、炮身和炮口共用一条笔直中轴，口沿椭圆与管身透视一致；保留深灰带锈配色与圆管轮廓，参考投石车和弩车的绘画色块减少金属碎纹。车架不设扶手或长推杆，操作者俯身双掌直接抵木板后缘。单格紧凑构图让操作者贴近后轮并屈肘推车，双待机保持车架轮底，移动四张完整姿态表现换脚与过步，三轮轮辐同步推进；双手分别捂耳、轻缩肩和撤手重后仰区分发射与受击。每张姿态独立生成高分辨率完整原图，按正式布局及最高地图缩放需求导出，透明完整画布沿正式布局统一配准，致死复用重受击。[生产Controller同尺度全姿态对照](../../../media/art/goblin-mortar/repaint-2026-11-08/Goblin_GoblinMortar-native-poses.png)覆盖左右镜像与两种玩家色，原型为已实现的哥布林臼炮。

猎人、边防军和射击军保有清晰深色外轮廓，衣甲、手部和武器的体积明暗各随材质。剑盾与持斧维京各十张动作按狼人剑士的人形底稿重绘，蓝灰布、暖白毛皮、棕皮木与冷灰铁以成组明暗和局部轮廓线区分。剑盾维京使用完整直剑，持斧维京双手分握长柄巨斧，全身预览均取普通待机。

### 主体类型与配准

铁冠王召唤的非游荡者外观各有独立欢呼帧，保留待机的衣甲、配色和体型，并共用征召白光。持矛、持旗、爆炸武装与猎手的欢呼姿态按人物主体和支撑脚与双待机对齐。野猪用抬前蹄表现欢呼。含游荡者的外观沿用待机 A，六团烟雾的 Shader 锚点取主体实际支撑脚或蹄底。烟团错时冒出、向上和两侧扩散，单位在烟团中淡入。

双待机以身体及支撑位置对照配准，画布相同也需检查主体是否在另一张图中缩小；作者帧倍率与偏移补偿源图的构图差异，保留自然呼吸姿态。地面器械整体放大后保持轮底基线，飞行主体保持悬空锚点；主体可适度超过逻辑占地框，完整原图仍保留透明画布。严寒疆域伤害复用受击 shader 的透明轮廓叠层短暂闪蓝光，结束恢复原衣装与玩家色。

格里兹克的游荡者系地面主体按哥布林步兵和食人魔各自的战场尺度配准。双待机取头顶到实际支撑脚底，武器和道具轮廓不计入主体身高。移动、攻防和疲劳以同一布局为基础，保留屈膝、前倾和换步的高度差。食人魔刺客以叶掩护、空手出拳。忍者单手用环柄苦无迈步前刺或背身后刺，另一只手用于平衡，两种姿势的短风痕均与尖端同向。叶盾食人魔的芭蕉叶按待机装备比例绘制，叶柄跟随握持手，叶尖随角度和挥动产生弯垂。近战风痕沿拳面、棒头、矛尖与踢脚的轨迹收束。猎骑兵单手挥弯刀，另一手控缰。上挑时刀尖从身侧向前上方挑起，风痕沿低到高的弧线收束。下劈时骑手前倾，风痕由高处沿刀尖落下。战场奇兵的蒙面骑手持反曲弓，搭箭平射时离弓点对齐弓握把上方的箭杆。近战由野猪前冲或抬头挑撞，冲击风痕与獠牙运动方向一致。踢击姿势以落地腿承重，保持支撑脚底和原战场基线对齐。游荡者系普通弓手抬弓抛射，食人魔伏击者前手平举巨弓，后手在脸侧拉满弓弦，单箭平搭。

食人魔刺客在[近战蓄力](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_WandererOgreAssassin/Crown_GOB_GrizzikFusion_WandererOgreAssassin_Attack_01.png)时以远手举叶挡脸，近臂向后收拳。[出拳](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_WandererOgreAssassin/Crown_GOB_GrizzikFusion_WandererOgreAssassin_Attack_02.png)时侧身前伸，近臂遮住叶面，脚踝绑带始终在近腿。食人魔破坏者的[近战第二帧](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_WandererOgreBomber/Crown_GOB_GrizzikFusion_WandererOgreBomber_Attack_02.png)由远手在额前握住叶柄，带肩片的近臂向前下方挥拳，球体挂在腰侧。[主攻](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_WandererOgreBomber/Crown_GOB_GrizzikFusion_WandererOgreBomber_Ranged_01.png)时近手张开，远手仍举叶。

| 主体类型 | 共用比例与识别特征 | 配准与动作差异 |
| --- | --- | --- |
| 地面人形 | 按物种保持成年体型；小型哥布林头部相对躯干略大，以衣甲、头饰和武器区分职能；盾牌和长柄武器保持固定形制 | 以头部、躯干和站姿支撑区确定尺度，脚底沿共同地面基线；屈膝、前倾和跨步保留自然高度变化 |
| 地面骑乘 | 骑手与坐骑构成完整主体，骑手装备与坐骑体积保持跨动作一致 | 以骑手头部、马身和蹄底配准，长枪尖不决定主体高度；落马与坐骑离场保留各自轨迹 |
| 飞行主体 | 羽翼、骑手与坐骑完整入画，翼拍与悬空屈腿保持轮廓节奏 | 以躯干或坐骑体积确定尺度，不以翼尖和摆动爪尖包围框居中；俯冲、侧倒及离场空间保留 |
| 攻城器械 | 车架、轮组、弦或投臂共同形成识别轮廓，木材与金属比例稳定 | 以车架、轮底和机械支点配准；投臂、弦回弹及碎片移动不改变车架尺寸 |
| 成长型人形 | 同一角色的等级变体保留身份、配色和持械方式，衣甲、护具、工具金属表现成长；披风盾牌型与工装围裙型保持各自轮廓 | 每级动作以该级待机作为装备与体型参照；等级变化不改变脚底基线和朝向中心 |

大型地面兽躯以实际支撑足和躯干确定画面比例，当前北极熊与半猛犸的主体充分占据多格范围，允许毛皮、巨角或武装轮廓略越占地边框。待机、步态、攻击及受击使用同一主体尺度，放大后重新登记落脚点；飞行主体继续按躯干登记悬空位置，不把下拍翼尖当作脚底。见[大型主体配准对照](../../../media/art/unit-registration/large-creature-registration.png)和[半猛犸现用全帧](../../../media/art/northern-half-mammoth/redraw-frame-overview.png)。新版长毛以暖象牙白的大块迎光面和灰褐背光面表现，长矛完整保留，腰布在双方队色下可辨。

半猛犸抬角时由胸肩上提和整颗头上仰表现动作。短吻、眉眼与角根沿用待机比例，四蹄承重、长矛由双手斜持。[巨角抛物原帧](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Northern_HalfMammoth/Crown_NOR_MAM_Pose_09.png)

半猛犸的十二个正式姿态使用统一的主体布局。横向以躯干至支撑蹄的重心线配准到占地中央，纵向分别保留各姿态的承重基线。完整原图用于生成放大后的运行贴图和全身预览，武器及挥击风痕随姿态完整显示。

巨角抛物使用同一张原地抬角姿态与独立飞行层。该侧目标从姿态首帧一起抛起，落地尘土的地面锚点分别对齐各目标受击姿态的脚底基线。

地面持杖者贴身时以双手握杖发力。哥布林大祭司和萨满保留各自的羽冠与杖头轮廓，索菲亚使用各等级原有的两张持杖击打姿态。索菲亚五级共六十张重绘姿态，一级与二级保留分叉杖头，三级与四级为外露冰晶，五级使用木环嵌蓝晶。各等级的普通待机、攻击及举杖护体使用同级的帽檐和分层裙摆。[五级全姿态采样](../../../media/art/unit-redraw-20261211/anna-level5-native.png)摩根的近战发力点在坐骑的颈部和下颚，骑手持书、持杖随鞍前倾。

### 画布、颜色与单帧一致性

眼镜王蛇展开蓝边颈罩，金色腹鳞沿地面弯曲。响尾蛇的蓝褐菱纹沿躯干延伸，浅色尾响随尾段摆动。两种蛇移动时展开盘身，停下后盘起。手枪骑兵的钢盔、刀和手枪随骑手保持朝向。食人魔战士双手握住刺棒，换步时红布垂在两腿间。爆破骑射手将带火的箭横持在竖弓前。五种单位的待机与四帧移动见[朝右](../../../media/art/movement-ground-1219/units-1-right.png)和[朝左](../../../media/art/movement-ground-1219/units-1-left.png)对照。

游骑兵的弓、箭袋和鞍后刀鞘随鞍座起伏。野猪王骑兵的铁箍刺棒横在具装猪王上方。刀骑兵扬刀握缰，坐骑伸蹄后向腹下收腿。巨弓射手和巨型梨花枪手穿毛边皮衣，胸前铁片以交叉皮条相连，迈步时保持持弓或握枪的位置。五种召唤单位的待机与四帧移动见[朝右](../../../media/art/movement-ground-1219/units-2-right.png)和[朝左](../../../media/art/movement-ground-1219/units-2-left.png)对照。

队色落在可连续辨认的衣饰或动物花纹上。深色面巾保留折痕，灰蓝袖布、围裙和腰带在动作切换时沿用待机色。草裙兵种以腰部为主，木盾与车轮保留木色。猎鹰的外侧飞羽、蝙蝠翼膜与野猪的深色毛束显示队色。重装坐骑鼻头、食人魔眼睛和摩根飞龙的暖棕翼膜保留固有色。

哥布林萨满的治疗波与闪电链共用一张低头聚法帧。两手上下握住身前木杖，杖底与裸足对齐。保留骨环、羽饰与破袍，特效从杖头单独发射。 [施法原帧](../../../../ArtSources/Animations/Originals/Crown/Art/Units/Additional/GOB-SHM/Crown_GOB_SHM_HealingWave_05.png)

哥布林大祭司的普攻帧保留羽冠、几何纹样长袍与水晶木杖。持杖手将水晶举过羽冠，空手自然垂于身侧，双脚支撑身体。落雷由目标上方的独立表现层绘制。 [普攻原帧](../../../../ArtSources/Animations/Originals/Crown/Art/Units/Additional/GOB-HPR/Crown_GOB_HPR_PrimaryAttack_01.png)

绿林弓手的五级概念原画采用紧凑成年比例、明显粗深轮廓与简洁明暗块，双膝弯曲半蹲、腰前横持普通单弧长弓，另一手持待用箭。绿帽、绿衣及高等级轻披风与绯红袖子、分片裙摆分色；绯红衣料作为可染色区域的原画设计，与皮革、肤色和绿色部件分离。外观从软布帽、补丁粗布衣与绑腿起步，逐渐加入整洁猎装、领巾、羽饰帽、短披风、长披风及少量叶纹、镶边和扣饰；各级均为轻装布衣，不通过加厚盔甲成长。披风保留自然向两侧弯展的垂坠弧度，五级沿用四级的舒展程度，衣带自然偏斜下垂，不横向飞扬。双待机均保持宽站距半蹲，呼吸差异集中在胸肩与衣褶，双脚、骨盆及横弓位置稳定。当前已接入帝国英雄罗宾汉：五级各有双待机、两张低迈步、满弦射击、剑刺、挥砍及轻重受击，共45张完整姿态与35个动画资产。近战背弓由肩腰带固定，佩剑出鞘；致死复用重受击。身份胸像与五级预览独立。运行帧由完整透明原图按正式布局导出，使用既有阵营染色材质。

四相移动外观使用四张完整图片，包含普通步行、英雄各级、骑乘及轮式模型。多数人形与马匹保留接触姿态并补充整帧生图过步；野猪骑手、哥布林萨满及卡尔各级采用整体绘制的四相。萨满空闲手臂在身体外侧摆动，不扶腿；卡尔斜持大剑、屈膝迈步，肩胯与肘臂随承重协调转动。身体与肢体连贯绘制；卡尔各级移动使用完整身体配同级三维剑，手部前景沿同一人物变换遮挡剑柄。新增帧按人物头部、支撑脚底或轮底登记，循环时长与原声音时刻保持。见[四帧双向对照](../../../media/art/unit-four-frame-movement/empire-spearman.png)，为生产Controller固定镜头的Edit Mode采样。

同批四帧对照：[弓箭手](../../../media/art/unit-four-frame-movement/empire-archer.png)、[剑士](../../../media/art/unit-four-frame-movement/empire-swordsman.png)、[法师](../../../media/art/unit-four-frame-movement/empire-mage.png)、[牧师](../../../media/art/unit-four-frame-movement/shared-priest.png)。新过步帧使用完整生图单元；剑士、法师和牧师重绘过步对以区分相反承重腿。

各外观的动作帧按待机基准比较头部、躯干、骨盆和支撑区，人物、坐骑与器械保持各自既定体型。源图尺寸校正采用完整PNG等比处理并保留透明安全边，重新导入后以固定镜头和地图尺度检查双待机、攻击、技能、轻重受击及镜像；屈膝、前倾、骑乘摆动与收翼不被拉成同一屏幕高度。共用要求见人物规格 `CHAR-001`。

沙漠游牧民的地面外观以原脚底基线为支撑，秃鹫沿原悬空中心配准。秃鹫的待机和疲劳各用独立的上扬与下扑姿态循环，疲劳时头颈前垂、爪子放松。毒蝎的钳、腿和尾刺在左右朝向各姿态均收于一格静止绘制范围。帝国长矛兵的长矛和盾牌与人物一同从完整原图重烘焙。沙漠弓箭手及骆驼骑射手的发射点对齐箭杆与弓身的交点。[秃鹫姿态对照](../../../media/desert-nomads-faction/vulture-frames.png)

征召农兵与哥布林步行、施法及野猪骑乘主体的整套姿态共享正式模型尺寸和地面基线，运行帧由完整原图按实际展示尺寸重新导出、导入；人物、武器及坐骑保持同倍率变化，独立投射物从相应的出手位置发出。双待机、独立移动四帧、攻击、技能和轻重受击沿既有身体基准与透明画布配准，移动终点虚影沿同一布局显示。

双手长柄钝器重步兵沿民兵的简洁绘画明暗块和深色轮廓，灰钢采用哑光、低对比亮面与克制边饰，不使用密集写实金属纹理或刺眼白色反光。两手拇指和四指包握直柄，杆身穿过各自虎口并在握点两侧沿同一直轴延续；方块锤头、背刺和金属柄尾跨姿态保持一致。上挑与下劈的细风痕沿身体右侧分别向上或向下收束到当前锤头，下劈不以左上斜穿身体的光带代替锤头轨迹。

共和国布衣持盾民兵采用亮蓝衣料与盾面、米白镶边、暖棕皮具和中性钢灰金属，以深色轮廓和简洁明暗块保持小尺寸可读性，减少密集磨损划痕。剑盾外观保留原来的结实身形、围巾、头身比例及完整剑盾，双待机、移动、攻击与受击使用相同色板；棕色闭指皮手套完整包覆手掌、拇指和其余手指，握点与剑柄保持原位。

持矛持盾人形的单手刺击由持矛手随手臂向前伸出，盾臂弯曲握持盾后把手；上挑仍保持一臂持盾，矛杆从柄尾经过握点至尖端连续笔直。掷矛人形的近战沿同一武装绘制完整前刺与上挑姿态，持矛手闭握直杆，盾牌仍由另一臂支撑；前刺保留明显前探，上挑将持矛臂向前斜上方伸出，握点高于肩，肩、肘、腕连续发力并闭握短矛中后段，前段杆身和矛头更向前探出，后方露出的矛尾较短，另一臂屈肘持盾，较短矛尾从握点后方、抬起的前臂下方露出，风痕以帝国长矛兵的蓝白绘画笔触为参照：前刺采用矛尖附近的楔形风痕，上挑采用参照共和国持矛民兵的窄幅半透明淡蓝白弧带，贴近矛尖且保留弧内留白，白色内笔触和淡蓝外缘沿实际轨迹收束。矛尾、握点、杆身、金属套筒和矛尖共轴；两种动作都不采用脱手投掷姿态，透明画布无背景光晕。飞行猛禽的啄击采用收翼贴身、收爪、喙尖前伸的流线姿态，与伸爪攻击区分；仅在喙尖前方保留一小段细淡蓝白剑风，沿突刺方向收束，不形成包头光晕。

飞行主体的待机与移动分别维护上下翼双帧，部分外观复用同一组完整图片；闲置按普通单位节奏停留，移动沿原帧间隔交替扇翅。非飞行步行与地面骑乘主体沿接触、过步及对侧支撑循环，器械与封闭运输车体沿四种轮面相位循环；工装、剑盾与大剑英雄各级保持自身头饰、衣甲、工具及武器。人物与坐骑采用完整生图；卡尔各级移动为完整绘制身体配本级三维剑，采用原版待机的体型参照。脚与蹄保持低位，换帧不叠加程序摇晃，连续跨格延续相位。

北境飞行龙类的普通待机各有上拍、下拍两张独立全身画稿。冰蓝鳞甲、冰晶头冠与翼膜分区在两帧间保持一致，悬空位置按头部、躯干和骨盆配准。[双足飞龙](../../../media/art/northern-dye/frost-wyvern-idle.png)与[巨龙](../../../media/art/northern-flying-idle-redraw-20261110/Northern_FrostDragon_Idle-native-frames.png)展示固定镜头下的普通待机及镜像，全身预览从上拍待机原图生成。冰霜双足飞龙的七张全身画稿共用 103.68 地图单位的布局尺寸，移动复用双待机。颈布以金扣固定在靠近肩部的颈根，绣有北境白八芒星，下摆朝后飘。飞行单位的疲劳双帧通过低头喘息及上下拍翼表现疲劳，保持各自的躯干和骨盆配准。

双足飞龙和巨龙的普攻冰弹用亮冰晶和半透明蓝白尾迹表现飞行，接触目标后扩成冰雾。巨龙主动吐息从龙口推出窄束，在空中逐渐扩成翻卷冷雾，0.9 秒覆盖命中范围，1.8 秒散尽。冰霜重受击让目标身体逐渐染蓝并依次显露冰棱，冰层在冻结解除后淡出。冰弹、雾体和受击冰层分别合成。

完整透明画布保留武器尖端、盾牌、手脚及风痕安全边。人物按头部、躯干、骨盆和支撑区登记，坐骑按躯干与蹄底登记；武器摆动和画布留白不决定身体大小。持盾长矛上挑以转肩、侧身和自然前伸持矛臂送出握点，保持正常上臂/前臂比例与待机武器尺度，另一手握持盾后把手。近侧杆身后段经抬臂下方的腋下外侧向后露出，不横贴在上臂表面，也不穿入躯干；矛尾、握点和矛头为同一直杆。近战风痕跟随刃尖或棒头的实际运动方向，投掷释放姿态保持两条连续的肩、肘、腕连接，独立投射物从实际出手位置发出。

弓手的握弓手闭握中央皮革握把，拇指与其余手指在把上形成真实遮挡，手腕沿前臂自然延续；满弦抛射的拉弦手锚在面颊，两个弦段汇成明显V形，箭矢随抬弓指向上方。背弓以贴背的肩侧、腰侧固定带承托，中段与箭囊和躯干相互遮挡。持刀近战的空手收拳靠近体侧，弓具和身体不脱离。重甲长弓手的待机、移动和受击均由外侧近手下垂闭握长弓中部并横持，另一手放松或配合平衡；普通长弓为单一平顺弧线，弓梢不反曲。手套完整包覆手指，握点与前臂连续。正常站立与攻击保持同一结实躯干和四肢体积。

受击保持轻重两张姿态，致死直接使用重受击本体与事件并渐隐；原图保持完整透明度，不另绘尸体或烘焙淡出。程序虚影复用当前主体轮廓、材质和镜像，不另绘素材；起止比例控制向外扩大或向内收拢，起止透明度、延迟、时长及缓动由正式表现配置独立决定，禁止把虚影或程序位移烘焙进主体图。

工装围裙型持续施工每级采用举锤、落锤两张完整透明姿态。举锤双手高于头顶、身体仅轻微后仰，锤柄沿同一直线贯穿握点；落锤保留自然前倾和屈膝。两张图使用同级待机的头饰、衣袖、护腕、肩甲、围裙、手套及锤头形制；成长护具不能在动作中缺失，也不额外添加其他级别的金边或腰扣。配准沿共同脚底基线与双脚支撑中心，武器抬升不改变身体尺度；素材不烘焙声音关联、光效、虚影或扬尘。

红衣锁甲至红肩红膝板甲的剑圣外观，每级双待机、普通攻击、轻重受击、举剑技能与八向剑舞都采用同级三维剑完整拼接，剑身与柄轴保持刚性，手指/手腕按真实遮挡回贴；普通挥砍与八向剑舞统一补有淡蓝白剑风，按实际剑刃的下劈或上挑弧线配准并收束至刃尖，置于身体与刚体剑后方；待机、受击和举剑生效姿态没有挥砍剑风。五级剑舞均为八方向各下劈、上挑两张，正背面也通过屈膝、换重心、肩胯扭转和转脚呈现剑舞；干净衣甲保留轮廓描边与简洁明暗，双手闭握同级三维剑，短柄外观保留短余量，德国双手剑外观保留原始柄长与额外剑格。三级起为完整包覆脚背、脚踝、后跟和小腿前后的钢战靴；三级无红膝甲，四级保留红膝与布腿，五级保留红膝与全腿甲。

大盾人形移动时通过肩带背负巨盾，盾内侧贴合人物后背，盾面朝外背离镜头。前侧视角以窄侧边和主体遮挡表达盾体，不能为展示纹样把宽阔盾面或内侧木背转向镜头，也不把盾悬挂在身体侧面。持弩双手保持可用，换步时盾与背部关系稳定；站立及攻击沿各自原有持盾姿态。

骑乘长枪冲锋使用独立腋下夹枪单帧，完整保留骑手、盾牌、坐骑与平直枪杆，骑手俯身与坐骑伸展表达持续前冲。开始立即切换该帧，加速移动与起步扩大虚影同时播放；命中时敌人面朝骑士，既有受击姿态与向后击退同步，长距离冲锋产生更远击退，落点受阻仍保留受击后退；存活恢复待机，致死在同一受击过程中使用重受击姿态渐隐，无额外死亡动作，骑士随行虚影在命中时按冲锋距离增加放大幅度并渐隐。两种虚影均由程序叠层表现，不烘焙进主体图；完整原图与运行图沿既有动画精度目录维护。

## 6. 场景规格

## 7. 物件规格

食人魔战锚手使用独立完整透明锚头与链节原图，按现有手持武器的钢灰锚身、棕色柄段和尾环保持身份。运行锚头宽456、链节宽96，按原比例导出，Kaiser/Trilinear/bias0、透明、无压缩；脱手战锚与链节分别重绘。战锚按待机帧的轴长配准，使用宽双钩锚冠、铁制尾环和棕色握柄，向下斜插时水平裁切锚冠下缘。锁链按攻击帧手持链环的暖铁灰绘制。运行图按原尺寸攻击帧中链环的阴影、中间色和高光取样校色。外接链节按持链手铁环的可见尺寸配准，连接手中铁环和新锚尾环。完整原画、导入源及生成记录见 [脱手战锚与锁链原画](../../../../ArtSources/General/Originals/Crown/Art/Effects/battle-anchor-redraw-sources.md)。

独立木箭采用横向长画布、连续共轴木杆、尾扣白羽及短铁套箭头，材料沿对应持箭帧；粗杆宽尖用于食人魔重箭，普通细杆药筒箭用双箍暖铜装置、短引信与橙色火星区分。当前[药筒箭](../../../../ArtSources/General/Originals/Crown/Art/Projectiles/Crown_GOB_GrizzikFusion_ExplosiveArcher_Arrow.png)和[粗箭](../../../../ArtSources/General/Originals/Crown/Art/Projectiles/Crown_GOB_GrizzikFusion_OgreArcher_Arrow.png)均保留完整2172×724透明源及运行图，按显式共享Sprite保留原精度，真实RGBA32/12Mip、Kaiser/Trilinear/bias0、不可读；[左右两尺度采样](../../../media/art/grizzik-double-projectiles-20261113/static-sampling-native.png)为静态美术对照；药筒箭与粗箭均已绑定正式投射配置和对应出手点，另有EditMode正式飞行多帧核验。

已整理的独立箭矢、法术弹体、飞锤及火枪弹体运行图由完整源图按最高 6× 地图显示需求生成；保留透明画布、原比例、出手位置和已有资源键，连续投射帧采用相同精度。完整原图沿已有动画归档或通用 `ArtSources/General/Originals/` 镜像目录保存，不从缩小后的运行图制作后续版本。

希腊火弹的独立飞行四帧运行图为212方形，精度同时核对投射Task的普通与强效尺寸；通用斩击、刺击、法术和砸击命中特效运行图为332方形，共用箭矢命中特效为336方形。完整透明画布、UV与原时序保持一致，主体人物与器械模型使用各自既有图片。

| 物件或效果类型 | 共用构图、材质与背景 | 动态表现与一致性 |
| --- | --- | --- |
| 持械与盾牌 | 透明母版，完整刃尖、柄端与握持区；木杆、皮革、金属和盾面分材质 | 同主体各动作复用固定形制和比例，围绕握点或机械轴心转动；脱手后独立落定 |
| 石质投射物 | 居中不规则多面灰石，克制深轮廓，四周透明；不烘焙烟尘、光焰或外部投影 | 保持石块原比例，散射使用较小显示尺度；离车后具有上升减速、下降加速的轨迹 |
| 箭矢与弩矢 | 细长透明轮廓，杆身、箭头和尾羽比例一致 | 发射方向与器物朝向匹配，飞行转向不改变长度；释放位置沿主体配准 |
| 法术与治疗效果 | 通用受疗沿当前模型轮廓亮起绿光，翠绿和浅黄绿的叶片带弯曲叶脉。白光束为半透明光芯和流动丝带 | 受疗复用轻火焰受击的上升明暗，Shader 生成错时上浮、摆动和翻转的叶片。萨满治疗波保留独立命中光。白光束保持十二帧、原模型比例与落地锚点，只改变光流和透明度 |
| 甘露 | 单滴半透明亮青露水，细椭圆高光和逐渐淡去的湿痕 | 露滴从头顶加速坠落，按脚底支撑点配准。涟漪前缘经过足尖，后缘与湿痕贴地。起浪时叠加共享牧师现用的受疗光层 |
| 能量注入与施法虚影 | 独立重绘的紫色细线序列，象牙紫亮心与稀疏流动微光，独立于球体与施法者；虚影复用完整施法主体 | 单束细线从接收球体正上方插入，与祭司施法动作和注入音效同起；旧等级球保持至接触后渐隐，新等级球随后渐显，细线收束并随声音尾部消散。主体周围的同姿态虚影从明显放大的轮廓继续扩散淡出，人物保持原比例 |
| 机械附属与碎片 | 与车架一致的木材和金属笔触，独立轮组、投臂与碎片保留形制 | 移动只改变可见木轮面的拼板/纹理或轮辐相位，轮毂、轮缘、车架和武器稳定；其他机械动作围绕固定轴心，散架或离场保留各部件轨迹；完整运行帧包含其遮挡关系 |
| 召唤结构与施工架 | 蓝屋顶、暖木/石墙与金属部件分材质，完整透明主体；完工时已有的升级特征可叠加，整体视角与光照一致 | 旗布顶边挂点和塔体尺度固定；射箭/火枪的主阁楼与瞭望台均方形，希腊火两者均圆形；瞭望台独立位于上层且无武器，射击孔扩大主阁楼；管身从孔内朝外伸出，普通与多装置版本分开绘制。加固将全部承重、交叉支撑和塔身改为石质，保留蓝瓦屋顶；木/石构架各接对应成品，未完成构架退场不出现成品废墟；全部完成塔及施工架没有移动动画；模型布局关闭转向，所有姿态和虚影均保持原画初始方向 |
| 封闭轮式运输外观 | 蓝篷、木车体与同形双轮组成完整主体，车内不露人物 | 完整车体四帧，双轮各保留八根轮辐并交替半轮辐相位，轮心/轮缘与车篷/车厢固定；双轮沿共同地面基线；整帧镜像生成另一朝向，纵向沿用朝向，移动结束切回当前等级人物，无停放车体 |

普通攻击候选按命中逐次抽选，多候选时相邻不重复；末次姿态有独立保持段。卡尔二连击沿用现有完整动作图片；受击前轻后重，同目标后退距离保持固定，整段曲线随命中跨度变化，手部、剑风、描边和画布无需新增变体。箭塔多连射沿用同模型射击图，单候选可重复。

## 8. 参考图片

| 参考图片 | 来源或项目内路径 | 参考特征 | 适用范围 |
| --- | --- | --- | --- |
| [修女待机](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/Werewolf_Nun/nun-human-idle-a.png) · [修女移动](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/Werewolf_Nun/nun-human-move-a.png) | 狼人阵营人形修女 | 浅色头巾、蓝袖和裙边的连续暖暗线，布料内部留出明暗层次 | 战场主体的外轮廓 |
| ![厨师沉腕](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/Werewolf_Cook/cook-human-meal-dip.png) ![厨师送出](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/Werewolf_Cook/cook-human-meal-toss.png) ![烤肉](../../../../Assets/Resources/Crown/Art/Effects/Crown_CookRoastSteak.png) | 厨师人形颠锅动作与独立烤肉 | 原地压腕和抬手的幅度，锅沿与烤肉的交接 | 手持道具的原地投掷动作 |
| ![药桌待机](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/Werewolf_MarketVendor/market-vendor-stall-idle-a.png) ![撑桌投掷](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/Werewolf_MarketVendor/market-vendor-stall-potion.png) | 市场摊主摆摊外观的待机与投掷帧 | 三色药水共用同一张过肩出手帧，近侧爪撑桌，远侧腕前扣，陈列与飞行药瓶共用瓶身 | 有固定前景道具的投掷姿态 |
| ![换装军士](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_IdlePreview_Werewolf_SwordSergeant_Forged.png) | 军士换装待机预览 | 人形保留罩衣和钢盔，以宽刃区分装备 | 同一角色换装 |
| ![换装长矛](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_IdlePreview_Werewolf_SpearSergeant_Forged.png) ![狼形长矛](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_IdlePreview_Werewolf_SpearSergeant_Wolf.png) | 持矛军士的换装人形与狼形 | 浅木杆在前手外延伸，银色矛头有清晰的中脊，尾端包银 | 同款装备在两种体态下的轮廓 |
| ![铁匠举锤](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/Werewolf_Blacksmith/blacksmith-human-fine-weapons.png) | 铁匠举锤姿态 | 视线、抬臂和砧面定位 | 生产类技能起手 |
| ![锻造金锤](../../../../Assets/Resources/Crown/Art/Effects/Crown_Forge_GoldenHammer.png) | 金锤标记 | 锤面接触点与转动方向 | 受术者锻造特效 |
| ![铁匠落锤](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/Werewolf_Blacksmith/Crown_Werewolf_Blacksmith_ForgeStrike.png) | 铁匠落锤姿态 | 砧面与锤面接触点、支撑脚和围裙褶皱 | 生产类技能姿态 |

格奥里的[一级裸上身](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_Geori_L1/Crown_GOB_OGR_Geori_L1_V4_Idle_A.png)、[三级单肩斜披](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_Geori_L3/Crown_GOB_OGR_Geori_L3_V5_Idle_A.png)与[五级长披风](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_Geori_L5/Crown_GOB_OGR_Geori_L5_V3_Idle_A.png)展示衣装由腰间往肩背扩展的过程。一级以酒红腰布承载染色，[二级的窄斜带与腰布](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_Geori_L2/)延续相同的玩家染色，十一张独立重绘姿态用哑光笔触表现灰蓝皮肤、带木结的素木棒和皮革绑带，三级展开成宽幅斜披，四级加[单侧酒红半披风](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_Geori_L4/Crown_GOB_OGR_Geori_L4_V4_Idle_A.png)，以铜环扣固定，五级加浅色毛肩并延伸成火纹分片长披风。五级外观均以深色外轮廓和宽幅阴影表现灰蓝皮肤，木料与皮革呈哑光。一级、二级使用带木结的素木棒，三、四级的木棒使用同款双铜箍，五级将棒头的宽箍与柄部窄箍换成火纹金属件。下砸时淡蓝白风痕自高处落向棒头，横扫时沿低平弧线拖过身前。酒红布料沿用食人魔染色源色。[招募胸像](../../../../ArtSources/General/Originals/Crown/Art/Heroes/Geori/Crown_Geori_Portrait_V3.png)与[简版像素全身头像](../../../../ArtSources/General/Originals/Crown/Art/Units/Avatars/Crown_Avatar_Goblin_Geori_V3_Transparent.png)采用五级外观。以上为美术源图。

格奥里的法术与升级图标采用既有蓝底和手绘暖色轮廓。火焰爆轰以放射焰团表示，引燃以裹火的卷布表示，嗜血术以带红色动势的皮靴表示。远程施法使用斜向飞焰，多重施法以两个至四个分开的焰芯表示，傻人傻福用骰子与治疗十字。三枚主动技能和八枚升级分别绘制，沿用项目对应的深蓝和海军蓝底色。[图标主体源图](../../../../ArtSources/General/Originals/Crown/Art/Skills/Geori/Subjects/)

格奥里五个等级各有一张完整施法主体帧。躯干稍朝目标转侧，木棒横持于胸腹前。靠棒尾的一手握紧细柄，靠棒头的一手张开抵住木棒背面，指尖从粗棒头上沿露出，近镜头的木面保持完整。法术效果单独绘制。[五级施法原图](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_Geori_L5/Crown_GOB_OGR_Geori_L5_Cast.png)

[上方能量注入逐帧对照](../../../media/art/chaos-orb-unity/injection.png)与[施法放大虚影逐帧对照](../../../media/art/chaos-injection-2026-11-09/chaos-cast-echo.png)来自Edit Mode生产Controller；按从左到右、从上到下查看同一固定镜头的连续采样，重点为细线接触后的球顶下凹、紫色尾迹绕行与尺寸增长，以及施法放大虚影的淡出。

[双待机配准对照](../../../media/art/unit-registration-2026-11-09/idle-registration.png)第一行展示矮小施法者的普通双帧及镜像。[食人魔与食人魔战士双向待机对照](../../../media/art/ogre-idle/idle-pair.png)展示木棒与钉头棒从棒尾穿过双手到棒头的连续轴线；[严寒蓝光对照](../../../media/art/unit-registration-2026-11-09/blue-flash.png)展示同一生产Controller的原色、shader蓝光叠层与清除后的原色，均为Edit Mode采样。

[持弓人形疲劳双向对照](../../../media/art/fatigue/empire-archer-fatigue-native-frames.png)与[骑乘人形疲劳双向对照](../../../media/art/fatigue/empire-scout-cavalry-fatigue-native-frames.png)：生产Controller固定镜头、同尺度Edit Mode采样，每图依次A右、A左、B右、B左。持弓人形前倾扶腿，另一手持低垂长弓，完整保留弓弦、箭筒和衣甲；骑乘人形伏向马颈，持缰支撑与垂剑保持，坐骑静立低头。独立双帧以头肩和胸部变化表达喘息，不整体缩放；正式帧偏移匹配普通待机支撑基线，骑乘保留各蹄透视高度差。[持弓全部姿态](../../../media/art/fatigue/empire-archer-all-poses.png)及[骑乘全部姿态](../../../media/art/fatigue/empire-scout-cavalry-all-poses.png)覆盖原有动作、疲劳、左右镜像及红蓝染色。完整透明源图均1254方形，运行图分别528与540方形，按正式布局和地图最大缩放导出并启用Mip。原图沿Originals镜像目录，提示词见[内置image_gen记录](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/archer-scout-prompts.json)。

[持矛步兵疲劳双向对照](../../../media/art/fatigue/empire-spearman-fatigue-native-frames.png)：帝国长矛兵的正式疲劳双帧经生产Controller固定镜头、同尺度Edit Mode采样，依次为A右、A左、B右、B左。低头前倾、微屈膝，以接地长矛支撑身体，另一臂保留红盾；胸肩与头部呈现呼吸差异。共同脚底通过正式帧偏移配准，不按各帧包围框缩放。完整透明原图均为1330×1182，运行帧按正式布局导出为708×629并带Mip；`Empire_Spearman_Fatigue`已通过模型Fatigue请求接入自动待机切换；双帧循环、动作打断恢复与所属回合恢复经过Edit Mode生产Controller验证，未做游戏内动态验收。原始提示词见[内置image_gen制作记录](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/spearman-prompts.json)。

[直棒重受击修复前后对照](../../../media/art/ogre-club-redraw/heavy-hit-before-after.png)：完整原图的统一画布对照，左列修复前、右列完整重绘后；展示棒头与双手间棒柄的轴线关系。灰色背景仅用于审图，正式图片保留透明度。

[绿色巨棒与黄色狼牙棒重受击对照](../../../media/art/ogre-club-redraw/Goblin_Ogre-native-poses.png)、[披甲巨型人形对照](../../../media/art/ogre-club-redraw/Goblin_OgreWarrior-native-poses.png)：完整重绘并导入后的正式运行帧，经生产 Controller 生成统一尺度、双向及红蓝染色的 Edit Mode 预览；重受击时棒尾、双手握点和棒头沿同一直轴延续，皮肤、衣甲、脚底及屈膝支撑保持同外观连续性。完整重绘源与[内置 image_gen 提示词](../../../../ArtSources/Animations/FrameBakeSources/ogre-club-redraw-2026-11-07/prompts.json)保留制作来源。

北境骑兵冲锋时，浅沙色尘团从后爪或后蹄边缘扬起，下缘带暖褐色阴影，贴地的薄尘衔接各次蹬地。纵向移动时尘源仍贴近侧身坐骑的后足，尘迹沿实际来路展开。撞击定格时收尘，恢复前进时重新扬起。[熊骑兵草地冲锋实录](../../../media/art/dynamic-skill-effects/northern-bear-charge-board.gif) · [两种坐骑的原生渲染对照](../../../media/art/dynamic-skill-effects/northern-charge-dust.png)

[熊骑兵月刃斧基础八帧对照](../../../media/art/bear-cavalry-moonaxe/bear-cavalry-native-poses.png)：正式运行帧经生产Controller的Edit Mode采样；八列依次为双待机、移动双帧、攻击1（风痕自上而下）、攻击2（内侧横劈）、重受击、轻受击，四行依次为蓝色朝右、蓝色镜像、红色朝右、红色镜像。参考贯穿斧眼的直柄、侧装月刃、朝前刃口、淡蓝白挥斧风痕与骑乘主体配准。

大型四足猛兽的多姿态参考：[北极熊三种攻击与镜像](../../../media/art/northern-polar-bear/polar-bear-three-attacks.png)、[爪击表情近景](../../../media/art/northern-polar-bear/polar-bear-claw-expressions.png)、[全部姿态与阵营染色](../../../media/art/northern-polar-bear/Northern_PolarBear-native-poses.png)。白熊沿用厚重紧凑体型、象牙白毛块、暖灰阴影与深蓝染色围巾；胸前横挥采用短粗前腿自然屈肘，连接见[前腿近景](../../../media/art/northern-polar-bear/polar-bear-attack1-joints.png)，双爪下拍由后腿支撑半站起，两者压眉皱鼻露齿且配色一致。爪击风痕沿横扫或下拍路径，避开爪尖。伏低啃咬张大嘴，保留清楚的上下颌、口腔和牙齿；不添加口前吐息。半站起保留自然高度变化，以足底配准对齐原外观。最终源图及提示词位于 `ArtSources/Concepts/NorthernPolarBear/AttackFinal20261107/`，攻击资源按01～03连续编号。

共和国刺客的[待机 A](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Republic_Assassin/Crown_REP_ASN_Idle_A.png)以持弩民兵和人形追猎者为参照。暖深褐轮廓分开兜帽、面罩和肩带。炭灰长衣以成组的褶皱表现厚度，棕皮护腕和靴口保留窄亮边与缝线，腰带随队色变化。双待机屈膝前倾，移动按两脚落地和过步交替，开衩衣摆露出支撑靴。前刺露出前手掌侧，[背身反刺](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Republic_Assassin/Crown_REP_ASN_ReverseStab.png)时画面右侧的前臂斜向上，手背朝外，柄尾和刀身分居拳头两端。[扎刺](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Republic_Assassin/Crown_REP_ASN_DoubleStab.png)的银灰细风痕从举起的手外侧向下延伸，在刀尖处收束。踢腿时抬手与大腿之间留出空隙。轻受击时双臂交叉，重受击时肩胸后仰。参见[固定镜头双向与队色对照](../../../media/art/republic-assassin/assassin-20261212-native.png)、[十四帧双手细节](../../../media/art/republic-assassin/assassin-20261212-hands.png)和[生成记录](../../../../ArtSources/Animations/FrameBakeSources/UnitFrameRedraw20261212/generation-index.json)。


卡尔全部等级的正式剑帧及等级预览均带黑色剑体外轮廓。各级下戳已接入普通攻击候选列表：后手握棕色剑柄，一至三级前手以四指与拇指包握白色绷带段，四、五级前手纵向握住两层护手之间的棕色握持段，剑尖斜向右下。身体按本级待机的衣甲与比例重绘；低阶手部参照实际三维剑单独绘制透明前景，保持掌宽和较小的指宽，以指关节折弯处贴合剑上缘。低阶原三维短柄剑绕长轴转70度重渲染，保留原渲染贴色及既有短柄长度，收窄握持段投影；高阶使用原始完整德国剑，保留主护手、刃侧额外剑格与原始长柄。剑层保持细黑边，手指层另有细轮廓；拼接使用统一缩放、旋转和平移。五级下戳在剑尖附近带短蓝白刺击风痕，尖端沿剑轴向前延伸，镜像时同步反转；风痕置于剑体后方，人物、握持及剑体原不透明像素保留。当前[同尺度攻击对照](../../../media/art/karl-horizontal-slash/attack-comparison.png)来自正式运行图与生产Controller的Edit Mode采样，非游戏截图；[身体绘制提示词](../../../../ArtSources/Animations/Work/KarlRicassoGrip20261107/body-redraw-prompts-complete.json)、[实际剑握持层提示词](../../../../ArtSources/Animations/Work/KarlRicassoGrip20261107/actual-sword-cutout-prompts.json)、[关节与指宽修正提示词](../../../../ArtSources/Animations/Work/KarlRicassoGrip20261107/joint-scale-prompts.json)、[三维转轴登记](../../../../ArtSources/Animations/Work/KarlRicassoGrip20261107/Rolled3D/registration.json)和[最终拼接记录](../../../../ArtSources/Animations/Work/KarlRicassoGrip20261107/composition-5.json)保留制作依据。

卡尔每级普通攻击图片依列表顺序编号01～04，03为下戳、04为横斩。每级横斩为一张腰胸高度横向劈砍，采用[完整身体重绘](../../../../ArtSources/Animations/Work/KarlHorizontalSlash20261107/WholeRedraw/final-selected-provenance.json)；肩胯扭转、前后脚支撑、双臂及双手共同构成发力。画面右手从上方正握，左手从下方反握，两手都只握剑柄，手掌与前臂连贯；[握柄近景](../../../media/art/karl-horizontal-slash/grip-comparison.png)展示本级正常手部比例。拼接本级既有细黑边三维剑，高级完整保留两层护手和长柄。横斩[剑风来源](../../../../ArtSources/Animations/Work/KarlHorizontalSlash20261107/horizontal-wind-provenance.json)为浅扁椭圆扫掠弧，沿横切路径收束到当前剑尖，位于人物和剑层后方。主体用整帧透明遮罩去除生成底光，保留原身体与双手颜色；[最终拼接记录](../../../../ArtSources/Animations/Work/KarlHorizontalSlash20261107/horizontal-composition-5.json)保留配准。

卡尔 1～5 级普通攻击 03 都以原握点重拼各级三维剑。转动剑身后，剑面更朝向镜头，四、五级保留完整德国剑的两道护手。短风痕沿刺击方向收在剑尖。[旧版五级剑尖近景](../../../media/art/karl-ricasso-grip/tip-wind.png)展示向前刺击的短风痕；[透明剑风提示词](../../../../ArtSources/Animations/Work/KarlDownThrustWind20261107/generation-prompt.json)及[五级剑尖配准](../../../../ArtSources/Animations/Work/KarlDownThrustWind20261107/wind-composition-5.json)保留制作来源。

持盾掷矛人形：[近远程全姿态对照](../../../media/art/goblin-melee/goblin-javelin-poses.png)，风痕参照[持矛民兵同尺度对照](../../../media/art/goblin-melee/spear-militia-reference-poses.png)及[帝国长矛兵对照](../../../media/art/goblin-melee/empire-spearman-reference-poses.png)；以正式待机A为基准，固定镜头和相同模型尺度采样全部动作、双朝向及两种玩家色；前刺的低身变化保留，脚底沿同一基线。

罗宾汉五级轻装概念原画：[一级](../../../../ArtSources/Concepts/RobinHood/2026-11-05-v3/RobinHood-Level1.png)、[二级](../../../../ArtSources/Concepts/RobinHood/2026-11-05-v3/RobinHood-Level2.png)、[三级](../../../../ArtSources/Concepts/RobinHood/2026-11-05-v3/RobinHood-Level3.png)、[四级](../../../../ArtSources/Concepts/RobinHood/2026-11-05-v3/RobinHood-Level4.png)、[五级](../../../../ArtSources/Concepts/RobinHood/2026-11-05-v3/RobinHood-Level5.png)。参考实际帝国长弓卫队与长矛手的轮廓、头身及衣料分色；五张均为1312×1199透明PNG、内置image_gen绘制，体现乡野粗布至精制游侠衣装的成长。四级披风舒展程度由用户指定为基准，五级在此基础上增加少量装饰。正式全姿态已通过生产Controller同尺度双向Edit Mode配准核对；五级另有正式蓝色染色材质对照，未进入游戏。[完整提示词](../../../../ArtSources/Concepts/RobinHood/2026-11-05-v3/Final-Generation-Prompts.json)记录生成输入。

| 参考 | 参考特征 | 范围 |
| --- | --- | --- |
| [1级](../../../media/art/unit-four-frame-movement/republic-elliott-level1.png)、[2级](../../../media/art/unit-four-frame-movement/republic-elliott-level2.png)、[3级](../../../media/art/unit-four-frame-movement/republic-elliott-level3.png)、[4级](../../../media/art/unit-four-frame-movement/republic-elliott-level4.png)、[5级](../../../media/art/unit-four-frame-movement/republic-elliott-level5.png) | 正式移动四帧的生产Controller同尺度双向Edit Mode对照，非游戏截图 | 剑盾英雄整帧重绘，蓝木盾/灰木盾/金属盾及各级护甲、低步换脚 |
| [工装一级](../../../media/art/unit-four-frame-movement/republic-will-level1.png)、[二级](../../../media/art/unit-four-frame-movement/republic-will-level2.png)、[三级](../../../media/art/unit-four-frame-movement/republic-will-level3.png)、[四级](../../../media/art/unit-four-frame-movement/republic-will-level4.png)、[五级](../../../media/art/unit-four-frame-movement/republic-will-level5.png) | 正式移动四帧经生产Controller生成的同尺度双向Edit Mode对照，非游戏截图；五级二十张整帧重绘并作整图配准，原图只供角色/画风/装备参考 | 工装型成长英雄的真实低迈步、持械稳定、跨级衣甲和脚底配准 |
| [投石车](../../../media/art/unit-four-frame-movement/empire-catapult.png)、[弩车](../../../media/art/unit-four-frame-movement/republic-ballista.png)、[大篷车](../../../media/art/unit-four-frame-movement/republic-will-caravan.png) | 正式移动四帧经生产Controller生成的同尺度双向Edit Mode对照，非游戏截图；保留原接触轮相位，新增完整车体生图过渡相位，投石车每帧的投斗都装有同一块灰石 | 载荷连续性、轮面相位与轮底配准 |
| [骑士](../../../media/art/unit-four-frame-movement/empire-knight.png)、[斥候](../../../media/art/unit-four-frame-movement/empire-scoutcavalry.png)、[公民骑兵](../../../media/art/unit-four-frame-movement/republic-citizencavalry.png)、手枪骑兵[朝右](../../../media/art/movement-ground-1219/units-1-right.png)和[朝左](../../../media/art/movement-ground-1219/units-1-left.png) | 正式移动运行帧经生产Controller生成的同尺度双向Edit Mode对照，非游戏截图；前后两组腿均交换近远侧前后与承重，四蹄低位，骑手/马具/持械体量稳定 | 马匹骑乘主体的低迈步、四肢路线和蹄毛归属 |
| [牧师](../../../media/art/unit-four-frame-movement/shared-priest.png)、[持弩民兵](../../../media/art/unit-four-frame-movement/republic-crossbowmilitia.png)、[塔盾外观](../../../media/art/unit-four-frame-movement/republic-crossbowmilitia-towershield.png) | 完整新绘源图经正式导入与生产Controller生成的同尺度双向Edit Mode对照，非游戏截图；低位脚步、袍褶承重交换、贴背窄侧视巨盾与完整交叉腿可见 | 长袍与持弩/大盾人形的低迈步、持械及遮挡 |
| [持矛民兵](../../../media/art/unit-four-frame-movement/republic-spearmilitia.png)、[持剑民兵全帧](../../../media/art/sword-militia-style/all-poses.png)、[长戟兵](../../../media/art/unit-four-frame-movement/republic-halberdier.png) | 正式帧通过生产Controller生成的同尺度Edit Mode预览，非游戏截图；开步与交叉步真实交换近远腿，低迈步、完整握点及原衣甲 | 布衣持盾与板甲长柄步兵的低迈步、关节遮挡及脚底配准 |
| [布衣持盾上挑](../../../media/art/spear-upswing/republic-spear-militia-idle-upswing.png)、[甲衣持盾上挑](../../../media/art/spear-upswing/empire-spearman-idle-upswing.png) | 全新完整绘制帧经生产Controller固定镜头生成的双向Edit Mode对照；正常臂长、前伸握点、腋下露出后杆、待机武器尺度，长筒皮手套包覆前臂并与上臂深灰袖层区分，非游戏截图 | 持盾长柄武器人形的上挑姿态、腋下空间关系、原有手套材质与支撑配准 |
| [野猪骑手](../../../media/art/unit-size-110/boar-rider-idle.png)、[征召农兵](../../../media/art/unit-size-110/peasant-levy-idle.png) | 当前正式运行帧经生产Controller生成的相同镜头、地图尺度与基线双向Edit Mode待机对照，非游戏截图；主体扩大后保留完整武器、坐骑与支撑配准 | 地面人形和野猪骑乘主体的当前展示尺寸与双待机 |
| [公民骑兵与牧师待机对照](../../../media/art/republic-unit-size/idle-comparison.png) | 同一编辑器镜头下分别对照手枪骑兵和剑士。图中下排为当前运行帧，马蹄和靴底沿原支撑位置配准 | 骑乘主体与长袍人形的展示尺寸 |
| [斥候骑兵与骑士双待机](../../../media/art/scout-cavalry-size/idle-comparison.png) | 编辑器使用同一固定镜头和地图尺度。斥候的当前主体在中列，骑士在右列，支撑蹄底沿既有基线配准 | 轻骑和重骑的待机高度 |
| [剑盾民兵](../../../media/art/sword-militia-style/all-poses.png)、[左右镜像](../../../media/art/sword-militia-style/mirrored-poses.png)、[猎鹰](../../../media/art/unit-body-size/Shared_Falcon.jpg) | 正式运行帧经生产Controller生成的统一镜头 Edit Mode 全姿态对照，非游戏截图；剑盾民兵保留原身形和动作，亮蓝米白配色、简洁明暗与闭指手套覆盖全部八帧；武器与翼展不决定主体大小 | 人形及飞行主体的跨动作尺寸与脚底配准 |
| [持盾前刺](../../../media/art/militia-falcon-attacks/republic_spearmilitia-primaryattack_light.png)、[持盾上挑](../../../media/art/militia-falcon-attacks/republic_spearmilitia-primaryattack_heavy.png)、[收翼喙刺与剑风](../../../media/art/militia-falcon-attacks/shared_falcon-primaryattack_light.png) | 正式运行帧经生产Controller生成的固定尺度双向 Edit Mode 预览，非游戏截图；前伸矛手、笔直矛杆、盾臂承托与收翼前突的喙尖剑风 | 持盾长柄武器人形及飞行猛禽攻击姿态 |
| [猎鹰](../../../media/art/unit-flight-movement/falcon-movement.png)、[飞龙](../../../media/art/unit-flight-movement/wyvern-movement.png)、[蝙蝠](../../../media/art/unit-flight-movement/bat-movement.png) | 正式移动动画通过生产Controller生成的双向Edit Mode帧对照，复用原上下翼姿态与共同配准；非游戏截图 | 飞行主体移动扇翅，左右镜像保持身体中心、装备与画布尺度 |
| [飞马上拍](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/FlyingIdle-REP-PEG/Crown_FlyingIdle_REP_PEG_Idle_Flat_01.png)、[飞马下拍](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/FlyingIdle-REP-PEG/Crown_FlyingIdle_REP_PEG_Idle_Flat_05.png) | 待机和移动共用的完整透明原图 | 暖白羽毛使用深棕描边与清晰叠羽阴影，两帧的骑手、长矛和飞马配准一致 |
| [飞龙上拍](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/FlyingIdle-IMP-WYV/Crown_FlyingIdle_IMP_WYV_Idle_Flat_01.png)、[飞龙下拍](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/FlyingIdle-IMP-WYV/Crown_FlyingIdle_IMP_WYV_Idle_Flat_05.png) | 待机和移动共用的完整透明原图 | 暖棕翼膜和灰橄榄色鳞片保留深棕外轮廓，冠盾、罩衣和披风随阵营色变化 |
| [摩根下拍遮挡](../../../media/art/fatigue/morgan-downstroke-layering.png) | 同时对照飞龙骑士和摩根五级外形中的待机、疲劳、重受击、汲取下拍帧 | 近翼根位于鞍座后沿，翼骨沿体侧下垂，再向后下方展开。远翼从胸颈下方露出，挂旗压在翼膜前方。两种坐骑均使用深棕轮廓、灰橄榄色鳞片和暖棕翼膜 |

| 参考图片 | 来源或项目内路径 | 参考特征 | 适用范围 |
| --- | --- | --- | --- |
| [全等级攻击对照](../../../media/art/karl-horizontal-slash/attack-comparison.png) | 正式运行帧经生产Controller固定镜头Edit Mode采样，非游戏截图 | 本级头身、衣甲、黑色剑体轮廓和下戳握持；高阶完整德国双手剑保留额外剑格 | 成长型大剑人形 |
| [一级移动循环](../../../media/art/karl-final-2026-11-06/movement-level1.gif)、[四级双向](../../../media/art/karl-full-german-sword/level4-left.png)、[五级双向](../../../media/art/karl-full-german-sword/level5-left.png) | 正式四相及全姿态采样，非游戏录屏 | 原版体型、近远腿换步、低位过步与完整武器随行 | 四相大剑携行 |
| [一级剑舞](../../../media/art/karl-final-2026-11-06/windmill-level1.gif)、[四级剑舞姿态](../../../media/art/karl-full-german-sword/level4-right.png)、[五级剑舞姿态](../../../media/art/karl-full-german-sword/level5-right.png) | 正式Controller采样；一级GIF展示姿态而非一次施法，高阶为当前全姿态静态对照 | 剑风收束至完整剑尖、转体屈膝、剑格完整 | 八向剑舞 |
| [白光束动态预览](../../../media/art/dynamic-skill-effects/white-column.gif) | 十二张独立帧通过生产控制器采样并编码为 GIF，白柱原尺寸半透明流光，末尾收起 | 技能独立效果层，[提示词与交付来源](../../../../ArtSources/Animations/FrameBakeSources/skill-effects-12-2026-10-30/prompts.json) |
| [剑圣举剑姿态](../../../media/art/karl-full-german-sword/level5-right.png)、[飞锤脱手](../../../media/art/skill-single-poses/will-release.png)、[完整车体](../../../media/art/skill-single-poses/caravan.png) | 技能正式单帧及车体A经生产Controller生成的双向Edit Mode预览；沿同级衣甲、武器与脚底配准，动作如潮以短促金白闪光起势，独立叠层中的实心白柱沿脚底锚点收窄并淡出，英雄因经验升级、骑兵或骑士受勋时均在对应单位脚边复用该叠层；车轮落地；车体完整四帧见轮式移动对照，非游戏截图 | 技能生效/脱手姿态及移动替换外观 |
| [工装双姿态](../../../media/art/will-channel-task/level-1-poses.png)、[护腕与肩甲](../../../media/art/will-channel-task/level-3-poses.png)、[金边甲与手套](../../../media/art/will-channel-task/level-5-poses.png) | 正式运行帧经生产Controller生成的双向Edit Mode预览；高举直柄、轻微后仰、落锤及同级装备连续性，非游戏截图 | 成长型工装人形的持续施工姿态与配准 |
| [弓箭手握弓斜切](../../../media/art/unit-archers/archer-melee-grip.png)、[满弦抛射](../../../media/art/unit-archers/archer-full-draw.png) | 正式运行图经生产Controller生成的Edit Mode双向预览；前侧握把、刀风路径及抬弓V形弦 | 持弓人形的关节、握点与远程发射 |
| [长弓卫队双待机](../../../media/art/unit-archers/longbow-idle-build.png)、[贴背携弓近战](../../../media/art/unit-archers/longbow-slung-bow.png)、[满弦抛射](../../../media/art/unit-archers/longbow-full-draw.png) | 正式运行图的统一尺度Edit Mode预览；结实体型、闭握中央把、背部绑带与收拳 | 重甲弓手的姿态一致性及携具关系 |
| [全塔合法组合原生预览](../../../media/art/will-tower-upgrades/tower-combinations.png) | 按射箭、火枪、喷火分行，对照未升级、瞭望、射击孔及加固叠加外观；来自正式待机的 Edit Mode 原生预览，不是游戏截图 | 主阁楼形状、无武器瞭望台、装置孔口与全石质加固 |
| [农兵低迈步](../../../media/art/unit-four-frame-movement/empire-peasantlevy.png)、[野猪四足交替](../../../media/art/unit-four-frame-movement/goblin-armoredboarrider.png) | 已导入的正式移动四帧经生产Controller固定镜头生成的双向Edit Mode对照，非游戏截图；真实腿部交替、低脚步、相同装备及身体基准 | 步行和四足骑乘主体的移动姿态 |
| [待机飘旗完整帧对照](../../../media/art/will-tower-upgrades/tower-flag-frames.png) | 同一完成模型的正式待机帧，旗布变化、塔身和脚底保持登记；不是游戏截图 | 结构待机、固定挂点与飘旗 |
| [暖红衣料参考](../../../media/art/reference-examples/spr-approved-cloth.png) | 衣褶高光与暗部、克制暖红色调 | 可染色衣料 |
| [双向握持参考](../../../media/art/reference-examples/halberd-idle-grips.png) | 固定武器尺度、握点与手掌遮挡 | 持械人形 |
| [哥布林小子](../../../../ArtSources/Animations/Originals/Crown/Art/Units/Additional/GOB-BOY/Crown_GOB_BOY_Idle_01.png)、[食人魔](../../../../ArtSources/Animations/Originals/Crown/Art/Units/Additional/GOB-OGR/Crown_GOB_OGR_Idle_01.png)、[蝙蝠](../../../../ArtSources/Animations/Originals/Crown/Art/Units/Additional/GOB-BAT/Crown_GOB_BAT_Idle_01.png) | 当前完整透明原图，明显描边与简洁明暗块；草裙式短裤衩与稍大头部、巨型体量、翼膜与整簇毛发各保留物种识别 | 哥布林阵营人物及动物的画风与材质 |
| [剑盾稍站直待机](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/IMP-SWD/Crown_IMP_SWD_Idle_Flat_24.png) | 当前正式待机完整人物与装备，膝髋略展、肩背抬起，闭握剑柄并保持钢盔、衣甲和冠纹盾配色；属于角色素材，非游戏截图 | 剑盾人形的自然待机与持械连续性 |
| [长弓外侧手横持与低迈步](../../../media/art/unit-archers/longbow-outer-grip-movement.png) | 完整重绘原图重新导入后的生产Controller双向Edit Mode预览；非游戏截图 | 外侧近手闭握中部、普通单弧长弓及三扣靴随整条近腿交换前后 |
| [锤兵双待机](../../../media/art/unit-hammer/hammer-idle-matte.png)、[低迈步](../../../media/art/unit-hammer/hammer-movement-matte.png)、[上挑](../../../media/art/unit-hammer/hammer-attack-up-matte.png)、[下劈](../../../media/art/unit-hammer/hammer-attack-down-matte.png) | 新完整原图重新导入后的生产Controller双向Edit Mode预览，非游戏截图 | 民兵式简洁明暗、哑光钢铁、双手虎口包握和右侧挥锤轨迹 |

罗宾汉五级各有 15 张独立姿态，含普通站姿与瞄准半蹲各两张、双疲劳、四步移动、近战两张、射击一张及轻重受击。[1 级](../../../media/art/unit-redraw-20261213/robinhood-1.png) · [2 级](../../../media/art/unit-redraw-20261213/robinhood-2.png) · [3 级](../../../media/art/unit-redraw-20261213/robinhood-3.png) · [4 级](../../../media/art/unit-redraw-20261213/robinhood-4.png) · [5 级](../../../media/art/unit-redraw-20261213/robinhood-5.png)
[蝙蝠后仰上挑原图](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_Bat/Crown_GOB_BAT_Pose_PrimaryAttack_01.png)：当前完整透明原图，半后仰躯干、前上挥出的双后爪与后展双翼；淡蓝白风痕沿爪尖上挑路径，体现飞行兽类的发力与肢体连接。

[穆萨重受击](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/DesertNomads_Musa_L5/Crown_Musa_L5_Recoil.png)与[单手下挥](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/DesertNomads_Musa_L5/Crown_Musa_L5_Blow.png)可对照宽袖、杖身与缰绳在身体前后的遮挡关系。

### 北境一本人物参考

Northern_Hunter、Northern_Ascetic、Northern_VikingWarrior、Northern_VikingAxeman各自配置完整人物姿态；这四种外观均有独立疲劳双帧。猎人为毛皮帽冬衣弓手，苦修士为破袍赤足持杖，剑盾维京与巨斧维京共享北方毛皮、钢盔与蓝灰甲布语言；装备、肤色、钢铁、木质和布料保持独立材质。

双待机保持角色身份；移动为两张完整姿态各0.6秒，实际交换近远腿与支撑。普通近战每模式两候选，猎人远射单独释放姿态，轻重受击可辨，死亡复用重受击。全部帧按人体头顶、骨盆与支撑脚手工配准，不用武器包围框归一化；运行帧沿正式精度导出与Mip采样；猎人与剑盾维京的当前原图及运行帧已按最高地图缩放重新导入。苦修士攻击采用完整补绘版，清除旧图格残片。

正式图位于 `Assets/Resources/Crown/Art/Units/FlatFrames/Northern_*/`，完整原图镜像位于 `ArtSources/Animations/Originals/`。全身预览与 `UI/UnitPortraits` 下的独立肖像分开使用。猎人和边防军的棉衣、维京战士的布甲、僧侣战士的披肩、冰女巫和索菲亚的帽袍随玩家换色，毛皮、裸露皮肤和钢铁保留原色。冰霜双足飞龙只换颈布底色，保留白星、金边、银白鳞甲和蓝灰翼膜。[北境换色对照](../../../media/art/northern-dye/northern-dye-final.png)每组左蓝右红。具体姿态与剧本见[北境单位索引](../../../Project/Units/index.md)。

### 北境二本人物参考

Northern_BorderGuard、Northern_WarriorMonk、Northern_OrthodoxPriest、Northern_FrostWyvern、Northern_BearCavalry配置42张完整帧和32个动画候选；牧师包含一张PrayerChannel持续姿态。源姿态表与独立补绘帧位于ArtSources/Animations/Originals/Crown/Art/Units/，运行帧位于Assets/Resources/Crown/Art/Units/FlatFrames/对应单位目录。边防军移动以四张完整姿态轮换，熊骑兵的待机、移动、近战、轻重受击、疲劳及冲锋均使用独立整帧原画，合计 16 张。粗深描边、大块明暗和宽幅高光沿用波耶铁骑的表现方式。移动 A 的远侧前腕和宽爪掌在胸下自然分开，冲锋收腿时远侧后爪从臀下露出。重受击的双手都握住斧柄，缰绳单独垂落。重受击的斜柄与待机 A 的可见柄长相当，月刃从柄轴侧面垂直伸出。熊骑兵与波耶铁骑的冲锋各四帧均沿用这一刃形比例，双尖跨度约为刃腹深度的 1.7 倍。月刃统一为侧装银色新月刃、内凹缺口和双尖角，木柄从柄尾、握点至斧眼连续笔直，穿过斧眼并露出短柄端；攻击时刃面位于柄轴一侧。双待机及移动的凸刃面朝角色正面，受击保留同一武器。攻击1的淡蓝白半透明风痕自上而下落向当前刃缘；攻击2转肩横劈，月刃本身转入水平面并呈压缩透视，内凹缺口、套筒和外露柄端可辨。横劈风痕从远离镜头的内侧经过柄轴后方扫向远侧刃缘，前景双手、斧柄和斧刃遮挡风痕，腰前不再横穿外侧风痕。笔触参照共和国持矛民兵的近战挥击。全套画稿以本单位待机 A 为体型和色板基准，使用清晰深色轮廓与简洁明暗块；冲锋四帧的熊毛在背部向光面、侧腹中间色和腿部阴影分别匹配待机 A；熊毛保持低饱和棕色，布料压回接近待机的低饱和深灰蓝，钢铁与奶油色毛领保持中性色，避免攻击时布料因偏蓝而出现明显染色跳变。头像来自高精度原画的独立头肩裁切，运行236像素；Preview由既有生产Controller生成。

飞龙保留双翼、两只后足、水平飞行轮廓及独立深蓝翼膜；骑乘主体保留鞍具、骑手与武器的完整组合。祷告图标Crown_Skill_NorthernPrayer位于Skills，单体冰息弹体Crown_NOR_FrostProjectile位于Units/Additional/Effects，其完整源位于General/Originals同镜像目录。实际参数以正式动画和CrownPresentationData为准。

正教牧师的圣光弹以金白亮核和渐长尾迹表现飞行，命中时在目标模型中心展开金色星芒，同时在目标轮廓上叠加圣轻受击光层。祷告保持单张吟唱姿态，治疗生效时沿受疗者轮廓绘制绿光和向上飘散的叶片。

### 波耶铁骑人物参考

Northern_BoyarCavalry使用十一张独立完整姿态：双待机、移动四帧、斧头下劈与横劈、射箭、轻重受击，死亡复用重受击。直木柄贯穿斧眼，月刃侧装并保留双尖角；下劈风痕沿刃缘下降，横劈时斧柄水平、刃面翻为水平面，以压扁透视表现月刃，风痕从内侧经过柄后。射箭时唯一斧头收于鞍侧，弓弦、箭杆与双手关系清楚。移动四相交换近远侧前后蹄，统一共同落地线。

最终原图为1254像素，运行帧按当前最大6倍缩放导出为612像素，启用Mip及三线性采样；初始姿态表仅保留制作历史。独立头肩头像与全身Preview分别使用，两个技能图标为三向刺甲与绿色十字。源图和运行资源沿既有归档及精度清单管线管理。

[正式双向与染色姿态对照](../../../media/art/boyar-cavalry/boyar-cavalry-native-poses.png)来自生产Controller固定镜头Edit Mode采样，非游戏截图。列序为双待机、移动双帧、下劈、横劈、射箭、重受击、轻受击；行序为蓝右、蓝左、红右、红左。[单位文档](../../../Project/Units/northern/northern-boyar-cavalry.md)记录当前动画与资源引用，完整原图位于`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Northern_BoyarCavalry/`。

[骑士全姿态对照](../../../media/art/empire-charge/knight-lance-official-poses.png)采用生产 Controller 固定视口的同尺度 Edit Mode 采样，包含双待机、移动四帧、双疲劳、两张攻击候选、冲锋、推击及轻重受击的红蓝双向。骑枪按固定尺度核对枪尖、握点与柄尾。平刺和上挑的后杆分别从前臂下方和腰侧露出，枪轴连续，风痕留在枪尖一侧。冲锋与推击共用平枪姿态，红布与哑光钢的色阶沿用待机 A。[普攻枪杆对照](../../../media/art/empire-charge/knight-attack-lance-rear.png)。[冲锋与待机材质对照](../../../media/art/empire-charge/knight-charge-idle-material.png)。[六张长枪修复帧同尺度对照](../../../media/art/empire-charge/knight-lance-restoration.png)。

### 北境步兵统一画风参考

猎人与边防军各有十一张新画稿，采用统一的灰蓝菱格棉衣、奶油色毛边、三枚黄铜衣扣、箭袋和窄靴。以沙漠阵营人形单位的材质和线条为参照，保留柔和明暗与成簇毛边。双待机以同一套头身比例和落脚位置配准。猎人常规动作持加长柄单手斧，边防军手与矛杆共同绘入整帧。边防军前刺以新待机为人物参照，双手共同握住连续矛杆。常规动作离线合成独立背弓，两者射击共用抬弓底图，分别挂左腰短斧或箭袋背侧长矛。

[猎人全姿态](../../../media/art/northern-shared-uniform-20261207/Northern_Hunter-native-poses.png)与[边防军全姿态](../../../media/art/northern-shared-uniform-20261207/Northern_BorderGuard-native-poses.png)来自正式 Controller 的固定镜头 Edit Mode 采样，覆盖蓝右、蓝左、红右和红左。边防军前刺新增矛尖方向的浅蓝白风痕。原画、共用射击底图与分离武器归档在北境共用冬装制作目录。[绘制与配准索引](../../../../ArtSources/Animations/FrameBakeSources/northern-shared-uniform-20261207/generation-index.json)。

[射击军](../../../media/art/northern-streltsy-horizontal-wind-20261208/Northern_Streltsy-native-poses.png)、[维京人战士](../../../media/art/unit-redraw-20261211/northern-viking-warrior-native.png)与[维京人持斧战士](../../../media/art/unit-redraw-20261211/northern-viking-axeman-native.png)各有固定镜头动作对照。

[射击军全姿态](../../../media/art/northern-streltsy-horizontal-wind-20261208/Northern_Streltsy-native-poses.png)沿用猎人与边防军的手绘材质和体型。待机和移动的斧杆斜向一致，刃口位于斧杆右下侧。各姿态使用同一宽刃腹与上下双尖轮廓。近战横劈以前手从下托握、后手从上握持斧柄中后段，斧头前伸，双尖宽月刃位于横杆下侧，靠柄一尖微翘。横劈与斜劈使用同一风痕色调和由淡到亮的渐变，横劈风痕沿上方弧线贴至前刃尖。蓝灰冬衣、毛边、皮木和钢刃与射击帧对齐。斜劈风痕与横劈同样轻细，重受击沿轻受击的宽月刃斧形，刃口朝右下。疲惫时斧杆接地，两帧使用独立斧定稿刃片，凸刃朝角色前方。人物与月刃斧按完整动作出图，直管火绳枪在非射击姿态斜背。射击时斧柄接地，枪身架在斧头顶部，枪口的橙白短闪和灰烟由手枪骑兵同款 Shader 绘制，挂点随枪口左右镜像。其余动作的蓝灰冬衣、奶油毛边、棕皮木及透明轮廓以正式射击帧为准。[射击色板浅底与深底对照](../../../media/art/northern-streltsy-shot-palette-20261208/Northern_Streltsy-shot-palette.png)。[原画和挂载索引](../../../../ArtSources/Animations/FrameBakeSources/northern-streltsy-bardiche-alignment-20261207/generation-index.json)。

这五个单位的53张完整原图保存在`ArtSources/Animations/Originals/`镜像目录；猎人与边防军采用上述当前制作索引，其余描边成稿与提示词归档在`ArtSources/Animations/FrameBakeSources/northern-outlines-2026-11-08/final-prompts.json`。运行帧按正式布局、帧倍率和最大地图缩放导出，所有源图满足当前需求。[正教牧师](../../../media/art/orthodox-priest-2026-11-09/Northern_OrthodoxPriest-native-poses.png)同样参照剑士与威尔的清楚深色描边和中等手绘明暗，长袍只保留主要褶皱，去除织物颗粒与密集细纹；灰蓝布、奶油白和少量旧黄铜参照北境边防军与战僧。人物主体按头顶至支撑脚与剑士、威尔对齐，[同尺度对照](../../../media/art/orthodox-priest-2026-11-09/style-comparison.png)保留同镜头、同锚点与脚底基线。


[混沌球注能连续采样](../../../media/art/chaos-orb-unity/injection.png)按从左到右、从上到下展示固定镜头下的球顶受压、绕行尾迹和换级完成。

[混沌之球四十帧原生显示](../../../media/art/chaos-orb/all-forty-frames.png)：固定相机Edit Mode生产Controller采样，行对应由低到高五种形态，列为各形态的八个连续帧。透明原画按等格拆分为独立完整PNG，帧序与节拍保存在正式动画资产中。

五级棋盘爆裂由球体回弹、抽滴、雨线和格心水花组成。[当前爆裂逐时采样](../../../media/art/chaos-orb-unity/burst.png)取自 Edit Mode。

[混沌之球五级旧版十二帧素材对照](../../../media/art/chaos-burst-12-2026-11-10/all-sixty-burst-frames.png)：固定相机Edit Mode生产Controller沿正式序列采样，行从低到高、列按十二帧顺序。低阶为简洁亮核和冲击环，高阶增加裂纹、能量舌与破碎环纹；旧版后段能量碎丝逐渐稀疏、变暗。五套独立透明源帧采用448×406完整画布，运行帧保留原尺寸、不插值放大，完整生图及提示词归档于ArtSources/Animations/Sheets/ChaosBurst1220261110/，完整帧源图与运行帧在Originals及Resources的Crown/Art/Effects/ChaosBurst12/镜像保存。


### 疲劳待机参考

普通人形的疲劳双帧沿普通待机A逐张核对服饰、头身与肢体比例、装备及颜色；屈膝和俯身改变姿态。同尺度生产Controller对照含左右镜像及红蓝染色：[征召农兵](../../../media/art/fatigue/empire-peasant-levy-all-poses.png)扶腿并扶接地草叉，[剑士](../../../media/art/fatigue/empire-swordsman-all-poses.png)以垂直长剑支撑并垂盾，[法师](../../../media/art/fatigue/empire-mage-all-poses.png)双手扶水晶木杖，[牧师](../../../media/art/fatigue/shared-priest-all-poses.png)抱经书扶太阳轮杖。两帧均为独立完整人物图，以头肩与胸部小幅变化表达喘息；正式帧偏移对齐普通待机支撑基线，未按各帧包围框缩放。完整透明源图与运行帧沿Originals及Resources镜像目录保存；农兵1254方形→644方形、剑士1330×1182→664×590、法师1254方形→496方形、牧师1254方形→360方形，运行帧带Mip。[八张原图制作记录](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/infantry-casters-prompts.json)。

已接入的六十六套疲劳双帧均已与普通待机A做固定镜头、同尺度的服装、体型和颜色人工复核；长矛兵另有[完整姿态对照](../../../media/art/fatigue/empire-spearman-all-poses.png)。持斧维京俯身双手扶住立地巨斧，头肩起伏喘息，[疲劳双向对照](../../../media/art/fatigue/northern-viking-axeman-fatigue-native-frames.png)。上述为Edit Mode检查，未做游戏内动态验收。 瞭望塔的施工架与完成塔不制作疲劳专用帧，沿原普通待机保持塔体结构及旗布节奏。
重甲骑乘与共和国普通民兵的疲劳双帧：[骑士](../../../media/art/fatigue/empire-knight-fatigue-native-frames.png)保留全身钢甲、冠盾、长矛、马面甲/胸甲和红白马衣，骑手伏向马颈喘息；[持矛民兵](../../../media/art/fatigue/republic-spear-militia-fatigue-native-frames.png)扶接地长矛并垂圆盾；[持剑民兵](../../../media/art/fatigue/republic-sword-militia-fatigue-native-frames.png)以接地单手剑支撑并垂圆盾；[普通持弩民兵](../../../media/art/fatigue/republic-crossbow-militia-fatigue-native-frames.png)裸手扶腿、持弩向下放低。人物头身、衣甲、盾径、武器、马具与颜色逐张对照各自普通待机A；头肩与胸部的小幅变化构成独立呼吸双帧，支撑脚/蹄底由正式帧偏移匹配普通待机。普通与塔盾变体均有各自独立疲劳双帧。

完整透明原图均1254方形，运行帧分别为692、820、692、344方形，沿正式布局和当前最高地图缩放导出并带Mip。[全部姿态：骑士](../../../media/art/fatigue/empire-knight-all-poses.png)、[持矛民兵](../../../media/art/fatigue/republic-spear-militia-all-poses.png)、[持剑民兵](../../../media/art/fatigue/republic-sword-militia-all-poses.png)、[持弩民兵](../../../media/art/fatigue/republic-crossbow-militia-all-poses.png)为同尺度生产Controller的普通/疲劳/动作、镜像及红蓝染色对照；骑士长矛完整性另见较大固定视口的疲劳双向图。完整原图保存在Originals镜像目录；[八张最终原图与提示词](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/knight-militia-prompts.json)和[剑长及透明边修正来源](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/knight-militia-corrections.json)可追溯制作过程。
构装体器械使用普通待机，不再配置疲劳帧；[投石车](../../../media/art/constructs/Empire_Catapult-native-poses.png)与[弩车](../../../media/art/constructs/Republic_Ballista-native-poses.png)当前全动作对照包含双向与红蓝染色，保留原有轮式移动和发射、装填、受击姿态。

[公民骑兵](../../../media/art/fatigue/republic-citizen-cavalry-fatigue-native-frames.png)保留钢盔、蓝象牙边衣、长矛、缰绳和马具，骑手俯向马颈喘息；马脸沿原棕色与浅灰棕鼻端，无新增白斑。[手枪骑兵](../../../media/art/fatigue/republic-pistol-cavalry-fatigue-native-frames.png)保留胸甲、弯刀、手枪及马脸白斑，骑手俯身将双武器放低；后腿浅色蹄毛保持。两者以头肩/胸部小幅变化表达喘息，四蹄静立并保留透视高度差。[公民骑兵全部姿态](../../../media/art/fatigue/republic-citizen-cavalry-all-poses.png)与[手枪骑兵全部姿态](../../../media/art/fatigue/republic-pistol-cavalry-all-poses.png)为同尺度生产Controller的镜像与染色对照，均属Edit Mode证据。

本批前三套完整原图1254方形，运行图分别360、316、1020方形；手枪骑兵两张原图1197×1315、1197×1314，运行图均437×480。按正式布局/帧配置和地图最大缩放导出，保留完整透明画布与Mip；原图在Originals镜像目录，[最终八帧及提示词](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/siege-cavalry-prompts.json)及[投石车手柄修正记录](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/siege-cavalry-corrections.json)可追溯。
重步兵和塔盾外观的疲劳参考：[长戟兵](../../../media/art/fatigue/republic-halberdier-fatigue-native-frames.png)以接地直长戟支撑，[战锤兵](../../../media/art/fatigue/republic-warhammer-infantry-fatigue-native-frames.png)以接地长柄锤支撑；二者保留钢盔、板甲、链甲/围巾、蓝象牙边衣、棕手套/靴及完整武器头。[塔盾弩兵](../../../media/art/fatigue/republic-crossbow-militia-tower-shield-fatigue-native-frames.png)俯身倚盾，弩搭在盾顶；盾形、金属铆钉、蓝木板/塔徽、弩弦矢与裸手沿原普通待机A核对。塔盾初稿的低盾底与盾形已重绘，长戟靴底偏移校准；不整体缩放制造呼吸。三套每帧0.8秒。[长戟全部姿态](../../../media/art/fatigue/republic-halberdier-all-poses.png)、[战锤全部姿态](../../../media/art/fatigue/republic-warhammer-infantry-all-poses.png)、[塔盾全部姿态](../../../media/art/fatigue/republic-crossbow-militia-tower-shield-all-poses.png)含正式动作、镜像和红蓝染色。

[猎鹰疲劳双向图](../../../media/art/fatigue/shared-falcon-fatigue-native-frames.png)保留棕/深棕翼背、浅色胸腹条纹/翼带/扇尾、琥珀眼、黑喙黄蜡膜和黄爪黑钩。低头微张喙，双翼低位缓慢交替，每帧0.4秒；胸腹主体沿普通待机保持悬空锚点，不用最低翼尖/爪尖落地配准，也不画折翼或坠落。[猎鹰全部姿态](../../../media/art/fatigue/shared-falcon-all-poses.png)为同尺度生产Controller的普通/疲劳、移动、攻击及受击、镜像/染色对照。所有新增图均与普通待机A逐张核对，未见明显服色、主体比例或武装漂移；证据为Edit Mode，未做游戏内动态验收。

本批长戟/战锤完整原图1254方形，运行图分别592与368方形；塔盾原图1189×1323，运行图413×460；猎鹰原图1405×1120，运行图444×354。完整透明原图沿Originals镜像目录，运行帧按正式布局/帧参数和地图最大缩放生成并带Mip。[八帧提示词和来源](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/heavy-infantry-falcon-prompts.json)及[塔盾修正记录](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/heavy-infantry-falcon-corrections.json)保留制作溯源。
飞行骑乘的疲劳参考：[飞马骑士](../../../media/art/fatigue/republic-pegasus-knight-fatigue-native-frames.png)采用戴开面护鼻钢盔的女骑手、蓝色象牙边衣、长矛、白马灰鬃、棕马具和双羽翼。骑手低头伏向马颈，飞马交替上拍和下拍，蹄保持悬空；[飞龙骑士](../../../media/art/fatigue/empire-wyvern-knight-fatigue-native-frames.png)保留钢甲骑手、红象牙披衣、冠盾与长剑，橄榄灰绿鳞、棕脊和棕黄膜翼，骑手伏低、双翼低位缓拍。飞龙始终为双后腿和双翼前肢，不新增前腿。两者每帧0.4秒，以躯干/肩背匹配普通待机的悬空锚点，不以翼尖、尾尖、蹄爪最低点落地配准。飞马骑士的攻击为水平刺击与俯冲下刺。两帧均以浅蓝白风痕沿各自的矛尖路径收束，铁制矛头保持清晰。飞马的[征召像素头像](../../../../Assets/Resources/Crown/Art/Units/Avatars/Crown_Avatar_Republic_PegasusKnight_Transparent.png)沿用半伏、护鼻盔、低握斜矛和白马羽翼。 [飞龙全姿态](../../../media/art/fatigue/empire-wyvern-knight-all-poses.png)含左右镜像及红蓝染色，部分动作翼尖超出默认表格视口，另以256世界单位宽视口复核全部六组动作。

[长弓卫队](../../../media/art/fatigue/empire-longbow-guard-fatigue-native-frames.png)保留钢盔甲、红象牙围巾衣、箭囊及棕三扣靴，俯身扶腿并放低完整长弓；刺客保留灰面罩/兜帽、炭灰长分叉衣、蓝腰带和双反握短匕，屈膝俯身喘息。两者每帧0.8秒，正式帧偏移对齐普通待机靴底；喘息用独立身体变化表达。[长弓全部姿态](../../../media/art/fatigue/empire-longbow-guard-all-poses.png)、[刺客全部姿态](../../../media/art/republic-assassin/assassin-20261212-native.png)为生产Controller固定镜头Edit Mode对照。四套均逐张对照普通待机A核对身份、体型、服色、完整武装及透明边；长弓透明边清理、刺客B重绘后复验。

本批完整源图均1254方形，运行帧依次为飞马868、飞龙1254、长弓360、刺客两张分别为392和352方形，保留完整画布与Mip。飞龙最大地图缩放需求约1758像素，源精度不足，按公开管线保留1254原图，不以插值放大冒充原生精度；最高缩放锐度仍受源图限制。八图沿Originals与Resources镜像目录保存，[长弓和飞行单位生成记录](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/flying-mounts-guard-assassin-prompts.json)可追溯。刺客两张见[本组提示词](../../../../ArtSources/Animations/FrameBakeSources/UnitFrameRedraw20261212/generation-index.json)。以上均为 Edit Mode 采样。
飞行疲劳翼姿经用户反馈重绘：飞马、飞龙及猎鹰均以A下拍/B明显上拍维持飞行，每帧0.4秒；保留低头疲态、体型、服色及躯干悬空锚点，不能把疲劳画成静止垂翼。[三张上拍源图与提示词](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/wing-correction-prompts.json)。飞龙抬翼超出默认姿态表视口，疲劳双向图采用360世界单位固定视口展示完整双翼。

北境普通步兵疲劳参考：[猎人](../../../media/art/hunter-bow-redraw-20261112/reactions.png)扶腿喘息并垂短斧，[边防军](../../../media/art/fatigue/northern-border-guard-fatigue-native-frames.png)双手扶接地长矛，[射击军](../../../media/art/northern-streltsy-horizontal-wind-20261208/Northern_Streltsy-native-poses.png)以接地长柄斧支撑，火枪斜背，[维京人战士](../../../media/art/fatigue/northern-viking-warrior-fatigue-native-frames.png)以接地直剑支撑、垂圆盾。前两者保留背弓和箭袋，射击军保留斜背火枪，维京保留钢盔、金发辫、毛皮披肩与裸手。逐张核对低饱和蓝灰冬衣、象牙毛边、棕手套/靴与衣甲体型，射击军以正式射击帧为材质基准；边防军多余衣扣、维京额外胸带金属扣已修正。

四套均独立双帧、每帧0.8秒，呼吸由头肩/胸部小幅变化表达，不用整图缩放。正式帧偏移对齐普通待机A靴底及双脚支撑中心；服色、头身、武器与手部握点按同尺度对照核验。[猎人全姿态](../../../media/art/northern-shared-uniform-20261207/Northern_Hunter-native-poses.png)、[边防军全姿态](../../../media/art/northern-shared-uniform-20261207/Northern_BorderGuard-native-poses.png)、[射击军全姿态](../../../media/art/northern-streltsy-horizontal-wind-20261208/Northern_Streltsy-native-poses.png)、[维京全姿态](../../../media/art/fatigue/northern-viking-warrior-all-poses.png)为正式Controller固定镜头Edit Mode采样，含普通/疲劳、全部动作、左右镜像及红蓝染色，未进入游戏。

猎人、边防军、射击军、剑盾维京及巨斧维京的当前疲劳原图与运行图沿各外观Fatigue子目录镜像保存，运行图按各自正式布局与帧倍率导出并带Mip，均满足当前地图最大缩放需求。猎人疲劳时扶膝喘息，低头闭眼时毛领随肩膀下沉，双靴保持着地。见[猎人双向姿态对照](../../../media/art/idle-redraw-20261213/northern-hunter-native.png)。[描边制作提示词](../../../../ArtSources/Animations/FrameBakeSources/northern-outlines-2026-11-08/final-prompts.json)保留此前描边修正过程，画风重绘历史另见northern-swordsman-style-2026-11-08/generation-history.json。

北境施法步兵与巨兽疲劳参考：[苦修士](../../../media/art/fatigue/northern-ascetic-fatigue-native-frames.png)双手扶木杖、保留赤足与破袍；[冰女巫](../../../media/art/fatigue/northern-ice-witch-fatigue-native-frames.png)扶冰晶法杖与腿部、保留雪花冬裙；[正教牧师](../../../media/art/orthodox-priest-2026-11-09/fatigue-native-frames.png)倚三横十字法杖、保留高冠与金边披带。胸肩小幅变化表达呼吸，双脚保持各自普通待机支撑基线，无新增漫画标记或施法光效。

[僧侣战士](../../../media/art/fatigue/northern-warrior-monk-fatigue-native-frames.png)保持骑乘，骑手俯向棕马颈部、长矛及十字纹马衣完整；[半猛犸](../../../media/art/northern-half-mammoth/redraw-fatigue-poses.png)低头扶矛，四蹄前后错开，露出远侧后蹄，胸肩和口部的小幅起伏表现呼吸；[北极熊](../../../media/art/fatigue/northern-polar-bear-fatigue-native-frames.png)保持四足静立，低头张嘴喘息，深蓝围巾与自然熊体比例保留。地面大型主体保留原有多格落脚基线，马具、矛尖、巨角与四肢未用包围框归一化。

上述十二帧沿普通待机A逐张复核，苦修士多余肩部补丁已移除；北极熊根据躯干与爪掌比例使用正式单帧倍率配准，保持呼吸双帧稳定。原图及运行图沿Originals/Resources镜像路径，运行精度按正式布局和最大地图缩放导出；本轮全部原图满足需求。[制作提示词及修正](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/northern-casters-beasts-prompts.json)，各单位文档提供包含普通、疲劳、行动、受击的完整镜像染色对照。全部为Edit Mode生产Controller证据，未进入游戏。

射击军与两类维京人当前描边以剑士及威尔的外轮廓和内部结构线为参照，在正式地图导出精度下保留黑色线条；风痕和枪口火光保持轻透。此前描边修正以180视口、3像素/世界单位采样，上排修正前、下排当次修订运行图：[northern-hunter](../../../media/art/northern-outlines-2026-11-08/Northern_Hunter-outline-before-after.png)、[northern-border-guard](../../../media/art/northern-outlines-2026-11-08/Northern_BorderGuard-outline-before-after.png)、[northern-streltsy](../../../media/art/northern-outlines-2026-11-08/Northern_Streltsy-outline-before-after.png)、[northern-viking-warrior](../../../media/art/northern-outlines-2026-11-08/Northern_VikingWarrior-outline-before-after.png)、[northern-viking-axeman](../../../media/art/northern-outlines-2026-11-08/Northern_VikingAxeman-outline-before-after.png)。猎人与边防军沿本节的沙漠阵营风格与共用冬装对照。

[冰霜巨龙](../../../media/art/fatigue/northern-frost-dragon-fatigue-native-frames.png)保留冰白青鳞、白翼膜和深蓝外翼带，[冰霜双足飞龙](../../../media/art/northern-dye/frost-wyvern-fatigue.png)保留银白叠鳞、蓝灰翼膜和星徽颈布。疲劳时两者均低头张口喘息，双翼 A 下拍、B 上拍，每帧 0.4 秒。双翼即前肢，后足保持悬空。躯干与骨盆对齐普通待机 A，上拍横画布使用独立倍率补偿。[巨龙全姿态对照](../../../media/art/fatigue/northern-frost-dragon-all-poses.png)使用 260 世界单位宽视口以容纳翼尖。[双足飞龙全姿态对照](../../../media/art/northern-dye/frost-wyvern-poses.png)按固定镜头从上至下展示蓝队朝右、蓝队朝左、红队朝右、红队朝左。

北境骑乘疲劳参考：[熊骑兵](../../../media/art/fatigue/northern-bear-cavalry-fatigue-native-frames.png)骑手俯身扶腿、扶竖直月刃斧，保留熊头甲、圆扣毛领、几何纹鞍毯；[波耶铁骑](../../../media/art/fatigue/northern-boyar-cavalry-fatigue-native-frames.png)保留尖顶钢盔、银灰板甲、背弓箭袋与双奶油边深蓝披风，骑手低头扶腿。两者保持骑乘、原鞍具和坐骑比例，四爪/四蹄稳定；呼吸双帧各0.8秒，不整图缩放喘息。[熊骑兵全姿态](../../../media/art/fatigue/northern-bear-cavalry-all-poses.png)、[波耶铁骑全姿态](../../../media/art/fatigue/northern-boyar-cavalry-all-poses.png)含普通/疲劳、行动、受击及双向红蓝染色。

上述八张透明完整成稿与[制作提示词](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/northern-flyers-cavalry-prompts.json)已归档，源图与运行图沿Originals/Resources的本外观Fatigue子目录镜像保存并按正式布局导出，运行图带Mip。本批源图均满足当前最大地图缩放需求。原有普通姿态及其布局保留；当前媒体均为Edit Mode生产Controller采样，非游戏截图。
哥布林疲劳参考：[小子](../../../media/art/fatigue/goblin-boy-fatigue-native-frames.png)低头扶腿、放低木棒并垂破方盾；[掷矛兵](../../../media/art/fatigue/goblin-javelin-thrower-fatigue-native-frames.png)右手倚接地标枪、左臂垂圆盾，保持原来的持械分工；[重装哥布林](../../../media/art/fatigue/goblin-armored-goblin-fatigue-native-frames.png)保留铆钉钢盔、拼甲、红围巾与鸢盾，持斧前臂扶腿、斧头放低。绿色皮肤、尖耳、草裙或衣甲、盾形及木材色沿各自普通A保持，疲劳没有新增衣装或漫画标记。

[萨满](../../../media/art/fatigue/goblin-shaman-fatigue-native-frames.png)在普通佝偻姿态基础上更深俯身低头，扶腿及骨弧杖喘息，保留破棕袍、羽饰、串珠、垂布与腰包；[大祭司](../../../media/art/fatigue/goblin-high-priest-fatigue-native-frames.png)双手倚水晶木杖，保留红白羽冠、长垂带、金色圆饰与红白绿三角纹长袍。[食人魔](../../../media/art/fatigue/goblin-ogre-fatigue-native-frames.png)保持粗壮体格，双手扶粗头接地的木棒，保留红肩带、腰绳、破布与皮护腕/脚缠带。六套均为独立双帧各0.8秒，以胸肩和头部细小变化表达呼吸，不整图缩放；正式帧沿各自普通A的现有倍率和脚底支撑配准，食人魔沿多格基线保留体量。

当前完整姿态与红蓝镜像：[小子](../../../media/art/fatigue/goblin-boy-all-poses.png)、[掷矛兵](../../../media/art/fatigue/goblin-javelin-thrower-all-poses.png)、[重装哥布林](../../../media/art/fatigue/goblin-armored-goblin-all-poses.png)、[萨满](../../../media/art/fatigue/goblin-shaman-all-poses.png)、[大祭司](../../../media/art/fatigue/goblin-high-priest-all-poses.png)、[食人魔](../../../media/art/fatigue/goblin-ogre-all-poses.png)。食人魔采用240世界单位固定宽视口保留所有举棒动作的棒头，其余沿各自同尺度默认姿态表；全部为Edit Mode生产Controller采样，非游戏截图。六套普通全身Preview从各自现有原图重建。

十二张完整源图与运行图沿Originals/Resources的本外观FlatFrames/Fatigue子目录镜像保存，按正式动画/布局与当前最大地图缩放导出并带Mip，本批源精度均满足需求。[制作提示词与标枪手持械修正](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/goblin-infantry-casters-prompts.json)。原有普通、移动、攻击/技能、受击与独立法术特效配置保留。

[蝙蝠](../../../media/art/fatigue/goblin-bat-fatigue-native-frames.png)低头喘息并持续A下拍/B上拍，每帧0.4秒，保留褐毛、浅颈毛、粉耳与翼指和深褐翼膜；身体沿悬空躯干锚点配准。[重装野猪骑士](../../../media/art/fatigue/goblin-armored-boar-rider-fatigue-native-frames.png)与[野猪骑士](../../../media/art/fatigue/goblin-boar-rider-fatigue-native-frames.png)保持骑乘，前倾低头并低垂砍刀，每帧0.8秒，四蹄沿原基线；前者保留原简鞍、赤脚、拼甲、红围巾、圆木盾与野猪额甲，后者保留裸上身、草裙、赤脚和无马具的棕毛野猪。

[食人魔战士](../../../media/art/fatigue/goblin-ogre-warrior-fatigue-native-frames.png)以银色柄端接地的直立钉头棒支撑，另一手扶腿，每帧0.8秒；金黄色皮肤、大型体格、红布、交叉胸带及刺甲沿普通A保持。 哥布林臼炮具有构装体被动，保持普通待机与原有操作者、炮管和轮组，不再配置疲劳双帧。

五套完整姿态及双向采样：[蝙蝠](../../../media/art/unit-redraw-20261211/goblin-bat-native.png)、[重装野猪骑士](../../../media/art/unit-redraw-20261211/armored-boar-rider-native.png)、[食人魔战士](../../../media/art/fatigue/goblin-ogre-warrior-all-poses.png)、[野猪骑士](../../../media/art/fatigue/goblin-boar-rider-all-poses.png)、[构装体臼炮普通动作](../../../media/art/constructs/Goblin_GoblinMortar-native-poses.png)。食人魔战士使用260世界单位固定宽视口保留各动作完整棒头，其余采用默认固定镜头；均为Edit Mode生产Controller采样，非游戏截图。[原批次制作记录](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/goblin-specialists-prompts.json)保留各自普通A参考和选稿；当前疲劳源/运行图仅保留其余四套，臼炮疲劳帧已移除。

当前两种野猪骑士的四张疲劳图已修正刀柄：柄尾、闭握手掌、护手中心与刀根沿一条直轴连接，重装骑士保留银色柄尾；武器从握点自然下垂，棕柄不绕手掌折弯。黑色轮廓、衣甲、坐骑与两张呼吸姿态保持；[定向修正与选稿](../../../../ArtSources/Animations/FrameBakeSources/fatigue-weapon-handles-2026-11-08/selected-prompts.json)另行归档。

成长型剑盾英雄疲劳参考：艾略特[一级](../../../media/art/fatigue/republic-elliott-level1-all-poses.png)、[二级](../../../media/art/fatigue/republic-elliott-level2-all-poses.png)、[三级](../../../media/art/fatigue/republic-elliott-level3-all-poses.png)、[四级](../../../media/art/fatigue/republic-elliott-level4-all-poses.png)、[五级](../../../media/art/fatigue/republic-elliott-level5-all-poses.png)的普通/疲劳及全动作红蓝双向对照，均为固定镜头Edit Mode生产Controller采样，非游戏截图。各级俯身低头喘息，以接地直剑支撑，另一臂保留低垂圆盾；金色柄尾、握点、护手与刀根保持直轴，胸肩小幅起伏形成独立双帧，每帧0.8秒。

艾略特五级分别保留蓝白布衣/皮护臂、皮胸甲/钢护臂、肩甲/锁甲/钢手套、全板甲/灰木盾，以及护颊盔/塔徽战袍/金属盾；低级裸手、皮靴和各级蓝披风/金胸针沿各自普通A保持。身体沿本级普通倍率、靴底与支撑中心配准，前倾和屈膝保留自然高度变化，不按长剑或盾牌包围框缩放。[完整十图与制作提示词](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/elliott-prompts.json)保留来源；原图/运行图沿本级FlatFrames/Fatigue镜像目录保存。

轻装长弓英雄疲劳参考：罗宾汉[一级](../../../media/art/unit-redraw-20261213/robinhood-1.png)、[二级](../../../media/art/unit-redraw-20261213/robinhood-2.png)、[三级](../../../media/art/unit-redraw-20261213/robinhood-3.png)、[四级](../../../media/art/unit-redraw-20261213/robinhood-4.png)、[五级](../../../media/art/unit-redraw-20261213/robinhood-5.png)的普通/疲劳及全动作红蓝双向对照，均为固定镜头Edit Mode生产Controller采样，非游戏截图。宽站距半蹲基础上俯身低头，右前臂靠腿仍松握待用箭，左手放低横持长弓；胸肩与头部小幅起伏，每帧0.8秒。保留单弧弓形、黑弦、握把、完整箭杆、箭袋和入鞘直剑，不将弓当直杖接地承重。

罗宾汉瞄准半蹲基准与疲劳逐级保留补丁粗布与无羽软帽、整洁猎装/领巾、短羽帽/绳扣短披风、长羽帽/圆扣长披风/象牙腰带，以及少量叶饰/镶边/叶扣/绯红腰带；四五级仍为宽展长披风，保持轻装体型。橄榄绿衣料、绯红袖裙、灰裤、棕靴、绑带与皮护臂延续各自普通A，黑色外轮廓和内部结构线保持。[逐帧制作记录](../../../../ArtSources/Animations/FrameBakeSources/UnitFrameRedraw20261213/generation-index.json)

威尔五级疲劳以俯身扶腿与接地重锤支撑表达休整，另一手扶直柄，头肩和胸部的小幅变化形成两张独立呼吸画稿；蓝衬衣、皮围裙、棕靴及各级护腕、肩甲、钢盔、金边甲片分别保留。石锤绳结、铁箍和钢锤金边沿各自普通A，不跨级增减装备。五级普通与大篷车共用本级人物疲劳组，车队只在移动期间显示原车体。[一级双帧](../../../media/art/fatigue/republic-will-level1-fatigue-native-frames.png)、[二级](../../../media/art/fatigue/republic-will-level2-fatigue-native-frames.png)、[三级](../../../media/art/fatigue/republic-will-level3-fatigue-native-frames.png)、[四级](../../../media/art/fatigue/republic-will-level4-fatigue-native-frames.png)、[五级](../../../media/art/fatigue/republic-will-level5-fatigue-native-frames.png)及[全部动作索引](../../../Project/Units/republic/rep-will.md)为固定镜头、红蓝与双向Edit Mode生产Controller采样。保留本级普通A倍率，以靴底排除接地锤头登记；源图一级至三级及五级为1254方形→运行344方形，四级1266×1243→344×338，均保留完整透明画布，双帧0.8秒。普通等级预览由普通横持待机重建为512方形；完整原图、正式配准及[内置imagegen提示词](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/will-prompts.json)归档。

卡尔五级疲劳以俯身屈膝、低头喘息及放低双手合握大剑表现休整，剑尖朝上，胸肩与头部在两张独立画稿间小幅变化，每帧0.8秒。低阶锁甲红衣、皮靴到钢护臂/钢靴，高阶开放盔半板甲/闭面全板甲及红肩红膝分别保持；黑色外轮廓和内部结构线沿普通A。身体按同级头盔体量及靴底整体等比配准，正式帧倍率沿普通A；完整三维剑只等比缩放、旋转和平移，低阶沿已用短柄版本的实际注册，高阶保留完整德国剑长柄、额外剑格与剑首，以原手掌前景处理握持遮挡。十张完整源图为1254像素方形，剑体已随人物合成。运行帧按当前战场布局导出，保留完整透明画布与原有脚底配准。[身体提示词](../../../../ArtSources/Animations/FrameBakeSources/fatigue-karl-rigid-2026-11-08/body-registration.json)、[三维剑图层](../../../../ArtSources/Animations/FrameBakeSources/fatigue-karl-rigid-2026-11-08/composition.json)与[五级当前对照](../../../Project/Units/empire/imp-karl.md)保留来源及Edit Mode生产Controller红蓝镜像采样。

构装体被动以[扳手与齿轮](../../../../Assets/Resources/Crown/Art/Skills/Crown_Skill_Construct.png)为共同图标：深海军蓝满底、粗深轮廓、钢灰扳手和齿轮搭配黄铜轮毂，不烘焙外框；完整源图1254方形，按技能栏实际76方形尺寸导出。投石车、弩车、哥布林臼炮和瞭望塔均不再配置疲劳帧，沿普通待机保持器械及操作者结构。当前[投石车](../../../media/art/constructs/Empire_Catapult-native-poses.png)、[弩车](../../../media/art/constructs/Republic_Ballista-native-poses.png)、[臼炮](../../../media/art/constructs/Goblin_GoblinMortar-native-poses.png)普通全动作对照为100张红蓝/镜像Edit Mode生产Controller采样。

罗宾汉五级普通待机现为独立的休闲双帧：侧身、交叉脚点地、单腿承重，前臂搭在竖直英式长弓的上梢，下梢接地；自由手臂自然垂下，手中不持箭。双帧以胸肩、颈部及衣褶小幅变化表现呼吸。原半蹲横弓双帧保留为瞄准模型待机，移动、疲劳、射击、拔剑和受击共享本级原动作。姿势参考仅采用简洁人形动作草图；角色头部尺度、服饰、材质、细描边和各级装备均以原帧为参照，保留弓弦、中央皮革握把、两端缠带及五级弓身叶纹。

罗宾汉普通待机完整原稿保存在各级 FlatFrames 下的 Relaxed 目录，运行图由动画精度导出器生成。普通站姿比瞄准姿态高，靴底与支撑中心按正式帧偏移配准。[逐帧制作记录](../../../../ArtSources/Animations/FrameBakeSources/UnitFrameRedraw20261213/generation-index.json)

[短刀下劈与前刺对照](../../../media/art/longbow-melee-redraw/longbow-guard-native-poses.png)：长弓卫队正式运行帧的固定镜头、同尺度 Edit Mode 生产 Controller 预览，含全部姿态、左右镜像及红蓝染色。近战01正握下劈，风痕由高处收束到右下刀尖；02水平戳刺，短促风痕仅沿刀尖刺出方向。背部木弓保留单一连续弓身、连接两端的弓弦及两处固定带，箭囊独立。完整透明原图沿现有Originals镜像目录归档，[内置image_gen提示词](../../../../ArtSources/Animations/FrameBakeSources/longbow-melee-redraw-2026-11-11/prompts.json)记录最终重绘和留白修正。

五种基础召唤外观52帧本次详细终检（2026-11-13）：战士10/弓箭手11/爆破手11/裸猪10/食人魔10，52完整原图和416正式色向尺度样本已查；弓箭手V弦接箭尾、前刺白楔和食人魔专用宽白下挥已修，食人魔十帧足底按实际2×2配准。短直柄/双握直棒/掌托弹/单引信/裸猪肢体无新明显穿插，五布局保持、资源核验0失败；仅EditMode美术预备。[当前报告](../../../Temp/2026-11-13-Grizzik-BaseGrip-FinalReview-Report.md)。

格里兹克英雄五级55帧当前手部/关节/遮挡终检（2026-11-13）：55完整原图、440当前红蓝/双向/两尺度正式样本及62板已查，空手拳指/召唤掌/扶膝和披风衣甲遮挡正常；已审IdleA/Concept全部保持。未改正式资产，55资源/35动画核验0失败；与六基础62及十五双项157共274张完成本线程详细持握复查，玩法已完成正式接入。[当前报告及总索引](../../../Temp/2026-11-13-Grizzik-HeroGrip-FinalReview-Report.md)。

威尔瞭望塔的完成态发射沿用普通待机塔身。火枪短闪光与火药烟、希腊火喷口和飞行火束使用独立着色器，依据十六种火器外观的实际枪口挂接。希腊火命中使用火焰轻受击。[火器着色器采样](../../../media/art/unit-redraw-20261211/will-tower-weapon-shaders.png)

威尔瞭望塔的木、石施工架及24种完成外观各有六张坍塌图：结构开裂、倾斜断裂、屋顶及构件落下、烟尘展开、烟尘散去、低矮废墟。保留原蓝瓦、蓝旗浅色塔徽、木梁或灰石，以及火枪管/黄铜喷口和瞭望台、射击孔差异。六帧使用共同透明画布与固定地面配准，未逐帧按废墟高度放大。[生产Controller待机及死亡对照](../../../media/art/tower-death-20261116/production-contact.png)。塔受击本体不动，待机虚影反向退散；坍塌不叠加通用重受击渐隐。完整原图及提示词保存在ArtSources/Animations/Work/TowerDeath20261116，切帧完整源按Originals镜像归档。

死亡帧源画布为576×576（512方形单元加32像素透明边），保持原生精度及完整Mip。24种完成塔在最大6×下理论长边需求约583—693像素，源图不足时保留576而不插值放大；施工态需求约422—428像素。该限制只涉及最大倍率下的纹理清晰度，不改变配准、播放帧数或时长。

格里兹克的基础游荡者及二十套融合外观的普通待机、疲劳、轻重受击和两相移动各使用八张独立透明画稿。重绘对照覆盖武装、落脚、骑手与坐骑以及既有风痕。黑夜之花在原有持弓姿态保留贴箭尖的小火芯。索魂人的野猪在第二张疲劳图低头，随后回到站立高度。[动作前后对照](../../../media/art/unit-redraw-20261211/grizzik-wanderer-poses-compare.jpg) · [游荡者](../../../media/art/unit-redraw-20261211/grizzik-wanderer.png) · [黑夜之花](../../../media/art/unit-redraw-20261211/grizzik-night-flower.png) · [索魂人](../../../media/art/unit-redraw-20261211/grizzik-soul-reaper.png)

木施工架使用两张站立和六张坍塌成稿，原站立结构分别表现无斜撑和已加斜撑的阶段。排布沿用四个石脚和原地面配准，坍塌中期的灰褐色碎尘集中在木梁后方及两侧。[正式采样](../../../media/art/unit-redraw-20261211/will-tower-wood-site.png)

带瞭望台和射击孔的希腊火塔、带射击孔的火枪塔各使用十六张独立主体画稿。瓦面使用低饱和度蓝灰色，主体保留木梁、石脚及三处武器开口。发射时使用普通待机塔身，末段坍塌的淡灰尘贴近瓦砾消散。[希腊火塔正式采样](../../../media/art/unit-redraw-20261211/will-tower-greek-fire-lookout-ports.png) · [火枪塔正式采样](../../../media/art/unit-redraw-20261211/will-tower-musket-ports.png)

其余成塔按原武器、瞭望台、射击孔和加固组合逐帧绘制。二十一套完成态与木施工架的 344 张主体图沿用透明画布和共同配准，木、石、蓝灰瓦材质各自着色。每套保留原坍塌次序与按阶段收束的尘团。[塔型前后对照](../../../media/art/unit-redraw-20261211/will-watchtower-redraw-compare.jpg)

