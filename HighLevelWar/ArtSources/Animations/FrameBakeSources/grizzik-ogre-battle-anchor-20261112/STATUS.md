# 食人魔战锚手当前状态

2026-11-12。战＋弓＋魔，VisualId Goblin_GrizzikFusion_OgreBattleAnchor。已完成11独立完整透明源/运行PNG、7正式预备动画与1正式布局，尚无Unit/Model/Attack玩法绑定，仅EditMode美术；完整三项前十goal active。

18次内置image_gen调用/11采用：1、2、4、5、6、8、10、18、15、16、17。A为唯一体型/色材/质感母版，hash D3B19712F16FDE89DF6D5C4E503516199270E672CD06147348FF1C90520909EF。current仅采用源，iterations为来源追溯，不能批量导入。链过长疲劳稿、重复移动步相、短锚杆投掷、偏黄下砸和薄层背景候选未作为最终源。

光头重躯橄榄绿食人魔，粗铆灰铁胸肩甲/棕皮布/黄褐裙片/深棕裤/蓝布。远手握锚中段缠皮直柄，近手抓链端，短尾露出；圆锚眼/短横杆/长直杆/锚冠/两反曲爪完整。普通/疲劳各双帧，低步真实换腿各0.6秒，横扫向外/下砸向下白风收当前锚冠；投锚远手空掌放开，近手仍握链，链连续连到空中锚眼，无风；轻重后仰不同，死亡素材复用重受击。无硬弓/短刀。

参照当前普通食人魔102.03395与持剑食人魔102.11779主体，采用后者102.1178，2×2实际脚底−43.55651。MapSize109.377808，MapOffset(12.6094942,6.73817635)，FacingCenterX0。完整画布物理高度统一，Scale=max(W,H)/H、q=MapSize/H；排除锚/链/风、按头胸髋与支撑足配准，不逐帧强拉同高。屈身投锚主体93.61262保留自然降低，其他姿态98.49..105.21。

源8张1374×1145、近战2张1536×1024、投锚1564×1006；运行8张788×657、近战2张988×659、投锚1024×659。按既有最大缩放6导出完整UV，不裁留白，不升采样。11Complete/hash/OutputSourceHash/GUID/FullRect/采样、7Validate/正式Sequence/时钟/条件/受击声音和Crown规范相对路径登记通过。

固定生产Controller viewport280/center(0,20)，蓝0x497DCD/红0xD34B3F，高3/低1.2px每地图单位。新22中性、88红蓝两向两尺度、24同类参照共134格/24板全部查看；6正式媒体复看，材质与握点链眼放大图已查看。QA青线标2×2脚底−43.55651，原预览灰线−19只作旧引导，不当新单位足底。链段透视/遮挡随动作变化，不宣称逐像素等长或完整飞行已实现。

第一次Plan保存manifest遇Win32 IO1224，7资产/布局/11源导入已成功；核对实态后仅重跑公开Plan/导出恢复，未重复建资产。后续Refresh0错误0警告，Finish/首预览既有12资源重名警告，末边界Console0。原1223动画/GUID、所有旧布局及非单位字段、2509旧manifest条目完全保留；只新增7动画/1布局/11条目。无手工meta、无专属参数Editor脚本，无玩法代码/CSV/Task改动。

精确请求与hash见generation-index.json，模式内置image_gen。证据AutoDoc/Temp/Grizzik/evidence/ogre-battle-anchor-production-20261112/，报告AutoDoc/Temp/2026-11-12-Grizzik-OgreBattleAnchor-Production-Report.md。未Play/验真实跨格虚影、死亡生命周期或动态链锚飞行；PrimaryAttack为空ProjectileId预备配置，不能视为可用单位。

