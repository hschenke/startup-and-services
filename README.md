# Startup & Services

Lightweight Windows utility to manage startup entries and background services from one clean dark UI:

## Tabs
- **Services & Power**
  - **Microsoft PC Manager** (`PCManager Service Store` + startup flag)
  - **Phone Link / CrossDevice** (`CrossDeviceService`, `CrossDeviceResume`, `PhoneExperienceHost`, background app permissions)
  - **Power Plan** (`Balanced` <-> `High Performance`)
- **Startup Apps**
  - Unified Autoruns-style list of **Registry Run** (`HKCU`, `HKLM`, `WOW6432Node`), **Startup Folders** (User & Common), and **Task Scheduler** (Logon/Boot tasks)
  - 1-click **Enable / Disable** synced with Windows Task Manager (`Explorer\StartupApproved\*` binary flags + Task Scheduler `Enabled` state) without deleting entries
  - Live category filter and search box

## Build

```bat
build.bat
```
