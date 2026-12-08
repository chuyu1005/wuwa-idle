# WuwaIdle · 鸣潮挂机助手

[![build](https://github.com/chuyu1005/wuwa-idle/actions/workflows/build.yml/badge.svg)](https://github.com/chuyu1005/wuwa-idle/actions/workflows/build.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)

> **非官方同人工具**，与库洛游戏（KURO GAMES）及《Wuwa Tappo》官方无关。
> 本项目不读取、不修改任何游戏数据，只做一件事：按随机节奏向系统注入按键。

一个用 **.NET 8 + WPF** 写的 Windows 托盘工具。启动后常驻后台，定时模拟一次键盘按键，
用来给桌宠类应用积累活跃度。

![界面截图](docs/screenshot.png)

---

## 功能

- **托盘常驻**：关闭窗口即最小化到托盘，不占任务栏
- **全局热键** `Ctrl + Alt + F`：随时开始 / 停止
- **随机间隔**：在设定区间内随机取值，避免固定节拍
- **空闲感知**：检测到**真实**键鼠输入后自动让路，不打扰你正在输入的窗口
- **会话配额**：达到目标次数自动停止
- **配置持久化**：保存到 `%AppData%\WuwaIdle\config.json`
- **开机自启**：写入 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`，无需管理员权限

---

## 工作原理

### 1. 输入注入

通过 Win32 `SendInput` 同时发送「按下 + 抬起」两个事件：

```csharp
inputs[0].u.ki.dwFlags = 0;                       // KEYDOWN
inputs[1].u.ki.dwFlags = KEYEVENTF_KEYUP;         // KEYUP
SendInput(2, inputs, Marshal.SizeOf<INPUT>());
```

默认使用 **F24（虚拟键码 0x87）**——绝大多数程序会忽略这个键，不会往当前焦点窗口里打出乱码。

### 2. 区分真实输入与注入输入

同时挂上 `WH_KEYBOARD_LL` 和 `WH_MOUSE_LL` 两个低级钩子，读取事件结构体里的标志位：

```csharp
if ((info.flags & LLKHF_INJECTED) == 0)
    LastRealInputUtc = DateTime.UtcNow;   // 只有真实硬件输入才会更新
```

注入事件带 `LLKHF_INJECTED` 标志，因此不会被误判成「用户在操作」。
检测到真实输入后，引擎暂停 `PauseAfterUserInputSeconds` 秒再继续。

### 3. 调度

后台任务循环，每次成功后等待一段随机时间：

```csharp
int delay = random.Next(minIntervalMs, maxIntervalMs);
await Task.Delay(delay, token);
```

停止通过 `CancellationToken` 实现，不使用 `Thread.Abort` 之类的强制手段。

---

## 快速开始

需要 [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)。

```bash
git clone <本仓库地址>
cd wuwa-idle

# 开发运行
dotnet run --project src/WuwaIdle

# 发布（推荐日常使用）
dotnet publish src/WuwaIdle -c Release -r win-x64 --self-contained false -p:PublishSingleFile=false
```

产物在 `src/WuwaIdle/bin/Release/net8.0-windows/win-x64/publish/`。

> 提示：开机自启记录的是**当前进程路径**。用 `dotnet run` 启动时记录的是 `dotnet.exe`，
> 因此请用发布后的 exe 来开启自启。

---

## 配置项

| 字段 | 默认值 | 说明 |
|---|---|---|
| `VirtualKey` | `0x87` | 注入的虚拟键码（F24） |
| `MinIntervalMs` | `800` | 两次按键的最小间隔 |
| `MaxIntervalMs` | `1500` | 两次按键的最大间隔 |
| `PauseAfterUserInputSeconds` | `5` | 检测到真实输入后暂停的秒数 |
| `SessionTarget` | `1000` | 单次运行目标次数，`0` 表示不限 |
| `AutoStart` | `false` | 是否开机自启 |

---

## 项目结构

```
src/WuwaIdle/
├─ Interop/
│  └─ NativeMethods.cs      # SendInput / 钩子 / 热键的 P/Invoke 声明
├─ Models/
│  └─ AppConfig.cs          # 配置模型
├─ Services/
│  ├─ IKeySender.cs         # 按键发送抽象
│  ├─ IActivitySource.cs    # 真实输入来源抽象
│  ├─ IDelayScheduler.cs    # 延时抽象
│  ├─ Schedule.cs           # 调度决策（纯函数，无状态无 I/O）
│  ├─ InputSimulator.cs     # IKeySender 的 SendInput 实现
│  ├─ ActivityMonitor.cs    # IActivitySource 的全局钩子实现
│  ├─ IdleEngine.cs         # 调度核心：随机间隔、配额、暂停
│  ├─ ConfigStore.cs        # 配置读写
│  └─ AutoStart.cs          # 注册表自启
├─ App.xaml(.cs)            # 托盘、全局热键、应用生命周期
└─ MainWindow.xaml(.cs)     # 主界面

tests/WuwaIdle.Tests/       # xUnit 单元测试
.github/workflows/build.yml # CI：构建 + 测试
```

---

## 测试

```bash
dotnet test
```

覆盖两类：

- **`Schedule` 纯函数**：暂停判定、会话配额判定、随机间隔的边界与非法区间
- **`IdleEngine` 状态机**：达到目标自动停止、用户活跃时暂停、停止后不再发送、
  重复 `Start()` 无副作用

`IdleEngine` 的三个依赖（`IActivitySource` / `IKeySender` / `IDelayScheduler`）全部通过
接口注入，测试用假实现替换，因此**不依赖真实键盘钩子和真实计时器**，整个测试套件在 0.5 秒内跑完。

> 边界说明：Win32 层（`InputSimulator`、`ActivityMonitor`）不纳入单元测试——
> 它们的行为取决于真实输入栈，只能在真机上验证。测试覆盖的是它们之上的决策逻辑。

---

## 已知限制

- **仅 Windows**：依赖 `user32.dll`，未做跨平台适配
- **锁屏 / 睡眠时不生效**：锁屏后输入会被送往安全桌面，用户桌面的钩子收不到；睡眠时进程被挂起
- **不保证目标应用一定计数**：是否符合预期取决于对方是否过滤注入事件。本项目在《Wuwa Tappo》上验证有效
- 未做 MVVM 重构，界面逻辑在 code-behind 中
- **单文件打包可能被安全软件误杀**：使用 `-p:PublishSingleFile=true` 产出的 exe 带有
  「自解压 + 注入按键 + 写启动项」的组合特征，容易被 360 等国产安全软件判定为可疑程序并删除。
  默认改用多文件发布（`PublishSingleFile=false`），实测可通过。首次运行如被拦截，
  请将该目录加入安全软件白名单。

## 免责声明

本项目仅供**技术学习与个人使用**。使用自动化手段积累活跃度可能违反目标软件的用户协议，
由此产生的一切后果（包括但不限于账号受限、数据清除）由使用者自行承担。
