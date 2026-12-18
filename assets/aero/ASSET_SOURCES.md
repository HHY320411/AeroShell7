# AeroShell 7 visual asset provenance

The bitmap files here are bundled for a personal, non-commercial fan desktop shell. Microsoft artwork and third-party redraws are **not** licensed under the MIT License that covers the C# source.

## Windows 7 wallpapers

All three are original Windows 7 wallpapers from the public
[bartekl1/windows-ui-assets](https://github.com/bartekl1/windows-ui-assets)
archive under `Wallpapers/Windows 7/Desktop/`:

- `harmony.jpg` — `Windows/img0.jpg` (1920×1200): Windows 7 default blue Windows-light wallpaper.
- `glacier.jpg` — `Landscapes/img8.jpg` (1920×1200).
- `lake.jpg` — `Landscapes/img7.jpg` (1920×1200).

## Windows 7 shell icons

`icons/xp-*.png` (16/32/48 frames) are extracted from original Windows 7
`shell32.dll` ICO resources in
[bartekl1/windows-ui-assets](https://github.com/bartekl1/windows-ui-assets)
(`Icons/Windows 7/ico/shell32.dll/ICON{id}_1.ico`). The historical `xp-` prefix
is kept only for source compatibility. Resource ID → bundled name:

- 16→my-computer, 4→folder (also folders), 5→folder-open, 8→hard-drive,
  12→cd-drive, 9→network-drive, 20→control-panel, 33→recycle-bin-empty,
  32→recycle-bin-full, 235→my-documents, 236→my-pictures, 237→my-music,
  21→recent-documents, 24→help, 23→search, 46→search-folder, 25→run,
  17→printer, 270→display, 220→user (User Accounts), 28→power, 277→volume,
  276→clock, 39→font, 264→folder-up, 184→view, 18→network-places,
  19→network (Network Connections), 166→add-remove, 35→properties,
  240→delete, 512→internet-explorer.

Some resource IDs only contain 32px or 24/32/48 frames in this archive; missing
sizes were resized from the original frame. Icons are stored as RGBA PNGs.

## Windows flag

- `icons/windows-flag.png` — 500×442 transparent four-pane Windows flag from
  [Alex313031/chromium-xp](https://github.com/Alex313031/chromium-xp)
  (`logos/xp_flag.png`). Used inside the Aero Start orb and every generic
  Windows flag surface (About, Help, System, notifications, logoff screen).
  It is a Windows trademark / art asset, not MIT-licensed.

## Third-party XP-style redraw artwork

From [holylance98/WinXpIcons](https://github.com/holylance98/WinXpIcons)
(480×480 PNG redraws; not Microsoft original binaries):

- `icons/security-center.png` — Security Center shield.
- `icons/security-firewall.png` — Firewall.
- `icons/security-update.png` — Windows Update.
- `icons/security-antivirus.png` — Virus Protection.
- `icons/audio-devices.png` — Audio Devices.
- `icons/logout.png` — Logout key.
- `icons/restart.png` — Restart.
- `icons/notepad.png`, `paint.png`, `calculator.png`, `media-player.png` —
  application icon redraws inherited from the LunaShell XP sister project.

## Other references

- [wieslawsoltes/WinXp](https://github.com/wieslawsoltes/WinXp) — sister project's original asset archive; not part of this repository's Win7 wallpaper/icon set.
- [dremin/RetroBar](https://github.com/dremin/RetroBar) — reference for taskbar/Start-orb proportions and the XP sister project's iconography; no RetroBar code is bundled here.
- [XP.css](https://github.com/botoxparty/XP.css) — general reference for classic Windows chrome proportions; not bundled.

## Careful-use note

Public archival availability is not a Microsoft redistribution license. Original
Windows artwork, wallpapers, icons and trademarks remain Microsoft property or
the property of their respective third-party authors. If you fork or redistribute
this project, replace the artwork with your own assets unless you have the rights.
