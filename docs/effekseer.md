# Effekseer のキット

## Effekseer をキットの依存に書かない

`Assets/kits/effekseer/package.json` の `dependencies` に `org.effekseer.effekseerforunity` を書かない。Effekseer for Unity は git の URL で配られ、UPM はパッケージの `dependencies` に git の URL を書けないので、書くと Effekseer をレジストリから探して解決に失敗する。代わりに、入れるプロジェクトの `Packages/manifest.json` に版を固定して足してもらい (キットの README の「導入」の 2.)、キットの asmdef は Effekseer が入っているときだけビルドする。

## Effekseer の版を上げる

1. このリポジトリの `Packages/manifest.json` の `org.effekseer.effekseerforunity` の `#` の後ろを新しいタグにする。
2. `Assets/kits/effekseer/README.md` の「導入」の 2. の版を同じものにする。
3. `Tools > Game Kit > Effekseer Demo > Build Scene` で見本を組み直し、Play して見本が出ることを見る。
