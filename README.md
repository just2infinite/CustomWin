# CustomWin
Lightweight, open-source, Windows-only customization suite. C# .NET 8 WPF, Win32, zero external packages.

    dotnet run                              # from this folder
    dotnet publish -c Release -r win-x64    # single lean exe (Assets/CustomWin.ico is embedded)

- Home: live CPU/RAM/disk, Smart advisor (local health check with one-click safe fixes), quick actions.
- Backgrounds: organized search. Results are grouped by source in a fixed order (Wallhaven, Bing Daily, Wikimedia,
  Openverse) and ranked by each source's relevance. Filter by source, sort (relevance / newest / popular) and quality (HD / 2K / 4K).
  Only images that load are shown.
- Tweaks: Essentials, Customize, Cleaner, Advanced, System Tools, Downloads (78 apps, fixed search + download bar).
- Settings: English / Arabic (RTL), behavior, self-check.

See SECURITY.md.

First run: the welcome screen appears once. After Start, a short tour offers language, two quick settings and a map of the app. Skip is always available (Settings > Show the welcome tour replays it).
Downloads: direct official link -> official winget manifest link (real progress bar) -> winget -> the vendor's page. Errors are shown on the card.
