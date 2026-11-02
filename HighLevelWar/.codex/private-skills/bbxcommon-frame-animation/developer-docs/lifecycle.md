# 生命周期与迁移约束

入口为 `ResourceApi.FrameAnimation.cs`、`FrameAnimationAsset.cs` 和原 ResourceManager 的 `ResourceManager.FrameAnimation.cs` 部分；它与原 LoadSprite 共用资源记录，不存在第二套贴图缓存。

- 注册作者资产只登记小型定义与图片 Key，不加载全部图片。Resources 定义及目录 JSON 共用内存序列；目录 JSON 必须通过格式/版本和业务扩展校验。
- 缓存以 Key、来源索引代次区分，索引刷新使新请求获得新版本；旧租约的已复制帧/事件数据保留到归还。Editor 导入会改变 Unity 原资产对象，预览窗口在 ProjectChanged 时先释放预览再刷新索引。
- 同版本请求共享准备结果。消费者取消只释放自己的持有，准备任务仍负责清理半成品；失败移除条目，使后续申请可重试。共享 Sprite 加载结果保留一次临时持有，直到其他等待方有机会建立租约。
- Directory 文件 I/O 在线程池读取；使用 Editor/player-loop 驱动查询已完成的 I/O，在主线程创建 Unity 对象。Edit Mode 不依赖普通 Task 等待 UnitySynchronizationContext 持续推进。
- 按唯一 Texture 实例计量，重复帧、同纹理和资源别名去重；元数据使用保守估算。原始 LoadSprite 没有 Release 契约，按外部钉住处理；不能仅清字典就宣称释放了原生资源。
- 活动动画的租约与实际 Image/RawImage/材质引用分别持有；淘汰动画后仍显示的单帧可继续存在。关闭显示引用后才归还帧租约，最后引用释放才卸载/销毁纹理；运行时 Destroy 的延迟释放单列 PendingRelease。
- 实际卸载按 MaxPrepareOperationsPerTick 分批执行。首次登记取 Profiler 与 graphicsFormat/mip/副本估值的较大值；Editor 的 AssetDatabase 可能保留 UnloadAsset 对象，这些字节仍计入 PendingRelease。再次使用同一对象时撤销待释放账目，不能重复计量。
- 同时用于静态模型和动画的图片，静态调用者沿原 LoadSprite 显式钉住；不能仅凭某 Key 出现在动画中就取消静态使用者的加载或持有。数据组卸载会退出运行时新申请入口，Editor 独立资产预览可以重新申请。
- Task Context 的注册字段值也包含运行对象快照，回池必须清理注册值和黑板，业务派生 OnContextCollect 要调用基类。具体 Context 的 EField 注册不能因继承发生枚举索引覆盖。
- 迁移前保存通用序列、事件、随机池、业务元数据及 SerializeReference 扩展快照。通过 Unity Editor 序列化保存并重载比较，不手写 .asset YAML 或 .meta。Task 节点全名/Context 改动必须同步 .task.setting 并运行既有转换和元数据导出。
- `FrameAnimationVerification` 是可复用的 Edit Mode 验证入口，覆盖纯查询、Context、通用音效、并发、取消、来源版本、共享纹理、预算、失败恢复和真实原生回收。其测试配置通过受控临时索引使用真实资源加载器，结束恢复原索引；不启动 Play Mode。

本 skill 不要求新增统一播放状态机。任务涉及业务时钟或新的事件补发规则时，单独界定需求，不把它们附加到资产格式迁移中。
