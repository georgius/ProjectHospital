# Project Hospital mods — agent instructions

This repo holds Harmony mods for [Project Hospital](https://store.steampowered.com/app/868360/Project_Hospital/) (Unity 2018.2, **Mono** scripting backend, so the game code is managed .NET and can be decompiled and patched directly). The main mod is **Advanced Game Changes (AGC)** in `ModAdvancedGameChanges/`.

## Locations

`%STEAM_ROOT%`, `%DNSPY_ROOT%` and `%MSBUILD_ROOT%` are placeholders, not real environment variables. Their machine-specific values are in `CLAUDE.local.md`; substitute them before running commands. `%USERPROFILE%` is the standard Windows variable (`$env:USERPROFILE` in PowerShell).

| What | Path |
| -- | -- |
| Steam game root | `%STEAM_ROOT%\steamapps\common\Project Hospital` |
| Game managed assemblies | `%STEAM_ROOT%\steamapps\common\Project Hospital\ProjectHospital_Data\Managed` (`Assembly-CSharp.dll` = game code, namespaces `Lopital` + global) |
| Vanilla game database (XML) | `%STEAM_ROOT%\steamapps\common\Project Hospital\ProjectHospital_Data\StreamingAssets\Database` |
| Installed mod (deploy target) | `%STEAM_ROOT%\steamapps\common\Project Hospital\ProjectHospital_Data\StreamingAssets\Addons\ModAdvancedGameChanges` (`ModAdvancedGameChanges.dll`, `0Harmony.dll`, `Assets\`, `Database\`) |
| Game log (mod output, exceptions) | `%USERPROFILE%\AppData\LocalLow\Oxymoron Games\Project Hospital\output_log.txt` |
| Crash reports | `%USERPROFILE%\AppData\Local\Temp\Oxymoron Games\Project Hospital\Crashes` |
| dnSpy (GUI + CLI) | `%DNSPY_ROOT%\dnSpy.exe`, `%DNSPY_ROOT%\dnSpy.Console.exe` |
| MSBuild (Visual Studio 2026) | `%MSBUILD_ROOT%\MSBuild.exe` |

## Repo layout (AGC)

- `ModAdvancedGameChanges/Data/` — static mod data deployed to the addon folder: `Database/*.xml` (departments, rooms, tweakables, strings, …) and `Assets/` (icons).
- `ModAdvancedGameChanges/ModAdvancedGameChanges/ModAdvancedGameChanges.sln` — the C# solution.
  - `ModAdvancedGameChangesLibrary/` — sources. `*Patch.cs` = Harmony patches, named after the patched game class (`Lopital/` subfolder for classes in the `Lopital` namespace). `Constants/` = database IDs, icons, localization keys. `Helpers/` = reflection helpers for private fields/methods.
  - `lib/` — reference copies of `Assembly-CSharp.dll`, `0Harmony.dll` (Harmony **2.4**) and Unity DLLs. After a game update, refresh `lib/Assembly-CSharp.dll` from the game's `Managed` folder.
- `ModAdvancedGameChanges/docs/` — user docs for mod features and tweakables. Update them when behaviour or tweakables change.

## Decompiling the game

The user works with **dnSpy**. Use `dnSpy.Console.exe` from the command line (don't install other decompilers globally):

```powershell
$dll = "%STEAM_ROOT%\steamapps\common\Project Hospital\ProjectHospital_Data\Managed\Assembly-CSharp.dll"
# one type, C#
& '%DNSPY_ROOT%\dnSpy.Console.exe' --no-color -t DepartmentManagementLogisticsHybridController $dll > <scratch>\Type.cs
# one type, IL (needed for transpilers)
& '%DNSPY_ROOT%\dnSpy.Console.exe' --no-color -l IL -t DepartmentManagementLogisticsHybridController $dll > <scratch>\Type.il
# whole assembly as a project, then grep it
& '%DNSPY_ROOT%\dnSpy.Console.exe' --no-color --no-sln -o <scratch>\full $dll
```

- Write decompiled output to a **scratch/temp folder, never into this repo**. Don't commit decompiled game code.
- Prefer grepping a full decompile to find who reads/writes a field (equivalent of dnSpy's *Analyze → Read By / Assigned By*).

## Building

- The project targets **.NET Framework 3.5**. `dotnet build` fails (no 3.5 reference assemblies); build with Visual Studio's MSBuild:
  ```powershell
  & '%MSBUILD_ROOT%\MSBuild.exe' `
    ModAdvancedGameChanges\ModAdvancedGameChanges\ModAdvancedGameChangesLibrary\ModAdvancedGameChangesLibrary.csproj /p:Configuration=Debug /v:m
  ```
- To only verify compilation without touching `bin\`, add `/p:OutputPath=<scratch>\build\ /p:IntermediateOutputPath=<scratch>\build\obj\`.
- There is no post-build copy. Deploying (copying the DLL and `Data\` into the addon folder) and running the game is done by the user; don't deploy unless asked.

## Coding conventions

- One static class per patched game type: `[HarmonyPatch(typeof(X))] public static class XPatch`, methods named `<Method>Prefix` / `<Method>Postfix` / `<Method>Transpiler`.
- Every patch starts with `if (!ViewSettingsPatch.m_enabled) return true;` (or `return;`) so the *[AGC] Enable mod changes* option disables everything.
- Logging: use the mod's `ModAdvancedGameChanges.Debug` (not `UnityEngine.Debug` directly): `Debug.Log(MethodBase.GetCurrentMethod(), msg)`; `Debug.LogDebug(...)` only prints when the *[AGC] Debug output* option is on. Log lines start with `AGC:`.
- Look up database entries through constants: `Database.Instance.GetEntry<GameDBDepartment>(Constants.Departments.Mod.TrainingDepartment)`.
- Private fields: `PrivateFieldAccessHelper<TClass, TField>("m_field", __instance)`, or Harmony's `___m_field` parameter injection.
- Transpilers: use `CodeMatcher` with `ThrowIfInvalid(...)` so a game update fails loudly instead of patching the wrong IL.
- Most mod features require the **Hospital Services DLC**.

## Gotchas

Lessons learned while patching the game are kept in memory (local only, ignored by git). See `CLAUDE.local.md` for instructions. Read the lessons before patching UI or department logic, and add new findings according to those instructions, not here.
