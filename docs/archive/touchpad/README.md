# InputFlow 触控板 Stage 1～6 归档

> 历史任务、原始试次和执行证据。最新进度见[当前状态](../../status/CURRENT_STATUS.md)。

旧 `docs/tasks/`、`docs/records/` 中下表所列触控板文档按原文件名分别移入本主题的
`tasks/`、`records/`。原 `docs/planning/InputFlow-Touchpad-Expansion-Proposal.md` 作为
[原始设计提案](InputFlow-Touchpad-Expansion-Proposal.md)归档，后续设想见[现行项目规划](../../planning/PROJECT_PLAN.md#25-触控板后续方向)。

| 阶段 | 原任务卡 | 执行记录与结论 |
|---|---|---|
| 1 · 只读探针 | [Stage 1](tasks/TOUCHPAD_STAGE_1_PROBE.md) | [1A](records/TOUCHPAD_STAGE_1A_PROBE.md) 验证设备枚举与报告读取，[1B](records/TOUCHPAD_STAGE_1B_PROBE.md) 验证描述符和单指接触生命周期。证据来自本机前台。 |
| 2 · Touch Click 原型 | [Stage 2](tasks/TOUCHPAD_STAGE_2_TOUCH_CLICK.md) | [Stage 2](records/TOUCHPAD_STAGE_2_TOUCH_CLICK.md) 记录只读识别、前台合成点击、原生点击冲突和 F7 复测。 |
| 3 · Touch Click 集成 | [Stage 3](tasks/TOUCHPAD_STAGE_3_TOUCH_CLICK_INTEGRATION.md) | [Stage 3](records/TOUCHPAD_STAGE_3_TOUCH_CLICK.md) 记录后台只读和正式输出。本机主要流程通过，其他设备与生命周期覆盖见原记录。 |
| 4 · 激光笔与同键双击 | [Stage 4](tasks/TOUCHPAD_STAGE_4_PRESENTATION_POINTER.md) | [Stage 4](records/TOUCHPAD_STAGE_4_PRESENTATION_POINTER.md) 记录普通双击、相对和绝对光点、笔迹及临时鼠标。单屏核心流程已验证，扩展屏、会议共享等保留为待测。 |
| 5 · 数字键盘 | [Stage 5](tasks/TOUCHPAD_STAGE_5_NUMPAD.md) | [Stage 5](records/TOUCHPAD_STAGE_5_NUMPAD.md) 记录双框焦点、跨格取消及顶排扫描码修复。Num Lock 开关两态均实测送达数字 2。 |
| 6 · 虚拟操作面板 | [主任务](tasks/TOUCHPAD_STAGE_6_VIRTUAL_PANEL.md) · [修复与复验](tasks/TOUCHPAD_STAGE_6_PANEL_FIXES_AND_ACCEPTANCE.md) | 本轮开发已收口。两张任务卡共用[最终验收矩阵](records/TOUCHPAD_STAGE_6_VIRTUAL_PANEL.md#验收矩阵进度)。 |

### Stage 6 收口

- G1 移边前分别在 A、B 区轻触，得到 `a`、`b`，移边后复触原 B 点得到 `a`。三次均为一次确认和两条插入事件。早期出现 `abaa` 的试次按原样保留。
- [结项现场的锁屏试次](records/TOUCHPAD_STAGE_6_VIRTUAL_PANEL.md#lock-screen-initial)发现解锁后面板无法用 F9 双击重新进入，当时暂缓结项。[后续 S2 专项复验](records/TOUCHPAD_STAGE_6_VIRTUAL_PANEL.md#lock-screen-retest)确认修复后离板和保持接触锁屏两种场景均可在解锁后首次双击 F9 进入面板。
- O1 的 Num Lock 两态数字、算术与表格试验，以及 S2 的睡眠、物理断连等仍待实机。其余覆盖和限制见表中的最终矩阵。

截图、命令和本地证据路径见各执行记录。当前工作区缺少 Stage 2、3 的部分独立探针日志和
Stage 5 的本地试验目录，原路径留在记录中。Stage 6 结项及解锁专项的本地证据仍位于
`target/stage6-closeout-20261121/` 和 `target/stage6-s2/`。
