# TaskNodeSelector

## 1. 节点声明
TaskNodeSelector；BbxCommon.TaskNodeSelector。

## 2. 节点功能
按配置顺序尝试可进入子节点；失败继续下一个，首个成功即成功，全部失败或无子节点时失败。持续节点未结束时保持运行。

## 3. 字段列表
- Tasks，TaskConnectPoint；可空，默认空连接；依连接顺序选择，空时失败。
