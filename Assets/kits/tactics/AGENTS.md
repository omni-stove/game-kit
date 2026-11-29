In the tactics kit, put the rules, the board, the units, the AI and the turn flow in `Tactics.Core` (`Scripts/Core`), which references only `GameKit.Core`, has no engine references and also builds with dotnet (`dotnet/Tactics.Core.Tests`). Put what needs Unity (the bootstrap, the stage, the looks, the sounds, the input actions) in `Tactics.Runtime` (`Scripts/Runtime`), and the scene builder in `Tactics.Editor` (`Scripts/Editor`).

Put the tuning JSON the kit ships in `Resources/Tactics/`, as a copy of the `Default*` values in `Tactics.Core`, and keep the two equal. A game or a sample puts its own JSON in another folder under its own `Resources/` (the Demo sample uses `Resources/TacticsDemo/`), never in a `Tactics` folder, and hands it to the scene builder as `TacticsDataFiles`.

Genre-neutral types live in the core kit (`Assets/kits/core`) under the `GameKit.Core`, `GameKit.World`, `GameKit.Navigation`, `GameKit.Net` and `GameKit.Runtime` namespaces, not under `Tactics.*`; look a type up there before adding it to the tactics kit.

The game flow (`Tactics.Core` and `Tactics.Runtime`) holds no display text and no UI types: it hands out ids and name keys (`nameKey`), raises events on `TacticsGame` and `TacticsCommander`, builds log lines in `TacticsLog`, and leaves the text and the UI to the game through `GameStarted`.
