# 百变怪桌面伙伴

Windows 桌面鼠标伙伴，支持十种形态、贴纸与立体动画、自定义光标和当前用户登录自启动。

- [设置与操作说明](desktop/README.md)
- [上游项目 onlyLT/ditto-cursor](https://github.com/onlyLT/ditto-cursor)

本仓库从本地修改的桌面版 1.0.6 开始管理版本。源码和资源来自用户提供的项目及后续本地修改。上游未标明项目许可证，仓库仅用于私有维护，未另行授予分发许可。

## 在 Windows 构建

使用 PowerShell 和 .NET Framework 4.x。运行下列命令前进入仓库根目录。

```powershell
.\desktop\build.ps1 -Test -Output "$PWD\DittoCursorWorkArea.exe"
```

可选安装包使用 NSIS 3。在仓库根目录运行 `makensis.exe setup.nsi`。安装包和本地设置不纳入版本控制。

## 版本

- 1.0.9 略微缩短伊布和月亮伊布的躯干，奔跑时随四肢的伸展和收拢调整背部姿态。
- 1.0.8 调整伊布和月亮伊布走跑时的肩胯距离、腿长与落脚位置。
- 1.0.7 增加开机自启动开关，按实际轮廓靠近底部任务栏。
- 1.0.6 导入本机已有版本，包含全形态步态和开始菜单光标修复。
