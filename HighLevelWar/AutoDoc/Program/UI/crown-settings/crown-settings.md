# 设置界面

## 1. 核心数据来源

### 1.1 Component

`CrownSettingsController`在战斗中取得`CrownBattleComponent`，显示/隐藏时配对增加/减少`UiBlockers`；交接阶段立即隐藏。它不修改战斗State。设置由`CrownPreferences.Current`持有，独立存入PlayerPrefs的`Crown.Preferences.v1`。

战场显示模式随同一份偏好保存，旧偏好缺少该字段时使用标准模式。Tab 固定用于战场显示，改键时保留该键。单位切换默认使用 Q。加载已有配置时，将占用 Tab 的操作迁移到该操作的默认键，默认键已占用时选用一个空闲数字键。

### 1.2 Csv和ScriptableObject配置项

没有直接读取兵种CSV。静态控件来自`Assets/Resources/Crown/UI/CrownSettings.prefab`，由`CrownSettingsUiBuilder`维护；菜单/战斗UiScene分别从对应UI编辑场景导出。四页签、六滑杆、九改键按钮及显示确认层都通过View序列化引用。

通用配色来自 `CrownUiColors`，包括纸面、大面板乘色、浅色文字与危险强调。各页面Builder在 `CrownUiEditor.Save` 中统一纸面染色及按钮布局后，执行既有预初始化和Prefab保存。按钮直接Label使用四边拉伸内缩，九宫格倍率按按钮类型设置，文字在允许字号范围内适配。组合卡片保留自身文字布局，选中状态刷新继续乘同一面板色；状态条在纸面内保留四周留白。普通与危险确认分别保留白色与偏红按钮着色。

## 2. UI界面

### 2.1 关联界面Controller列表

`CrownSettingsController`配对`CrownSettingsView`。音量、平移速度、缩放速度与闪光即时生效，连续拖动合并并延时保存，隐藏时提交剩余保存。刷新滑杆使用`SetValueWithoutNotify`。

无障碍页提供命中震动、闪光强度和减弱界面动效。CrownPreferenceData.ReduceUiMotion 随设置持久化，影响按钮、顶栏下拉、右侧预览及结算入场，不改变战斗演出时长。

改键按钮建立待处理操作，`OnCrownUpdate`采集键盘后调用同一`AcceptBindingKey`入口；输入回放也可调用此入口。只有页面显示、无显示预览、存在待改键且没有待确认冲突时接受合法键盘键。空键、鼠标键和未定义枚举被拒绝。同键直接完成；冲突只展示确认，不立即改值，点击替换交换两个操作的键位。取消、切页或隐藏撤销待处理改键。保存前校验键位唯一性与取消键有效性。接受合法候选键时消费当前输入帧，绑定取消键不会同时触发页面返回。

九个已绑定快捷键由CrownFrontEndComponent持有的CrownHotkeyBinding向InputApi注册按下/持续模式；框架InputSystem采样，CrownPageInputSystem在其后同步改键、处理页面返回和战场输入。旧键注册在替换时解除，Base卸载回收Front时全部注销，重入重新绑定。设置页未确定的新键仍以原始键盘采集进入AcceptBindingKey。

显示设置通过限时预览确认，保留前不写偏好；取消、超时、隐藏恢复原显示。默认UI字号固定，仅支持16:9显示选项，没有字体/UI大小选项。

### 2.2 每个Controller监听的Component变量

当前没有Component变量监听。页面由按钮/滑杆事件、输入轮询和UI更新生命周期驱动。战斗阻挡计数在显示与隐藏中配对处理，不建立额外输入或页面管理器。

### 2.3 不同Controller之间的跳转关系

主菜单或战场齿轮打开设置。战场侧先隐藏工具页再打开设置，保存并返回后恢复原战场。`CrownPageInputSystem`在改键中不处理页面取消；显示预览存在时优先取消预览。设置隐藏时释放自身的输入阻挡。

## 3. 所属GameStage

菜单通过`CrownMenuStage`的`CrownMenuUI`加载设置；战斗通过`CrownBattleStage`的`CrownBattleUI`加载。沿用`CrownUiControllerBase`和`UiApi`生命周期，不生成运行时静态页面或单独Stage。
