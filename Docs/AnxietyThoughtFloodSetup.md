# 高焦慮滿版內心話

已沿用 `gym` Scene 的 `GymAnxietyCore` → `Gym Inner Thoughts (Script)`，以及現有 `GymCoreCanvas`。不用建立或掛載另一個 Canvas、NPC 或對話管理器。此次沒有修改 Scene、NPC／器材設定、玩家控制、對話資料或音樂管理器。

## 自行填寫內容

1. 停止 Play，開啟 `Assets/Scenes/gym.unity`。
2. Hierarchy 選取 `GymAnxietyCore`，Inspector 找到 **Gym Inner Thoughts (Script)**。
3. 展開 **Thoughts**，調整清單大小，每個 Element 輸入一句內心話。可以直接覆寫目前保留的舊句子，或用 `+` 增加句子。內容完全來自這份清單。
4. 每句以短句為佳。開啟 `Auto Size Text` 時會自動換行與縮小，過長仍超出格子時顯示省略號；`<...>` 視為一般文字，不解析富文字標籤。
5. 儲存 Scene。Play 中可預覽修改，但停止 Play 後通常會還原，正式內容請在停止 Play 時編輯。

清單內的空白與重複句子會略過。若有效句子少於畫面格子數，會隨機洗牌輪替重用；若想在滿版時看到更多不同句子，可自行填寫至少 30 句。清空清單就不顯示這項效果，也不會自動補上新的預設句子。

這份 `Thoughts` 同時供原本「NPC 附近的內心話」使用。對話完成的反思內容仍由 `Gym Game Bridge` 的 `Reflection Settings` 管理，保留既有先顯示反思、再逐漸降低焦慮的流程。

## Screen Thoughts 設定

在同一個 **Gym Inner Thoughts** 展開 **Screen Thoughts**：

| 欄位 | 預設 | 功能 |
| --- | --- | --- |
| Enabled | 開啟 | 啟用高焦慮滿版文字 |
| Start Anxiety | 50 | **必須大於**此值才開始；剛超過時出現少量文字 |
| Full Anxiety | 90 | 到達此值立即補滿全部格子，90～100 保持滿版且持續換句 |
| Maximum Visible | 30 | 滿版時的文字數，程式限制最多 60 個 |
| Slow Interval | 1.2 | 剛超過門檻時的跳字間隔，單位秒 |
| Fast Interval | 0.12 | 接近滿版時的跳字間隔，單位秒 |
| Lifetime | 7 | 單句最長停留時間的基準，實際略為錯開；也會依跳字間隔提早換句 |
| Font Size | 28 | 字級，支援 1～200；是否自動縮小由下方外觀設定控制 |

## 每句外面的方框、字級與顏色

同樣選取 `GymAnxietyCore` → **Gym Inner Thoughts (Script)**：

1. **Screen Thoughts → Font Size**：調整文字大小。現在不再對每句字級套用額外的隨機倍率。
2. 展開 **Screen Thought Appearance**，調整下列欄位。每句預設都有方框，會貼合文字實際的換行與顯示範圍；沒有建立新的 Canvas 或素材。

| 欄位 | 功能 |
| --- | --- |
| Text Color | 文字顏色，包含透明度 |
| Auto Size Text | 開啟時，長句會在格子內自動縮小；關閉時使用 `Font Size` 指定的固定字級 |
| Minimum Font Size | 自動縮小時的最小字級，最多到 `Font Size` |
| Show Frame | 開啟／關閉每句外面的方框與底色 |
| Frame Color | 方框線條顏色與透明度 |
| Frame Thickness | 方框線條粗細，預設 2，設成 0 可隱藏線條並保留底色 |
| Frame Padding | X 為左右內距，Y 為上下內距。數值越大，文字四周的方框空間越大 |
| Background Color | 方框底色；Alpha 設為 0 可顯示透明底的外框 |

方框會與文字一起淡入淡出，並保留在各自格子內以避免相鄰句子重疊。若想使用更大的文字與方框，可減少 **Screen Thoughts → Maximum Visible**，讓每句分配到更大的空間。固定字級的長句超出範圍時仍會以省略號呈現。

Play 中改動字級、顏色、線條與內距可以即時預覽。要保留設定，請停止 Play 後再修改並儲存 Scene。不要修改執行時產生的 `Thought_01/Frame`／`Text`：它們會由這組 Inspector 設定自動更新。

外觀測試可先在 `Anxiety Manager` 按 **90**，將 `Text Color` 和 `Frame Color` 設成明顯不同的顏色，再調整 `Font Size`、關閉／開啟 `Auto Size Text`、改變 `Frame Thickness` 與 `Frame Padding`，確認每句外框同步更新。將 `Background Color` 的 Alpha 設為 0 可確認只剩邊框；回到 **50** 應連同方框一起隱藏。

焦慮越高，顯示目標數量越多、換句越快；焦慮固定在 51 或 90 仍會持續跳出不同句子，不必等新的 NPC 事件。下降時立即減少多餘文字，到 50 以下清空滿版效果。上方舊的 `Anxiety Threshold`／`Global Cooldown`／`Same Npc Cooldown` 仍只控制原本 NPC 附近的單則內心話，不是滿版門檻。

執行時在 `GymAnxietyCore/GymCoreCanvas` 自動建立一個 `AnxietyThoughtFlood` 文字層，重複使用文字格子，按螢幕比例分散排列；文字彼此不重疊，HUD 和 E/Q 選擇保持在上層，文字不攔截滑鼠。停止 Play 不會把此執行時物件寫回 Scene。

進入對話、反思（含降焦慮階段）、器材小遊戲、暫停及結算時會隱藏滿版文字，返回主場景正常遊玩後依當下焦慮重新顯示。此效果本身不增減焦慮、不影響器材計分或 NPC FSM。

有文字顯示時沿用既有 `GymAudioManager` 的 `heartbeats.mp3` 與 BGM 降音量方法，音檔自然播完後才重播，不會每跳一句就重新從頭播放；隱藏時釋放這個音量需求，其他對話／焦慮上升的降音量需求繼續由原管理器處理。

## Unity Play 驗證

1. 先填入幾句自己的 `Thoughts`，按 Play。
2. 找到執行時的 `GymGameManager`（可能在 `DontDestroyOnLoad` 底下），選取 **Anxiety Manager (Script)**。
3. 按 **50**：不顯示滿版文字。原本 NPC 偵測時的單則內心話仍可能出現。
4. 按 **51**：立即出現少量文字，持續輪替。這些按鈕會自動勾選「暫時固定焦慮（測試）」，方便觀察，不會立刻被環境回復蓋掉。
5. 按 **70**：稍等數秒，文字逐漸變多、換句變快。
6. 按 **90**：畫面各區域立即出現文字，保持滿版並繼續更新；聽心跳並確認 BGM 變小。
7. 由 **90 → 70 → 50**：數量應依序減少並清空。確認 BGM 會在其他降音量原因也結束後回復。
8. 再設 90，完成一項器材後讓 NPC 靠近，按 E 進入既有 `DialogueScene`：滿版文字應隱藏；NPC／玩家回覆沿用正常逐字音效；反思先顯示，再降低焦慮。返回 gym 後依降低的焦慮量顯示相應密度。
9. 開啟既有小遊戲、暫停或完成所有器材，確認滿版文字隱藏。返回一般遊玩時再恢復。結束測試可取消「暫時固定焦慮（測試）」；停止 Play 後正常測試值不會儲存到 Scene。

## 備份與程式驗證

修改前的 Scene 與原腳本備份：`Backups/AnxietyThoughtFlood-20261207-222033-Taipei/`。`sha256-before.json` 保留原資產雜湊供確認 Scene、音效及其他既有程式沒有遭此次改寫。

追加「每句方框與可調外觀」前的備份：`Backups/ThoughtFrames-20261207-223847-Taipei/`，包含當時的 Scene、文字顯示／連接腳本、Inspector 與本說明。此次也沒有改寫任何 Scene。

程式變更：`GymInnerThoughts.cs` 接入高焦慮顯示與原流程的優先順序；新增 `AnxietyThoughtFloodModel.cs` 處理密度與文字輪替、`AnxietyThoughtFloodView.cs` 處理既有 Canvas 內的文字池；`GymCoreMenu.cs` 增加 Inspector 說明及 50／51／90 測試按鈕。

可執行：

```sh
python3 Tests/run_anxiety_thought_flood_tests.py
python3 Tests/run_gym_audio_tests.py
python3 Tests/run_anxiety_phase2_tests.py
python3 Tests/run_visual_novel_tests.py
python3 Tests/compile_unity_scripts.py
```

測試涵蓋門檻、密度、持續輪替、自填內容、空清單、暫停／恢復、長時間數量上限，以及多種螢幕比例下的格子分布。編譯使用本機 Unity 參考組件。這些自動檢查不代表已在 Unity Game View 目視或實際聆聽驗收；畫面與聲音請依上方 Play 步驟確認。

本次驗證：新增功能測試 25,613 項、音效流程 107 項、反思流程 584 項、視覺小說流程 1,737 項通過；Runtime／Editor／Player 三種編譯通過。與備份雜湊比對後，38 個既有 Scene 均未改變。

額外執行舊的 `audit_gym_audio_scene.py` 時，全專案檢查因本來就存在的 `Assets/Scenes/gym origin.unity` 副本也含音樂管理器而未通過；這是「所有保存場景合計只能有一個管理器」的靜態限制，不能據此判定執行時有重複實例。該副本不在目前啟用的全域 Build Settings 內。限定目前啟用的 `gym`、`DialogueScene` 和所有 Prefab 後，音效接線檢查通過。本次保留這份副本，沒有更改原檢查工具或任何音樂設定。
