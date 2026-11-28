# Items

持ち物のマス・重さ・山と、手に持つ物の山、ドロップと保管庫。武器・弾薬などの中身はジャンルのキットが `IItemPart` の部品として足す。

- アセンブリと名前空間: `GameKit.Core`
- ソース: `Scripts/Core/Items`
- 境界のテスト: `Tests/EditMode/Core/GenreNeutralTypesTests.Items.cs`

| まとまり | 型 |
| --- | --- |
| 持ち物 | `Inventory`・`InventoryRule`・`InventoryEntry`・`InventoryMoveResult` |
| 物の定義と部品 | `ItemCatalog`・`ItemSpec`・`IItemPart`・`IHeldItemPart`・`ItemCount` |
| ドロップ | `LootRoll`・`LootSpec`・`LootJson`・`LootLog` |
| 保管庫 | `StashSpec`・`StashJson`・`StashLog`・`StashSave` |
