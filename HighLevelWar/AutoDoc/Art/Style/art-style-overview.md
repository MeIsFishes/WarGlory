# 王冠与宪章美术风格总文档

## 1. 核心风格
有深色轮廓和绘画质感的中世纪幻想战棋，使用草地棋盘、金属装备与海军蓝黄铜界面。

## 2. 形状与线条
地图为正方格；人物和装备外轮廓较深，内部保留金属高光、衣料褶皱与皮革纹理。面板是直线长方形和切角金色边框，字号与信息留白层级明确。

## 3. 色彩规范
### 3.1 整体色彩设计
地图以草绿、土黄和水蓝为主；界面深蓝底配纸白文字和黄铜边框。衣料源色为帝国绯红、共和国青绿或蓝，运行显示可随玩家选色改变，明暗纹理保留。肤色、皮革、金属与浅色徽记使用独立色系；同源色域装饰可能同时换色。

帝国衣料以中暗、克制的红色为主，配象牙白衣边、深棕皮革和冷灰钢铁。不同动作的色调比较保持同背景、同比例和同玩家色，分别辨认衣料、肤色、金属和浅色滚边。代表色#A83248是默认玩家色；衣料原图仍保留受光与阴影层次。

### 3.2 代表色
| 名称 | HEX / Alpha | 用途 | 搭配规则 |
| --- | --- | --- | --- |
| 深蓝 | #0E1724 / 1 | 页面底色 | 配纸白文本 |
| 纸白 | #E8DBB5 / 1 | 主要文字 | 配深蓝面板 |
| 绯红 | #A83248 / 1 | 默认帝国玩家色 | 金属和浅色徽记保留 |
| 青绿 | #299E91 / 1 | 默认共和国玩家色 | 与绯红区分 |
| 紫罗兰 | #A567CC / 1 | 玩家色预设 | 与金黄配对实机核验 |
| 金黄 | #D5AD43 / 1 | 玩家色预设 | 保留衣料明暗 |

## 4. 整体风格样图参考

美术文档的参考展示集中在以下9张项目现有素材，分别覆盖人物、界面、建筑与环境的共同视觉语言。各模块保留文字规格与资源路径；动作制作记录由[兵种人物规格](../Modules/units/units.md#5-人物规格)维护。样图只说明所列特征，不代表整组动画或完整界面已经验收。

| 样图 | 来源或项目内路径 | 参考特征 |
| --- | --- | --- |
| ![持矛民兵](../../../Assets/Resources/Crown/Art/Units/Crown_REP_PMIL.png) | Assets/Resources/Crown/Art/Units/Crown_REP_PMIL.png | 深描边、布料与金属分色、塔楼徽记 |
| ![面板](../../../Assets/Resources/Crown/Art/UI/Crown_UI_Panel.png) | Assets/Resources/Crown/Art/UI/Crown_UI_Panel.png | 深蓝纹理、黄铜切角边框 |
| ![弓箭手](../../../Assets/Resources/Crown/Art/Units/Previews/Crown_IMP_BOW_Preview.png) | Assets/Resources/Crown/Art/Units/Previews/Crown_IMP_BOW_Preview.png | 成年主体比例、中暗红衣料与完整长弓轮廓 |
| ![羊皮纸](../../../Assets/Resources/Crown/Art/UI/Crown_UI_Parchment.png) | Assets/Resources/Crown/Art/UI/Crown_UI_Parchment.png | 暖纸纹理、纸边与正文留白 |
| ![地图桌背景](../../../Assets/Resources/Crown/Art/UI/Crown_Menu_Backdrop.png) | Assets/Resources/Crown/Art/UI/Crown_Menu_Backdrop.png | 中世纪地图桌主题与绘画背景材质 |
| ![主城](../../../Assets/Resources/Crown/Art/Buildings/Crown_HQ_2.png) | Assets/Resources/Crown/Art/Buildings/Crown_HQ_2.png | 石墙、木构与旗布分材质，斜俯视建筑体量 |
| ![据点村庄](../../../Assets/Resources/Crown/Art/Buildings/Crown_Village_Cross5.png) | Assets/Resources/Crown/Art/Buildings/Crown_Village_Cross5.png | 开放庭院、屋舍组合与透明外轮廓 |
| ![草地](../../../Assets/Resources/Crown/Art/Terrain/Crown_Terrain_Plain_Quiet.png) | Assets/Resources/Crown/Art/Terrain/Crown_Terrain_Plain_Quiet.png | 低对比草绿底纹与地表色彩 |
| ![森林](../../../Assets/Resources/Crown/Art/Terrain/Factions/Crown_ForestTemplates_Empire.png) | Assets/Resources/Crown/Art/Terrain/Factions/Crown_ForestTemplates_Empire.png | 深浅绿色树冠组合、疏密变化与透明树脚 |

## 5. UI设计风格
全项目使用同一套海军蓝黄铜界面，普通窗口压暗绘画底纹，操作按钮复用结束回合的蓝金图片，均用九宫格保留边角。正文信息区使用降低亮度的暖羊皮纸与深墨字，纸面保留纹理。悬停/选择偏暖，按下偏暗，禁用灰暗；正文使用Noto Serif CJK SC，符号回退至Noto Sans，授权文件随字体保存。按钮文字与可见金边保留间距。生产页使用纵向列表和右侧立绘。

## 6. 人物设计风格
全身单主体透明PNG，装备轮廓区分长柄武器、弓弩、法杖、骑兵与攻城机械。棋盘和详情使用同一组主体图，血量变化不切换成多人单位图。衣料染色与玩家所属关联，阵营身份不以颜色单独承担。

## 7. 场景设计风格
俯视地形纹理与略有立体感的建筑棋子组合。大本营按等级增加结构复杂度，村庄以围栏、庭院和屋舍交代整体范围；地图预览沿用实际地貌与建筑表现。

按主题查阅[美术模块导航](../Modules/crown-and-charter/crown-and-charter.md)。各资产尺寸、动作和界面编排由具体模块维护，本篇保留全项目共同视觉语言。
