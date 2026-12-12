# Adam 角色成長變身系統

已讀取根目錄 `GymJueNeiHao_Transformation_Codex.cmd`。功能使用現有五項健身進度：完成 0～1 項為 Stage 0、2～3 項為 Stage 1、4～5 項為 Stage 2。每一階段的正式變身只播放一次，完成第五項沿用原本通關流程。

程式與初始化工具已加入。本次保留所有 Scene 的磁碟原檔；請先執行下方工具，再拖入自己的三階段素材並儲存 Scene。沒有製作或猜選你的增肌角色素材。

## 實際專案資料流

| 項目 | 現有元件與物件 |
| --- | --- |
| 正式主場景 | `Assets/Scenes/gym.unity` |
| 玩家 | `Circle`，掛載 `Player`（`Assets/script/player.cs`）及根物件 `SpriteRenderer`；目前這個玩家沒有 Animator |
| 玩家初始化 | `GymStageBootstrap` 沿用原本的 Tag、Rigidbody2D、Collider2D 與 `PlayerGymInteractor` 初始化 |
| 五項進度 | 現有持續存在的 `GymGameManager` 上的 `GymProgressManager`；`ProgressChanged`、`RoundReset`、`AllStationsCompleted` 事件 |
| 完成入口 | `GymProgressManager.CompleteStation(id)`，同一器材重複完成回傳 false |
| gym 內器材 | `GymGameManager.CompleteActivePlaceholder()` 及真正深蹲小遊戲的完成回呼 |
| 獨立跑步機 | `TreadmillGame` 的成功分支現在也呼叫同一個完成 API；失敗、重試的操作與計分規則保留 |
| NPC 對話 | `VisualNovelDialogueCoordinator` 附加載入／卸載 `DialogueScene`，保留 gym 的玩家；沒有另建對話系統 |
| 新一輪 | 既有 `GymGameBridge.RestartRound()` → `GymGameManager.ResetForNewRound()` → `GymProgressManager.ResetRound()` |
| 新的外觀狀態 | `AdamGrowthSession` 掛在同一個既有 `GymGameManager`；只記錄變身階段及待播演出，不存第二份器材完成表 |

正式五個 ID 仍為 `Dumbbell`、`Treadmill`、`Squat`、`Bike`、`LegPress`。讀取到的 `BikeInteraction` 使用舊 ID `spinning bike`，`LegPressInteraction` 使用 `leg press machine`；現在由既有進度入口轉為 `Bike`／`LegPress`，Scene 欄位保持原樣。舊 ID 與正式 ID 共用同一個完成狀態，不能重複計數。

目前沒有實作蛋白粉跳過功能，也沒有 `StartScene`／`IntroScene` 場景。未來開始新遊戲請沿用上述 Reset API，不會因任意切換 Scene 自動清掉外觀。外觀保存於這次 Play／遊玩工作階段，沒有新增 PlayerPrefs 存檔。

`Assets/JamiUI/PixelAnimDriver.cs` 與 `visual.controller` 存在於另一份 `gym jami ui` 場景，不是正式 gym 的 Circle 動畫。新系統將動畫放在玩家的美術子物件上，不修改原本 Player 移動腳本。

## 第一步：初始化既有玩家

1. 等 Unity 編譯完成，停止 Play，開啟 **`Assets/Scenes/gym.unity`**。
2. Hierarchy 選取 **`Circle`**。
3. 上方選單執行 **Tools → Gym → Initialize Adam Transformation (Reuse Existing Player)**。
4. 工具先備份磁碟上的 Scene 及目前編輯中尚未儲存的版本，再加入下列純美術結構；可 Undo、可重複執行。

```text
Circle [Player、AdamTransformationController]
  AdamVisual                   ← 僅供美術縮放與特效，不放碰撞
    Artwork [SpriteRenderer、Animator]
```

5. Circle 原本的 `SpriteRenderer` 會保留在原處並關閉顯示，外觀資料複製到 `Artwork`。沒有刪除舊 Renderer，也沒有重建玩家、NPC、進度管理器或 Canvas。
6. Inspector 的 **Adam Transformation Controller (Script)** 應自動連接：

| 欄位 | 指向 |
| --- | --- |
| Player | `Circle` 的 `Player` |
| Player Visual Root | `Circle/AdamVisual` |
| Player Visual Sprite Renderer | `Circle/AdamVisual/Artwork` 的 `SpriteRenderer` |
| Player Visual Animator | `Circle/AdamVisual/Artwork` 的 `Animator` |

7. 儲存 Scene。初始化工具不會替你自動覆寫原 Scene。若之後重複執行，會沿用這些引用並保留已填的階段素材；不要再另建 Circle 或另一個成長顯示器。

如果玩家原本已經有正確的美術子物件，工具會沿用。若根物件有 Animator，工具會先停止初始化並要求確認動畫綁定，避免移動或停用可能影響玩法的根 Animator。

## 第二步：拖入三個階段的 Adam 素材

選取 **Circle → Inspector → Adam Transformation Controller**，依序展開 **Stage 0**、**Stage 1**、**Stage 2**：

| 欄位 | 填寫方式 | 必填情況 |
| --- | --- | --- |
| Stage Name | 例如「初始 Adam」、「初階增肌 Adam」、「進階增肌 Adam」 | 可自訂；可留空 |
| Appearance Sprite | 從 Project 拖入該階段的 Adam Sprite | 使用單張靜態外觀時填入 |
| Animator Controller | 拖入該階段的 `.controller` 或 Animator Override Controller | 使用動畫外觀時填入；單張圖可留空 |
| Visual Only Prefab | 選填，各階段不同的純美術 Prefab | 使用 Prefab 外觀時填入 |
| Transformation Vfx Prefab | 拖入粒子、閃光或光圈 Prefab | Stage 1／2 選填；不會自動播放 Stage 0 的變身 |
| Transformation Sfx | 拖入該次變身的短音效 Clip | 選填 |
| Effect Duration | 演出總長，預設 1.2 秒；有效範圍 0.1～30 秒 | 可調 |
| Flash Duration | 閃白後換造型的等待時間，預設 0.18 秒；最多為總長一半 | 可調，0 為立即切換 |
| Message | 演出提示文字 | 可自訂或清空 |

例如：

1. **Stage 0 → Appearance Sprite**：拖入原始 Adam。
2. **Stage 1 → Appearance Sprite**：拖入稍微強壯的 Adam；在同一階段填入第一個 VFX／SFX。
3. **Stage 2 → Appearance Sprite**：拖入更強壯的 Adam；可使用另一個 VFX／SFX。
4. 自己的單張 PNG 請先在圖片 Import Settings 選 **Texture Type → Sprite (2D and UI)**，再拖入 Sprite 欄位。若為切好的 Sprite Sheet，展開圖片拖入其中一張 Sprite。
5. 若想保留 PNG 原色，可在 `Artwork → SpriteRenderer → Color` 自行設為白色；工具原先會保留 Circle 的材質、顏色與排序。
6. 儲存 Scene。替換素材只需重拖欄位，不必改程式或圖片路徑。

### 靜態圖、動畫與 Prefab 的選擇

- **單張 Sprite**：填 `Appearance Sprite`，該階段 `Animator Controller` 留空。系統停用純美術 Animator，避免動畫每幀把新圖片蓋掉；Circle 的 Player 移動仍照常。
- **動畫**：拖入 `Animator Controller`。每階段可使用不同 Controller／Override Controller。只有動畫時 Sprite 可以留空，Controller 的動畫會設定 Sprite。
- **純美術 Prefab**：填 `Visual Only Prefab`，會在 `AdamVisual` 下建立該階段的美術，優先使用這個 Prefab。若也填 Controller，會套用到其 Animator。
- 某階段三種外觀欄位全部留空時，沿用最近一個有設定的較低階段；全部沒填則維持原始外觀，不會報 NullReference。
- VFX／SFX 沒填時仍可使用內建的美術閃白、輕微回彈與畫面提示。想完全關閉回彈，可將 `Visual Pulse Scale` 設為 1。

Prefab 請只保留 SpriteRenderer、Animator、粒子或其他美術元件。不要包含 Player、器材／NPC 控制、進度或音樂管理器、Rigidbody／Collider、Camera、AudioSource 或 Canvas；檢查發現這些元件時會略過該 Prefab 並提供 Log。音效請填 `Transformation Sfx`，不需要將 BGM 放進 VFX。

### 動畫相容設定

**Drive Animation From Movement** 預設開啟，讀取 Circle 的位置變化：

- 支援 `Idle_Down`／`Idle_Up`／`Idle_Left`／`Idle_Right`、`Run_Down`／`Run_Up`／`Run_Left`／`Run_Right`。
- 缺少某方向時嘗試 Down，再嘗試通用 `Idle`／`Walking`；不會呼叫不存在的 State。
- 若 Controller 有 `Speed`、`MoveX`、`MoveY`（Float）、`IsWalking`（Bool），會更新這些參數。MoveX／MoveY 保留最後移動方向，停止後不會強制轉回正面。
- 若 Prefab 已有 `PixelAnimDriver` 或自己的動畫驅動器，關閉 **Drive Animation From Movement**，沿用該驅動器。
- 既有 `visual.controller` 有八個 State，但部分 Idle State 使用 `right_down` 等名稱；如需四向待機，可在自己的 Controller 副本設定相容名稱。系統不改寫原動畫資產。

Player Visual Animator 請指向 **Artwork**，不能拖 Circle 根物件的 Animator。回彈只縮放純美術根物件，保留玩家根 Transform、朝向、互動碰撞與既有移動邏輯。

## 第三步：一般演出及跳過設定

- **Count Skipped As Completed** 預設勾選：與正式五項完成進度一致。
- 現在沒有蛋白粉 NPC；未來若加入，請呼叫 `progress.SkipStation(id)`，或 `CompleteStation(id, GymStationCompletionSource.Skipped)`。
- 關閉開關時，只有上述明確標記的跳過器材不納入變身門檻，正式 5/5 仍照原本規則。舊的普通 `CompleteStation(id)` 無法判斷是否為跳過，會當作正常完成。
- 同一輪已得到的外觀不會因事後取消這個開關而退階。新一輪由既有 Reset API 一起重置。
- **Quiet Seconds Before Effect／After Effect**：對話、反思、小遊戲或前一段演出結束後的緩衝，預設各 0.6 秒。
- **Vfx Offset**：世界中的變身特效相對於玩家的位置。
- **Transformation Sfx Source**：可留空，系統只在需要音效時建立專用音源。若自行拖入，請使用 Circle 底下的獨立 AudioSource。不能使用 BGMmanager 的 BGM／NPCVoice／Heartbeats 音源。
- **Transformation Sfx Volume**：變身音效音量。
- **Log Transformations**：輸出 `[AdamGrowth]` 的階段、正式進度與有效完成數，方便驗證。

提示 UI 沿用 `GymAnxietyCore/GymCoreCanvas`，不受世界攝影機震動影響。變身期間使用既有橋接器鎖定／恢復玩家和 NPC，音效使用獨立音源；BGM 不會被停止或重播。

## 第四步：先預覽，再測真正的 2/5、4/5

### 只預覽外觀，不改進度

1. 按 Play，在 gym 選取 **Circle → Adam Transformation Controller**。
2. 確認 **Enable Editor Preview** 開啟。
3. 按 **預覽 2/5 變身（不修改進度）**，確認 Stage 1 的特效、音效、圖片或動畫。
4. 演出結束會恢復目前正式階段；HUD 仍維持原完成數。
5. 按 **預覽 4/5 變身（不修改進度）** 驗證 Stage 2。
6. 可按 **靜默重套目前外觀（不播放特效）**。Preview 按鈕只存在 Editor，正式 Player 不包含這些預覽入口。

預覽會等待對話、反思、器材小遊戲及 NPC 搭話結束；有真正待播的變身時，先讓真正演出完成再預覽。

### 驗證正式進度

1. 停止再按 Play，從 0/5 開始。也可在遊戲原有通關 UI 按重新開始。
2. 完成任意一項：1/5、Stage 0，不播放變身。
3. 完成不同的第二項：2/5，只播放一次 Stage 1。
4. 重玩同一項：完成數保持不變，也不重播變身。
5. 完成不同的第三項：3/5，維持 Stage 1。
6. 完成不同的第四項：4/5，只播放一次 Stage 2。
7. 完成第五項：5/5、Stage 2，原有通關畫面照常；若有先前尚未播放的變身，先播完才顯示通關。
8. 各階段測試上下左右移動、器材 E 互動、NPC E/Q、焦慮、內心話、BGM。變身只暫時使用既有互動鎖，結束後應恢復控制。

想加快測試，可在 Play 找到 **DontDestroyOnLoad → GymGameManager → Gym Progress Manager**，使用原本的 **模擬完成：啞鈴／跑步機／深蹲／健身車／腿推機** 按鈕，依序完成不同 ID。這些按鈕會改當次 Play 的真實進度，停止 Play 後不會寫入存檔；新增加的「預覽」按鈕連當次進度也不改。

## 第五步：跨場景、反思和重置驗證

1. 正式達到 Stage 1 後，完成原有 NPC 對話並返回 gym，應保留 Stage 1，沒有第二次變身特效。
2. 同樣在 Stage 2 往返 `DialogueScene`，確認依然保持 Stage 2。先反思、再逐漸降低焦慮的順序保留。
3. 在 1/5 時切到獨立 `Treadmill` 小遊戲並成功，完成數會達 2/5；此時記錄待播 Stage 1，返回 gym、玩家與美術載入後才播放。
4. Editor 可使用原本 **GymGameManager → Anxiety Manager → 測試切換：現有 Treadmill Scene／測試返回：現有 gym Scene**。目前全域 Build Settings 只啟用 gym、DialogueScene；獨立 Treadmill 的正式進出場景路由及 Build 設定保持原樣，本次沒有新增切場景按鈕。
5. 已完成跑步機後再 Retry 成功，不能再增加器材數。失敗也不能增加。
6. 在變身演出途中用上述測試工具切場景，再回 gym：已開始的那個階段直接恢復外觀，不重播；尚未開始的下一階段繼續待播。
7. 若最後一項完成時還有反思與待播變身，會先完成反思及焦慮漸降，再演出，最後顯示通關，避免彼此等待或疊在一起。
8. 演出途中暫停／改 Time.timeScale 後再恢復，演出使用 unscaled time，不應卡住控制。外部暫停仍保有自己的控制鎖。
9. 按既有「重新開始」：完成數、外觀階段及待播演出一併重設為 Stage 0。停止 Play 也會結束這次遊玩狀態。

## 變更與備份

修改前備份：`Backups/AdamTransformation-20261211-193702-Taipei/`，包含原 Scene、原腳本、需求檔及所有相關資產雜湊。Editor 初始化工具另會產生 `Backups/AdamTransformationEditor-…-UTC/OnDisk` 與 `InEditor` 備份，保留執行工具前尚未儲存的 Inspector 設定。

新增：

- `Assets/script/GymCore/AdamTransformationModel.cs`：0／2／4 階段、去重與待播佇列。
- `Assets/script/GymCore/AdamGrowthSession.cs`：掛在既有持續存在的 GymGameManager，訂閱原進度與重置事件。
- `Assets/script/GymCore/AdamTransformationController.cs`：Inspector 三階段資料、場景／反思仲裁、正式演出與 Editor 預覽。
- `Assets/script/GymCore/AdamVisualAppearance.cs`：Sprite、Animator、純美術 Prefab 套用及動畫相容。
- `Assets/script/GymCore/AdamTransformationPresentation.cs`：閃白、純美術回彈、VFX、獨立 SFX、既有 Canvas 上的提示。
- `Assets/Editor/AdamTransformationSetup.cs`：備份、可 Undo／重複執行的初始化工具與 Inspector 測試按鈕。
- `Tests/AdamTransformationTests.cs`、`Tests/run_adam_transformation_tests.py`：實際進度、變身工作階段與跑步機成功分支的隔離測試。

修改：

- `GymProgressManager.cs`：保留原 API，補上舊器材 ID 的相容轉換、完成來源與新一輪版本；原本五項進度模型不變。
- `GymGameBridge.cs`：沿用原有互動鎖，避免 NPC、變身與通關疊在一起。
- `GymInnerThoughts.cs`：僅在 5/5 且有待播變身時允許先完成反思，避免通關的模態鎖讓反思停住。
- `TreadmillGame.cs`：成功時回報同一個 `Treadmill` 進度；開始時標記 InProgress，不改操作或勝負規則。

`player.cs`、`GymGameManager.cs`、NPC FSM、音樂腳本、Animator 資產、Prefab 與所有 Scene 保留原檔。正式的 Scene 變更由你在 Editor 執行初始化工具、檢查及儲存後產生。

## 自動檢查與實際驗收的界線

```sh
python3 Tests/run_adam_transformation_tests.py
python3 Tests/compile_unity_scripts.py
python3 Tests/run_gym_core_tests.py
python3 Tests/run_anxiety_phase2_tests.py
python3 Tests/run_squat_tests.py
python3 Tests/run_visual_novel_tests.py
python3 Tests/run_gym_audio_tests.py
```

新增測試編譯實際的 `GymProgressManager`、`AdamGrowthSession`、變身模型及 `TreadmillGame`，用模擬的 Unity 元件生命週期驗證 120 種器材順序、重複完成、場景待播、演出中斷、預覽不改進度、跳過來源、反思／通關順序和重置。完整腳本也以本機 Unity 參考組件進行 Runtime、Editor、Player 編譯。

編譯及隔離測試不代表已在 Unity Game View 播放你的三階段素材。Editor 初始化的場景編輯、實際動畫、VFX／SFX 和移動互動仍請依上面的步驟驗收。

本次檢查結果：

| 檢查 | 結果 |
| --- | --- |
| Adam 變身／實際進度與跑步機分支 | 3,952 項斷言通過 |
| 既有健身核心 | 211 項通過 |
| 反思與焦慮第二階段 | 584 項通過 |
| 深蹲 | 957 項通過 |
| 視覺小說對話 | 1,737 項通過 |
| 音效流程 | 107 項通過，使用模擬音源，不代表實際聆聽 |
| Runtime／Editor／Player 編譯 | 通過，95／8／95 個 C# 來源檔 |
| 中文字型與對話場景靜態引用 | 通過，字型涵蓋目前使用的 389 個中文字 |
| 資產雜湊比對 | 38 個 Scene、14 個原 Prefab／Controller／Animation Clip 未變更；原 Player、GymGameManager、NPC 與音樂腳本未變更 |
