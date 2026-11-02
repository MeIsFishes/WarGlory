import json
import os
from pathlib import Path

root=Path.cwd()
out=root/'AutoDoc/Archive/temp-cleanup-20261024'
check=out/'2026-10-24-TempCleanup-Checklist.md'
text=check.read_text(encoding='utf-8-sig')
text=text.replace('通过（待清理命令落地复核）：稳定目录的临时截图、日志、旧备份、缓存已列入 deletion-manifest.json 的生成范围；','通过：已删除稳定目录的 69,892 个临时文件、11,172,711,300 字节，删除清单见 deletion-manifest.json，实际结果见 cleanup-result.json；')
text=text.replace('该目录完整保留，已向用户询问并行任务处理方式；未收到答复，不删除正在写入的制作源。','该目录完整保留；另保留检查期间新写入的 2026-10-24-goblin-prototype-builder.py 与 2026-10-24-goblin-art-prompts.json。已向用户询问并行任务处理方式；未收到答复，不删除正在写入的制作源。')
text=text.replace('清理后补充 cleanup-result.json 与 Unity 状态。','cleanup-result.json 证明已清理稳定范围；unity-final-state.json 记录自动刷新已恢复、仍在原 Main 场景运行、无编译或更新、控制台错误为零。')
check.write_text(text,encoding='utf-8')
state={'autoRefreshRestored':True,'isPlaying':True,'isCompiling':False,'isUpdating':False,'activeScene':'Assets/Scenes/Main.unity','consoleErrorCount':0,'evidence':'Unity MCP execute_code and read_console after stable cleanup; no play-state change requested or executed','forcedAssetRefresh':False}
(out/'unity-final-state.json').write_text(json.dumps(state,ensure_ascii=False,indent=1),encoding='utf-8')
remaining=[]
for base,dirs,files in os.walk(root/'AutoDoc/Temp'):
    for name in files:
        p=Path(base)/name
        remaining.append({'path':p.relative_to(root).as_posix(),'bytes':p.stat().st_size})
final={'remaining_files':len(remaining),'remaining_bytes':sum(e['bytes'] for e in remaining),'top_level':[p.name for p in (root/'AutoDoc/Temp').iterdir()],'outside_active_karl':[e['path'] for e in remaining if not e['path'].startswith('AutoDoc/Temp/KarlWindmill20261024/')],'remaining':remaining}
(out/'final-temp-state.json').write_text(json.dumps(final,ensure_ascii=False,indent=1),encoding='utf-8')
report='''# Temp 资产整理报告

已完成稳定目录的源资产归档和临时文件清理；**Temp 尚未完全清空**。检查期间另一任务持续改写 `KarlWindmill20261024/`，随后又新建哥布林任务脚本和美术提示词。这些正在进行的制作输入未删除；已向用户询问并行任务处理方式，尚未收到回复。

本次盘点 88,238 个文件、18,748,424,278 字节。归档后的保留映射有 15,582 条，去重后新增 13,923 个物理文件、5,861,575,001 字节；1,659 条映射复用相同内容。归档位置为 `Assets/Resources/Editor/Crown/ArtSources/RecoveredTemp/`、`AudioSources/RecoveredTemp/` 和 `ReferenceEvidence/RecoveredTemp/`。原路径、目标、来源理由、原始及归档哈希见[迁移记录](migration-result.json)。历史候选原件属于离线回收源，当前动画仍由原正式配置与制作清单确定。

已删除 69,892 个临时文件、11,172,711,300 字节，约 11.17 GB。删除前验证每个解析后的绝对路径位于 AutoDoc/Temp 内，并检查文件是否在审核后变化；新建或改写文件自动排除。见[删除清单](deletion-manifest.json)、[清理结果](cleanup-result.json)与[最新剩余状态](final-temp-state.json)。本次审计文件已移出 Temp。

[静态验证](validation.json)通过媒体内容一致性、新媒体文件名唯一性、归档 JSON 解析、现有资产完整性、源说明路径有效性检查；无缺失原资产或意外改动。所有归档 PNG 的原始头部有效。两份剑士制作源 README 的 WholeBody 与 BodyTiming 引用已同步；资源读取程序文档已补充回收目录及边界。玩家可见体验、美术风格、正式图像、运行配置、代码与资源字典没有本任务导致的变化。逐项结论见[结束检查清单](2026-10-24-TempCleanup-Checklist.md)。

带 sourceJson 指纹的制作描述保留原历史证据字段，以外部迁移映射定位回收文件，避免修改准备产物的身份；65 份描述的恢复字节长度与操作前一致。没有手写 Unity 序列化资产或导出产物，没有手动创建、编辑或删除 .meta。归档位于原有 Editor 排除范围，不进入运行资源索引。

复制阶段遇到磁盘空间不足，保留原文件并改用同盘逐文件移动；目标校验通过后才删除重复源副本。清理稳定范围后释放了空间。发现五份原本为空的历史 JSON，已丢弃；UTF-16 历史 JSON 按原编码保留并通过解析。历史资料中检查前已存在的缺失引用记录在 preservation-plan.json；没有将这些历史记录作为当前制作事实。

Unity 自动刷新已恢复；末次查询仍在 Main 场景运行游戏，未编译、未更新，控制台错误为零，见[Editor 最终查询](unity-final-state.json)。没有启动、停止或重启游戏，没有强制重新导入全部源文件或修改 Player 字典。验证覆盖文件归档和静态依赖，不宣称本轮执行游戏验收。

未完成项：停止并行写入任务后，还需重新审核活动目录的最新源文件并清空剩余 Temp。此范围未因等待回复而当作已通过。
'''
(out/'2026-10-24-TempCleanup-Report.md').write_text(report,encoding='utf-8')
print(json.dumps({k:v for k,v in final.items() if k!='remaining'},ensure_ascii=False,indent=1))
