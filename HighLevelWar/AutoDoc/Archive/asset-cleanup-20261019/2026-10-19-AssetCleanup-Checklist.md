# 2026-10-19 资产归档与清理检查清单

- [x] 通过：盘点临时目录、散落资产、源文件/导出文件和引用，记录基线。
  - 初始 Temp 有 54,879 个文件、约 11.59 GB；Evidence/unity-baseline-paths.json、unity-baseline-guids.json、external-paths.json 记录原路径及 GUID。
- [x] 通过：正规收纳仍需保留的制作原件、合成图片、登记与引用证据。
  - 13,837 个文件归档到 Assets/Resources/Editor/Crown；运行导出文件沿用原正式目录。映射与原始哈希见 Evidence/plan.json。文档专用图片仍按规则保留在 AutoDoc/media。
- [ ] 未通过（部分完成）：清理废弃资产、临时 Python、备份和导入中间产物，不手动编辑或删除 .meta。
  - Unity 工具删除 3,182 个无引用预览/中间文件、212 份无当前消费方且引用退役精灵的旧 JSON、13 个空制作目录及空 Assets/Editor；媒体目录移除 83 个临时 Python。9 对旧场景/元数据整体交给 Unity 清理，未编辑元数据正文。Temp 内尚有临时脚本及中间文件；删除被自动审批拒绝，未执行，详见末项。
- [x] 通过：GUID、文件路径、资源键、配置、生产源/导出关系验证；不进入游戏。
  - Evidence/unity-validation.json：18,609 个保留原资产 GUID 一致；13,837 个归档文件已导入；795 个序列化文件的 215 个 GUID 可解析；698 个动画、6,916 帧校验通过。
  - Evidence/final-static-validation.json：2,390 份源 JSON、37,929 处精灵键引用无缺失；10,645 个图像/音频哈希一致，待删除产物全部消失。
  - Evidence/final-prepared-source-validation.json：105 份准备源快照与正式输入逐字一致。Evidence/final-documentation-link-validation.json：文档链接错误为零。
- [x] 通过：框架边界审计，沿用现有 ResourceApi、Editor 导入器和 Bbx 导出流程。
  - 仅补齐框架 Editor 扫描与原资源字典导出的 Editor 目录排除；使用 ResourcesDictionaryBuilder 和公开索引刷新入口，无平行加载器、资产格式或手写序列化产物。
  - Evidence/player-dictionary-validation.json：按 Player 路径从 Resources TextAsset 读取的 8,519 条记录与 Editor 索引对应；制作清单被排除，CrownUnit Prefab 可加载。未执行完整 Player 构建。
- [x] 不适用：新增函数、字段复用及对象池审计。
  - 无新增正式业务函数、字段、生命周期或运行对象分配；临时审计脚本随 Temp 清理。
- [x] 不适用：玩家视角设计文档同步。
  - 已读 design-doc-format；玩家流程和最终像素均未变化，有二进制哈希证据，不修改 AutoDoc/Design 正文。
- [x] 通过：美术文档同步。
  - 已读 art-doc-writer 和 art-module-format；已更新 AutoDoc/Art/Modules/units/units.md 的归档范围及实际资源链接，画面规格不变。
- [x] 通过：程序文档同步。
  - 已读 program-doc-format、gameplay-module-doc-format 和 combat-system 格式；同步战斗系统源路径，新增 AutoDoc/Program/Gameplay/resource-loading/resource-loading.md，记录归档、索引与导出链路。
- [x] 通过：新增发现的旧文档引用、损坏备份元数据与旧导入产物清理。
  - 保留仍被引用的具体原件；已失效的历史临时目录引用改为清理标记。删除诊断及消费方审计见 Evidence/retired-json-descriptors.json、retired-json-current-consumer-audit.json。9 份旧损坏元数据删除后，刷新及编译的 Console 错误为零，原日志保留在 Evidence/retired-metadata-import-log.json。
- [x] 通过：保护用户 Editor 状态。
  - 完整工具目录发现并固定 HighLevelWar@be0ce0ed；全程 Edit Mode，Assets/Scenes/Main.unity 始终未脏；未关闭、重启 Editor 或进入游戏，无永久审计脚本。
- [ ] 未通过：清单与报告已复核归档，但 AutoDoc/Temp 未清空。
  - 最终审计已复制到 AutoDoc/Archive/asset-cleanup-20261019。递归清理和基于明确清单的逐文件清理均被自动审批拒绝，唯一原因为 blocked by policy；两条删除命令均未执行。快照为 54,359 文件、11,523,481,013 字节；具体清单在 Evidence/temp-deletion-manifest.json，拒绝记录在 Evidence/cleanup-rejections.json。原 Temp 检查清单、报告和临时审计脚本也尚未删除。

