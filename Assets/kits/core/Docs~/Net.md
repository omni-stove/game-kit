# Net

試合の通信の口と UDP の実装、メッセージの口と読み書き。UDP は LiteNetLib を使うので、`Assets/Plugins/LiteNetLib` を入れる。

- アセンブリと名前空間: `GameKit.Net`
- ソース: `Scripts/Net`
- 境界のテスト: `Tests/EditMode/Core/GameKitBoundaryTests.Net.cs`

| まとまり | 型 |
| --- | --- |
| 試合の通信の口と UDP の実装 | `IMatchTransport`・`UdpMatchTransport`・`UdpTransportOptions`・`TransportEvent` |
| メッセージの口と読み書き | `IMessage`・`MessageReader`・`MessageWriter` |
