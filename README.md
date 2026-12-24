# QuickReminder · 随时记录，随时提醒

常驻 Windows 托盘的快速记录 + 定时提醒小工具，数据保存为本地 Markdown 文件（默认程序目录下的 `reminders.md`）。

## 安装与启动

```powershell
# 重新编译（生成 QuickReminder.exe 与 SHA256SUMS.txt）
powershell -ExecutionPolicy Bypass -File .\build.ps1

# 编译 + 运行核心层表驱动单元测试（不引用 WinForms）
powershell -ExecutionPolicy Bypass -File .\build.ps1 -Test

# 编译 + 创建开始菜单快捷方式 + 启动
powershell -ExecutionPolicy Bypass -File .\build.ps1 -Install
```

版本号来自 `VERSION`，更新日志见 `CHANGELOG.md`，回滚方式见 `docs/ROLLBACK.md`。

- 首次运行默认开启「开机自启」（写入 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`），可在托盘右键菜单关闭。
- 程序已在运行时再次启动，会直接唤出快速记录框。

## 使用

| 操作 | 方式 |
| --- | --- |
| 快速记录 | 全局热键 `Ctrl+Alt+R`，或左键单击托盘图标 |
| 查看 / 完成 / 延后 / 删除 | 右键托盘 → 查看全部，或点击提醒气泡 |
| 打开记录文件 | 右键托盘 → 打开记录文件 |
| 退出 | 右键托盘 → 退出 |

快速记录框中输入内容后按 `Enter` 保存，`Esc` 取消；底部会实时预览解析出的提醒时间。

### 输入语法

写不写时间都可以：带时间会到点弹出 Windows 通知，不带时间只当随记保存。

| 输入示例 | 解析结果 |
| --- | --- |
| `买牛奶` | 仅记录，不提醒 |
| `明天 9:00 交报告` / `明天9点交报告` | 明天 09:00 提醒，内容「交报告」 |
| `明天 买牛奶` | 明天 09:00 提醒（只写日期时默认 09:00） |
| `后天 开会` | 后天 09:00 |
| `今晚8点 取快递` | 今天 20:00 |
| `明早 7点 赶车` | 明天 07:00 |
| `今天下午3点 开会` | 今天 15:00（「今天」不带时间按随记处理） |
| `9:00 交报告` | 今天 09:00；已过则明天 09:00 |
| `14:30 代码评审` / `9点半 吃药` | 当天或次日对应时间 |
| `明天九点 交报告` / `明天九点半 开会` / `明天九点三十分 复盘` | 支持中文数字：九点、九点半、九点一刻、九点三刻、九点零五、十一点 |
| `明天 9：00 开会` / `明天 ９：３０ 复盘` | 全角/半角数字与冒号混用均可 |
| `12-24 09:00 买礼物` / `12月24日 9点 买礼物` | 12 月 24 日 09:00（已过则明年） |
| `2026-12-25 08:30 体检` | 指定年月日时分 |
| `周五 10:00 复盘` / `下周一 10:00 例会` | 最近的下一个周五 / 下周一 |
| `30分钟后 喝水` / `半小时后 喝水` / `2小时后 写周报` / `三十分钟后 喝水` / `两个小时后 写周报` / `1天后 复查` | 相对当前时间 |
| `交报告明天9点` / `提醒我 明天9点 交报告` | 时间写在中间也能识别，自动去掉「提醒我」「记得」等前缀 |

到点未处理的事项会标成「已提醒」，不会重复弹；可在「查看全部」里双击标记完成，或点「延后 10 分 / 延后 1 时」重新计时。

### 解析置信度

快速记录框会实时显示解析结果，不阻塞 Enter 直接保存：

- **高置信**（如 `明天9点 交报告`）：直接按明确时间保存。
- **中置信**（仅日期/相对时间，如 `明天 买牛奶`、`30分钟后 喝水`）：提示默认时间，Enter 仍可直接接受。
- **低置信**（未识别到时间）：按随记保存，并提示可补充时间。

### Webhook 通知（可选）

到点后除本地弹窗外，可向配置的 URL 发送 HTTP POST；默认关闭，失败最多重试 3 次（指数退避），不影响本地提醒状态。支持 `json`、`text`（ntfy 等）、`wecom`（企业微信机器人）、`bark`、`telegram`。设置 `webhook_hide=true` 时仅发送“有一条提醒待查看”。详见 `config.ini` 说明。

## 重复提醒与结构化字段

在记录行末尾追加可选字段（用 ` | ` 分隔），旧行无需迁移：

```markdown
- [ ] 2026-12-24 09:00 | 吃药 | @daily
- [ ] 2026-12-24 09:00 | 健身 | @weekly:135
- [ ] 2026-12-24 09:00 | 还信用卡 | @monthly:1
- [ ] 2026-12-24 09:00 | 交报告 | #工作 #重要 !high
```

- `@daily` 每天；`@weekly:135` 每周一/三/五（1=周一 … 7=周日，留空则按原日期星期）；`@monthly:1` 每月 1 号（留空按原日期，超出当月天数自动取月末）。
- 在「查看全部」中双击或按 Enter 完成重复任务时，会自动生成下一次实例，历史记录保留。
- `#tag` 标签可多个；`!high` / `!normal` / `!low` 影响排序（默认 `!normal`）；未知字段原样保留。
- 「查看全部」顶部提供预置视图：全部、今天、即将到期（7 天内）、已逾期。

## 数据文件

`<数据根目录>/reminders.md`（默认与 exe 同目录），UTF-8 无 BOM，可用任意文本编辑器查看和手动编辑（程序每 2 秒检查外部修改并重载，外部修改后也会按时提醒）：

```markdown
# 快速记录
- [ ] 2026-12-24 09:00 | 交报告 | #工作 !high   ← 待提醒（带标签/优先级）
- [ ] 2026-12-24 09:00 | 吃药 | @daily           ← 每日重复
- [ ] 买牛奶                                      ← 随记
- [>] 2026-12-24 09:00 | 取快递                  ← 已提醒、未完成
- [x] 2026-12-23 10:00 | 已办                    ← 已完成
```

## 配置 `config.ini`

位于 exe 同目录，首次运行自动生成：

| 键 | 说明 | 默认 |
| --- | --- | --- |
| `base` | 数据根目录；留空则为 exe 所在目录 | 程序目录 |
| `data` | 记录文件路径，相对 `base` 或绝对路径 | `reminders.md` |
| `hotkey` | 全局热键，写法如 `Ctrl+Alt+R`、`Win+Shift+Space`、`Ctrl+Alt+F9` | `Ctrl+Alt+R` |
| `autostart` | 开机自启 | `true` |
| `snooze` | 「延后 N 分」按钮的分钟数 | `10` |
| `log` | 开启结构化日志（写入程序目录 `QuickReminder.log`） | `false` |
| `webhook` | 到点 POST 通知地址；留空关闭 | 空 |
| `webhook_format` | `json` / `text` / `wecom` / `bark` / `telegram` | `json` |
| `webhook_hide` | 隐藏正文，仅发送“有一条提醒待查看” | `false` |

修改热键或路径后需在托盘菜单退出并重新启动。

## 命令行（可与托盘程序同时使用）

```powershell
.\QuickReminder.exe --add "明天 9:00 交报告"   # 追加一条（托盘程序会通过文件变更自动感知）
.\QuickReminder.exe --list                     # 列出全部记录
.\QuickReminder.exe --selftest                 # 解析与存储自检
.\QuickReminder.exe --version                  # 显示版本号
```

## 源码结构

架构说明见 `docs/ARCHITECTURE.md`，.NET 8 迁移评估见 `docs/DOTNET_MIGRATION_EVALUATION.md`。

| 文件 | 作用 |
| --- | --- |
| `src/Core/TimeParser.cs` | 中文时间解析与置信度 |
| `src/Core/TaskStore.cs` | Markdown 读写（原子替换）、重复规则、标签/优先级、预置视图筛选 |
| `src/Core/Config.cs` | `config.ini` 与开机自启 |
| `src/Core/Log.cs` | 可选结构化日志 |
| `src/Core/WebhookNotifier.cs` | Webhook 格式构建、隐藏正文、重试与退避 |
| `src/Core/NotificationSink.cs` | 本地通知 + Webhook 出口聚合 |
| `src/Core/UpgradeBackup.cs` | 升级前自动备份提醒文件 |
| `src/UI/TrayHost.cs` | 隐藏消息窗体、托盘图标、热键、定时检查 |
| `src/UI/QuickAddForm.cs` | 快速记录弹窗与置信度预览 |
| `src/UI/ListForm.cs` | 记录列表（视图/完成/延后/删除/添加） |
| `src/UI/Ui.cs` | 颜色、圆角、按钮等界面辅助 |
| `src/UI/ReminderPopup.cs` | 到点置顶提醒弹窗 |
| `src/Program.cs` | 入口、单实例、命令行与自检用例 |
| `tests/UnitTests.cs` | 表驱动单元测试（仅链接核心层：解析、存储、Webhook、日志、通知出口） |
| `VERSION` / `CHANGELOG.md` | 版本号与变更日志 |
| `docs/ROLLBACK.md` | 回滚说明 |
| `build.ps1` | 生成图标并用 .NET Framework 4.x `csc` 编译为单文件 exe（无额外依赖）；`-Test` 运行单元测试 |
| `.github/workflows/ci.yml` | GitHub Actions 干净环境构建与测试 |
