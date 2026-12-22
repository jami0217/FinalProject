# gym 的腳底遮擋排序

這次修改只在 `Assets/Scenes/gym.unity` 的既有 `GymAnxietyCore` 增加 `GymDepthSortingSetup`；原物件、位置、碰撞、互動、NPC 搭話、地板及 UI 設定保留。共享 `Gym Room.prefab`、角色動畫 Prefab、Sprite 匯入 Pivot、相機與 Renderer2D 設定都沒有改寫。

## 原因及修正

- 玩家包含停用的根 Sprite（character 層）、`PlayerVisual/Artwork`（Default / Order 10）以及真正播放角色動畫的 `visual`（playarea / Order 0）。`visual` 的 local Y 是 3.12，不能用玩家根物件位置或下方的 Artwork 方塊當腳底。
- `NPCWander2D.UpdateAnimatedVisual` 每次切換方向／走路 Prefab，會把動畫 Sprite 設為 playarea / Order 0；舊佔位 Sprite 則原本用 Default / Order 5。這些固定排序不會比較腳底。
- 房間器材美術多在 playarea / Order 0；許多 Scene Override 雖然把 Sprite Sort Point 改成 Pivot，但素材 Pivot 仍置中。原本沒有 Sorting Group，Renderer2D 的透明排序模式也是 Default，只有 Y 軸欄位數值不足以保證 Y 排序。

現在以既有 playarea 層進行整組排序。`GymDepthSort2D` 在玩家根、每位 NPC 根、房間內各個獨立器材／擺設根加入 `SortingGroup`，同一組內的 Sprite 保留原本的相對層級，不會和別人的頭或身體交錯。

排序值為 `Round(-groundY × 100)`，每幀 LateUpdate 更新。玩家的 groundY 明確取既有 `visual` Sprite 的可見下緣；NPC 與器材取該組啟用中 Sprite 的下緣，忽略停用、隱藏及透明佔位 Sprite。可以在 `GymDepthSort2D.Ground Anchor` 指定更精確的腳底／落地點。NPC 改變動畫 Prefab 時會重新收集 Sprite，移動、轉向、從側邊經過都使用同一排序規則。

房間中 floor 層的地板／墊子不加入排序；世界空間 NPC 標記與 Overlay UI 的既有排序保留。額外包含房間 Prefab 外的 `leg press machine`。設定只存在 gym，其他場景不會自動套用。

## 回到 Unity

1. 停止 Play，等待腳本編譯。若跳出場景被外部修改提示，按 **Reload**；有尚未儲存的場景編輯時先另存副本。
2. 開啟 `Assets/Scenes/gym.unity`，從 gym 開始 Play。`GymAnxietyCore` 的新設定已指向原玩家、`visual` 和原 `Gym Room`，不必執行任何重建工具。
3. 先測左下方的**跑步機**，互動目標約在世界座標 `(-8.89, -4.27)`。讓玩家圖像從上方、下方、左側及右側繞過；比較玩家腳底和器材美術下緣，玩家在下方應整組顯示在前，在上方應被器材遮住，側邊繞行時應自然切換。進入互動區確認仍有跑步機 E 提示，按 E 能進原小遊戲並返回。
4. 完成任一器材後回到 gym（1/5 即可），走近原 **Alex**（通常在 NPC 活動區右側，出生點隨機）。在他走動時從上、下、左、右繞行；腳底較低者應顯示在前。等他主動邀請，按 E 確認仍可正常對話、返回，且 4 秒冷卻與三人輪替保留。
5. Play 中選取玩家、NPC 或器材，可以在 SortingGroup 查看動態 Order：Y 降低時 Order 應增加。玩家或 NPC 的所有 Sprite 應在同一個根 SortingGroup 下；地板和 Canvas 不應取得新排序元件。

## 檢查與限制

已通過 Runtime、Editor、Player 腳本編譯及 Scene fileID／引用檢查。原 334 筆場景物件資料保留，只在 Core 的元件清單增加初始化器，另增加該元件及指向既有房間根的 stripped 引用；沒有衝突標記。搭話、器材互動、NPC 移動程式及碰撞資料與修改前相同。

另以 Unity API 替身執行實際 `GymDepthSort2D.cs`，17 項檢查通過，包含玩家 visual 腳底偏移、多張 Sprite 共用落地點、上／下及左右移動、NPC 走動與切換 Prefab、隱藏佔位圖、明確落地錨點及排序值範圍。這些是排序邏輯檢查，不代表已完成 Unity 畫面或物理測試。

本次嘗試在隔離副本啟動 Unity 6000.0.43f1 的有畫面及無畫面模式，都被授權服務以 `No valid Unity Editor license found` 阻擋。因此尚未實際驗證畫面遮擋、E 互動或穿透，請依上述跑步機與 Alex 路線驗收。

碰撞的靜態線索：`leg press machine` 位於 `(-6.48, -2.86)`，本身只有 Transform 和 SpriteRenderer，沒有自己的 Collider2D；場景另有合併在 `Gym Room/Walls_Collider` 的器材／牆體碰撞。若實測這台可以直接穿過，可先檢查該位置是否被合併 Collider 覆蓋，本次未改碰撞。
