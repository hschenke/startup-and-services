# Startup & Services

Lightweight Windows utility to manage startup entries and background services from one clean dark UI with a custom icon and persistent window bounds:

## Tabs
- **Services & Power**
  - **Microsoft PC Manager** (`PCManager Service Store` + startup flag)
  - **Phone Link / CrossDevice** (`CrossDeviceService`, `CrossDeviceResume`, `PhoneExperienceHost`, background app permissions)
  - **Power Plan** (`Balanced` <-> `High Performance`)
  - Color-coded active action buttons (`Turn Off` in red, `Set High Perf` in amber, `Turn On` / `Set Balanced` in blue)
- **Startup Apps**
  - Unified Autoruns-style list of **Registry Run** (`HKCU`, `HKLM`, `WOW6432Node`), **Startup Folders** (User & Common), and **Task Scheduler** (Logon/Boot tasks)
  - **Owner** (`Mine` vs. vendor / `Other`) and color-coded **Risk** (`Low` / `Medium` / `High`) columns with dual filter dropdowns (category + owner) plus live search
  - Copyable **Command** entries (double-click cell, `Ctrl+C`, or right-click -> **Copy Command** / **Copy Name**)
  - Hover tooltips showing what each entry does, who owns it, risk level/reason, and full command
  - 1-click **Enable / Disable** synced with Windows Task Manager (`Explorer\StartupApproved\*` binary flags + Task Scheduler `Enabled` state) without deleting entries

## Features
- Remembers last window position, size, and maximized state in `HKCU\Software\StartupAndServices` (with off-screen multi-monitor safety)
- Custom multi-resolution icon (`app.ico`) embedded in `StartupAndServices.exe`

## Build

```bat
build.bat
```
