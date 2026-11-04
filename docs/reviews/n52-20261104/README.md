# N-52 骑狮子的缝（2026-11-05）

只在编辑模式下量和拍，用烘焙后的蒙皮，真实骑乘姿势，真实座位。**没有进 Play，也没有试玩。** 脚本见 [ride_measure.cs](ride_measure.cs)，原始输出见 [before_measure.txt](before_measure.txt)、[seat_measure.txt](seat_measure.txt)、[dor_measure.txt](dor_measure.txt)。

## 原因

座位太高：胯骨离狮子背约 40 cm。腿水平悬在空中，下面是空的。

## 改了什么

只改座位高度（`Ch4Director.RideSeat`），骑乘姿势 `A_RideLion` 不变。试过三组更收拢的腿，腿反而更多地穿进狮子身体，所以不改。

| 骑手 | 胯骨离背：修前 → 修后 | 腿到狮子身侧的中位距离：修前 → 修后 | 序列图 |
|---|---|---|---|
| 铁皮人 | 约 40 cm → 13.8 cm | 8.2 → 11.8 cm | [dor_H70_TinWoodman.png](dor_H70_TinWoodman.png) |
| 稻草人 | 约 41 cm → 12.2 cm | 14.8 → 10.9 cm | [seat_D_Scarecrow.png](seat_D_Scarecrow.png)（腿略收的对照） |
| 多萝西 | 约 43 cm → 22.2 cm | 26.3 → 2.3 cm | [dor_H70_Dorothy.png](dor_H70_Dorothy.png) |

修后的铁皮人和稻草人都按图看过，胯部落在背上。**“腿到身侧”的距离铁皮人反而变大：腿张开后，小腿离身侧更远，而大腿已贴在背上。** 这个数只算腿外侧的顶点，混了膝盖和小腿，不等于缝的大小。

## 没做好的

- **多萝西大腿根有切面。** 大腿从裙子两侧伸出，根部能看到模型的切口和一小块深色面（图 [dor_H70_Dorothy.png](dor_H70_Dorothy.png) 中、右两格）。修前就有。Tripo 的腿在裙子里被截短，要改模型或裙子权重，已写进早上问题。按“三次无改善就停”，我停在这里。
- **多萝西不能再低。** 按铁皮人那样降到 12 cm 左右，裙子会穿过狮子从侧面露出来，腿也埋进身体（[seat_D_Dorothy.png](seat_D_Dorothy.png)）。
- **裙子和狮子背有穿插，看不到。** “穿模”只按画面判断：蒙皮和狮子身体在腰胯处本来就重叠，数字里的“inside”占比不能当穿模率。
- **只量了 Idle 的狮子。** 跑动和起跳时他的背会动，没量。
