
This repository contains mod files for [Advanced game changes]() mod from [Project Hospital](https://store.steampowered.com/app/868360/Project_Hospital/) game.

- Data - contains mod static data (assets, database files)
- ModAdvancedGameChanges - contains Visual Studio 2026 solution with sources and dependencies

# Requirements
The mod requires [**Hospital Services DLC**](https://store.steampowered.com/app/1282550/Project_Hospital__Hospital_Services/) to work.
Without [**Hospital Services DLC**](https://store.steampowered.com/app/1282550/Project_Hospital__Hospital_Services/) will be all effects of mod disabled.

# Changes in mod
- completely changed flows of doctors, nurses, lab specialists, janitors, patients, visitors and pedestrians
- implemented [non-linear skill leveling](docs/non-linear-skill-leveling.md) and [non-linear employee leveling](docs/non-linear-employee-leveling.md)
- implemented *Training department*, where employees can get higher skill or employee level without training costs (wages are still paid)
- allowed pedestrians to go to pharmacy to buy drugs, see [pharmacy behavior](docs/pharmacy-behavior.md)
- changed [action time calculation](docs/action-time-calculation.md)
- changed [needs fulfilling](docs/needs-fulfilling.md)

# Options
The are several mod options that can be controlled directly from game options.
Some options require restart of game after changing.

| Option | Restart required| Default | Description |
| -- | -- | -- | -- |
| [AGC] Debug output | no | off | Enables or disabled verbose output of mod to game log file. |
| [AGC] Enable mod changes | yes | on | Enables or disables **ALL changes** introduced by mod. It is useful when player wants to play game without mod modifications. In such case it is not needed to uninstall mod. |
| [AGC] Non-linear skill leveling | no | on | Enables or disables both non-linear skill leveling and non-linear employee leveling (one option controls both). When turned off, the vanilla skill and employee leveling is used. See more at [Non-linear skill leveling](docs/non-linear-skill-leveling.md) and [Non-linear employee leveling](docs/non-linear-employee-leveling.md). |
| [AGC] Enable pedestrians go to pharmacy | no| on | Enables or disables pedestrians to go to pharmacy to buy medicine. See more at [Pedestrians going to pharmacy](docs/pharmacy-behavior.md#pedestrians). |
| [AGC] Force employee lowest hire level | no | on | Forces hiring of all employes with lowest level. |
| [AGC] Biochemistry lab employee | yes | on | Forces lab specialists in *Medical laboratories* department to have *Advanced biochemistry* skill. |
| [AGC] Limit clinic doctors level | no | on | Enables or disables clinic doctors from gaining more level than specified by tweakables. |
| [AGC] Patients go through emergency | no | on | Enables or disables that all patients must go through emergency department. If turned off, some patients can go directly to specialized clinic offices. |
| [AGC] Night shift staff lunch | no | on | Enables or disables lunch for night staff shift. |
| [AGC] Same length for staff shifts | yes | on | Enables or disables same length for day and night shift. |

# Tweakables
The mod behavior can be further adjusted by many tweakable values, see [Tweakables](docs/tweakables.md).

# Development
The **Advanced game changes** mod is developed in Visual Studio 2026 Community, the project needs *.NET Framework 3.5* to be installed. The .NET Framework 3.5 can be added in *Control Pannel* / *Programs and Features* / *Turn Windows features on or off*. When installing Visual Studio 2026 Community, add *NET Framework 3.5 development tools* component.