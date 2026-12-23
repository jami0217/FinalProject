# 視覺小說式 NPC 對話：DialogueScene 設定與驗收

已閱讀根目錄 `Unity2D_VisualNovel_DialogueScene_Codex.cmd`，依需求文字實作，沒有執行該 CMD。Unity 版本為 **6000.0.43f1**。[參考圖片](https://img.1shop.tw/B9rGMnDaXRagOzz0Ozo1ZlWE/DoBrmR7Vlwx1AwrbN8wbGZKL/original.jpg) 僅用作上方角色、下方大型文字框的版面參考，沒有匯入圖中的角色。沒有正式立繪時顯示程式繪製的人形占位圖。

## 目前台詞與回覆（後續更新）

Peetaria、Alex 維持原有姓名與立繪，沿用綁定的 `NPC_A.asset`／`NPC_B.asset`。每次接受邀請後，從下列三句**隨機只選一句**，玩家回覆與它一起固定，不在切 Scene 或選友善時重新抽選。

| NPC 台詞 | 選友善後的玩家回覆 |
| --- | --- |
| 你的健身服很好看誒 | 謝謝你 我也喜歡你的健身服 |
| 請問可以共用器材嗎？ | 好呀，可以一起用 |
| 請問你還有幾組呢？我們可以一起用嗎？ | 好呀，可以一起用 |

第一次、第二次及後續交流的內心話均改為「**好像也沒那麼恐怖**」。讀完後才開始原本的 25／20／10 漸降；漸降及等待返回時保留這句，狀態改在提示列顯示。婉拒流程不計次、不減免。尚未指派對話資料的 NPC 也使用同一套隨機配對預設。

`NPC_A.asset`／`NPC_B.asset` 的 **Randomize Entries** 已啟用，**Entries** 每項新增 **Friendly Reply**，優先於資產外層的共用 Friendly Reply；關閉 Randomize Entries 的自訂資料仍依序播放。舊 NPCDialogueController 的 Friendly Lines／Progress Lines 已由這組配對資料取代，不再混入舊鼓勵句。

本次更新前備份：`Backups/NPCDialogueCopy-20261203-072921-UTC/`。只局部更新 gym 的三組反思文字，沒有重建 Scene、NPC 或 UI，也沒有改動器材或立繪引用。停止 Play、重新開啟 gym 後測試即可，不必重跑 UI 初始化工具。

## 備份與保留範圍

修改前快照：`Backups/VisualNovelDialogue-20261203-135325/`，含 183 個既有腳本、Scene、Prefab、設定、字型資產與測試檔，以及 `sha256-before.json`。開始時已有第一、第二階段及其他工作區修改；以這份快照保留，沒有還原成 Git 舊版。

首次建立 DialogueScene 時**沒有改寫任何既有 Scene／Prefab**；其後的台詞更新僅局部調整 gym 反思文字，詳見上節。原玩家 `Circle`、NPC 生成／巡邏、五項器材與小遊戲設定保留。新增 `Assets/Scenes/DialogueScene.unity`，Build Scenes 保留原順序、追加此 Scene。

對話使用 **Additive** 加載獨立 Scene。gym 留在記憶體中，暫停玩家／NPC、隱藏其 Canvas；結束只卸載 DialogueScene。因此返回沿用同一個 NPC、玩家位置／朝向、器材進度、交流次數及焦慮。協調元件掛在既有 `GymGameManager`，沒有另一個 DontDestroyOnLoad 根物件／管理器。

本功能不改 `Time.timeScale`，文字及反思尊重外部暫停。一般返回不重載 gym；若其他程式強制卸載原 gym，會警告並以原 Scene 恢復共用進度，無法還原已被外部刪除的原場景物件。

## 玩家流程

1. 開局保留漫遊；**完成至少一項器材後**老手才發現／接近玩家。注意到玩家後，先保留驚嘆號、負面內心話與焦慮上升 **2 秒**，再走近並顯示邀請；玩家已在身旁時約 2 秒後出現邀請，較遠時另需行走時間。
2. 原 `GymAnxietyCore/GymCoreCanvas/VeteranChoice` 顯示邀請。E 接受才進 DialogueScene；Q 婉拒則沿原 FSM 離開。
3. Scene 上方顯示發起對話的 NPC 立繪，下方約 33% 顯示姓名與大型對話框。E／Space／滑鼠左鍵先補完打字，再按一次換頁；長內容由 TMP 分頁。
4. NPC 內容讀完顯示「友善回應 [E]」「先不聊了 [Q]」。↑↓ 選擇、Enter／Space 確認，選項有焦點外框。Q／Esc 可在 NPC 內容、選項、尚未讀完的玩家回應時婉拒；讀完禮貌回覆後返回，不計次／不減免。
5. 選友善後先讀玩家回應，**整段回應讀完**才發唯一完成事件。邀請、選友善、補完打字都不會立即降焦慮。
6. 留在 DialogueScene，依序自動播放不同色調、斜體的「內心話」。**全部讀完才漸降焦慮**，完成後按 E／Space／點擊返回。E／Q 不能跳過反思或漸降。
7. 返回原位置、朝向、進度；原 NPC 轉 Leaving／Cooldown。邀請結束（婉拒、走開、超時）或正式對話返回健身房後，開始計算 **2 秒**間隔，回程包含在內，最長不超過該 NPC 的搭話冷卻時間；回程仍保留單人名額。玩家不必離開感知範圍，附近且視線可達的 NPC 便可再次邀請。返回鍵不會同時啟動器材或重新開對話。

目前 `gym.unity` 的 **Automatic Veteran Minimum Completed Stations = 1**、**Notice Duration = 2**、**Cooldown = 2**、**Encounter Quiet Seconds = 2**、**Require Player Exit Before Repeat = 關閉**。完成第一項訓練後可立即被注意到，首次也先累積約 2 秒焦慮再邀請；後續從前一次邀請／對話結束算起約 2 秒可再次被注意到，每次同樣保留 2 秒發現停頓及必要的行走時間。**後續搭話不需穿插完成其他器材，保持 1/5 也能反覆交談**。暫停、小遊戲、正式對話、反思及變身期間仍不新增邀請；重新開始回合後仍須先完成第一項器材。

目前從原本 5 位 NPC 中啟用 **3 位**主動搭話者：**Peetaria、Alex、健身老手 C**。原本左右兩位的姓名及資料綁定順序保留，再加入中間的一位；不是另行生成三位 NPC。Peetaria 沿用 `NPC_A.asset`、Alex 沿用 `NPC_B.asset`，目前專案只有這兩份對話資產，因此 C 共用 `NPC_A.asset` 的既有台詞，立繪沿用該 NPC 的現有動畫外觀。若場景已有個別設定對話的 `GymVeteranNPC`，會先保留註冊，個別資料優先。

多位 NPC 同時通過進度、距離、視線及狀態檢查時，優先選**最久未發起邀請**的角色（未邀請過者優先），同順位才比距離與固定 ID。接受、婉拒或讓邀請逾時都算該角色已獲得一次機會，避免最近的一位持續壟斷；一次仍只有一位持有邀請／對話名額。重新開始回合會清除輪替紀錄。

三位角色更新已在目前檔案的隔離副本，以 **Unity 6000.0.43f1 批次 Play Mode** 實際載入 gym 驗證：原 5 位 NPC 保留，3 位註冊且都有對話資料；0/5 時沒有邀請；透過既有 `CompleteStation("Squat")` API 達成首項器材條件後，移動測試玩家靠近各 NPC，由原 UI 按鈕接受邀請，依序確認 **Peetaria → 健身老手 C → Alex** 的 DialogueScene 身分與資料一致。三次全程保持 1/5，沒有重疊邀請或重複載入 DialogueScene。此為無畫面的自動 Play Mode 測試，未人工操作深蹲或檢視 Game View；輪替及選角另通過 803 項核心模型檢查，對話模型 1,737 項與 Runtime／Editor／Player 編譯也通過。場景修改前後的 334 個物件 ID 及本地引用完整，僅 Bridge 的 NPC 人數與第三份外觀資料有本次差異。

| 全回合有效交流 | 依序顯示的反思 | 之後才執行的預設漸降 |
| --- | --- | --- |
| 第 1 次 | 好像也沒那麼恐怖 | 3 秒共 -25 |
| 第 2 次 | 好像也沒那麼恐怖 | 3 秒共 -20 |
| 第 3 次起 | 好像也沒那麼恐怖 | 3 秒共 -10 |

次數跨 NPC 累計、重新開始回合歸零。反思期間保持當時焦慮；漸降不疊加環境減免。主場景震動／暗角、深蹲難度、跑步機倍率及 Reduce Motion 沿用第二階段。文字使用 Screen Space Overlay，不受相機震動影響。

## 建立可在 Inspector 編輯的對話 UI

停止 Play、等待編譯完成，保持原 `Assets/Scenes/gym.unity` 開啟。

1. 執行 **Tools → Gym → Visual Novel → Create or Repair DialogueScene**。
2. 工具先備份 gym、DialogueScene、Build Settings 與目前自訂 Build Profile（若有）至 `Backups/DialogueSceneSetup-…-UTC/`。已開啟的 Scene 另存編輯中內容的副本，包含尚未儲存的修改。
3. 工具暫開 DialogueScene，只補其 UI／引用／預覽文字，**只儲存 DialogueScene**，再回到原場景；若 DialogueScene 原本已開啟，則保留供編輯。
4. 再執行會重用同名 UI，保留既有位置、尺寸及美術引用，只補缺失。重複 Canvas／顯示元件、同名歧義、指向外部階層的引用會報錯，不會自動刪除你的物件。
5. 從 Project 開 `Assets/Scenes/DialogueScene.unity`，選 **DialogueCanvas → Visual Novel Dialogue View**。初次尚未執行工具時，Scene 只有這個 Canvas，子 UI 欄位可為 None；Awake 也會補建，但先跑工具才能在編輯模式查看完整引用／版面。

完成後的階層如下，不必手動增加 Canvas、NPC 或管理器：

```text
DialogueCanvas [Canvas / CanvasScaler / GraphicRaycaster / VisualNovelDialogueView]
├─ GymBackground
└─ SafeArea
   ├─ NPCPortrait
   ├─ PortraitPlaceholder
   ├─ DialoguePanel
   │  ├─ NamePlate / SpeakerName
   │  ├─ DialogueText
   │  ├─ ContinueHint
   │  ├─ ContinueButton / Label
   │  └─ Choices
   │     ├─ FriendlyReply / Label
   │     └─ DeclineReply / Label
   ├─ ReflectionPanel [ThoughtBubbleUI / CanvasGroup]
   │  ├─ InnerThoughtName
   │  ├─ ReflectionText
   │  └─ ReflectionHint
   ├─ AnxietyHUD
   │  ├─ AnxietyText
   │  └─ Track / Fill
   └─ ReduceMotion
      ├─ Checkmark
      └─ Label
```

View 的 UI 欄位對應上方同名物件，工具完成後應完整連接。`ReflectionPanel/ThoughtBubbleUI` 的 **Message = ReflectionText**，**Group = ReflectionPanel 上的 CanvasGroup**；不要拖入 gym 的 Thought UI。Overlay Canvas 的 Camera 留空正確；Scaler 為 1280×720、Scale With Screen Size、Match 0.5。`Characters Per Second = 28` 只控制對話，反思速度仍由原 Reflection Settings 控制。

正常遊戲沿用 gym 的 `EventSystem` 與 `Main Camera`。單獨從 DialogueScene 按 Play 只有預覽說明／返回按鈕；僅在找不到 EventSystem／相機時補此 Scene 所屬的預覽元件，隨 Scene 卸載。**完整測試前關閉 DialogueScene 預覽，只從 gym 開始 Play**；已手動載入時會拒絕重複載入並在 Console 報錯。

## NPC 立繪與對話資料

目前 `NPCOverthinkingSystem` 生成數量為 5，`GymAnxietyCore` 的 Veteran Count 為 3。既有系統在 Play 產生 `NPCOverthinkingSystem/GymNPC_1` 等，再從候選提升為老手，**不用額外建立 NPC**。

對目前自動老手，在停止 Play 時設定：

1. 匯入自己的角色 PNG；Inspector 的 **Texture Type = Sprite (2D and UI)**、單張圖的 **Sprite Mode = Single**，按 Apply。建議透明背景；UI 等比縮放立繪。
2. 選 **GymAnxietyCore → Gym Game Bridge → Automatic Dialogue Appearances**，Size 設 2。
3. Element 0 對應「健身老手 A」：填 Display Name、A 的 Portrait，Dialogue 拖 `Assets/Dialogue/NPC_A.asset`。
4. Element 1 對應 Alex，保留其姓名、立繪與 `NPC_B.asset`；Element 2 為「健身老手 C」，目前共用既有 `NPC_A.asset`。保留其他生成、巡邏及器材設定。
5. 儲存 gym、重新 Play。本次程式沒有預先寫入這些 gym 美術欄位，這一步由你指定要使用的角色圖。

Appearance 對應**本次註冊的 A／B**，並非固定 `GymNPC_1`／`GymNPC_2`；隨機位置可能影響候選。若已有編輯模式可見且帶 `GymVeteranNPC` 的固定 NPC，直接設該元件的 **Display Name / Dialogue Portrait / Dialogue Expressions / Visual Novel Dialogue**，個別設定優先。不要把該元件掛到玩家 **Circle**。

| 位置／欄位 | 用途、可否留空 |
| --- | --- |
| NPC.Dialogue Portrait／Appearance.Portrait | 可空，顯示該 NPC 的人形占位圖；有美術時指定自己的 Sprite。 |
| Dialogue Expressions／Expressions | 可空。每項填 expression 名稱與 Sprite，例如 `neutral`、`friendly`、`happy`，對應 Entry.Expression，不分大小寫。 |
| Visual Novel Dialogue／Appearance.Dialogue | 可空，使用上方三組隨機台詞與配對回覆。 |
| Data.Default Portrait | 可空，個別 NPC／自動外觀沒有立繪時使用。 |
| Data.Player Portrait | 可空，玩家說話／反思時顯示玩家；空時保留淡色的該 NPC 立繪。 |
| Data.Gym Background | 可空，半透明背景後方是原健身房；有背景 Sprite 時使用該圖。 |
| DialogueCanvas/NPCPortrait.Image.Source Image | 可空，執行期依發起 NPC 切換；**角色圖應設在 NPC／Appearance／Data**。 |

立繪順序：個別 NPC 表情 → 個別 NPC 預設立繪 → 自動外觀表情 → 自動外觀預設立繪 → Data.Default Portrait → 占位圖。姓名、內容與立繪都從發起對話的同一 NPC 取得，不在新 Scene 任意搜尋其他 NPC。

選取 `NPC_A.asset`／`NPC_B.asset` 編輯 **Entries**（Speaker、Expression、Text、Friendly Reply）、**Randomize Entries**、外層共用 **Friendly Reply** 及 **Decline Reply**。也可用 **Create → Gym → Visual Novel Dialogue** 建新資料。Speaker = NPC 使用該 NPC 姓名；Player 使用 Circle 的 `Player.playerName`（目前 Eva）。Entries 的 Text／Friendly Reply 支援 `{completed}`／`{total}`。空行略過，全空使用三組隨機預設；Randomize Entries 開啟時只抽 NPC 行，關閉時保留依序播放。玩家回覆優先採最後一個 NPC Entry 的 Friendly Reply，空白時才用外層共用值。

## 原 gym Inspector 與 Build Profiles

以下是磁碟檢查確認的現有引用，保持不變：

| 元件欄位 | 既有物件 |
| --- | --- |
| GymAnxietyCore/GymGameBridge.Player | `Circle` 上的 Player |
| GymGameBridge.Ui | `GymAnxietyCore/GymCoreCanvas` 上的 GymCoreUI |
| GymCoreUI.Overhead Dialogue | 同一 GymCoreCanvas 的 NPCOverheadDialogueView |
| Choice Panel／Choice Text | `VeteranChoice`／`VeteranChoice/ChoiceText` |
| Talk Button／Ignore Button | `VeteranChoice/TalkButton`／`VeteranChoice/IgnoreButton` |
| 原 Dialogue Panel／Friendly Text | `FriendlyDialogue`／`FriendlyDialogue/FriendlyText` |
| 原 Dialogue Close Button | `NPCDialogueControls/ContinueButton` |
| 原 Thought UI | `GymCoreCanvas/ThoughtBubbleCanvas`，保留 ThoughtPanel/Message 與 CanvasGroup |
| 原 Overhead Gameplay Camera | `Main Camera` |

原 FriendlyDialogue、Title、FriendlyText、NPCDialogueControls 保留相容，正式對話改由 DialogueScene 顯示；不要清掉引用或重跑整套 NPC／Anxiety Core 建立工具。`GymAnxietyCore/NPCDialogueController` 的 **Dialogue Scene Path = Assets/Scenes/DialogueScene.unity**，Talk／Ignore Key 保持 E／Q。

**GymGameBridge → Reflection Settings** 預設減免 25／20／10、Relief Seconds 3、反思速度 18、每句最少 2.5 秒、打完保留 1.5 秒。未序列化的新欄位使用預設，舊 Minimum Completed Stations = 0 也至少視為 1，不需為遷移覆寫 Scene。

開 **File → Build Profiles → Scene List**，確認 gym 與 DialogueScene 均啟用，gym 保持啟動場景。本次已追加全域清單；工具也補進**目前使用的**自訂 Profile（若開 Override Global Scene List），保留其他項目順序。日後切換其他自訂 Profile，請再跑工具或手動加 DialogueScene。既有 Treadmill 等其他 Scene 的啟用狀態不會被工具修改。

## Unity Play 驗收

下列是待操作的驗收，**本次未操作 Game View，也未在 Editor 執行原生排版檢查**。

1. 停止 Play，跑建立／補接工具兩次，再跑 **Tools → Gym → Visual Novel → Check Layout and UI**。後者只在臨時場景測重複初始化、16:9／16:10、TMP 分頁與引用防護，不儲存 Scene。確認 PASS 且無新錯誤。
2. 關閉對話 Scene 預覽，只從原 gym 開 Play。開局靠近 NPC 不邀請；用原 **深蹲（Squat）** 完成 5 次並返回，確認 1/5，以真正玩法驗證。
3. 在 DontDestroyOnLoad → GymGameManager → AnxietyManager 的既有測試 Inspector 按 **70**，保留「暫時固定焦慮」。只固定環境增減，方便量測反思漸降。
4. 選一位老手：先驚嘆號／內心話與邀請，E 才載入對話 Scene。姓名／立繪應匹配，玩家／其他 NPC 停止移動，交流數仍為 0。連按 E／點擊不應同影格連跳或開器材。
5. 讀完隨機選中的一句 NPC 台詞，選 E 友善，確認回覆符合上方配對表。讀完玩家回應，次數只加到 1。先播「好像也沒那麼恐怖」，**閱讀保持 70**，之後約 3 秒 **70 → 45**，才有返回按鈕。
6. 返回仍 1/5、玩家同位置／朝向、同一 NPC GameObject；NPC Leaving／Cooldown，不即刻再開。GymGameManager、AnxietyManager、EventSystem 沒有多一份。
7. 返回後留在老手感知範圍內，保持進度 1/5、不再操作其他器材，確認約 2 秒後同位或另一位 NPC 再次接近，不必離開範圍。完成第二次交流，姓名／立繪應匹配發起 NPC，每次重新從三句隨機抽選；同樣先播「好像也沒那麼恐怖」，閱讀保持 45，再 **45 → 25**。第三次起仍為這句反思、-10。

   三位角色驗收：完成任一原有器材（例如深蹲 5 次）並返回，維持 1/5，分別走到 NPC 活動區的左側、中央及右側，觀察 **Peetaria、健身老手 C、Alex** 的邀請；出生位置隨機，不保證貼近同一地點可同時遇到全部角色。等待 `!` 及邀請，E 接受後確認對話姓名與發起者一致，返回後至少等 2 秒。兩位以上都在 4 單位感知範圍且視線暢通時，剛邀請過者不應一直搶先；任何時刻只應有一個邀請及一份 DialogueScene。
8. 分別測邀請時 Q、接受後在 NPC 內容／選項／未讀完玩家回應時 Q／Esc；後者先讀禮貌回覆再返回。次數、反思、減免不增加。已友善完成後 Q 不能跳過反思。
9. 測 1280×720（16:9）、1280×800 或 1920×1200（16:10）的姓名、長文字分頁、選項、ReflectionText、焦慮 HUD。反思建議短句：會縮字至 18，超長內容省略，不支援反思分頁；長篇對話放 Entries。
10. 閱讀／漸降中暫停再恢復，進度應停住再接續。另測空立繪／資料、快速按鍵、NPC／對話元件停用；未完成不計次，已產生的反思由原系統保留接續。
11. 關閉固定焦慮，測 0／100 的主場景效果、原深蹲難度與跑步機倍率。Reduce Motion 跨場景共用，關閉震動但保留難度；對話文字固定。五項器材入口與完成進度逐項回歸。

現有 gym 的深蹲有五次操作小遊戲，獨立 `Treadmill.unity` 有 A／D 遊戲；其餘主場景路由保留原面板。`BikeInteraction`／`LegPressInteraction` 的既有 ID 和核心 Bike／LegPress 不一致，先前已存在，本次未改它們或新增玩法。

## 已執行的自動驗證

```sh
python3 Tests/run_visual_novel_tests.py
python3 Tests/run_anxiety_phase2_tests.py
python3 Tests/run_gym_core_tests.py
python3 Tests/run_squat_tests.py
python3 Tests/run_anxiety_update_tests.py
python3 Tests/run_npc_dialogue_tests.py
python3 Tests/run_overthinking_tests.py
python3 Tests/audit_visual_novel_scene.py
python3 Tests/audit_npc_ui_scene.py
python3 Tests/verify_chinese_font.py
python3 Tests/compile_unity_scripts.py
```

初版曾通過 11,082 項模型斷言。本次台詞更新重新執行對話及第二階段焦慮測試，共 **2,321** 項通過（對話 1,737、焦慮 584），加驗三種隨機分支、台詞與回覆不錯配、選定後不重抽、空資料預設，以及單句反思後才漸降。Scene／Build GUID、NPC_A/B 的配對內容與 gym 三組已序列化反思也通過稽核。

使用此 Unity 安裝的編譯器與 DLL，83 個 runtime、7 個 Editor、移除 UNITY_EDITOR 後的 83 個 Player 腳本編譯通過。這不是完整 Player Build；Additive 實際載入／卸載、原生 TMP 渲染、正式立繪、碰撞、音效與 Console 仍需上方 Unity 驗收。原生排版檢查已編譯、尚未在 Editor 執行；沒有關閉使用者開啟的 Unity 或另開程序寫同一專案。

## 本次檔案清單

| 既有檔案變更 | 用途 |
| --- | --- |
| `Assets/script/GymCore/NPCDialogueController.cs` | 原邀請／輸入攔截接 Scene 請求，完整回應後完成交流、返回沿用 FSM。 |
| `Assets/script/GymCore/GymVeteranNPC.cs` | 個別立繪、表情、對話資料欄位，原行為保留。 |
| `Assets/script/GymCore/GymGameBridge.cs` | 自動 A／B 外觀、載入／返回互動鎖。 |
| `Assets/script/GymCore/AnxietyManager.cs` | 允許對話 Scene 暫接反思，保留去重、暫停、漸降。 |
| `Assets/script/GymCore/AnxietyPhase2Models.cs` | 新反思呈現政策介面，原反思模型不重寫。 |
| `Assets/script/GymCore/GymInnerThoughts.cs` | 返回接回原內心話 UI。 |
| `ProjectSettings/EditorBuildSettings.asset` | 追加 DialogueScene。 |
| `Tests/verify_chinese_font.py` | 加驗新對話資料的中文字。 |
| `Docs/NPCInteraction2Setup.md`、`NPCUIReferencesSetup.md`、`AnxietyPhase2Setup.md` | 更新流程指引，保留歷史紀錄。 |

| 新增檔案 | 用途 |
| --- | --- |
| `Assets/Scenes/DialogueScene.unity` | 單一 Canvas／View，子 UI 由工具或 Awake 補接。 |
| `Assets/script/GymCore/VisualNovelDialogueCoordinator.cs` | 既有管理器上的 Scene 切換、保留／恢復及清理。 |
| `Assets/script/GymCore/VisualNovelDialogueData.cs` | ScriptableObject、表情／外觀與請求。 |
| `Assets/script/GymCore/VisualNovelDialogueModels.cs` | 可測試的文字、選項、完成、返回狀態。 |
| `Assets/script/GymCore/VisualNovelDialogueUIFactory.cs` | 重用／補接 UI、字型、配置與引用防護。 |
| `Assets/script/GymCore/VisualNovelDialogueView.cs` | 畫面、輸入、立繪、反思與焦慮 HUD。 |
| `Assets/script/GymCore/VisualNovelPortraitGraphic.cs` | 原創人形占位圖。 |
| `Assets/Editor/VisualNovelDialogueMenu.cs` | 備份、建立／補接及目前 Build Profile 設定。 |
| `Assets/Editor/VisualNovelDialogueChecks.cs` | 不儲存 Scene 的原生 UI／排版檢查。 |
| `Assets/Dialogue/NPC_A.asset`、`NPC_B.asset` | 兩組可選樣板，未自動寫入 gym。 |
| `Tests/VisualNovelDialogueTests.cs`、`run_visual_novel_tests.py`、`audit_visual_novel_scene.py` | 新流程測試與序列化稽核。 |
| `Docs/VisualNovelDialogueSceneSetup.md` | 本說明。 |

新增 Unity 腳本、Scene、Dialogue 資料／資料夾附 `.meta`，既有 GUID 不變。備份另附 `changes.patch`、`verification.json` 記錄本次差異、檔案保留與結果。持續資料限同次執行，不包含關閉程式的磁碟存檔或腳本熱重載。
