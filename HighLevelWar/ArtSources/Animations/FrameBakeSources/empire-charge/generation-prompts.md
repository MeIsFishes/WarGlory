# 冲锋美术生成记录

使用内置 image_gen（imagegen skill），未使用CLI/API fallback。

## 专用平枪姿态最终提示词
Use case: identity-preserve. Create ONE new transparent PNG full body game sprite of this exact mounted empire knight in a sustained couched-lance CHARGE pose, facing RIGHT. Keep same steel helmet and armor, red gold-edged cape/tabard, red shield with pale gold crown, brown horse, black mane and tail, white muzzle, steel horse forehead plate, clean thick dark outlines and flat hand painted colors. Change pose: lance held under the right arm tight against torso (couched lance rather than arm fully extended), straight wooden shaft perfectly HORIZONTAL with complete steel spearhead pointing right; knight leans forward, shield protects left chest; horse in forceful forward gallop, front legs reaching, rear hooves pushing, natural anatomy. No magic, no wind effect, no afterimage (these added at runtime). Full mounted figure and entire lance and tail inside square canvas with transparent margin, similar body scale as reference. Actual transparent background, no ground, no text, no shadow floor. Single complete new pose only.

参考：ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Empire_Knight/Crown_IMP_KNT_Pose_PrimaryAttack_01.png。
输出：ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Empire_Knight/Crown_IMP_KNT_Charge.png（1254×1254透明）；运行图同Resources镜像路径，704×704，按正式资产比例与地图最高缩放导出。

## 图标最终修订提示词
Use case: precise-object-edit. Edit this square game charge ability icon. REMOVE THE SHIELD COMPLETELY, including crown and all red/gold shield parts. Keep only one complete wooden cavalry lance with sharp steel spearhead, same diagonal direction from bottom-left to top-right, warm brown shaft and simplified steel facets with bold dark outline. Replace wind trails: cream-white sleek motion/wind streaks must flow PARALLEL to the lance shaft from bottom-left toward top-right and converge near the spear tip, communicating a forward lance thrust. No sideways/horizontal streaks crossing the lance. Leave clear navy negative space around the lance. Preserve full-bleed uniform deep navy background and hand-painted strategy game icon style. No shield, no sword, no armor, no border, no letters, no numbers. Whole lance must fit safely inside image.

输出：ArtSources/General/Originals/Crown/Art/Technology/Crown_Tech_empire_charge.png（1254×1254）；运行图Assets/Resources/Crown/Art/Technology/Crown_Tech_empire_charge.png（92×92，覆盖提示图90×90并按同类精度取整）。科技与技能共享该图。
