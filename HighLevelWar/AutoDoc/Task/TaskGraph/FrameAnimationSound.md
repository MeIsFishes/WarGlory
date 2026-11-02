# 底层动画音效

## 1. Task图集概览

入口图：FrameAnimationSound。

配置为 `Assets/Resources/BbxCommon/Task/FrameAnimationSound.json`，绑定 TaskContextFrameAnimationEvent。独立于项目业务类型，提交一次动画音效请求后同步成功结束；声音由调用方的输出作用域管理。

## 2. 入口图与关联图

### 入口图：FrameAnimationSound

- json 路径：`Assets/Resources/BbxCommon/Task/FrameAnimationSound.json`。
- 驱动类型：行为树。
- 图内职责：按参数提交一次音效请求。
- 节点摘要：TaskBtRoot 直接调用 TaskOnceFrameAnimationSound。
- 字段来源摘要：Key 读取 Blackboard Audio.Key；Volume 读取 Blackboard Audio.Volume。
- Blackboard 来源摘要：动画帧事件的 Parameters 提供初始值，RandomStrings 可覆盖音效 Key。
- 关联图：无。业务派生 Context 使用绑定其具体类型的图并复用相同节点。
