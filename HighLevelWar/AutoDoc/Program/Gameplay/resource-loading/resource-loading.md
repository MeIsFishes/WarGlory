# 资源读取与制作源归档

## 1. 核心数据来源

### 1.1 Component

当前无独立 Component。资源索引、来源优先级和缓存由框架管理，业务通过 `ResourceApi` 读取。

### 1.2 Csv和ScriptableObject配置项

`Assets/Resources/ResourcesDictionary.json` 由 `ResourcesDictionaryBuilder.BuildResourcesDictionary` 导出，保存文件名到 Resources 相对路径的对应关系。资源 key 不含目录与扩展名；同名资源不能依靠目录区分业务用途。

运行配置和导出图片沿用 `Assets/Resources/Crown/`。正式动画关联图片的原图保存于项目根目录 `ArtSources/Animations/Originals/`，完整原图不经过 Unity 导入；`ArtSources/Animations/FrameBakeSources/` 仅保存历史制作描述，不参与当前配置和加载。`ArtSources/Animations/manifest.json` 记录原图与派生图路径、校验值、尺寸及共用用途保留原因。其他历史角色制作源、部件图、导入清单、已准备源快照和引用证据仍按所属模块保存在 `Assets/Resources/Editor/Crown/` 的 `ArtSources`、`AnimationSources`、`ArtMedia` 等目录；它们不属于此次完整帧派生导出的迁移范围。文档专用图片仍按项目文档规则保存在 `AutoDoc/media/`。

临时目录回收内容只保留现有制作描述、正式源说明及活动任务实际引用的输入和证据，位于 `ArtSources/RecoveredTemp/` 与 `ReferenceEvidence/RecoveredTemp/`。没有外部引用的临时候选、历史草稿及音频原件已删除。保留媒体采用带内容指纹的 `TempSource_` 文件名，避免与正式制作输入的文件名查找冲突；内容完全相同的文件复用既有副本。当前保留文件的原路径、目标路径及校验值见 `AutoDoc/Archive/temp-cleanup-20261024/delete-unused-archives/retained-sources.json`；旧迁移记录只描述整理历史，不能作为当前文件存在的依据。这些历史制作输入不代表当前动画选图，当前产物仍由正式配置及制作清单确定。

`Mods/*/ModSettings.json` 提供目录资源来源及优先级。配置数据仍通过 `DataApi` 和现有数据组加载。

逐帧动画使用底层 FrameAnimationAsset，CrownAnimationData 只保存业务扩展；FrameAnimationCacheSettings 配置视觉资源软预算。动画定义与 Mod JSON 共用 ResourceApi 的准备、租约和来源版本机制，细节见[逐帧动画](../frame-animation/frame-animation.md)。

## 2. 逻辑驱动

### 2.1 System

当前无独立资源 System。

#### 2.1.1 重要的System顺序依赖

框架资源初始化先于依赖资源的业务数据与表现加载。

### 2.2 StageListener

当前无独立资源 StageListener。

### 2.3 关联Task启动入口

当前无独立 Task 启动入口。动画、音频及表现 Task 使用各自配置中的资源 key，经公开 API 读取。

### 2.4 调用链路梳理

`GameEngineStage.InitReflectionAndResource` 初始化资源系统，业务调用 `ResourceApi`。Editor 文件扫描和 Player 字典导出均排除路径中的 `Editor` 目录，避免制作清单、同名原图及编辑器入口进入运行资源索引。原有 Mod 排序和公开加载接口保持一致。

`ResourceApi.LoadNativeMaterials(resourcesFolder)` 为加载期渲染准备提供 Resources 文件夹内的作者材质与子材质，拒绝空目录参数，避免扫描整个资源树。它不解析目录 Mod 的图片或 JSON，也不改变按 key 读取资源的优先级；普通磁盘 Mod 不包含 Unity 序列化材质。返回的数组由调用方持有，材质是共享资产引用，调用方不得销毁。CrownBaseStage 使用 UI、美术 UI 与字体目录完成去重、预热并保持这些引用到卸载；释放数组引用不主动卸载其他页面仍在使用的资产。

正式动画参数直接维护在 `CrownAnimationData.asset` 中，完整 PNG 通过通用 `CrownAnimationResolutionAssets.ImportSprite` 导入；该工具只处理原图捕获与纹理设置。`SourcePath` 优先返回外部高精度原图，已登记原图缺失时拒绝回退派生图；`RuntimePath` 返回实际 Resources 路径。预览和作者尺寸量测使用完整原图，不读取旧部件描述或角色专属制作清单。

`CrownAnimationResolutionAssets` 根据当前布局、逐帧配准和地图缩放上限生成派生 PNG；同图复用取最大需求，非单位图集及未明确量测的共用用途保留原精度。采样在预乘 Alpha 下完成，再保存直通 Alpha PNG；原图先校验落盘，运行帧保留原路径和 GUID。导入仍使用 TextureImporter，完成后沿原资源字典与 Editor 索引公开入口刷新。运行时不增加读取 ArtSources 的分支。

Editor 完成导入或删除后，使用 `ResourceApi.EditorOperation.RefreshResourcesIndex` 刷新当前索引；通过 `ResourcesDictionaryBuilder` 重新导出 Player 字典。二者分别负责当前 Editor 索引与磁盘上的打包字典。

动画运行时产物保存去重图片引用、累计时长及预解析事件。原 LoadSprite 与动画共用资源记录，原始引用按外部钉住，活动和静态显示帧使用租约保护；只淘汰空闲动画，不在热播放中读盘、解码或全量清理。BbxCommon/Frame Animation 提供 Editor 搜索预览，默认只显示事件而不执行 Task。

## 3. 所属GameStage

资源系统由框架 Game Engine Stage 初始化。CrownBaseStage 及其组合业务 Stage 使用同一框架资源入口。
