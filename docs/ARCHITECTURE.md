# QuickReminder 架构说明（v2.1）

## 分层与命名空间

源码按 `src/` 分为核心层、界面层与入口：

| 目录 / 命名空间 | 文件 | 职责 |
| --- | --- | --- |
| `src/Core` · `QuickReminder.Core` | `TimeParser.cs` | 中文时间解析、置信度分级 |
| | `TaskStore.cs` | Markdown 读写（含子任务缩进、清单/图标/备注字段）、重复规则、标签/优先级、查询/搜索/排序、清单维护、撤销快照 |
| | `Config.cs` | `config.ini` 读写、主题、开机自启注册 |
| | `Log.cs` | 可选结构化日志 |
| | `WebhookNotifier.cs` | Webhook 格式构建、隐私隐藏、重试与退避 |
| | `NotificationSink.cs` | 通知出口聚合：本地通知 `ILocalNotifier` + Webhook |
| | `UpgradeBackup.cs` | 升级前自动备份与版本标记 |
| | `BackupManager.cs` | 启动轮转备份（`backups/` 保留最近 10 份） |
| | `BuildInfo`（构建生成） | 版本号常量 |
| `src/UI` · `QuickReminder.UI` | `TrayHost.cs` | 托盘图标、热键、定时检查、启动备份、主题重载；实现 `ILocalNotifier` |
| | `QuickAddForm.cs` | 快速记录框与置信度预览 |
| | `ListForm.cs` | 列表、视图/搜索/筛选/排序、清单与子任务拖拽、编辑、撤销、添加（含更多选项） |
| | `TaskEditDialog.cs` | 任务编辑窗口 |
| | `ManageForm.cs` | 管理窗口（日期范围、完成状态、清单维护、清除已完成、主题） |
| | `ReminderPopup.cs` | 到点置顶弹窗 |
| | `Ui.cs` | 主题色、圆角、按钮等界面辅助 |
| `src/Program.cs` | `QuickReminder.UI` | 入口、单实例、命令行与自检 |

## 依赖规则

1. `QuickReminder.Core` 不得引用 `System.Windows.Forms` / `System.Drawing`（构建测试时仅链接 `System.dll` 与 `System.Core.dll`，不引用界面程序集）。
2. `QuickReminder.UI` 依赖 `QuickReminder.Core`；核心层不反向依赖界面层。
3. 核心模块可在不启动托盘 UI 的情况下由 `tests/UnitTests.cs` 编译并测试。

## 通知出口

```
TrayHost.OnTick()
  └─ NotificationSink.Notify(title, content)
       ├─ ILocalNotifier → TrayHost.NotifyLocal() → 系统气泡 + 置顶弹窗
       └─ WebhookNotifier.NotifyAsync() → 后台线程 POST + 有限重试
```

- 本地通知失败只记录日志，不影响 Webhook；Webhook 失败也不影响本地提醒与任务状态。
- Webhook 默认关闭，仅当 `config.ini` 配置了 `webhook` 才启用。
- `webhook_hide=true` 时在发送前替换为“有一条提醒待查看”。

## 构建与测试

- `build.ps1`：生成 `obj/BuildVersion.cs`（版本来自 `VERSION`），用 .NET Framework 4.x `csc` 编译单文件 `QuickReminder.exe` 与 `SHA256SUMS.txt`。
- `build.ps1 -Test`：额外编译并运行 `tests/UnitTests.cs`，只链接核心层源码，验证核心可独立测试。
- CI：`.github/workflows/ci.yml` 在干净 Windows 环境执行 `build.ps1 -Test` 与 `--selftest`。

## 扩展点

- 新增通知渠道：实现/扩展 `WebhookNotifier` 格式或在 `NotificationSink` 增加出口，保持失败隔离。
- 新增视图：在 `TaskView` 与 `TaskStore.Filter` 增加枚举与筛选逻辑，UI 仅绑定按钮。
- 新增解析规则：在 `TimeParser` 增加表驱动测试用例后修改实现；保持旧样例回归通过。
