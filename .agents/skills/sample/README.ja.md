# sample

```mermaid
flowchart TD
  list[キットとサンプルが組むシーンを<br/>渡した言葉で絞って並べる]
  list --> fit{当てはまる数は?}
  fit -- "複数" --> ask[/どのシーンか聞く/]
  ask --> read
  fit -- "なし" --> list
  fit -- "1つ" --> read[そのコード・データ・テストを読む]
  read --> reply[/"手順: 取り込む・シーンを組む・Play・<br/>押すものと出るもの"/]
```
