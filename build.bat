@echo off
setlocal
echo Compiling ServiceToggle.exe...
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /target:winexe /optimize+ /win32manifest:"%~dp0app.manifest" /out:"%~dp0ServiceToggle.exe" /reference:System.Windows.Forms.dll,System.Drawing.dll,System.ServiceProcess.dll "%~dp0Program.cs" "%~dp0SystemInterop.cs" "%~dp0ServiceHelper.cs" "%~dp0MainForm.cs"
if %ERRORLEVEL% equ 0 (
    echo Compilation successful!
) else (
    echo Compilation failed.
    exit /b 1
)
