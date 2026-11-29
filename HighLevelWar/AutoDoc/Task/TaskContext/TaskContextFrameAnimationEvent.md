# TaskContextFrameAnimationEvent

## 1. TaskContext声明

TaskContextFrameAnimationEvent；BbxCommon.TaskContextFrameAnimationEvent。非抽象，允许业务派生扩展。

## 2. 使用场景

承载一次通用动画帧事件的动画、帧位置与音效输出。适用于通用音效图，也作为业务动画事件 Context 的共享输入。输出作用域独立持有声音，事件结束不会自动终止已提交音效。

同样用于实例创建、交互及普通提示的音效图；非逐帧请求可不提供 Animation。需要循环、音高或声像等选项时，AudioOutput 必须实现可选扩展 IFrameAnimationAudioOptionsOutput；循环句柄由实例持有并在实例销毁时停止。

## 3. 字段列表

- Animation，FrameAnimationAsset，源动画配置；条件可空，正式动画事件需要提供，独立节点验证可空，默认 null。
- Frame，int，当前事件帧的零起始索引；不可空，默认 0，0 表示首帧，正式事件必须在动画帧数范围内。
- AudioOutput，IFrameAnimationAudioOutput，音效输出契约；条件可空，音效响应不可空，其他事件可空，默认 null。
