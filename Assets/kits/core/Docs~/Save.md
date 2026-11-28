# Save

セーブの保存先の口と、手元のファイルへのセーブ・クラウドセーブとの同期。クラウドセーブの値と判定は [Services](Services.md)、セーブの JSON は [Json](Json.md) にある。

- アセンブリと名前空間: `GameKit.Core` と `GameKit.Runtime`
- ソース: `Scripts/Core` の直下 (`ISaveStorage`)、`Scripts/Runtime`
- 境界のテスト: `Tests/EditMode/Core/GameKitBoundaryTests.Save.cs`・`Tests/EditMode/Runtime/GameKitRuntimeBoundaryTests.Save.cs`

## `GameKit.Core`

| まとまり | 型 |
| --- | --- |
| セーブの保存先の口 | `ISaveStorage` |

## `GameKit.Runtime`

| まとまり | 型 |
| --- | --- |
| 手元のファイルへのセーブ | `FileSaveStorage` |
| クラウドセーブとの同期 | `CloudSaveSync`・`ICloudSaveBackend` |
