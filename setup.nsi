Unicode true
RequestExecutionLevel user
SetCompressor /SOLID lzma
!include MUI2.nsh
!include FileFunc.nsh
!getdllversion "DittoCursorWorkArea.exe" VER_
!define VERSION "${VER_1}.${VER_2}.${VER_3}"
Name "Ditto Cursor 百变怪"
OutFile "DittoCursor-${VERSION}-Setup.exe"
InstallDir "$LOCALAPPDATA\Programs\DittoCursorDesktop"
!define MUI_ICON "desktop\assets\paper.ico"
!define MUI_UNICON "desktop\assets\paper.ico"
!define MUI_WELCOMEPAGE_TITLE "安装百变怪桌面伙伴"
!define MUI_WELCOMEPAGE_TEXT "${VERSION} 百变怪桌面伙伴$\r$\n$\r$\n支持弹力拖拽、连续分身和自定义光标。$\r$\n$\r$\n安装前请先退出正在运行的百变怪。安装仅对当前用户生效，可在设置中开启开机自启动。"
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
${GetParameters} $0
ClearErrors
${GetOptions} $0 "/UPDATE=" $1
IfErrors normal_install
IfSilent 0 normal_install
IfFileExists "$INSTDIR\DittoCursorWorkArea.exe" 0 update_failed

; Wait for the previous process to release its cursor and single-instance handle.
System::Call 'kernel32::OpenProcess(i 0x100000, i 0, i r1) p.r2'
StrCmp $2 0 stage
System::Call 'kernel32::WaitForSingleObject(p r2, i 30000) i.r3'
System::Call 'kernel32::CloseHandle(p r2)'
StrCmp $3 0 stage update_failed

stage:
ClearErrors
GetTempFileName $4 "$INSTDIR"
IfErrors update_failed
File /oname=$4 "DittoCursorWorkArea.exe"
IfErrors cleanup
StrCpy $5 "$INSTDIR\DittoCursorWorkArea.exe"
StrCpy $6 "$INSTDIR\DittoCursorWorkArea.previous.bak"
System::Call 'kernel32::CopyFileW(w r5, w r6, i 0) i.r7'
StrCmp $7 0 cleanup
System::Call 'kernel32::MoveFileExW(w r4, w r5, i 9) i.r7'
StrCmp $7 0 cleanup
ClearErrors
Exec '"$5" --startup'
IfErrors rollback
ReadRegStr $8 HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\DittoCursorDesktop" "DisplayIcon"
StrCmp $8 $5 0 done
WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\DittoCursorDesktop" "DisplayVersion" "${VERSION}"
Goto done

rollback:
System::Call 'kernel32::MoveFileExW(w r6, w r5, i 9) i.r7'
StrCmp $7 0 update_failed
cleanup:
Delete "$4"
Exec '"$INSTDIR\DittoCursorWorkArea.exe" --startup'
update_failed:
SetErrorLevel 2
MessageBox MB_ICONEXCLAMATION "无法自动完成更新。请退出桌面伙伴后手动安装。"
Quit

normal_install:
File "DittoCursorWorkArea.exe"
WriteUninstaller "$INSTDIR\Uninstall-DittoCursor.exe"
CreateShortcut "$SMPROGRAMS\Ditto Cursor 百变怪.lnk" "$INSTDIR\DittoCursorWorkArea.exe"
WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\DittoCursorDesktop" "DisplayName" "Ditto Cursor 百变怪"
WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\DittoCursorDesktop" "DisplayVersion" "${VERSION}"
WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\DittoCursorDesktop" "DisplayIcon" "$INSTDIR\DittoCursorWorkArea.exe"
WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\DittoCursorDesktop" "UninstallString" '"$INSTDIR\Uninstall-DittoCursor.exe"'
done:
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



