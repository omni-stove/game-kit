# Input

入力機器と操作の値、キーの割り当て直し、ゲームパッドの配置、押し続けの切り替え。Unity の Input System の上の部分は `GameKit.Runtime` が持つ。

- アセンブリと名前空間: `GameKit.Core` と `GameKit.Runtime`
- ソース: `Scripts/Core/Input`、`Scripts/Core` の直下 (`InputDeviceKind`・`ControlValue`・`ControlValueRange`)、`Scripts/Runtime`
- 境界のテスト: `Tests/EditMode/Core/GameKitBoundaryTests.Input.cs`・`Tests/EditMode/Core/GenreNeutralTypesTests.Input.cs`・`Tests/EditMode/Runtime/GameKitRuntimeBoundaryTests.Input.cs`

## `GameKit.Core`

| まとまり | 型 |
| --- | --- |
| 入力機器と操作の値 | `InputDeviceKind`・`ControlValue`・`ControlValueRange` |
| キーの割り当て直しの値 | `RebindSlot`・`RebindResult`・`BindingConflict` |
| ゲームパッドの配置 | `GamepadLayout`・`GamepadLayoutBinding`・`GamepadLayoutJson`・`GamepadLayoutLog`・`GamepadLayoutSpec`・`GamepadSwap`・`GamepadSwapPair` |
| 押し続けの切り替え | `HoldMode`・`HoldToggleState` |
| 向きのキー | `DirectionalKeys` |

## `GameKit.Runtime`

| まとまり | 型 |
| --- | --- |
| 保存したキーの割り当ての読み書きと起動時の適用 | `InputBindingOverridesStore`・`AppliedInputBindings` |
| 押しっぱなしの判定 | `HeldInput` |
| 入力機器の見分け | `InputDeviceKinds` |
