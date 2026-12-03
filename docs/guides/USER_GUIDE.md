# InputFlow 用户指南（Windows x64 便携包）

**Flow your next input.**

[English](USER_GUIDE.en-US.md) | [简体中文](USER_GUIDE.md)

InputFlow 是一个本地运行的键盘与鼠标组合工具。`inputflow-agent.exe` 常驻并拥有托盘、输入 Hook、
配置和 IPC。`InputFlow.Settings.exe` 按需打开。本指南适用于 v1.0.0 便携版候选。正式
24／72 小时长测尚未执行。

## 首次运行

1. 从维护者提供的验收位置获取候选包。正式附件发布后见
   [GitHub Releases](https://github.com/for-nobody/input-flow/releases)。执行
   `Get-FileHash .\InputFlow-1.0.0-win-x64.zip -Algorithm SHA256`，将输出与随附的 `SHA256SUMS.txt` 核对。
2. 将整个 ZIP 解压到普通用户可写目录，保持程序文件和资源完整。
3. 双击 `InputFlow.exe`。启动器检查文件和运行环境，启动或复用 Agent，再打开设置。
   如弹窗列出问题，处理对应项目后再次双击。
4. 关闭设置后，Agent 仍留在通知区域，可从托盘重新打开设置。首次启动没有启用的演示规则。

包面向原生 Windows x64，声明最低 build 为 17763。具体系统范围取决于兼容运行时，干净环境的
实测范围以本版验收记录为准。需要兼容的 .NET 10 Desktop Runtime x64、可由 Windows App SDK 2.5.1
Bootstrap 加载的 Windows App Runtime x64，以及 Microsoft Visual C++ Redistributable x64
（`VCRUNTIME140.dll`）。运行库需单独安装。ZIP 保留 Settings 引导文件、应用资源和许可证。
`package-manifest.json` 记录该构建的入口和依赖。

已发布的首个 v0.9.0 ZIP 通过 `inputflow-agent.exe` 启动，再从托盘选择 **Open Settings**。
该包及其内置运行时以对应发行说明为准。

## 显示语言与 Narrator

Settings 默认跟随 Windows 显示语言，无匹配时回退英语。可在 **设置与诊断 > 显示语言** 中选择
**System default / 跟随系统**、**English** 或 **简体中文**。选择后关闭并重新打开 Settings 生效；
Agent、Hook 与当前规则会继续运行。

可见标签、动态状态和 UI Automation 名称会随界面语言本地化。Windows Narrator 会读取这些文本；
实际音色取决于系统已安装的语言语音。InputFlow 不安装语音，也不修改用户的 Narrator 配置。

## 创建方向规则

在 Settings 新建 Mouse Direction 规则，选择激活键、方向、动作，然后设置：

- 最小距离：屏幕像素；例如 80 px。
- 最长时间：毫秒；例如 500 ms。
- 偏轴容差：屏幕像素；例如 40 px。

保存后，按住激活键并移动鼠标。光标移动始终直通；每个按住周期最多触发一次动作，松开后才能重新
武装。规则失败、提前释放或超时会尽力回放被暂扣的激活键。

## 触控板管理器

1. 在主窗口左侧选择「触控板」，启用「触控板支持（实验性）」后，点「应用全部更改」。
2. 正式读回成功后，打开「触控板管理器」。总览显示各功能状态。侧栏分别进入触控点击、演示激光笔和
   虚拟操作面板。可用的页面和布局编辑能力取决于已连接的 Agent。
3. 快捷键、激光笔预设和画布使用「保存到草稿」。画布保存后返回 Manager 原预设并刷新预览。
   在任一窗口点「应用全部更改」，一起提交共享草稿内的规则、触控板和其他设置。
4. 关闭 Manager 或停用总开关时，按提示存入草稿、放弃此次局部编辑或取消关闭。总开关的改动在正式应用
   后由 Agent 采用。再次开启时可读回已保存的布局、样式和快捷键。

触控点击是默认关闭的实验功能。启用后，Agent 仅在 Windows 确认单指轻点已关闭时合成点击。
实体编辑键后 100 毫秒内起手的短触会被取消，抬手时也不会补发。实体按压、拖动和滚动仍按 Windows 原有方式操作。
启用触控点击后，仍可能出现意外点击或输入焦点改变。历史实机跨窗口打字出现过字符错投。
遇到异常时可按 `F12` 暂停 Agent，或在管理器中关闭触控点击并应用更改。

离线时界面标注上次已知状态。恢复连接后可核对正式配置，再应用保留的草稿。
其他客户端修改正式配置时，可以重新加载、保留草稿或确认覆盖刚读到的版本。若正式配置再次变化，
Settings 会保留草稿并要求重新确认。

## 暂停、关闭和退出

- `F12`：紧急暂停／恢复。
- 托盘右键菜单显示当前状态。**启用输入规则**与**启用触控板**分别保存各自的总开关，保留逐条规则及触控板偏好。
  **暂停全部／恢复全部**保留两项选择。双击图标打开设置。
- 触控板总开关已启用且控制连接可用时，可从托盘打开触控板管理器。菜单勾选显示已保存的偏好。
  Settings 中编辑的偏好在应用成功后生效。警告或错误的原因见托盘提示及设置与诊断。
- 关闭 Settings：只关闭设置程序，Agent 与规则继续运行。
- **Exit InputFlow**：正常退出 Agent；若有已消费按键仍处于按住状态，最多等待两秒接收释放。
- 强制结束进程不能保证恢复此前已经暂扣的历史输入。

输出受目标完整性（UIPI）、焦点和当前修饰键状态影响；非提升 Agent 不能保证向提升窗口注入动作。

## 可选登录自启动

自启动默认关闭，只为当前用户启动 Agent，不启动 Settings，也不创建服务或计划任务。

- 启用：运行 `Enable-InputFlow-Autostart.cmd`。
- 查看：运行 `Get-InputFlow-Autostart-Status.cmd`。
- 禁用：运行 `Disable-InputFlow-Autostart.cmd`。

脚本管理当前用户 Startup 目录中唯一的 `InputFlow Agent.lnk`，重复启用不会创建第二个入口。如果移动
或升级程序目录，请从新目录重新运行启用脚本，以更新快捷方式目标。

## 升级

1. 关闭 Settings，并从托盘正常退出旧 Agent。
2. 将新 zip 完整解压到一个新目录；不要在程序运行时逐个覆盖 DLL／EXE。
3. 保留并备份 `%LOCALAPPDATA%\InputFlow`，其中包含配置、界面语言偏好、有限备份和本地日志。
4. 如果使用自启动，从新目录重新运行启用脚本。
5. 双击新目录的 `InputFlow.exe`，核对规则、启用状态、方向参数和既有触控板偏好。确认后再删除旧程序目录。

当前 Agent 读取 Schema v1～v9。发布版 v0.9.0 的 v4 规则会迁移，未配置的触控点击默认关闭。
旧版迁移后普通规则总开关默认为开启。已有触控板偏好随配置保留，v7 数字键盘迁移成经典布局。
启动时在内存中迁移，应用时才保存 v9。
未来 Schema 会以无规则的旁路模式启动并保护原文件，Settings 的应用操作会被拒绝。
若要回退到 v0.9.0，先退出新版，再恢复升级前的 v4 配置备份并从旧目录启动。保留新版本配置备份，
切回新版时可恢复。自启动启用时从对应目录更新快捷方式。

## 移除

1. 关闭 Settings，从托盘正常退出 Agent。
2. 运行 `Disable-InputFlow-Autostart.cmd`。
3. 确认没有 InputFlow 进程后，删除解压出的完整程序目录。

默认保留 `%LOCALAPPDATA%\InputFlow`，便于以后恢复规则。只有明确不再需要配置和日志时，才手动删除
这个专属目录。不要删除共享 Visual C++ Redistributable 或其他软件的文件。

## 配置、诊断与反馈

- 配置与日志：`%LOCALAPPDATA%\InputFlow`。
- 默认日志不记录逐键 identity；只有显式诊断参数 `--debug-input` 才记录详细输入。
- 在「关于」打开[问题反馈页](https://github.com/for-nobody/input-flow/issues)。请提供 InputFlow
  版本、Windows build、规则类型与参数、复现动作、目标程序是否提升，
  以及去除敏感信息后的相关日志。不要上传私人配置或完整输入轨迹。

已知未完整验证项包括多屏／跨 DPI 热插拔、部分特殊键硬件、partial `SendInput`、睡眠／唤醒、
不同系统的 Narrator 语音可用性和 24／72 小时长测。

## 许可证

InputFlow 软件采用 MIT License。品牌资源 © 2026 for-nobody，保留所有权利，使用须遵循
[InputFlow 品牌政策](../governance/BRAND_POLICY.md)。在 Settings 的「关于」可离线查阅
`LICENSE.txt`、`BRAND_POLICY.md`、`ARTWORKS-LICENSE.txt` 与 `THIRD-PARTY-NOTICES.txt`。
上游许可材料见 `Licenses/`。
