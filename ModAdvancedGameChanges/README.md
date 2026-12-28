# Advanced game changes
This repository contains mod files for [Advanced game changes]() mod from [Project Hospital](https://store.steampowered.com/app/868360/Project_Hospital/) game.

- Data - contains mod static data (assets, database files)
- docs - contains documentation of mod features and tweakables
- ModAdvancedGameChanges - contains Visual Studio 2026 solution with sources and dependencies

# Requirements
The mod requires [**Hospital Services DLC**](https://store.steampowered.com/app/1282550/Project_Hospital__Hospital_Services/) to work.
Without the DLC, all mod changes are disabled.

# Installation
Copy following files and folders to `ProjectHospital_Data\StreamingAssets\Addons\ModAdvancedGameChanges` folder in the game folder:
- `ModAdvancedGameChanges.dll` and `0Harmony.dll` (build output)
- `Assets` and `Database` folders (from `Data` folder)

# Changes in mod
- completely changed flows of [doctors](docs/tweakables-doctors.md), [nurses](docs/tweakables-nurses.md), [lab specialists](docs/tweakables-lab-specialists.md), [janitors](docs/tweakables-janitors.md), [patients](docs/tweakables-patients.md), visitors and pedestrians
- implemented [non-linear skill leveling](docs/non-linear-skill-leveling.md) and [non-linear employee leveling](docs/non-linear-employee-leveling.md)
- implemented *Training department*, where employees can get higher skill or employee level without training costs (wages are still paid), see [Training](docs/tweakables-miscellaneous.md#training) and [Trainee exam](docs/trainee-exam.md)
- allowed pedestrians to go to pharmacy to buy drugs, see [pharmacy behavior](docs/pharmacy-behavior.md)
- changed [action time calculation](docs/action-time-calculation.md)
- changed [needs fulfilling](docs/needs-fulfilling.md)

# Options
There are several mod options that can be controlled directly from game options.
Some options require restart of game after changing (in game they are marked as *(requires restart)*).

| Option | Restart required | Default | Description |
| -- | -- | -- | -- |
| [AGC] Debug output | no | off | Enables or disables verbose output of mod to game log file (`output_log.txt`, lines starting with `AGC:`). |
| [AGC] Enable mod changes | yes | on | Enables or disables **ALL changes** introduced by mod. It is useful when player wants to play game without mod modifications. In such case it is not needed to uninstall mod. When turned off, the *Training department* is not available. |
| [AGC] Non-linear leveling | no | on | Enables or disables both non-linear skill leveling and non-linear employee leveling (one option controls both). When turned off, the vanilla skill and employee leveling is used. See more at [Non-linear skill leveling](docs/non-linear-skill-leveling.md) and [Non-linear employee leveling](docs/non-linear-employee-leveling.md). |
| [AGC] Enable pedestrians go to pharmacy | no | on | Enables or disables pedestrians to go to pharmacy to buy medicine. See more at [Pedestrians going to pharmacy](docs/pharmacy-behavior.md#pedestrians). |
| [AGC] Force employee lowest hire level | no | on | Forces hiring of all employees with lowest level. |
| [AGC] Biochemistry lab employee | yes | on | Changes the lab qualification of *Medical laboratories* department and its rooms requiring *Science education* to *Biochemistry* specialization, so lab specialists in the department must have *Biochemistry* specialization. See more at [Lab specialists' tweakables](docs/tweakables-lab-specialists.md). |
| [AGC] Limit clinic employees level | yes | on | Employees (doctors, nurses, lab specialists, janitors) working in clinic (janitors in all departments) do not get over the level specified by `AGC_TWEAKABLE_ALLOWED_CLINIC_EMPLOYEES_LEVEL` tweakable, and differential diagnosis is not available for clinic patients, see [Clinic employees level limit](docs/non-linear-employee-leveling.md#clinic-employees-level-limit). |
| [AGC] Keep lights on in public areas | no | on | Corridors, waiting rooms and receptions are lit during the whole night shift, and in rain when *[AGC] Room lights in rain* is turned on, also when nobody is in them (vanilla lights a room only while somebody is in it). Closed departments are excluded. |
| [AGC] Room lights in rain | no | on | Room lights are used in day while it is raining, also when *[AGC] No room lights in day* is turned on. |
| [AGC] No room lights in day | no | on | In daylight (7:00 - 19:00) no room is lit because of somebody in it, so the lights do not blink when people come and leave. Lamps, screens and other objects keep their light. For rain see *[AGC] Room lights in rain*. |
| [AGC] Patients arrive by staff shifts | no | on | Walk-in patients come mostly at the start of day and night shift, the rest is evenly spaced through the shifts. When turned off, the vanilla arrival times are used. The change takes effect when patients for the next day are generated (at midnight). See more at [Arrival of patients](docs/tweakables-patients.md#arrival-of-patients). |
| [AGC] Patients go through emergency | yes | on | Enables or disables that all patients must go through emergency department. If turned off, some patients can go directly to specialized clinic offices. If turned on, specialized departments have no reception and no waiting room, their patients wait in *Emergency* and their free doctors can take suitable patients of *Emergency*. See more at [Patients go through emergency](docs/tweakables-patients.md#patients-go-through-emergency). |
| [AGC] Realistic laboratory tests | yes | on | Enables or disables realistic laboratory tests in *Medical laboratories* department: changed durations and blocking of lab test steps. See [Realistic laboratory tests](docs/tweakables-lab-specialists.md#realistic-laboratory-tests). |
| [AGC] Night shift staff lunch | no | on | Enables or disables lunch for night staff shift. |
| [AGC] Same length for staff shifts | yes | on | Enables or disables same length for day and night shift. |

# Tweakables
The mod behavior can be further adjusted by many tweakable values, see [Tweakables](docs/tweakables.md).

# Development
The **Advanced game changes** mod is developed in Visual Studio 2026 Community, the project needs *.NET Framework 3.5* to be installed. The .NET Framework 3.5 can be added in *Control Panel* / *Programs and Features* / *Turn Windows features on or off*. When installing Visual Studio 2026 Community, add *.NET Framework 3.5 development tools* component.

The project targets .NET Framework 3.5, so `dotnet build` does not work. Build the solution in Visual Studio or with Visual Studio's `MSBuild.exe`:
```
MSBuild.exe ModAdvancedGameChanges\ModAdvancedGameChangesLibrary\ModAdvancedGameChangesLibrary.csproj /p:Configuration=Debug
```
There is no post-build copy, the build output and `Data` folder have to be copied to game manually, see [Installation](#installation).
