# LivePosition

A Beat Saber mod that shows your live position on the ScoreSaber or BeatLeader leaderboard while you play.

Made by Hammerdinnii.

![The live leaderboard during a song](images/in-song.webp)

## Screenshots

The LivePosition page in the main menu, where you move the panel:

![The LivePosition page with the position settings](images/position-page.webp)

The example panel up close. Drag it by the white bar:

![The example panel with the white bar on its left](images/panel.webp)

## Install

| Your Beat Saber version | File |
| --- | --- |
| 1.29.1 | `LivePosition-1.29.1.dll` |
| 1.39.1, 1.40.2 to 1.40.8, 1.46.0, 1.47.0 | `LivePosition-1.39.1-1.47.0.dll` |

1. You need a modded game with **BSIPA**, **BeatSaberMarkupLanguage (BSML)** and **SiraUtil**.
2. Put the file for your version in the `Plugins` folder inside your Beat Saber folder. Only use one, and delete older LivePosition files.
3. To move the panel, click **LivePosition** in the Mods list on the left of the main menu.
4. To change how it works and looks, pick a song, then open **Mods > LivePosition** on the left panel.

By default the panel shows whichever leaderboard, ScoreSaber or BeatLeader, is selected next to the song list.

In a replay, the live row shows the player you are watching instead of you.

BeatLeader sorts ranked maps by pp, so there your place is found by pp too. It is learned from the scores on that leaderboard, so it can be a little off if you use modifiers that few others used.

The mod used to be called LiveLeaderboard. Delete `LiveLeaderboard.dll` if you still have it; its settings are taken over.

Settings are saved in `UserData/LivePosition.json`. If the panel does not show up, `Logs/_latest.log` says why.

## Build it yourself

    dotnet build src -c Release -p:BeatSaberDir="C:\path\to\Beat Saber"

BSML and SiraUtil are looked up in the `Plugins` folder of that game. The build picks the right code for its version. The file for 1.39.1 and newer is built with 1.39.1.

`dotnet run --project tests` checks the position finder. Add `-- live` to check it against the real services.
