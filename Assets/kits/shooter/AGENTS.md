In the shooter kit's game flow (Core, Runtime, NetV2), publish typed state to `GameSignals` and one-off events through `CombatEvents`, and build log lines in `*Log` classes.

Genre-neutral types live in the core kit (`Assets/kits/core`) under the `GameKit.Core`, `GameKit.World`, `GameKit.Navigation`, `GameKit.Net` and `GameKit.Runtime` namespaces, not under `Shooter.*`; look a type up there before adding it to the shooter kit. Their key constants that only the shooter uses (`DamageKinds`, `PickupKinds`, `HoldActionKeys`) stay in `Shooter.Core`.

The game-flow assemblies do not reference `StringTable` or `ITextSource` (`GameKit.Core`); they hand out keys and `LocalizedText` only.

In the Demo sample's UI (`Samples~/Demo`):

- Turn `GameSignals` values and `ModeStatus.Detail` into text there (mode HUD text in a formatter registered with `ModeHudFormatters`).
- Put player-facing text in the sample's `Resources/Localization/<language>/*.json` with the same keys in every language, and read it through `GameText` / `LocalizedTexts`. `GameText` reads an `ITextSource`; `Localizer` hands it the current language's `StringTable` by default.
