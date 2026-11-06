# 地形配置入口

修改配置遵循[配置数据设计](../../../private-skills/config-data-design/SKILL.md)，需 Unity 序列化或导入的操作遵循[编辑器与官方MCP规则](../../../agents/MainAgent/MAIN_AGENT.md#团结编辑器与官方-mcp)。

- `CrownFactionCsvData.TerrainJsonKey` 关联 `Assets/Resources/Crown/Data/FactionTerrain/` 下的地表配置；按本次配置选择覆盖范围，不在 skill 中列举阵营。
- 地表 JSON 以 `Version/Faction/Textures` 描述身份和纹理映射，纹理项为 `Terrain/SpriteKey`，地形标识沿当前 `CrownTerrain`。同类型不重复配置，未覆盖项及中立地表沿现有默认回退，已配置资源必须存在。
- 树木、地貌和组合参数以当前配置及对应美术文档为准；更新时核对真实图集单元、UV、脚点、尺寸与权重，不沿用历史图集规格推断。
- 彩色地表纹理的 sRGB、Mipmap、过滤、寻址和原图精度按[场景纹理规格](../import-art-assets/SKILL.md#场景纹理规格)维护；地形状态、遮罩等数据纹理沿其独立契约处理。
- 继续使用现有地形材质与派生缓存入口，不另建按阵营或单元格硬编码的贴图替换流程。涉及规则地形或通行时，另外核对其玩法配置，不把美术换皮当作规则变更。
