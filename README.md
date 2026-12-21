# Memorial Mod for Casualties Unknown

This mod adds a button to the main screen to view the result of all previous runs. It hooks into the end of run code and pull out as much info about the character as possible before adding it to a JSON file.
It also takes an accompanying tiny screenshot of the player character during the run end screen.

The saved data is written to a json file created under `*user_appdata*/LocalLow/Orsoniks/CasualtiesUnknown/memorial.json`.
The screenshots are written to a folder `*user_appdata*/LocalLow/Orsoniks/CasualtiesUnknown/memorial_screenshots`

The in-game menu then loads these files and displays them and the data they contain. It also allows nicknaming character entries in the menu.

## Mod Requirements
- The full Casualties Unknow game
- BepInEx installed via mod manager or otherwise.
- The CUCoreLib `v1.0.7.2` plugin installed in the BepInEx plugins folder.

## Build Requirements
The mod is built using the CUCoreLib starter template here: https://github.com/jimmyking9999999/CCLScavTemplate
The requirements are essentially the same.
