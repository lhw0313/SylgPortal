# 沈阳理工校园网助手（SylgPortal）

Windows 桌面小工具，用于沈阳理工校园网联通 Portal 的在线设备查询、一键上线、一键下线，并支持开机自启与自动无感认证。

## 功能

- 查询当前账号下的在线设备（IP、账号、上线时间、会话 ID）
- 一键上线 / 一键下线 / 右键下线指定设备
- **开机自启**：登录 Windows 后自动在系统托盘后台运行（写入 `HKCU\...\Run`）
- **自动无感认证**：检测到校园网 `172.20.*` 地址后自动完成上线，断网重连后自动恢复
- 系统托盘常驻、单实例运行、网络变化即时检测
- 配置保存到程序目录下的 `.env` 文件（自动兼容迁移旧版 `%APPDATA%\SylgAutoAuth\config.bin`）

## 环境要求

- Windows 7 SP1 及以上（.NET Framework 4.0）
- 编译需要 .NET SDK（使用其自带的 Roslyn `csc.dll`），无需额外 NuGet 包

## 编译

双击 `build.cmd`，或在命令行执行：

```bat
build.cmd
```

产物位于 `bin\SylgPortal.exe`。

## 配置

首次运行后，通过左下角「⚙ 设置」填写账号密码并选择是否开启开机自启 / 自动无感认证。配置会写入程序同目录的 `.env`：

```ini
# SylgPortal configuration (auto-generated)
SYLG_USER="your_account"
SYLG_PASS="your_password"
SYLG_AUTO_START=true
SYLG_AUTO_AUTH=true
```

`.env.example` 为配置模板。`.env` 已加入 `.gitignore`，不会被提交到 Git 仓库。

> **安全提示**：`.env` 为明文文件，任何能访问该电脑或该文件的人都可读取你的账号密码，请勿将 `.env` 分享或上传到公开位置。旧版 `config.bin` 使用 Windows DPAPI 加密，如不需要可自行删除。

## 项目结构

```
SylgPortalOpt/
├─ build.cmd               # 编译脚本（Roslyn csc + .NET Framework 4.0）
├─ SylgPortal/
│  ├─ Program.cs           # 入口、命令行参数（--autostart/--minimized）、单实例
│  ├─ MainForm.cs          # 主界面、托盘、自动认证逻辑、操作流程
│  ├─ SettingsForm.cs      # 账号与自动化设置窗口
│  ├─ PortalApi.cs         # Portal 接口封装（保持原程序实现）
│  ├─ SylgSM4.cs           # SM4-CBC 实现（保持原程序实现）
│  ├─ ConfigStore.cs       # .env 读写与旧配置迁移、开机自启注册表
│  ├─ SessionInfo.cs       # 会话数据模型
│  └─ ApiResult.cs         # 接口返回模型
└─ Properties/
   └─ AssemblyInfo.cs
```

## 说明

- 本工具仅用于个人学习与自用，请遵守学校网络使用管理规定。
- 核心的接口地址、签名、SM4 加密逻辑均沿用原程序实现。
