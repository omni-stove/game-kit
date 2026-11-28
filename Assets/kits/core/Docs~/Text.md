# Text

キーから文を引く表・訳す文の値・言語の一覧・キーの照合。使わなくてもよい既定の実装で、複数形や性の変化は持たない。
文の JSON をどこから読むか (Resources など) と、画面がどの表を引くかの入り口はアプリが持つ。ゲームの流れはキーと差し込む値だけを出し、表の型を参照しない。

- アセンブリと名前空間: `GameKit.Core`
- ソース: `Scripts/Core/Text`
- 境界のテスト: `Tests/EditMode/Core/GenreNeutralTypesTests.Text.cs`・`Tests/EditMode/Core/GameKitBoundaryTests.Text.cs`

| まとまり | 型 |
| --- | --- |
| キーから文を引く口 | `ITextSource` |
| 文の表 (平らな JSON の読み取り・層の重ね・`{0}` の差し込み) | `StringTable` |
| 訳す文の値 (キーと差し込む値、そのままの文) | `LocalizedText` |
| キーの照合 (表に無いキー・使われていないキー) | `TextKeyCheck` |
| 言語と言語の一覧 | `GameLanguage`・`GameLanguageEntry`・`GameLanguageList`・`GameLanguages` |
