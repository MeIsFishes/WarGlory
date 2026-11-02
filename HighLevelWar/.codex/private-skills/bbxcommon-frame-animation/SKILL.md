---
name: bbxcommon-frame-animation
description: 配置、预览或排查底层逐帧动画及事件时使用
---

# 底层逐帧动画

逐帧作者配置使用 `FrameAnimationAsset`；项目可派生资产保存业务元数据。`FrameAnimationSequence` 保存完整帧、时长、配准、UV、事件和显式依赖。`FrameAnimationRuntime` 是资源框架准备的内存产物，不是播放器；业务仍提供时间和事件帧推进规则。

## 配置与事件

- 资源 Key 是不含路径和扩展名的文件名，区别于业务 Id。帧引用 SpriteKey，Seconds 必须为正有限数；Scale、UV、偏移和地面位移通过 `Validate()` 校验。
- 事件 Frame 从 0 开始，TaskKey 指向同步完成的 Task 图；Parameters 复用 TaskBlackboardInjection 的 `Key,Type,Value;...` 格式，RandomStrings 在参数后覆盖同名字符串。
- 通用图 `FrameAnimationSound` 绑定 `TaskContextFrameAnimationEvent`，使用 `TaskOnceFrameAnimationSound`；Key/Volume 通常读 `Audio.Key`/`Audio.Volume`。通过 IFrameAnimationAudioOutput 输出，声音生命周期由调用方的输出作用域管理。
- 业务可派生 Context，但图的 BindingContext 必须与传入实例的具体类型一致。业务图直接复用底层音效节点，不使用 RunTask 把派生 Context 传给通用 Context 图。
- 经 TaskApi 池化创建/回收 Context。`FrameAnimationEventInvoker.Invoke` 应用参数并执行 Task；需在参数后写入业务保留字段时使用 Prepare → 业务注入 → InvokePrepared，避免每个事件创建捕获委托。Context 回池不会终止已提交的声音。
- 节点与 Context 新增、导出和图配置遵循 [Task 工作流](../task-workflow/SKILL.md)。底层不引用项目单位、战斗事件或投射物类型。

## 加载与持有

业务只经 ResourceApi：`AcquireAnimationAsync(key,token)` 返回 AnimationLease；`TryAcquirePreparedAnimation` 仅命中内存，不同步加载。FrameAnimationResourceScope 可管理一批准备请求，调用方 Dispose 后归还租约，取消某请求不取消其他消费者的加载。

热播放使用租约的 Runtime.FrameAt、Sequence、EventsAt 和 SpriteAt；不要再次 LoadSprite 或解析作者配置。显示在 UI 上的帧用 `FrameAnimationViewResources.Bind` 持有，替换/关闭时清理图像后释放；材质持有纹理时使用 `RetainAnimationSprite` 并在解除材质引用后 Dispose。暂停或静态末帧仍算使用中。

FrameAnimationCacheSettings 提供视觉缓存软预算。超限只淘汰空闲 LRU，活动/显示中/旧 LoadSprite 外部共享资源继续保留；0 表示不保留空闲动画。`GetAnimationCacheStats` 观察预算、常驻、外部共享和待释放；`TrimUnusedAnimations(true)` 清理全部空闲项，不强卸载活动资源。音频与 Task 原有缓存不计入该视觉预算。

通用音效节点的固定键和随机候选在准备阶段提取并预载；其他动态事件依赖应在 Sequence.Dependencies 显式声明 Sprite/Audio/Task。不能假定框架能从任意业务节点推导资源。来源、Key 与原有加载 API 见 [资源 skill](../bbxcommon-resource/SKILL.md)。

## Editor

`BbxCommon/Frame Animation` 搜索资源 Key、Id、文件名和路径，支持 Edit Mode 播放/暂停、逐帧、循环、速度、时间条、事件标记与缓存统计。窗口默认不执行事件 Task；业务特殊渲染通过 IFrameAnimationPreviewExtension 扩展，不修改底层窗口来识别项目类型。

窗口预算调整作用于当前域；持久配置编辑 FrameAnimationCacheSettings 作者资产，经原数据加载生命周期生效。

选中作者资产，使用 `Assets/BbxCommon/Export Frame Animation JSON` 导出通用序列到 Mod；JSON 文件名沿用资源 Key，格式标识为 `BbxCommon.FrameAnimation`，Version 为 1。Assets 是作者源，导出 JSON 不作为第二份作者源。导入/迁移后沿原 ResourcesDictionaryBuilder 导出并刷新 Editor 索引。

修改资源底层、处理序列化迁移或排查版本/共享资源问题时，读取 [开发约束](developer-docs/lifecycle.md)。
