# Jellyfin.Plugin.UserStats

**User Stats** is a Jellyfin server plugin targeting Jellyfin 12.x (`net10.0`, `targetAbi: 12.0.0.0`) that generates yearly watch statistics per user directly from your local server data.

## Features

- Yearly summary per user: total watch time, total video plays, active days, longest consecutive viewing streak, and share of evening plays (`18:00–00:00`).
- Top 6 TV shows and top 6 movies with sorting by watch time or play count.
- Sort mode preferences persisted in `localStorage` (`userStats.settings`).
- Clickable cards opening item details in a new tab.
- Built-in English (`en`, default) and Russian (`ru`) localization driven by embedded JSON dictionaries (`Web/translations/*.json`).
- Native Jellyfin UI components and theme variables.

## Installation via Plugin Repository

1. In Jellyfin, open **Dashboard → Plugins → Repositories**.
2. Click **+** to add a new repository:
   - **Repository Name:** `kirichenec`
   - **Repository URL:** `https://raw.githubusercontent.com/kirichenec/Jellyfin.Plugin/master/solutionItems/manifest.json`
3. Save the repository and run the **Check for Plugin Updates** scheduled task (or restart Jellyfin).
4. Open **Dashboard → Plugins → Catalog**, install **User Stats**, and restart Jellyfin.
5. Access the report page from the dashboard navigation menu under **User Stats**.

## Development & Release Scripts

Release helper scripts live in `solutionItems/` and require the .NET 10 SDK, Git, and an authenticated GitHub CLI (`gh auth login`) for publishing.

### 1. Bump version and changelog (`solutionItems/bump.ps1`)

Updates `version` and `changelog` in `src/Jellyfin.Plugin.UserStats/meta.json` and `<Version>` in `src/Jellyfin.Plugin.UserStats/Jellyfin.Plugin.UserStats.csproj`. Versions must follow the four-part `Major.Minor.Build.Revision` format.

Pass changelog lines as an array:

```powershell
cd solutionItems
.\bump.ps1 -Version 1.0.1.0 -Changelog '- Added sort mode persistence', '- Fixed poster sizing'
```

Pass a multiline here-string:

```powershell
.\bump.ps1 -Version 1.0.1.0 -Changelog @"
- Added sort mode persistence
- Fixed poster sizing
"@
```

Or omit `-Changelog` to enter lines interactively (submit an empty line to finish):

```powershell
.\bump.ps1 -Version 1.0.1.0
```

Commit the updated `meta.json` and `.csproj` files before publishing.

### 2. Package and publish release (`solutionItems/pack.ps1`)

Runs `dotnet publish -c Release`, packs `Jellyfin.Plugin.UserStats.dll`, `meta.json`, and `thumb.png` into `Jellyfin.Plugin.UserStats_<version>.zip`, computes the lowercase MD5 checksum, updates `solutionItems/manifest.json`, commits and pushes the manifest (`chore: update manifest for v<version>`), creates or updates the `v<version>` GitHub Release asset via `gh`, and removes temporary `stage/` and `.zip` files on exit.

Preview the build, checksum, and `manifest.json` diff without committing, pushing, or creating a GitHub Release:

```powershell
cd solutionItems
.\pack.ps1 -DryRun
```

Publish the release:

```powershell
.\pack.ps1
```

Re-running `.\pack.ps1` without bumping the version updates the manifest checksum and overwrites the existing release archive (`--clobber`).

### 3. Bump, commit, and publish in one command (`solutionItems/bump_and_pack.ps1`)

Runs `bump.ps1`, commits `src/Jellyfin.Plugin.UserStats/meta.json` and `src/Jellyfin.Plugin.UserStats/Jellyfin.Plugin.UserStats.csproj` (`chore: bump version to <version>`), and then runs `pack.ps1` to update and commit `solutionItems/manifest.json`, push both commits, and publish the GitHub Release asset.

Pass changelog lines as an array (or omit `-Changelog` for interactive input):

```powershell
cd solutionItems
.\bump_and_pack.ps1 -Version 1.0.1.0 -Changelog '- Added sort mode persistence', '- Fixed poster sizing'
```

Preview the version bump, build, checksum, and `manifest.json` diff without committing, pushing, or creating a GitHub Release:

```powershell
.\bump_and_pack.ps1 -Version 1.0.1.0 -Changelog '- Test run' -DryRun
```

Accepts the same optional `-Owner` (default `kirichenec`) and `-Repo` (default `Jellyfin.Plugin`) parameters as `pack.ps1`.
