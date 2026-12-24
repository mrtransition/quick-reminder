# .NET 迁移评估报告（v2.0）

**评估对象**：QuickReminder 从 .NET Framework 4.x 迁移至 .NET 8+  
**基线版本**：v2.0.0（已完成解析/存储/通知/界面分层）  
**结论**：短期保持 .NET Framework 4.x 单文件发布；迁移作为独立提案评审，不与功能迭代混合发布。

## 1. 现状基线

- 构建：Windows 自带 `csc.exe`（.NET Framework 4.x）编译单个 `QuickReminder.exe`（约 70 KB），无第三方依赖。
- 运行：依赖 Windows 自带的 .NET Framework 4.x；无安装步骤。
- 界面：WinForms（托盘 `NotifyIcon`、全局热键、自绘弹窗）。
- 核心：`QuickReminder.Core` 已不依赖 WinForms/System.Drawing，可由独立测试程序编译运行。

## 2. 评估维度

### 2.1 现代 Windows 通知 API

| 方案 | 能力 | 约束 |
| --- | --- | --- |
| 当前 `NotifyIcon.ShowBalloonTip` + 自绘置顶弹窗 | 兼容 Windows 7–11，无注册要求 | 系统气泡可能被通知设置/专注助手拦截；已有自绘弹窗兜底 |
| WinRT Toast（`ToastNotificationManager`） | 系统通知中心、操作按钮 | 需要 AppUserModelID 与开始菜单快捷方式；无包标识应用受限 |
| Windows App SDK `AppNotificationManager` | 新版通知 API、卸载注册 | 需要 Windows App SDK 依赖；打包/非打包应用均需注册流程 |
| .NET 8 WinForms | 仍提供 `NotifyIcon`，无自动升级系统通知 | 通知体验不会因迁移自动改善 |

结论：迁移到 .NET 8 本身不能直接获得现代通知能力，需额外引入 Windows App SDK 或打包身份；当前“系统气泡 + 置顶弹窗”已覆盖可靠性需求。

### 2.2 单文件发布与一键构建

- .NET 8 支持 `dotnet publish -p:PublishSingleFile=true`：
  - 自包含（self-contained）单文件约 60–70 MB（含运行时），无需用户预装运行时。
  - 框架依赖（framework-dependent）体积小，但要求目标机器安装 .NET 8 Desktop Runtime。
- 一键构建需安装 .NET SDK；CI 需 `actions/setup-dotnet`，不再是开箱即用的系统 `csc`。
- 当前产物约 70 KB，符合“下载 exe 即用”的单文件体验；迁移会显著增大体积或增加运行时前置条件。

### 2.3 跨平台托盘壳

- WinForms 仅支持 Windows；.NET 8 不会改变这一点。
- 跨平台托盘可评估 Avalonia UI 等，但：
  - 全局热键、开机自启、托盘气泡、置顶弹窗在 Windows/macOS/Linux 需分别实现。
  - 当前 `TrayHost`、`Ui`、`QuickAddForm` 等 WinForms 代码需重写，核心层可直接复用。
- 核心层已解耦，未来若要做跨平台，可保留 `QuickReminder.Core` 与数据格式，仅替换 UI 壳。

### 2.4 兼容性

| 项目 | 迁移影响 |
| --- | --- |
| `reminders.md` 格式 | 无影响；纯文本与编码逻辑可直接复用 |
| `config.ini` | 无影响；键名与默认值保持 |
| 开机自启注册表 | Windows 专用，逻辑可保留（.NET 8 支持 Registry） |
| 热键与托盘 API | WinForms 在 .NET 8 可用；WinRT/Windows App SDK 需新增依赖与注册 |
| 单文件路径 | .NET 8 单文件下 `Assembly.Location` 可能为空，需改用 `AppContext.BaseDirectory` / `Environment.ProcessPath` |
| 回滚 | 旧版 exe 与数据备份可继续使用，Markdown 格式向前兼容 |

## 3. 方案对比

| 方案 | 改动量 | 分发体验 | 现代通知 | 跨平台 | 建议 |
| --- | --- | --- | --- | --- | --- |
| A. 保持 .NET Framework 4.x | 无 | 最佳（70 KB，系统自带运行时） | 现状（气泡 + 自绘弹窗） | 否 | **推荐（当前）** |
| B. .NET 8 WinForms 自包含单文件 | 中（工程化、路径/构建调整） | 体积增至约 60–70 MB | 需另接 Windows App SDK | 否 | 暂缓，独立提案 |
| C. .NET 8 + Avalonia 跨平台 | 大（UI 全部重写、平台适配） | 自包含多平台包 | 需平台各自实现 | 是 | 仅在明确跨平台需求时评估 |

## 4. 建议与后续步骤

1. **v2.0 不执行迁移**：保持 .NET Framework 4.x、单文件 exe、零外部依赖与现有数据/配置兼容。
2. **保持核心/UI 边界**：后续功能只向 `QuickReminder.Core` 增加可测试逻辑，UI 层不承载业务规则。
3. 若未来启动迁移，单独提交提案并完成：
   - 以 .NET 8 WinForms（或 Avalonia）建立分支原型，验证 `NotifyIcon`、全局热键、置顶弹窗、开机自启。
   - 验证 `AppContext.BaseDirectory` 下的数据/配置路径与单文件发布。
   - 评估引入 Windows App SDK 通知所需的注册与体积成本。
   - 保留旧版 exe 与 `docs/ROLLBACK.md` 回滚路径；数据格式与 `config.ini` 保持双版本兼容。
4. 迁移提案验收门槛：核心单元测试与 `--selftest` 全部通过、CI 构建通过、单文件发布体积与运行前置条件经维护者确认。
