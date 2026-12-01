# 焦慮震動、文字排版與 NPC 分布更新

2026-11-27 後續修正：震動速度已改為 **Shake Frequency Hz = 2**，各畫面改用共用中文字庫。請同時閱讀 [速度與字型修正](ShakeSpeed_ChineseFont_Fix.md)。

需求來源：`/Users/USER/Downloads/Unity2D_Anxiety_Shake_UI_NPC_Update.cmd`。已當作文字需求完整閱讀，沒有執行命令檔。

## 備份與保留範圍

修改前備份：`Backups/AnxietyShakeUI_NPC-20261127-165609/`，包含原始腳本、所有 Scene／Prefab、文件、測試及 550 個檔案的 SHA-256 基準。

本次沒有寫入任何 `.unity`、`.prefab`、既有 `.meta`、Project Settings 或 Packages 設定。玩家控制器、`PlayerGymInteractor.cs`、`TreadmillGame.cs`、`SquatGameModel.cs`、`SquatMinigameController.cs`、原始對話與內心話文字都保留。排版、裝飾背景及 NPC 分區在 Play 時套用，不需要重新產生場景。

## 實際原因

1. `AnxietyEffectsController` 原本最高只移動 0.025 世界單位，又把焦慮曲線平方；焦慮 40 的位移非常小。元件屬於健身房場景，卸載後無人處理新相機。原先只還原相機矩陣，沒有把原本自動跟隨 Transform 的相機恢復為自動模式，也存在後續跟隨停滯的風險。
2. 深蹲與跑步機都是 Screen Space Overlay UI；相機震動不會移動這些 UI，且不透明背景遮住了世界畫面。現在為這類遊戲加上裝飾網格背景，只移動背景圖形，計時條、綠區、指針、計分、操作說明及按鈕固定。
3. 核心內心話的巢狀 Canvas 在 Scene 裡為 **100×100**，用原本的百分比 Anchor 會把文字擠在小範圍。舊的器材 OnGUI 標籤只在深蹲隱藏，會穿過其他小遊戲介面；「按 E」提示也是另一套 OnGUI。
4. `Treadmill.unity` 的進度條與耐力條使用固定座標 `(497,260)`、`(497,380)`，部分說明框寬 2000。縮放後容易互相擠壓或超出畫面。
5. `gym.unity` 的 `NPCOverthinkingSystem` 位於 **(5,0,0)**，其活動區與出生點都跟著右移；原本老手還優先挑選最接近右側玩家出生點的 NPC。追逐結束後又會把當前位置設為新活動中心，長期可能往右漂移。

## 每個檔案的修改

路徑以專案根目錄為準。

| 檔案 | 修改用途 |
| --- | --- |
| `Assets/script/GymCore/AnxietyEffectsController.cs` | 復用既有持久化 GameManager 上的單一震動服務；Scene 原元件提供設定；切換場景重新選相機；分階段、平滑、有上限的像素震動；正確還原相機自動／自訂矩陣；保留減少動態效果。 |
| `Assets/script/GymCore/AnxietyShakeProfile.cs`（新增） | 可調整 30／60／80／100 階段的門檻、振幅、上限及平滑時間，與遊戲規則分開。 |
| `Assets/script/GymCore/AnxietyGameplayCamera.cs`（新增） | 選配的相機標記，供未標 MainCamera、另有 UI Camera 或動態建立相機時明確指定遊戲相機。 |
| `Assets/script/GymCore/AnxietyGameplayBackdrop.cs`（新增） | 程式繪製會跟隨同一焦慮震動的裝飾背景，不移動整個 Canvas 或判定元件。 |
| `Assets/script/GymCore/AnxietyManager.cs` | 增加僅 Editor 可用的「暫時固定焦慮」測試狀態；原本增減、友善對話降低焦慮及跨場景數值不變。 |
| `Assets/script/GymCore/GymGameBridge.cs` | 連到持久化震動服務與新版 UI；停用時解除場景連結；自動選老手時涵蓋地圖兩側。 |
| `Assets/script/GymCore/GymCoreUI.cs` | 修正巢狀內心話 Canvas、TMP 換行／Padding／縮放；加入 TMP 器材提示與原佔位玩法的顯示介面；集中處理顯示優先序與舊世界標籤避讓。 |
| `Assets/script/GymCore/GymCoreFactory.cs` | 共用安全的 UI 建立工具，新增文字換行與內距；不重新建立已存在的核心系統。 |
| `Assets/script/GymGameManager.cs` | 提供 UI 讀取提示、器材名稱／說明及原有完成／返回回呼；新 UI 啟用時停用重複的舊 OnGUI；沒有核心 UI 時保留原有介面。完成計分邏輯相同。 |
| `Assets/script/GymEquipmentInteractable.cs` | 小遊戲或正式對話期間暫停世界器材標籤，避免蓋住 UI；平時避讓 HUD／提示區，標籤限制在畫面內。器材觸發與內容不變。 |
| `Assets/script/Squat/SquatMinigameView.cs` | 加入可震動背景；主面板頂端留空給固定的焦慮 HUD。沒有修改綠區、空白鍵、力竭恢復、次數或計分。 |
| `Assets/script/GymCore/TreadmillPresentationLayout.cs`（新增） | 場景載入時自動附加到原 TreadmillManager，僅調整既有文字／滑桿／按鈕的 RectTransform 與 CanvasScaler；保留原按鈕事件及所有文字；加入同源背景，避免底層標題與開始／重試標題重疊。 |
| `Assets/script/NPC/NPCSpawner2D.cs` | 預設用相機可見區建立新的執行期活動區，解除根物件右移影響；左中右配額、區域內安全取樣、最小間距、玩家／器材避讓、既有 NPC 優先使用、Gizmos。原活動區／出生點／石頭位置不被改寫。 |
| `Assets/script/NPC/NPCSpawnDistribution.cs`（新增） | 分區配額與區域判斷的獨立計算，總數最多 30，五人預設分成 2／2／1。 |
| `Assets/script/NPC/NPCPhysics2D.cs` | 可選擇將玩家、NPC 身體與器材 Trigger 納入安全檢查，忽略感應區等無關 Trigger。 |
| `Assets/script/NPC/NPCWander2D.cs` | 區域內漫遊，避開器材與其他角色；追逐後保留原活動中心，允許從活動圈外逐步走回。 |
| `Assets/script/GymCore/GymVeteranNPC.cs` | 老手保留原始 home；追逐超時／冷卻可恢復原區漫遊，避免每次都把右側當作新家；主動接近、F／G 選擇與友善對話仍由原系統處理。 |
| `Assets/script/NPC/ThoughtBubbleUI.cs` | 接收核心已選好的中文字型，避免顯示時再用系統字型覆蓋；單一容器、淡入淡出、停留時間仍維持原值。 |
| `Assets/Editor/GymCoreMenu.cs` | AnxietyManager 的 Play 模式 Inspector 增加 0／40／70／100 測試與現有 Scene 切換按鈕；測試入口不進入正式遊戲。 |
| `Tests/AnxietyUpdateTests.cs`、`Tests/run_anxiety_update_tests.py`（新增） | 驗證震動階段、上限、平滑與 NPC 配額；原有模型測試也已另外執行。 |
| `Docs/AnxietyShakeUI_NPC_Update.md`（新增） | 本說明。五支新增 Unity 腳本各有自己的新 `.meta`，既有 GUID 不變。 |

## Unity Hierarchy 與 Inspector 設定

### 1. 先使用現有核心系統

1. 開啟 `Assets/Scenes/gym.unity`，等 Unity 完成編譯。
2. 選取現有 `GymAnxietyCore`。**不要再建立第二個核心系統。**
3. `GymGameBridge → Player` 應為原本 `Circle` 上的 Player；目前已有連結。
4. `GymGameBridge → Ui` 可以拖入現有 `GymCoreCanvas` 的 `GymCoreUI`；留空也會從同一核心根物件的子階層尋找。
5. 保留 `Freeze Anxiety During Minigames`、`Freeze Veterans During Minigames` 勾選。數值凍結不會停止背景震動；震動繼續依進入時的焦慮值顯示。

### 2. 焦慮震動設定

1. 在 `GymAnxietyCore → AnxietyEffectsController` 保持 `Shake Enabled` 勾選、`Reduce Motion` 取消。
2. 展開 `Shake Profile`。新欄位預設即可使用；舊 `Maximum Shake = 0.025` 已由這套設定取代。

| 欄位 | 預設值 |
| --- | --- |
| Start / High / Extreme Threshold | 30 / 60 / 80 |
| Tense / High / Extreme / Maximum Pixels | 4 / 10 / 18 / 26 |
| Pixel Limit | 32 |
| Response Seconds | 0.18 |
| Shake Frequency Hz | 2 |

3. 振幅是以畫面高 720 為基準的像素量，不是世界座標距離。縮放相機後仍保有可比較的視覺幅度。
4. `Target Camera` 可留空：優先使用目前 active Scene 的遊戲相機。若一個場景有多支 Camera，在**實際渲染遊戲世界的 Camera** 上 Add Component → `AnxietyGameplayCamera`。不要掛到 UI Camera 或 Cinemachine 的虛擬相機。
5. 本專案未安裝 Cinemachine，不會新增該套件。震動沒有寫入相機 Transform；原本相機跟隨腳本可以繼續控制相機。
6. Play 時 Hierarchy 的 `DontDestroyOnLoad → GymGameManager` 會包含唯一實際執行的 `AnxietyManager`、`AnxietyEffectsController`。Scene 原本的效果元件只提供初始設定，沒有註冊第二份渲染事件。
7. 要在 Play 即時調振幅，調整 **DontDestroyOnLoad 那份**效果元件。退出 Play 後要保留設定，請把數值填回 Scene 原有元件再自行儲存 Scene。

### 3. 文字、字型與小遊戲 UI

1. 選取 `GymCoreCanvas → GymCoreUI`，保持新增的 `Use Responsive Layout` 勾選。進入 Play 後，既有 Canvas 會套用新排版，無須刪除重建。
2. 保留目前 `Chinese Font` 已指定的 TMP Font Asset。不要拖 `.otf` 或材質取代它；若換字型，應拖入支援繁體中文的 TMP `.asset`。
3. 新的 `Interaction Panel/Text`、`Equipment Panel/Title/Description/Buttons` 欄位可留空，Play 時會建立一次並接回原有器材完成／返回功能。原有物件不會刪除。
4. 內心話位於中下區、按 E 位於最下方、NPC 選擇位於右側，完成進度位於左上、焦慮位於右上。正式對話／暫停／勝利畫面優先；小遊戲期間暫停一般提示與內心話。
5. 內心話沿用單一可重用容器：可見期間不插入另一句，不堆積過期訊息；沿用原本 2.5 秒、淡入淡出與 6／10 秒冷卻。對話結束後依正常條件恢復。
6. 深蹲不必新增元件；背景與面板留白在 `SquatMinigameView` 自動處理。指針與綠區不震動，空白鍵判定不變，仍五次完成。
7. `Treadmill.unity` 也不必改 Scene。Play 時 `TreadmillManager` 會自動取得 `TreadmillPresentationLayout`；仍使用原 `TreadmillGame` 的五個 Inspector 引用與 START／RESTART OnClick。
8. 若未來換成自己的美術背景，可在程式或 Editor 中採用同一效果服務的 `OffsetAt720Pixels`；只作用於裝飾背景。小遊戲也可讀取 `AnxietyNormalized`／`Intensity`，本次沒有把它接進任何玩法或難度規則。

### 4. NPC 分布與障礙物

1. 選取原 `NPCOverthinkingSystem → NPCSpawner2D`。不必移動整個根物件，避免連石頭或其他既有物件一起移動。
2. 保持 `Use Camera Centered Area` 勾選。`Distribution Camera` 可拖原 Main Camera，也可留空。此模式在 Play 開始時擷取相機可見區，預留 `Viewport Padding = 0.5`；之後不會隨相機移動而搬動活動區。
3. `Npc Count = 5`、`Region Counts = (0,0,0)` 代表自動平均，預設左／中／右為 **2／2／1**。若要指定分區人數，例如 `(2,1,2)`，會以分區合計取代 Npc Count，總數上限 30。
4. `Minimum Spawn Spacing = 1`、`Wander Radius = 1.6`、`Move Speed = 0.65` 可沿用。NPC 的實際活動範圍是「原始出生點周圍活動圈 ∩ 該分區 ∩ 有效活動區」。老手可暫時離開分區接近玩家，之後逐步返回。
5. 原 Spawn Points 仍可使用，但必須在對應分區且安全才會採用，否則在同一分區找位置。原本右偏點位不會強迫所有 NPC 出生在右側。
6. 保持 `Reuse Existing Scene Npcs` 勾選。已擺放的 NPC 會先計入數量，不會每次 Play 再生一批。固定 NPC 不會被自動搬家；若固定 NPC 全在右側，請自行在 Editor 移動它們並設定各自的活動中心／Walkable Area。
7. 打開 Scene View 的 Gizmos，選取 Spawner 可看青／綠／黃三區；Play 時選 NPC 可看活動圈與分區矩形。
8. `Obstacle Layers` 必須包含牆、障礙物、器材與角色的 Layer。出生檢查同時避讓器材 Trigger、其他 NPC、玩家，以及器材 Sprite 的可見範圍；位置不夠時只警告，不把缺額塞到右區。
9. **物件沒有 Collider2D，移動碰撞檢查就不能把它當牆。** 本次沒有替既有器材或牆新增／改寫碰撞元件。若要禁止 NPC 穿越某件只有圖片的器材，請在 Editor 確認其實體 Collider2D 與 Layer；器材原有用來偵測玩家的 Trigger 保留。
10. 若地圖有超出畫面的區域、捲動相機、凹形走廊或多邊形地板：取消 `Use Camera Centered Area`，把真正地板的 Box／PolygonCollider2D 拖到 `Walkable Area`，使用獨立 Trigger；再把 Spawn Points 分散到各區。此模式遵守原 Collider 形狀。

## Play 模式驗收

1. 從 `gym.unity` 按 Play，選取 `DontDestroyOnLoad → GymGameManager → AnxietyManager`。
2. Inspector 下方依序按 **0、40、70、100**。按鈕會勾選「暫時固定焦慮（測試）」；預設目標振幅分別為 0、6、14、26，等待約一秒讓過渡穩定。確認世界與網格背景變強，文字及按鈕保持固定。
3. 靠近深蹲按 E，測試空白鍵、五次完成、逐次縮小並移動的綠區、返回後續玩。再進入其他器材，確認同一焦慮值仍驅動背景。
4. 用同一 AnxietyManager Inspector 的「測試切換：現有 Treadmill Scene」按鈕進入跑步機，檢查值保留、背景震動、START／A-D／結果／RESTART。按「測試返回：現有 gym Scene」後再進入深蹲，確認沒有雙重震動或相機飄移。這兩個按鈕只在 Editor 運作，不需要更改 Build Settings。
5. 勾選右上「減少動態效果」後，主畫面與小遊戲背景都應停止震動。再取消測試固定，確認 NPC 靠近會加焦慮，F 友善交談完成後仍降低焦慮，G／走開仍可繼續訓練。
6. 在同時靠近器材與老手時，檢查內心話、F/G 選擇、按 E 各有獨立位置；正式對話時一般內心話暫停，進小遊戲時不會有全螢幕一般提示蓋住計分。
7. Game View 分別選 1280×720、1920×1080、1280×800、1920×1200；再用較小視窗檢查長句換行、標題／結果／耐力條／按鈕不重疊。這需要實際 Game View 驗收。
8. 重複 Play 幾次確認左中右都有 NPC、出生不重疊；等待 NPC 接近、離開、冷卻後，觀察是否回到原區。障礙物後方沒有路徑時可能停下重選方向，本次未加入尋路插件或讓 NPC 穿牆／傳送。
9. 測完取消「暫時固定焦慮（測試）」；退出 Play 即不保留測試值。檢查 Console 是否有新紅字，若有請先保留完整堆疊。

## 已驗證與限制

- 使用目前 Unity 6000.0.43f1 的實際 DLL／編譯參數，驗證 Runtime、Editor 及移除 UNITY_EDITOR 定義的 Runtime 版本；編譯成功。
- 自動測試：本次 1,213、核心 156、深蹲 957、原內耗 489，共 **2,815 項斷言通過**。它們覆蓋資料模型與分配／平滑，不代表已實際測過相機渲染或物理移動。
- 以修改前 SHA-256 清單確認既有 Scene／Prefab、玩家控制器、兩個小遊戲規則檔、既有 `.meta` 和專案設定沒有更動；驗證結果存於備份資料夾。
- 沒有啟動 Unity Game View，也沒有宣稱已完成 16:9／16:10 視覺、碰撞或實機驗收；請依上列步驟確認。
- 目前實際遊戲 Scene 只有 `gym.unity` 與 `Treadmill.unity`；深蹲是同場景 UI。其他器材的原佔位玩法保留，沒有捏造五個獨立小遊戲 Scene。可驗收「深蹲 UI＋跑步機 Scene」，無法宣稱測過兩個不同器材 Scene。
- Build Settings 原本只含 gym，按 E 的跑步機仍使用原本佔位入口；本次沒有把獨立 Treadmill Scene 接入正式入口，也沒有更動 Build Settings。
- 發現 Scene 原有 `BikeInteraction.equipmentId = spinning bike`、`LegPressInteraction.equipmentId = leg press machine`，與進度管理的 `Bike`／`LegPress` 不一致。本次未改 Scene；若這兩個物件就是正式器材入口，請在 Inspector 分別設為 **Bike**、**LegPress** 才能對應五項進度。不要更改原顯示名稱或刪除其他物件。
- 開工前已存在 `Assets/Scenes/SampleScene.unity.meta` 被刪除的 Git 變更；本次沒有操作它。

相機實作參考 Unity 官方說明：[worldToCameraMatrix](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/camera/worldtocameramatrix)、[ResetWorldToCameraMatrix](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Camera.ResetWorldToCameraMatrix.html)、[sceneLoaded](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/scenemanagement/scenemanager/sceneloaded)。相機自動矩陣需用 Reset 恢復，場景相機連結則在載入事件更新。
