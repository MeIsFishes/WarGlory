# UiPreviewFocus

## 1. 组件用途

让键盘聚焦触发条目详情，鼠标点击不会锁住详情。

## 2. 基本使用流程

将组件放在条目可选按钮上，引用保存到 View。Controller 在初始化时绑定 Changed，在回调中读取当前条目。

## 3. 配置项

### Changed

- 描述　聚焦变化回调
- 默认行为　空引用不触发业务回调
- 配置值说明　传入 Action<bool>，true 代表键盘选中，false 代表失焦或节点禁用。

### Active

- 描述　只读焦点状态
- 默认行为　初始为 false
- 配置值说明　true 表示键盘聚焦，false 表示未聚焦或由鼠标点击选中。

## 4. 常用 API

Changed 在焦点变化时通知调用方，可使用 Active 读取当前状态。

## 5. 使用示例

在英雄条目的 Select 上挂载组件，绑定 m_View.Focus.Changed = active => { if(active) Preview(); }。
