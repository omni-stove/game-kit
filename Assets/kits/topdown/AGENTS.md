In the top-down kit, put the game flow (specs, their JSON readers, the arena, the player, enemies and their behavior-tree keys, the mode session and its log lines) in `TopDown.Core`, which stays engine-free (`noEngineReferences`) and builds with dotnet. Put only the Unity side (the bootstrap, input, the stage, looks, sounds and the Resources paths) in `TopDown.Runtime`, and the scene builder in `TopDown.Editor`.

Put tuning, enemy kinds, behavior trees, room order and input actions as JSON in `Resources/TopDown`, keep each default in code (`Default*`) with the JSON as its copy, and read the configured value. A game's own JSON goes in another Resources folder and reaches the bootstrap through `TopDownFiles`, as the Demo sample (`Samples~/Demo`) does; never under `Resources/TopDown`.

Genre-neutral types live in the core kit (`Assets/kits/core`) under the `GameKit.Core`, `GameKit.World`, `GameKit.Navigation`, `GameKit.Net` and `GameKit.Runtime` namespaces, not under `TopDown.*`; look a type up there before adding it to this kit.

The game flow (`TopDown.Core`, `TopDown.Runtime`) holds no display text and no UI types: it hands out keys (`nameKey`, `visualId`) and events, and a game builds its own UI from them.
