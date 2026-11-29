# Security notes

**No secrets.** The source contains no API keys, tokens, passwords, certificates or hidden endpoints.
**No telemetry.** Nothing about you is sent anywhere. The self-check report only goes to your clipboard when you press Copy.

## Network (HTTPS only)
- Wallpaper search: wallhaven.cc, commons.wikimedia.org, api.openverse.org, www.bing.com
- App downloads: each vendor's own servers, raw.githubusercontent.com / api.github.com (Microsoft's public winget manifests), the vendor's own release page, github.com releases, and Microsoft's winget
  (fallback). Resolved links must be HTTPS and on the same site that published them.
- App logos: favicons fetched through www.google.com/s2/favicons (cached locally).

## Privileges
- Runs as a normal user. Registry changes are HKCU only. Nothing needs administrator rights.
- Repair tools (SFC, DISM, chkdsk, network reset, Registry Editor) open Windows' own UAC prompt; the app never elevates itself.

## Hardening
- Downloaded installers are checked with Windows' WinVerifyTrust (Authenticode). Unsigned/invalid files show a warning before install.
- Remote data is validated: image signatures, size limits, sanitized file names, HTTPS-only links.
- PowerShell is used only for one fixed command (removing preinstalled apps) without bypassing execution policy.
- Destructive actions (OneDrive, preinstalled apps, Recycle Bin, network reset) ask for confirmation.
