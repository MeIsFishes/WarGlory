# TaskOnceFrameAnimationSound

## 1. 节点声明

TaskOnceFrameAnimationSound；BbxCommon.TaskOnceFrameAnimationSound。

## 2. 节点功能

提交一次音效请求并成功结束。音效由通用动画事件 Context 的输出作用域管理，节点或 Context 回收不截断声音；缺失输出、空键或非法音量抛出配置错误。

## 3. 字段列表

- Key，string，音效资源键；不可空，默认 null，空白无效。
- Volume，float，局部音量；不可空，默认 0.7，范围 0—1，0 静音；负数、超过 1、NaN 和无穷值无效。
