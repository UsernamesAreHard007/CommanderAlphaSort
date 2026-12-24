# CommanderAlphaSort (AuroraPatch mod)

**Targets Aurora C# 3.3.1.** (Verified against AuroraPatch checksum `9jXVI8`; validates target types and fields at startup and refuses to apply if they change.)

In the **Commanders** window, lists **Naval**, **Ground Force**, and **Administrator** commanders alphabetically (**A–Z**) by name within each rank, while leaving **Scientists** in their vanilla order:

| Commander Group | Vanilla Order | With CommanderAlphaSort |
|---|---|---|
| **Naval Commanders** | Internal score (`bx.ad`) | **Alphabetical (A–Z) by name** |
| **Ground Force Commanders** | Internal score (`bx.ad`) | **Alphabetical (A–Z) by name** |
| **Administrators** | Internal score (`bx.ad`) | **Alphabetical (A–Z) by name** |
| **Scientists** | Internal score (`bx.ad`) | **Unchanged** (vanilla order) |
| **Retired / Died** | Internal score (`bx.ad`) | **Alphabetical (A–Z) by name** (except Scientists) |

Only the display order of commander entries inside the left-hand tree changes—ranks keep their own order, nothing is renamed, and no game data is modified.

> [!CAUTION]
> **Do not report bugs on a modded save file.** Never submit bug reports to the Aurora developer using a save file created or played with this (or any other) mod installed.

## What problem it solves

In vanilla Aurora, commanders inside a rank are ordered by an internal score, which can make it tedious to locate a specific officer, ground commander, or administrator in a large empire. Sorting each rank alphabetically makes scanning the Commanders tree much faster while keeping Scientists in their normal order.

## Install

1. Ensure **AuroraPatch** is already installed in your Aurora folder (providing `AuroraPatch.exe` and `0Harmony.dll`).
2. Download the release `.zip` and extract it into `<Aurora>\Patches\` so that `CommanderAlphaSort.dll` sits inside `<Aurora>\Patches\CommanderAlphaSort\`.
3. Launch Aurora via `AuroraPatch.exe` and check `AuroraPatch.log` for:
   ```text
   [CommanderAlphaSort] Active. Commanders are sorted alphabetically within each rank (by name as shown; Scientists sorted: False).
   ```[cite: 31]

## Building from source

If you prefer to compile the mod yourself (or customize the sorting options in `CommanderAlphaSort.cs`):

1. Ensure the **.NET Framework 4.8 targeting pack** and **.NET SDK** are installed[cite: 32].
2. *(Optional)* Edit the tuning knobs at the top of `CommanderAlphaSort.cs`:
   - `SortByLastName` (default `false` to sort by name as shown; set to `true` to sort by last word/last name first)
   - `SortScientists` (default `false` to leave Scientists in vanilla order; set to `true` to sort them alphabetically too)[cite: 31]
3. Open a terminal in the project folder and run:
   ```powershell
   dotnet build -c Release -p:AuroraRoot="C:\Path\To\Aurora"