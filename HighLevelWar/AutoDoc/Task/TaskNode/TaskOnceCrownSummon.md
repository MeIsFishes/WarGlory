## 1. 节点声明

TaskOnceCrownSummon；HighLevelWar.TaskOnceCrownSummon。

## 2. 节点功能

同步启动可占格的持续施工，或取消已有施工；成功登记/取消才标记技能生效。启动时记录技能身份，以便持续施法表现选择对应Task和姿态组；跨回合施工关系、完成时间与召唤物寿命由单位状态保存，不由节点等待。

## 3. 字段列表

- SummonId，string，召唤定义标识；条件可空，Cancel=false时必填，建塔图由技能表的 SummonId 列供值，默认null；定义不存在或位置不合法返回失败，Cancel=true时不使用。
- Cancel，bool，施工操作；可空，默认false；false启动施工，true取消当前施工，无可取消施工返回失败。
