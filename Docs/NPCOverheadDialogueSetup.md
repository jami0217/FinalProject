# NPC 頭頂對話框：設定與驗收

> Inspector 引用／安全初始化請見 [NPC 頭頂 UI 設定](NPCUIReferencesSetup.md)，其中列出可留空欄位、必要引用及目前 Scene 的實際物件路徑。

> 現行版本請先讀 [NPC 互動系統 2.0](NPCInteraction2Setup.md)：E 回應／Q 婉拒，新增發現狀態、驚嘆號與接近分流。以下保留先前改版紀錄。

已完整閱讀專案根目錄 `Unity2D_NPC_Overhead_Dialogue_Update.cmd`，當作需求文件處理，沒有執行它。

修改前備份位於 `Backups/NPC_Overhead_Dialogue-20261129-182130/`。備份含原始 C#、Scene、Prefab、資產與 831 個檔案的 SHA-256 清單；`changes.patch` 提供本次完整差異。

## 原有架構與修改方式

- Unity 版本為 **6000.0.43f1**，現有遊戲 Scene 為 `gym.unity`、`Treadmill.unity`；深蹲使用健身房內的 UI。
- `GymAnxietyCore` 上已有 `NPCDialogueController`、`GymGameBridge`。NPC 使用 `GymVeteranNPC` 與 `NPCWander2D`，一般內心話由 `GymInnerThoughts`／`ThoughtBubbleUI` 顯示。
- 原全螢幕背景由 `GymCoreFactory` 的 `FriendlyDialogue` 建立；`GymCoreUI` 已有 Friendly Text 與 Continue Button 的引用，Scene 也已接好。
- 選擇使用**既有 Screen Space Overlay Canvas**。在 LateUpdate 用遊戲相機投影 NPC 頭頂，維持清楚的螢幕字級，避免 World Space Canvas 因相機縮放而太小。既有震動只在相機渲染期間改變矩陣，氣泡在矩陣已還原的 LateUpdate 投影，固定 HUD／按鈕不套用震動位移。
- Play 時重用原 `FriendlyDialogue`、`Title`、`FriendlyText`，縮成淺色圓角氣泡；原 Continue Button 移到同 Canvas 的下方固定小區域。沒有刪除既有物件、對話資料或按鈕事件，也沒有新增另一個對話管理器。
- 同一時間只有一位說話者。F 選定 NPC 後，整段對話固定綁定該 NPC；附近其他 NPC 不會搶換姓名、內容或焦慮回呼。新請求在目前對話結束前不會插隊。

## 每個修改檔案

| 路徑 | 用途 |
| --- | --- |
| `Assets/script/GymCore/NPCDialogueController.cs` | 重用原 F／G／Esc、友善句子與完成流程，改呼叫頭頂氣泡；分開候選 NPC 與實際說話者；支援 NPC 自訂句子、分頁；完成僅降低一次焦慮，取消不降低。 |
| `Assets/script/GymCore/GymCoreUI.cs` | 自動掛載並連接氣泡顯示元件；提供 HUD／內心話／操作提示的避讓範圍；隱藏對話時一併清除氣泡與固定控制列。 |
| `Assets/script/GymCore/GymCoreFactory.cs` | 未來用 Tools 新建核心 UI 時，NPC 對話預設改成小面板；既有 Scene 不會被重建。勝利畫面與其他 UI 不變。 |
| `Assets/script/GymCore/GymVeteranNPC.cs` | 保留 Display Name，新增頭頂 Anchor、世界座標 Offset、可選的個人對話句子；預設姓名不再依賴 GameObject 名稱。 |
| `Assets/script/GymCore/GymGameBridge.cs` | 註冊老手時指派穩定的預設顯示名 A、B…；其他初始化、器材入口、場景切換、焦慮／進度邏輯不變。 |
| `Assets/script/GymCore/NPCOverheadDialogueView.cs`（新增） | 單一共用氣泡、說話者標記、NPC 名稱、內容尺寸、換行分頁、頭頂跟隨、鏡頭外隱藏與 HUD 避讓。 |
| `Assets/script/GymCore/NPCSpeechBubbleGraphic.cs`（新增） | 程式繪製圓角面板與指向尾巴，不替換現有美術或 Prefab。 |
| `Assets/script/GymCore/NPCDialoguePlacement.cs`（新增） | 選擇靠近頭頂且不遮住保留區的位置，處理畫面邊界；沒有足夠空間時隱藏氣泡，固定結束控制仍可使用。 |
| `Tests/NPCDialoguePlacementTests.cs`、`Tests/run_npc_dialogue_tests.py`（新增） | 驗證兩個位置、移動投影、HUD 避讓、邊界與多種解析度的幾何結果。 |
| `Docs/NPCOverheadDialogueSetup.md`（新增） | 本設定文件。新增三支 Unity 腳本各有 `.meta`，既有 GUID 不改動。 |

所有 `.unity`、`.prefab`、原玩家控制器、器材互動／小遊戲程式、焦慮數值與震動程式、原字型資產均保持不變。`GymVeteranNPC` 的移動、接近、冷卻程式沒有更動。

## Unity Hierarchy 與 Inspector：必要確認

### 1. 開啟現有 Scene

1. 停止 Play，等待 Unity 完成編譯。
2. 開啟現有 `Assets/Scenes/gym.unity`。
3. 使用既有 `GymAnxietyCore` 與 `GymCoreCanvas`，不要再建立第二個核心系統或 Canvas。
4. 選 `GymCoreCanvas → GymCoreUI`，確認原引用：
   - **Dialogue Panel** → `GymCoreCanvas/FriendlyDialogue`。
   - **Friendly Text** → `FriendlyDialogue/FriendlyText` 的 TMP 元件。
   - **Dialogue Close Button** → `FriendlyDialogue/ContinueButton` 的 Button 元件。
   - **Choice Panel / Choice Text / Talk Button / Ignore Button** → 原 `VeteranChoice` 對應物件。
5. 新增的 **Overhead Dialogue** 可留空，Play 時自動在這個 Canvas 上取得或新增 `NPCOverheadDialogueView`。目前 Scene 的原引用已接好，正常情況不必重新拖拉。
6. 保留 **Chinese Font** 的原 Noto TMP Asset；顯示元件沿用前次已修好的 `ChineseFontProvider`，不用重建字型。

### 2. 氣泡大小與相機（選配）

不做這一步也能直接 Play。若希望在退出 Play 後保留自訂大小：

1. 在 `GymCoreCanvas` Add Component → **NPCOverheadDialogueView**，只掛一份。
2. 把同一元件拖到 `GymCoreUI → Overhead Dialogue`。
3. Inspector 建議值：

| 欄位 | 預設／用途 |
| --- | --- |
| Gameplay Camera | 可留空；自動使用焦慮效果所綁定的遊戲相機，再備援 Main Camera。多相機時可拖真正的遊戲 Camera。 |
| Maximum Width | 380，以 Canvas 的參考座標為單位，並限制不超過畫面寬度的一定比例。 |
| Maximum Lines | 4，每頁內容的高度上限；長句換行，超長內容分頁。 |
| Body Font Size | 22，可依美術調整為 20～26。 |
| Screen Padding | 12，邊界留白。 |
| Head Gap | 8，投影後與頭頂錨點的額外間距。 |
| Show Speaker Marker | 勾選，顯示金色菱形，指出目前 F／G 選項或對話所屬的 NPC。 |
| Speech Panel / Speaker Name / Message / Fixed Controls | 預設留空，Play 時由既有 `GymCoreUI` 自動接上。 |

4. 使用既有 Canvas 的 **Screen Space Overlay、Canvas Scaler 1280×720、Match 0.5、Sorting Order 280**。`Use Responsive Layout` 勾選時原系統會維持這些設定。
5. 不需額外掛腳本到 Camera、玩家或器材，也不需要新 Prefab。若要自己永久保存自訂 Inspector 值，請在 Editor 正常儲存；本次沒有自動改寫 Scene。

### 3. NPC 姓名、頭頂位置與個別句子

目前老手由 Spawner 產生、核心系統自動選取。維持現有設定即可，兩位預設名稱會是 **健身老手 A、健身老手 B**，不用把所有 NPC 都改成老手。

若你有已放在 Scene／個別 Prefab 的老手，選其 **GymVeteranNPC**：

1. **Display Name**：填入顯示名稱，例如「健身老手 A」或「教練小林」。名稱獨立於 GameObject 名稱，明確填入的名字不會被自動覆蓋。
2. **Dialogue Anchor**：可留空，會取 NPC SpriteRenderer 上緣。自訂角色可以建立 `HeadAnchor` 子物件，放到頭部上緣，再拖入此欄。
3. **Dialogue Offset**：預設 `(0, 0.25, 0)`，使用世界座標；太高或太低可只調 Y。一般 2D 專案保留 Z 為 0。
4. **Friendly Dialogue Lines**：留空沿用 `NPCDialogueController` 的原隨機句子，包含「請問可以共用器材嗎？」與「你的健身服真好看！」。若需每位不同內容，個別填入，例如 A 設前一句、B 設後一句。
5. 自動產生 NPC 的上述欄位可在 Play 中臨時調整做測試；退出 Play 不會保存這些臨時修改。永久的個人設定應放在你已配置的固定 NPC／各自 Prefab 上。

### 4. Play 後會看到的 UI

- `FriendlyDialogue`：NPC 頭頂的小型淺色氣泡，包含姓名、原對話內容與尾巴。
- `NPCSpeakerMarker`：在目前對話目標頭上的金色菱形，只使用一份，不是每個 NPC 都生成 Canvas。
- `NPCDialogueControls`：畫面下方固定小控制列，顯示說話者、頁碼／繼續按鈕。
- 原 `VeteranChoice`：交談前仍在右側，保留 F 交談、G 先不要與滑鼠點擊。
- 玩家「心裡話」：維持原深色 HUD、標示「心裡話」，與 NPC 淺色氣泡區分。正式對話時沿用原優先序暫停內心話，避免兩者混在一起。

原 FriendlyDialogue 的 Scene 資產仍保留；尺寸與按鈕位置在 Play 時轉換，所以非 Play 的 Scene View 可能仍看到舊編輯配置。請以 Game View／Play 模式驗收，不要刪除舊引用。

## 對話規則保持的部分

- 靠近等待中的 NPC，F／滑鼠交談；G／滑鼠婉拒，或直接走開。
- 選定後只有該 NPC 能擁有目前氣泡。姓名、內容、頭頂位置及完成回呼都屬於同一物件。
- 單頁按 F 或「繼續訓練」結束；長對話先按 F／按鈕翻頁，最後一頁才完成。Esc 保留原本直接完成對話的行為。
- 友善完成才呼叫原 `ApplyFriendlyRelief()` 一次，降低量仍由原 AnxietySettings 控制（現值 40）。翻頁、婉拒、取消、NPC 被停用／刪除及場景切換不會重複降低焦慮。
- 保留原本正式對話期間的玩家／NPC 鎖定與焦慮暫停規則。更換顯示方式沒有重寫玩家控制器。
- NPC 離開鏡頭時氣泡／標記隱藏；固定控制列與 F／Esc 仍可結束對話，避免卡住。暫停或小遊戲期間不讓氣泡蓋住遊戲 UI。
- 氣泡優先放頭頂，空間不足時選擇附近較合適的位置，避開焦慮 bar、減少動態按鈕、操作提示及固定控制列；尾巴與標記共同指示說話者。

## 驗收步驟

1. 從 gym 按 Play，接近不同位置的兩位老手。交談前確認右側選項顯示 A／B，金色菱形指出對應 NPC。
2. 在 Play Inspector，先給 A 的 Friendly Dialogue Lines 填「請問可以共用器材嗎？」、B 填「你的健身服真好看！」。此步只為測試，不會永久改 Scene。
3. 按 F 與 A 交談：確認 A 的姓名、A 的句子出現在 A 頭頂。關閉後再與 B 交談，確認切換為 B，舊氣泡不殘留。
4. 對話中可在 Play Inspector 臨時移動 NPC 或相機，確認氣泡跟隨。原正式對話會暫停 NPC 自己走動，這是保留的原規則；一般漫遊／接近期間標記也應跟隨目標。
5. 將 NPC 放在左／右／上邊緣、焦慮 bar 下方，測試氣泡避讓與鏡頭外隱藏，確認仍可按 F／Esc／固定按鈕結束。
6. 給其中一位填入較長的繁體中文句子，測試自動換行、分頁、頁碼與最後完成。檢查每次翻頁不降低焦慮，完成僅降低一次；重複點擊不重複獎勵。
7. G 婉拒、直接離開，確認仍可按 E 使用器材。對話中停用 NPC，確認取消並恢復操作、不降低焦慮。
8. 在 1280×720、1920×1080、1280×800、1920×1200、800×600 檢查名稱、長句、按鈕不裁切，並確認一般內心話仍是玩家的獨立 HUD。
9. 先在主場景測原 2 Hz 震動，再進深蹲及跑步機驗收背景震動、原玩法與五項進度；本次沒有修改震動／小遊戲程式。
10. 查看 Console，確認沒有新增 Missing Reference／NullReference 等錯誤。若使用測試固定焦慮，驗收友善降低量時要讓焦慮起始高於降低量，避免被 0 下限影響比較。

## 自動驗證與實際限制

- 新增幾何測試 **5,854 項斷言**通過，覆蓋不同 NPC 位置、位移、邊界、多種比例與 HUD 避讓。
- 原焦慮／進度、深蹲、內耗與震動／NPC 分配模型共 **2,815 項斷言**通過。
- 原 Noto 字型資料涵蓋目前腳本／Scene 使用的 **192 個中文字元**；Resources 引用有效。
- 使用目前 Unity 的實際 DLL 驗證 Runtime、Editor 與移除 UNITY_EDITOR 定義的 Runtime；編譯通過。
- 備份比對確認 Scene／Prefab、玩家、器材、小遊戲規則、字型、焦慮／震動程式與專案設定保持不變。
- 尚未實際操作 Unity Game View；以上幾何／模型測試不等於已驗收相機渲染、TMP 分頁、滑鼠點擊與物理移動，請依前述步驟檢查。
