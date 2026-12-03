# InputFlow 美术资源清单

> 适用资源按 [InputFlow 品牌政策](../governance/BRAND_POLICY.md)及[美术许可](../../artworks/LICENSE.txt)使用。

## 正式源与实际用途

| SVG | 导出产物（Settings `Assets/` 下） | 使用位置 |
|---|---|---|
| `artworks/brand/logo-layered.svg` | `AppIcon.ico`（16、20、24、32、40、48、64、128、256 px） | Launcher、Agent PE 组 101，Settings PE `ApplicationIcon`，Windows Shell 应用标识 |
| `artworks/brand/logo-symbol.svg` | `BrandSymbol.png`（128 × 128） | Settings「关于」和 WinUI 自定义标题栏，双语根 README 使用 SVG 源 |
| `artworks/brand/logo-layered.svg` | `Square150x150Logo.scale-200.png`（300 × 300），`Square44x44Logo.scale-200.png`（88 × 88），两个 `Square44x44Logo.targetsize-*`（24、48 px） | Appx manifest 与 PRI 的缩放／无底板资产 |
| 同上 | `Wide310x150Logo.scale-200.png`（620 × 300），`SplashScreen.scale-200.png`（1240 × 600） | manifest 横向磁贴及启动图。透明画布内居中放置 250 px 和 288 px 主标识 |
| 同上 | `LockScreenLogo.scale-200.png`（48 × 48），`StoreLogo.png`（50 × 50） | 既有 manifest 锁屏与 Store 引用 |

每套主题的 SVG 位于 `artworks/icons/tray/{dark,light}/`。导出位于 `Assets/Status/`，文件名为 `{dark,light}-<状态文件名>.ico`。每个 ICO 含 16、20、24、32、40、48 px 透明帧。

| 状态文件名 | Agent 深色／浅色 PE 图标组 | Settings |
|---|---|---|
| `rules-active` | 201／207 | 当前窗口、标题栏、任务栏及 Alt+Tab 由应用设置，Shell 固定和分组依系统行为 |
| `touchpad-active` | 202／208 | 同上 |
| `all-active` | 203／209 | 同上 |
| `paused` | 204／210 | 同上 |
| `warning` | 205／211 | 同上 |
| `error` | 206／212 | 同上 |

Agent 直接从 PE 加载图标。Settings 从自己的 Assets 读取相同导出物。原始 SVG、概念图、导出工具和历史资源留在仓库。便携 ZIP 包含程序所需导出物和嵌入资源，以及 `LICENSE.txt`、`ARTWORKS-LICENSE.txt`、`BRAND_POLICY.md`、`THIRD-PARTY-NOTICES.txt` 和 `Licenses/`。

Settings 在窗口线程使用 `WM_SETICON` 更新每个窗口的小图标和大图标。自定义标题栏保留固定品牌标识。
[Win32 窗口图标文档](https://learn.microsoft.com/en-us/windows/win32/winmsg/wm-seticon)

高对比度开启时，Agent 和 Settings 按系统窗口背景的明暗选用现有状态图标。普通模式下，Agent 跟随 Windows 系统主题，Settings 跟随窗口的应用主题。各主题的托盘菜单状态行暂用系统原生文字，命令、勾选和默认项由 Windows 绘制。Settings 通过 `ThemeSettings.Changed` 响应高对比度切换。[托盘专项记录](../archive/artworks/records/FIX_TRAY_ICON_RENDERING_AND_INTERACTION.md) · [Windows 对比度主题文档](https://learn.microsoft.com/en-us/windows/apps/design/accessibility/high-contrast-themes)

## 导出与核查

仅重做导出时需要 Node.js 和本地 Inkscape。常规构建读取已生成的 Assets。Windows 上使用 Inkscape 的控制台入口，以便导出前取得实际工具版本。

```powershell
node scripts/export-artworks.mjs inkscape 'C:/Program Files/Inkscape/bin/inkscape.com'
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/test-artworks.ps1
```

也可使用 `chromium <Chrome/Chromium 路径>` 在本地栅格化。该方式为本轮生成资产所用，工具版本见[执行记录](../archive/artworks/records/ARTWORKS_BRAND_AND_TRAY_INTEGRATION.md)。脚本按透明画布渲染各目标尺寸，再把 PNG 帧封装为 ICO。同一工具与版本用于逐字节复验。不同渲染器可能产生抗锯齿或 PNG 编码差异。打包时复核 ICO 帧、颜色深度与透明通道，并读取三个 PE 文件的原生图标组。

## 历史、实验与参考

| 路径 | 可核对来源 | 权利范围或用途 |
|---|---|---|
| `brand/legacy/` | 本地历史从 `84e117b` 搬移的维护者早期图形与导出样本 | 历史保留，沿用有效既有授权。保留原文件元数据 |
| `icons/tray/experiments/touchpad-symbol.svg` | 本地提交来自 `for-nobody`。原始设计来源待维护者确认 | 不随包分发，作用域暂不纳入正式美术许可 |
| `01-brand-family.png` | `452c9bb` 提案说明图，按当时讨论重新绘制 | 概念参考，独立授权待确认 |
| `02-geometry.png` | 同一提案的几何与控制点说明 | 概念参考，独立授权待确认 |
| `03-palette.png` | 同一提案的配色说明 | 概念参考，独立授权待确认 |
| `04-tray-states.png` | 同一提案的深浅状态示意 | 概念参考，独立授权待确认 |
| `05-web-concept.png` | 同一提案的网站视觉概念 | 概念参考，独立授权待确认 |
| `06-tray-menu-reference.png` | 维护者提供的交互式菜单概念截图 | 概念参考，原截图素材授权待确认 |
| `07-tray-icon-reference.png` | 维护者提供的图标草案概念截图 | 概念参考，原截图素材授权待确认 |

七张图位于 `artworks/figures/`，保留在设计档案中。发行包只携带已核对的正式资源。
