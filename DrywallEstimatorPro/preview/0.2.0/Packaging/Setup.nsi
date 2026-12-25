Unicode True
!include "MUI2.nsh"
!include "x64.nsh"
!define APP "Drywall Estimator Pro"
!define PRODUCT "DrywallEstimatorPro"
!define UNKEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\DrywallEstimatorPro"
Name "${APP} 0.2.3.9"
OutFile "..\out\DrywallEstimatorPro-0.2.3.9-Setup.exe"
RequestExecutionLevel user
InstallDir "$LOCALAPPDATA\Programs\DrywallEstimatorPro"
SetCompressor zlib
CRCCheck force
VIProductVersion "0.2.3.9"
VIAddVersionKey "ProductName" "${APP}"
VIAddVersionKey "FileDescription" "Drywall Estimator Pro | Windows x64 setup"
VIAddVersionKey "FileVersion" "0.2.3.9"
VIAddVersionKey "LegalCopyright" "Drywall Estimator Pro contributors 2026"
!define MUI_ICON "..\Desktop\Board.ico"
!define MUI_UNICON "..\Desktop\Board.ico"
!define MUI_WELCOMEPAGE_TITLE "Drywall Estimator Pro 0.2.3.9"
!define MUI_WELCOMEPAGE_TEXT "This development build installs for your Windows account. Close any open copy first. Your projects are stored separately and retained after uninstall."
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_INSTFILES
!define MUI_FINISHPAGE_RUN "$INSTDIR\DrywallEstimatorPro.exe"
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "English"
Function .onInit
  ${IfNot} ${RunningX64}
    MessageBox MB_OK "Windows x64 is required."
    Abort
  ${EndIf}
  SetRegView 64
FunctionEnd
Section "Install"
  SetShellVarContext current
  SetOutPath "$INSTDIR"
  File /r "..\out\portable\*"
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  CreateShortcut "$SMPROGRAMS\${APP}.lnk" "$INSTDIR\${PRODUCT}.exe"
  CreateShortcut "$DESKTOP\${APP}.lnk" "$INSTDIR\${PRODUCT}.exe"
  WriteRegStr HKCU "${UNKEY}" "DisplayName" "${APP}"
  WriteRegStr HKCU "${UNKEY}" "DisplayVersion" "0.2.3.9"
  WriteRegStr HKCU "${UNKEY}" "DisplayIcon" "$INSTDIR\${PRODUCT}.exe"
  WriteRegStr HKCU "${UNKEY}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegDWORD HKCU "${UNKEY}" "NoModify" 1
  WriteRegDWORD HKCU "${UNKEY}" "NoRepair" 1
SectionEnd
Section "Uninstall"
  SetRegView 64
  SetShellVarContext current
  Delete "$INSTDIR\${PRODUCT}.exe"
  IfFileExists "$INSTDIR\${PRODUCT}.exe" 0 +3
    MessageBox MB_OK "Close the application and run uninstall again." /SD IDOK
    Abort
  Delete "$SMPROGRAMS\${APP}.lnk"
  Delete "$DESKTOP\${APP}.lnk"
  DeleteRegKey HKCU "${UNKEY}"
  Delete "$INSTDIR\DrywallEstimatorPro-0.2.1-UserManual.pdf"
  Delete "$INSTDIR\DrywallEstimatorPro-0.2.2-UserManual.pdf"
  Delete "$INSTDIR\DrywallEstimatorPro-0.2.3-UserManual.pdf"
  Delete "$INSTDIR\DrywallEstimatorPro-0.2.3.1-UserManual.pdf"
  Delete "$INSTDIR\DrywallEstimatorPro-0.2.3.2-UserManual.pdf"
  Delete "$INSTDIR\DrywallEstimatorPro-0.2.3.3-UserManual.pdf"
  Delete "$INSTDIR\DrywallEstimatorPro-0.2.3.4-UserManual.pdf"
  Delete "$INSTDIR\DrywallEstimatorPro-0.2.3.5-UserManual.pdf"
  Delete "$INSTDIR\DrywallEstimatorPro-0.2.3.6-UserManual.pdf"
  Delete "$INSTDIR\DrywallEstimatorPro-0.2.3.7-UserManual.pdf"
  Delete "$INSTDIR\DrywallEstimatorPro-0.2.3.8-UserManual.pdf"
  Delete "$INSTDIR\DrywallEstimatorPro-0.2.3.9-UserManual.pdf"
  Delete "$INSTDIR\Known-Limitations.md"
  Delete "$INSTDIR\Practice.pdf"
  Delete "$INSTDIR\Start-Here.txt"
  Delete "$INSTDIR\SHA256SUMS.txt"
  !include "RemoveNotices.nsh"
  Delete "$INSTDIR\Uninstall.exe"
  RMDir "$INSTDIR"
SectionEnd
