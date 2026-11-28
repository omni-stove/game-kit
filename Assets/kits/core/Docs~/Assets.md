# Assets

ゲームが差し替える見た目と音の参照と、カタログ (見た目と音をまとめた ScriptableObject) の読み込み。キットは参照が空のときだけ仮の形をコードで作る。

- アセンブリと名前空間: `GameKit.Runtime`
- ソース: `Scripts/Runtime`
- 境界のテスト: `Tests/EditMode/Runtime/GameKitRuntimeBoundaryTests.Assets.cs`

## `GameKit.Runtime`

| まとまり | 型 |
| --- | --- |
| 空なら仮の物で埋める参照 | `AssetOverride<T>` |
| カタログの読み込みと置き場所の決まり | `CatalogLoader`・`CatalogResourcePath` |

## 使い方

### 差し替えられる参照

`AssetOverride<T>` (`T` は `UnityEngine.Object`) は、プレハブや音の参照を包み、空のときの扱いを 1 つにそろえる。破棄されたアセットや参照切れも空とみなす。

| メンバー | 中身 |
| --- | --- |
| `Asset` | 入っている参照。空なら本当の `null` を返すので `??` が使える |
| `IsSet` | 参照が入っているか |
| `Resolve(Func<T> fallback)` | 入っていればそれを、空なら `fallback` の結果を返す |
| `Instantiate(Func<T> fallback)`・`Instantiate(Transform parent, Func<T> fallback)` | 入っていれば複製を、空なら `fallback` が作った物をそのまま返す。`fallback` は空のときにしか呼ばない |

既存のアセットが素の参照 (`GameObject _prefab` など) を保存している欄は、欄の型を替えると参照が外れる。欄はそのまま残し、読み取り専用のプロパティで包んで渡す:

```csharp
[SerializeField] private GameObject _prefab;

public AssetOverride<GameObject> PrefabOverride => new AssetOverride<GameObject>(_prefab);

var placed = PrefabOverride.Instantiate(() => CreatePlaceholder(spec));
```

新しく作る欄なら `[SerializeField] private AssetOverride<GameObject> _prefab;` と直に持ってもよい。

### カタログの読み込み

`CatalogLoader.Load<T>(Func<T> fromContent, string resourcePath)` は、ゲームの中身 (シューターなら `GameContent`) の欄を先に引き、空なら `Resources.Load<T>(resourcePath)` を読む。どちらにも無ければ `null` を返し、使う側が既定値や仮の形で続ける。`Resources` を読まずに確かめるときは、読み方を 3 つ目の引数で渡す。

`CatalogResourcePath.For(name)` はカタログの置き場所を `Presentation/<name>Catalog` に決める。フォルダーを変えるときは `For(folder, name)` を使う。名前とフォルダーは空にできず、空白・`/`・`\`・`.` を含められない。名前の末尾に `Catalog` は付けない (足される)。

```csharp
public const string CatalogName = "Water";

public static readonly string ResourcePath = CatalogResourcePath.For(CatalogName);

public static WaterCatalog Load()
{
    return CatalogLoader.Load(() => GameContent.Pick(c => c.Water), ResourcePath);
}
```
