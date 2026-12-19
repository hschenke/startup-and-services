@echo off
setlocal
echo Compiling StartupAndServices.exe...
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /target:winexe /optimize+ /win32icon:"%~dp0app.ico" /win32manifest:"%~dp0app.manifest" /out:"%~dp0StartupAndServices.exe" /reference:System.Windows.Forms.dll,System.Drawing.dll,System.ServiceProcess.dll,Microsoft.CSharp.dll "%~dp0Program.cs" "%~dp0SystemInterop.cs" "%~dp0WindowStateStore.cs" "%~dp0ServiceHelper.cs" "%~dp0StartupModels.cs" "%~dp0StartupInspector.cs" "%~dp0StartupManager.cs" "%~dp0StartupPanel.cs" "%~dp0MainForm.cs"
if %ERRORLEVEL% equ 0 (
    echo Compilation successful!
) else (
    echo Compilation failed.
    exit /b 1
)
