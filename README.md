# Claude Usage Widget

Widget de desktop pentru Windows care arată live consumul abonamentului Claude:
fereastra de 5 ore (procent + countdown până la reset) și fereastra săptămânală.

Card glassmorphic întunecat, always-on-top, cu bare de progres animate
(verde → chihlimbar → roșu după prag) și iconiță în system tray.

## Cum funcționează

Citește token-ul OAuth din `%USERPROFILE%\.claude\.credentials.json` (scris de Claude Code),
interoghează endpoint-ul de usage folosit de Claude Code însuși și își reîmprospătează singur
token-ul când expiră (scriindu-l înapoi în fișier, atomic). Fără scraping, fără browser.

## Utilizare

- **Cardul** se trage cu mouse-ul oriunde; poziția se reține între porniri.
- **Hover pe card** → apar butoanele: ⟳ refresh manual, ⚙ info setări, ✕ ascunde (rămâne în tray).
- **Tray:** tooltip cu procentele; dublu-click = arată/ascunde; click dreapta = meniu
  (refresh, interval 30s–5min, pornire cu Windows, ieșire).
- Setările se salvează în `%APPDATA%\ClaudeUsageWidget\settings.json`.

## Build & run

```powershell
dotnet test
dotnet run --project src/ClaudeUsageWidget
# publish (exe final):
dotnet publish src/ClaudeUsageWidget -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true
```

Exe-ul publicat: `src\ClaudeUsageWidget\bin\Release\net8.0-windows\win-x64\publish\ClaudeUsageWidget.exe`.
Necesită .NET 8 Desktop Runtime și Claude Code autentificat (`/login`).

## Stări de eroare

| Situație | Comportament |
|---|---|
| Fără internet | Păstrează ultimele date, dot gri, „actualizat acum X min" |
| Token expirat | Refresh OAuth automat, transparent |
| Refresh respins | Dot roșu + „Sesiune expirată — rulează /login în Claude Code" |
| Credențiale lipsă | „Claude Code nu pare instalat / autentificat" |
