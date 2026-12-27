# 百变怪桌面伙伴

Windows 桌面鼠标伙伴，支持十种形态、贴纸与立体动画、自定义光标和当前用户登录自启动。

- [设置与操作说明](desktop/README.md)
- [上游项目 onlyLT/ditto-cursor](https://github.com/onlyLT/ditto-cursor)

[下载最新安装包](https://github.com/APPLEzPIE/ditto-cursor-desktop/releases/latest) · 桌面版 1.0.10 起可以在设置或托盘菜单中点击「检查更新」。

## 授权范围

本仓库从修改后的桌面版 1.0.6 开始管理版本。[MIT 许可证](LICENSE)仅适用于 APPLEzPIE 有权授权的原创新增代码，包括本仓库新增的在线更新实现。上游 onlyLT/ditto-cursor 的既有代码、角色形象、图标、音效及其他第三方资源不在该授权范围内。上游未标明项目整体许可证，使用这些内容时请另行确认授权。

## 在 Windows 构建

使用 PowerShell 和 .NET Framework 4.x。运行下列命令前进入仓库根目录。

```powershell
.\desktop\build.ps1 -Test -Output "$PWD\DittoCursorWorkArea.exe"
```

可选安装包使用 NSIS 3。在仓库根目录运行 `makensis.exe setup.nsi`。安装包和本地设置不纳入版本控制。

## 版本

- 1.0.13 近处注视、探身和扑点，移远后再追赶。前台全屏时自动隐藏并暂停互动。
- 1.0.12 新增「截图时隐藏」开关，略微加粗伊布和月亮伊布的腿。
- 1.0.11 略微加粗伊布的四肢和脚掌，保留原有步态。
- 1.0.10 新增手动检查更新、下载安装包及 SHA-256 校验。
- 1.0.9 略微缩短伊布和月亮伊布的躯干，奔跑时随四肢的伸展和收拢调整背部姿态。
- 1.0.8 调整伊布和月亮伊布走跑时的肩胯距离、腿长与落脚位置。
- 1.0.7 增加开机自启动开关，按实际轮廓靠近底部任务栏。
- 1.0.6 导入本机已有版本，包含全形态步态和开始菜单光标修复。
