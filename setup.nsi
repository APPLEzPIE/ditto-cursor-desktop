Unicode true
RequestExecutionLevel user
SetCompressor /SOLID lzma
!include MUI2.nsh
Name "Ditto Cursor 百变怪"
OutFile "DittoCursor-1.0.15-Setup.exe"
InstallDir "$LOCALAPPDATA\Programs\DittoCursorDesktop"
!define MUI_ICON "desktop\assets\paper.ico"
!define MUI_UNICON "desktop\assets\paper.ico"
!define MUI_WELCOMEPAGE_TITLE "安装百变怪桌面伙伴"
!define MUI_WELCOMEPAGE_TEXT "1.0.15 步态、睡眠与近距离互动$\r$\n$\r$\n支持弹力拖拽、连续分身和自定义光标。$\r$\n$\r$\n安装前请先退出正在运行的百变怪。安装仅对当前用户生效，可在设置中开启开机自启动。"
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!define MUI_FINISHPAGE_RUN "$INSTDIR\DittoCursorWorkArea.exe"
!define MUI_FINISHPAGE_RUN_TEXT "启动百变怪"
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "SimpChinese"
Section
SetOutPath "$INSTDIR"
File "DittoCursorWorkArea.exe"
WriteUninstaller "$INSTDIR\Uninstall-DittoCursor.exe"
CreateShortcut "$SMPROGRAMS\Ditto Cursor 百变怪.lnk" "$INSTDIR\DittoCursorWorkArea.exe"
WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\DittoCursorDesktop" "DisplayName" "Ditto Cursor 百变怪"
WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\DittoCursorDesktop" "DisplayVersion" "1.0.15"
WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\DittoCursorDesktop" "DisplayIcon" "$INSTDIR\DittoCursorWorkArea.exe"
WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\DittoCursorDesktop" "UninstallString" '"$INSTDIR\Uninstall-DittoCursor.exe"'
SectionEnd
Section "Uninstall"
ReadRegStr $0 HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "DittoCursorWorkArea"
StrCmp $0 '"$INSTDIR\DittoCursorWorkArea.exe" --startup' 0 +2
DeleteRegValue HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "DittoCursorWorkArea"
Delete "$INSTDIR\DittoCursorWorkArea.exe"
Delete "$INSTDIR\Uninstall-DittoCursor.exe"
Delete "$SMPROGRAMS\Ditto Cursor 百变怪.lnk"
DeleteRegKey HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\DittoCursorDesktop"
RMDir "$INSTDIR"
SectionEnd



