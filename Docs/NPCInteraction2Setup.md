# NPC 互動系統 2.0：Inspector 與驗收

> 後續正式對話已改為獨立 DialogueScene，邀請與 FSM 保留。目前設定／驗收請先看 [視覺小說對話說明](VisualNovelDialogueSceneSetup.md)。以下保留原階段紀錄。

> 焦慮第二階段請讀 [反思、漸降與器材回饋](AnxietyPhase2Setup.md)。友善完成已改成先反思，再逐漸降低焦慮。

> Inspector 出現 None 或要永久接線時，先讀 [NPC 頭頂 UI 引用與安全初始化](NPCUIReferencesSetup.md)，使用重用既有物件的 Editor 工具。

沿用現有 `gym.unity`、`GymAnxietyCore`、Spawner、頭頂氣泡、焦慮與五項健身進度系統。既有 Scene、Prefab、玩家移動與小遊戲保留。

修改前快照：`Backups/NPCInteraction2-20261202-015055/`，含 144 個既有檔案及 `sha256-before.json`。開始時 `gym.unity` 與 Noto SDF 字型已有工作區修改，備份保留當時的版本，沒有覆蓋成 Git 舊版。

## 直接使用

1. 等待 Unity 編譯，開啟原 `Assets/Scenes/gym.unity`，按 Play。
2. 沿用原 `GymAnxietyCore`、Canvas、Player 與 Spawner，不需重建。只有完全沒有 Core 的場景才使用 `Tools > Gym > Create Anxiety Core System`。
3. 預設從原 NPC 挑兩位老手，沿用原左／中／右分區與出生間距。開局只漫遊；玩家必須先完成任一項器材訓練，NPC 才開放搭話。
4. 完成第一項器材並返回健身房後，玩家靠近：NPC 停頓、頭頂顯示 **!**，出現有冷卻的玩家內心話，焦慮增加，然後接近。
5. NPC 停下後，先顯示驚嘆號與「想和你搭話」選項，**E 搭話、Q 婉拒**。按 E 接受後才出現頭頂姓名、友善台詞與對話框；婉拒或直接走開不開啟對話。
6. 正式對話中，E 翻頁／最後一頁完成；Q 或 Esc 取消離開。完成後先播放玩家反思，讀完再漸降焦慮；翻頁、婉拒、取消不觸發反思減免。

舊 Scene 的 F／G 配對自動遷移成 E／Q，無需修改 Scene YAML。其他自訂鍵保留。本文件取代舊說明中的 F／G 與 Esc 完成對話規則。

## FSM 與去重

`Wandering → Detected → Approaching → Waiting → Talking → Leaving → Cooldown → Wandering`

- **Wandering**：使用原 `NPCWander2D` 活動中心與分區。需符合進度、感知、視線及全域名額才能發現玩家。
- **Detected**：停頓 0.65 秒、顯示驚嘆號。首次發現的內心話可低於焦慮門檻顯示，後續仍遵守門檻與全域／同 NPC 冷卻。
- **Approaching**：接近安全距離。碰撞探測避開牆、NPC、玩家及器材；失去視線、追太遠或超時就離開。
- **Waiting**：只顯示「想搭話」提示、驚嘆號與 E／Q 選項，不顯示友善台詞或對話框；走開、婉拒或等待超時即離開。
- **Talking**：玩家按 E 接受後才選取台詞、顯示姓名與對話框。固定說話者，暫停玩家移動、NPC 與焦慮計時；長句換行／分頁。
- **Leaving**：返回原活動中心，回程仍佔用接近名額，避免多位老手集中追來。
- **Cooldown**：恢復巡邏、冷卻 15 秒；同 NPC 預設還需拉開至 `Detection Radius + 0.5` 之外，再次進入才能觸發。

玩家不交談也可完成所有訓練；聊天不會增加器材完成數。

## Inspector 設定

### GymAnxietyCore → GymGameBridge

| 欄位 | 建議／作用 |
| --- | --- |
| Player / UI | 沿用原引用；留空時找原 Player／同根 Canvas。 |
| Veteran Count | 2；只控制自動挑選數，手動配置老手仍保留。 |
| Veteran Candidates | 可留空，跨地圖挑選原 NPC；指定時使用這些角色。 |
| Automatic Veteran Settings | 自動老手的 FSM 設定，見下表。 |
| Automatic Veteran Speed | 0.8。 |
| Automatic Veteran Minimum Completed Stations | 預設 1，完成第一項訓練後才接近；原 Scene 的 0 也會視為 1，不需重新建立 NPC 或修改 Scene。 |
| Encounter Quiet Seconds | 6，前一位回程完成或停用後，到下一位接近的間隔。 |
| Freeze Veterans / Anxiety During Minigames | 開啟。小遊戲期間不新增接近事件。 |

### GymVeteranNPC → Settings（或 Automatic Veteran Settings）

| 欄位 | 預設 |
| --- | --- |
| Detection Radius / Stop Distance | 4 / 1.25 |
| Chase Limit / Home Leash | 6 / 6 |
| Notice Duration | 0.65 秒 |
| Approach / Waiting / Return Timeout | 各 8 秒 |
| Cooldown | 15 秒 |
| Require Player Exit Before Repeat | 開啟，避免站在原地反覆搭話。 |

每位固定 NPC 另可設定：

- **Display Name**：自訂姓名；留原預設時自動命名「健身老手 A／B」。
- **Friendly Dialogue Lines**：個人台詞，優先於共用句庫；支援 `{completed}`、`{total}` 替換目前進度。
- **Dialogue Anchor / Dialogue Offset**：預設 Sprite 上緣加 `(0, 0.25, 0)`，不同角色可指定 HeadAnchor。
- **Minimum Completed Stations**：該角色開始接近所需的完成數，預設且至少為 1；固定／自動 NPC 都遵守。可提高至 2 或以上以延後特定角色。
- **Require Line Of Sight**：開啟，牆面阻擋發現與搭話。
- **Walkable Area / Obstacle Layers**：與原 `NPCWander2D` 共用。地板範圍為 Trigger，牆為實體 Collider；Obstacle Layers 包含牆所在 Layer。

Play Inspector 額外顯示 FSM 狀態、玩家距離、可回應／焦慮來源，並提供「模擬婉拒／離開」按鈕。Play 修改不會永久保存。調整自動老手 FSM 時，先停止 Play、改 Bridge 再重開。

### NPCDialogueController、UI、焦慮

- **Talk Key / Ignore Key**：E / Q。Friendly Lines 為初始共用台詞；完成至少一項後優先用 **Progress Lines**。個人台詞仍優先。
- 原 `GymCoreUI` 的 Dialogue Panel、Friendly Text、Close Button、Choice Panel／Text、Talk／Ignore Button 引用不變。事件由 Bind 註冊，不要再手動重複加 On Click。
- `NPCOverheadDialogueView` 自動接原 Canvas；Maximum Width 380、Maximum Lines 4、Body Font Size 22。Show Speaker Marker 現控制驚嘆號。
- 僅一份頭頂氣泡與驚嘆號，避開 HUD、選項、器材提示、內心話；超長內容分頁，鏡頭外隱藏。沒有可讀空間時隱藏氣泡，仍保留固定對話控制。
- `GymInnerThoughts`：焦慮門檻 30、全域冷卻 6 秒、同 NPC 冷卻 10 秒；正式對話／小遊戲期間收起。
- 焦慮初始 20、靠近 +8/秒、離開 -3/秒；友善完成改由 Reflection Settings 控制，先反思再依序漸降 25／20／10，來源不疊加。
- E 優先順序：等待中的 NPC → 正式對話 → 器材。完成／婉拒的當幀仍消耗互動鍵，下一幀恢復器材提示。NPC 尚在發現／接近時，E 仍可訓練。

## Game View 驗收

1. **原功能／開局**：從原 gym 按 Play，0/5 時即使貼近老手也只漫遊、不搭話；確認移動、器材 E 提示、深蹲與跑步機正常。
2. **FSM**：完成任一項器材並返回健身房後，選 Play 中老手並靠近，觀察 Wandering → Detected（!／內心話）→ Approaching → Waiting；此時只顯示搭話邀請，按 E 後才出現姓名、友善句子與對話框。按 Q 不應出現對話框。
3. **E 搶鍵**：在器材旁等 NPC 停下，E 只開對話；再 E 完成，當幀不開器材。下一次 E 才能訓練。Q 婉拒亦同。
4. **去重**：連按 E／關閉按鈕，只計一次有效交流與反思漸降；Q／Esc 不觸發減免。站著超過冷卻時間，同 NPC 不應重複；離開感知範圍再回來可重開。
5. **分流**：兩位同在感知範圍，只一位發現／接近。婉拒後等其返回，再隔至少 6 秒才開放下一位；其他 NPC 保留巡邏。
6. **牆與超時**：牆後不觸發；阻擋接近／回程，8 秒後應退出狀態，不能永久佔用名額。
7. **進度**：預設完成第一項後開放；只進入小遊戲就退出不算完成。特定 NPC 設 2，應等到 2/5 才接近。重新開始回到 0/5 後再次鎖定搭話。
8. **文字**：1280×720、1920×1080、800×600，測長姓名、長中文、畫面四邊、HUD／內心話並存，確認避讓與分頁。
9. **中斷**：對話中停用／刪除 NPC，應取消並恢復玩家；重新啟用能重新註冊。小遊戲／暫停期間不新增對話。
10. **重開**：保留原通關；重新開始清除名額、冷卻、內心話與進度。確認 Console 無新增錯誤。

## 自動檢查

在專案根目錄執行；預設 Unity 6000.0.43f1，各編譯／模型腳本可帶 Unity `Contents` 路徑：

```sh
python3 Tests/run_gym_core_tests.py
python3 Tests/run_npc_dialogue_tests.py
python3 Tests/run_overthinking_tests.py
python3 Tests/run_squat_tests.py
python3 Tests/run_anxiety_update_tests.py
python3 Tests/verify_chinese_font.py
python3 Tests/compile_unity_scripts.py
```

模型測試涵蓋發現停頓、暫停、超時、重複婉拒、回程名額、全域間隔、離開重進、E 當幀消耗、進度、焦慮、原深蹲與分區；幾何測試涵蓋驚嘆號／內心話／選項的避讓。核心另涵蓋首項訓練解鎖、原 0 門檻保護及重開後鎖定，斷言數以各次測試輸出為準。

編譯檢查使用 `.csproj` 的 Unity DLL，分別編譯 Runtime、Editor、移除 `UNITY_EDITOR` 的 Runtime，輸出只寫暫存目錄；三者均通過。CS0649／CS0169 為 Inspector 欄位／原範例警告。此檢查不等於完整 Player Build。

**尚未實際操作 Unity Game View**。移動使用原碰撞探測與超時退出，沒有加入完整繞障尋路，請實測場景的可通行路線。

## 修改範圍

修改既有 `GymCoreModels`、`GymVeteranNPC`、`GymGameBridge`、`NPCDialogueController`、`NPCOverheadDialogueView`、`GymInnerThoughts`、`GymCoreFactory`、`PlayerGymInteractor`、`GymCoreMenu`；擴充模型／幾何測試，新增本文件與編譯檢查腳本。

未改寫 `.unity`／`.prefab`、玩家移動、小遊戲規則、焦慮數值／震動程式、字型或 ProjectSettings。保留原 `.meta` GUID；`PlayerGymInteractor` 只新增互動閘門，原 E 器材入口沿用。
