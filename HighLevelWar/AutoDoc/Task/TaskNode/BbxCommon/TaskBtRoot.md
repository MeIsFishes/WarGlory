# TaskBtRoot

## 1. 节点声明
TaskBtRoot；BbxCommon.TaskBtRoot。

## 2. 节点功能
行为树入口，驱动第一个子节点并返回其状态；无子节点时成功。

## 3. 字段列表
- Tasks，TaskConnectPoint；可空，默认空连接；空时成功，多于一个时仅执行第一个。
