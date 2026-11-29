# TaskOnceFrameAnimationSound

## 1. 节点声明

TaskOnceFrameAnimationSound；BbxCommon.TaskOnceFrameAnimationSound。

## 2. 节点功能

提交一次可配置音效请求并成功结束。音效由通用动画事件 Context 的输出作用域管理，节点或 Context 回收不截断声音；循环音效必须由实例作用域持有并在实例销毁时停止。扩展播放选项需要 IFrameAnimationAudioOptionsOutput；旧输出仅接受默认选项，拒绝静默丢弃配置。缺失输出、空键或非法参数抛出配置错误。

## 3. 字段列表

- Key，string，音效资源键；不可空，默认 null，空白无效。
- Volume，float，局部音量；不可空，默认 0.7，范围 0—1，0 静音；负数、超过 1、NaN 和无穷值无效。
- Loop，bool，是否循环；可空，默认 false 表示单次，true 表示持续循环直至拥有者停止。
- Pitch，float，播放速度与音高；可空，默认 1；允许大于 0 且不超过 3 的有限值，0、负值、NaN 和无穷值无效。
- PanStereo，float，立体声偏移；可空，默认 0 居中，范围 -1 至 1，负值偏左、正值偏右，非有限值无效。
- Priority，int，声部优先级；可空，默认 128，范围 0 至 256，0 最高，负值无效。
- GroupKey，string，声音生命周期分组，可用于整组停止。
- ConcurrencyKey、MaxConcurrent、ConcurrencyVolumeFalloff 为旧图兼容字段，播放时忽略。
