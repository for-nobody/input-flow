# Touch Click 防误触阶段归档

> 历史快照 · 2026-12-02（Australia/Brisbane）。当前进度见 [CURRENT_STATUS](../../status/CURRENT_STATUS.md)。

维护者接受第四版作为发行选型，保留实验性合成短触左击与长触右击。新配置默认关闭。Windows 确认单指轻点已关闭后，Agent 才具备输出资格。第四版在落指时记下编辑键龄，取消 100 ms 内起手的合成短触，之后抬手也不会补发。另有置信度和向板外滑动保护。启用功能后仍有意外点击或错投风险，部分立即主动轻点也可能被取消。

本阶段依维护者接受的方案和风险正式结项。后续触控板联合验收沿用各场景的实体结果和安全门槛，见 [联合验收任务卡](../v1.0.0-release/tasks/TOUCHPAD_INTEGRATED_ACCEPTANCE.md)。

第四版同窗自然打字观察 300 秒，未出现标记误击或文字错投。跨窗口于约 27 秒出现一组非意图合成左击，随后 3 个字符进入另一窗口，C02 保留 **FAIL**。主动轻点的标记首击跨窗口 10/10、同窗 9/10。同窗唯一漏点记录了 `keyboard_recent_activity`。

| 归档材料 | 内容 |
|---|---|
| [防误触母卡](tasks/TOUCHPAD_ACCIDENTAL_ACTIVATION_HARDENING.md) | 取证、实施和原 H3/H4/H5 验收矩阵 |
| [附属设计卡](tasks/TOUCHPAD_ACCIDENTAL_ACTIVATION_DESIGN.md) | 第四版输入合同及更早的候选对照 |
| [T7 自然打字卡](tasks/TOUCHPAD_NATURAL_TYPING_CLOSEOUT.md) | 两条历史错投、取证与复验方法 |
| [执行记录](records/TOUCHPAD_ACCIDENTAL_ACTIVATION_HARDENING.md#发行选型与实机复验2026-12-02australiabrisbane) | 发行构建、实机结果、通过与未测范围 |
| [第四版实测数据](evidence/TOUCH_CLICK_V4_FIELD_RESULTS.json) | 观察时长、错误提交计数、20 次主动轻点的逐次交付 |
| [代表性轨迹](evidence/TOUCH_CLICK_TRACE_SAMPLES.json) | 已确认错投和快速主动轻点的脱敏 HID 片段，供后续复算 |
