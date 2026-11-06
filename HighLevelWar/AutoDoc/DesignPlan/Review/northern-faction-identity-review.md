## 1. 实现方式

新增北境阵营选择与本地AI、三级专属总部和雪地雪松，扩展四阵营外观权重并保留原地形与公共升级规则。

## 2. 验收

### 2.1 验收方式

流程log验收，主代理通过既有CrownMenuStageEntry/GameStageEntryLauncher进入Main及CrownBattleStageGroup、forest-ridges。与SP、经验、贡品、维护、狂信、一本共享趟次01/02，趟次03补充同一猎人的真实跨地形移动。本篇归档共享操作证据，其他篇分别摘录自身原编号结果。未要求游戏内截图，美术采用正式资产编排和实际动态录像多帧检视。

### 2.2 美术资产验收

| 本篇编号/case | 正式资产与编排证据 | 结果 |
| --- | --- | --- |
| ART-01／WORLD | `Crown_Terrain_Faction_Northern_Snow`632×632、FieldScale4；`Crown_ForestTemplates_Northern`1616×808、4×2八个独立模板，单独SourceUv/Bounds。FactionTerrain JSON经阵营表、ResourceApi、原地表/树林组合器绑定。实际新对局HQ影响3、RGBA(0,0,0,1)，雪地、雪松、暖土交叉路与中立/旧地表连续；浅色人物深轮廓清楚 | 通过（修正1后） |
| ART-02／HQ | `Crown_HQ_Northern_1/2/3`752×752完整图，Headquarters CSV与hq-northern空间/布局索引、两段正式升级绑定。原木积雪哨所→木石连体堡垒及礼拜堂→白石红塔蓝金圆顶宫殿，三级紧凑实心无庭院。三处旗布区域染红，雪顶与圆顶保留；首帧Offset抵消源/目标静态偏移，末帧归零 | 通过 |

主代理解码查看[一级到二级](../media/2026.11.06/northern-faction-identity/review/northern-hq-1-2.mp4)第1/24/48/64帧与[二级到三级](../media/2026.11.06/northern-faction-identity/review/northern-hq-2-3.mp4)第16/40/64帧；各8秒采集64帧、0丢帧，2fps慢放32秒。检查源静态、烟尘/锤击、目标静态及雪/路/林实际组合，未用静态图存在替代动态验收。

### 2.3 程序功能验收

| 本篇编号/case | 实际操作与输出 | 结果 |
| --- | --- | --- |
| FUNC-01／START | 真实菜单4旗，设置下拉Empire/Republic/Goblin/Northern并点击北境后Start；显示北境之民、前哨站、两个猎人，四单位名册。AI本地northern-voivode四候选有款可招，59贡品拒60，预计可支配黄金20不足维护25时拒绝 | 通过 |
| FUNC-02／UPGRADE | 同一总部正式Upgrade命令两次，300食物100金、600食物250金，各经过一个己方回合；等级2/3名称领主堡垒/沙皇宫殿。含本地图普通据点人口容量30→35→40，模型和公共产出同步 | 通过 |
| FUNC-03／TERRAIN | 同一猎人#3经真实移动队列5,5→4,5平原费1；4,5→5,5道路费1；分回合接近后2,5→2,6树林费2，移动实际spent对应1/1/2 | 通过 |

四阵营全量/观察/实时投影分别得到0/1/2/3，北境增量与演出快照仍3，全中立Fill全部-1；静态地图按Northern HQ模板得到3。玩家疆域继续按玩家数，未把四个阵营当四个玩家。旧普通据点17份布局显式包含Northern状态，复用Empire对应完成/施工素材，无运行时回退猜测。

## 4. 详细审查意见

结论：通过。初始代码round1发现总部端点配准/染色，修正后round2通过，包括旧Republic/Goblin图集SourceUV保留及三条Northern布局索引。首次实际验收仍发现两个影响生产者competitors固定3，已记录initial；修正趟次1改枚举数量，round3通过，主代理重新执行静态/观察/增量/快照、中立和实际地图，失败已闭合，无第二趟必要。

沿原DataApi、GameStage、UI Builder/UiSceneExporter、完整据点/地形管线与公共升级规则，未新增平行地图或升级System。RGBA将中立改为四权重余量，shader仍保留原地形语义。UI旗帜及AI角色资料完整，局部源色调色不使圆顶跟旗布变色。编译曾被ILPP管道故障阻塞，用户通知恢复后已确认新程序集、官方刷新0错误；域重载Bridge菜单错误为既有Editor问题，清理边界后的业务演出无新错误。三总部及本次地表已归入现状文档，未声称高阶兵种或严寒已实现。
