# sample

```mermaid
flowchart TD
  list[the scenes the kits and samples build<br/>are listed, narrowed by the words given]
  list --> fit{how many fit?}
  fit -- "several" --> ask[/asks: which scene?/]
  ask --> read
  fit -- "none" --> list
  fit -- "one" --> read[its code, data and tests are read]
  read --> reply[/"steps: import, build the scene, Play,<br/>what to press and what shows"/]
```
