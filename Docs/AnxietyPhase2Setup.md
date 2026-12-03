# 第二階段焦慮系統 2.0：反思、漸降與器材回饋

> 後續已接上獨立 DialogueScene：反思與漸降在對話 Scene 完成後才返回 gym。數值、句庫及器材效果保留；目前對話流程與驗收請先看 [視覺小說對話說明](VisualNovelDialogueSceneSetup.md)。以下為第二階段原始紀錄。

> 最新台詞調整已將第一次、第二次及後續反思統一為「好像也沒那麼恐怖」，仍先讀完才漸降，減免 25／20／10 不變。下方不同反思句庫為當時的歷史設定。

已完整閱讀根目錄 `Unity2D_Anxiety_Phase2_Codex.cmd`，只當作需求文字，沒有執行命令。修改前快照：`Backups/AnxietyPhase2-20261203-035650/`，含 176 個檔案及 `sha256-before.json`。

本次不改寫 Scene／Prefab、不新增 NPC、不替換玩家或現有 UI 引用。開始時 `gym.unity` 與 LiberationSans fallback 字型已有工作區修改；以快照當時的內容保留，不還原成 Git 舊版。

## 實際專案結構與整合範圍

- `GymAnxietyCore/GymGameBridge` 負責場景接線；`GymGameManager` 原本就使用 DontDestroyOnLoad。焦慮、反思進度、交流次數都由它上面的**同一個 AnxietyManager** 保存，沒有第二個持續管理器。
- `NPCDialogueController`、`GymVeteranNPC`、頭頂 `NPCOverheadDialogueView` 沿用第一階段。保留「完成第一項器材才接近 → 邀請 → E 接受／Q 婉拒 → E 翻頁／完成」；Q／Esc 中斷不算有效交流。
- 場景 `深蹲` 物件的 Equipment ID 是 `Squat`。原深蹲 UI 由既有流程開啟；本次只接難度與玩法條震動，五次完成、力竭恢復、Space、返回確認等規則保留。
- 獨立 `Assets/Scenes/Treadmill.unity` 有真正 A／D 跑步機；主健身房的 Treadmill 路由仍是原完成／返回面板。啞鈴、健身車、腿推機也沒有可確認的專屬操作模型，不把它們當作已完成的新玩法。
- 原 `BikeInteraction`／`LegPressInteraction` 序列化 ID 與核心 `Bike`／`LegPress` ID 存在差異；本次不改器材配置。這些器材的專屬玩法及 ID 整理仍待後續。

## 新流程

```text
NPC 頭頂友善台詞，玩家讀過最後一頁並按 E 完成
    ↓ 有效完成事件／唯一互動 token（同次只計一次）
NPC 離開、玩家恢復移動
    ↓ 玩家「心裡話」介面依序反思，焦慮值暫時保持
反思讀完
    ↓ 三秒 Smoothstep 漸降；Bar、震動、暗角、操作倍率隨值改變
恢復一般焦慮增減
```

| 全回合有效交流次數 | 依序顯示的反思 | 預設漸降 |
| --- | --- | --- |
| 第 1 次 | 他剛剛是在幫我加油嗎？ → 原來不是來嘲笑我的嗎？ | 3 秒共 -25 |
| 第 2 次 | 其實好像也沒想像中可怕。 | 3 秒共 -20 |
| 第 3 次以上 | 正向句庫輪替，避免連續重複 | 3 秒共 -10 |

次數跨不同 NPC、同一次 Play 的不同 Scene 累計；重新開始回合會歸零。接近、邀請、單純按 E、翻頁、Q／Esc 取消、NPC 停用／被刪除都不增加次數。

新介面會確認 NPC 當頁氣泡已在可讀位置呈現，才讓 E 繼續／完成，避免快速按鍵在內容尚未顯示時直接結算。若 NPC 移出鏡頭而無法繼續，可用 Q／Esc 取消，不會觸發反思。

反思佔用原玩家內心話介面，暫停普通負面內心話與新的 NPC 邀請，**不鎖住玩家移動**。反思期間不疊加環境回復或小遊戲加減，保留當時值；漸降期間也不疊加其他減免，避免把敘事的 -25 變成不可預期的大扣除。

暫停、反思文字／Canvas／元件停用或 Scene 卸載，會保留文字與進度；閱讀階段只在字幕可顯示時計時。切入小遊戲會暫停反思，返回後接續。若進入沒有玩家內心話 UI 的獨立 Scene，尚未讀完的反思保留到回到有 Core UI 的場景；已讀完後的漸降仍由持續管理器保存與執行。所有減免最終 clamp 到 0，不重複扣除。

## Inspector 設定

停止 Play，選原 **GymAnxietyCore → Gym Game Bridge**。既有 Player、Ui、Stations、NPC 候選與對話引用保持原值，不需重跑建立 Canvas／NPC 的選單。

新增 **Reflection Settings**：

| 欄位 | 預設／用途 |
| --- | --- |
| First Reduction / Second Reduction / Later Reduction | 25 / 20 / 10 |
| Relief Seconds | 3 秒，三次使用同一時長 |
| Characters Per Second | 18；設 0 可整句立即出現，但仍保留閱讀時間 |
| Minimum Line Seconds | 2.5，每句最少顯示時間 |
| Hold After Typing Seconds | 1.5，打字完成後留給玩家閱讀 |
| First Thoughts / Second Thoughts / Later Thoughts | 已填入要求的反思句子，可擴充；空資料使用安全預設 |

設定在回合開始／第一個有效交流前套用；交流開始後跨 Scene 不會重新建立計數或換掉正在播放的內容。要完整測試修改的敘事參數，重新進入 Play。

同一元件 **Anxiety Settings**：

| 欄位 | 預設／作用 |
| --- | --- |
| Initial Value | 20 |
| Increase Per Second / Recovery Per Second | 8 / 3，NPC 確實發現／接近／等待才上升 |
| Tense / Anxious / High Threshold | 25 / 50 / 75，對應平穩、緊張、焦慮、高焦慮 |
| Maximum Difficulty Multiplier | 1.35，指針硬上限另限制為 1.5 |
| Maximum Timing Window Reduction | 0.2，即最高焦慮時約保留 80% 綠區；硬下限倍率 0.65 |
| Mistakes Before Increase / Mistake Increase | 連續第 2 次起每次 +2，單次上限 +5 |
| Success Reduction | 原深蹲成功動作 -1；力竭恢復不額外刷減免 |
| Freeze Anxiety During Minigames | 保留開啟；暫停環境增減，小遊戲自己的小幅成功／失誤回饋仍可生效 |

舊 `Friendly Reduction = 40` 只保留 Scene 資料相容用途，**立即友善減免 API 已移除**；請改用 Reflection Settings 控制這次的量。舊預設 30／60 與震動 30／60／80 會在執行期升級為新四級門檻，不改寫 Scene；自訂門檻依安全排序保留。

既有 UI 路徑已由磁碟 Scene 檢查確認有效：

| 功能 | 既有位置 |
| --- | --- |
| NPC 姓名／內容 | `GymAnxietyCore/GymCoreCanvas/FriendlyDialogue/Title`、`FriendlyText` |
| E 繼續按鈕 | `GymAnxietyCore/GymCoreCanvas/NPCDialogueControls/ContinueButton` |
| 玩家反思文字 | `GymAnxietyCore/GymCoreCanvas/ThoughtBubbleCanvas/ThoughtPanel/Message` |
| 玩家內心話顯示元件 | `ThoughtBubbleCanvas` 上的 `ThoughtBubbleUI`；沿用原 Message／Canvas Group |
| 暗角／焦慮 HUD／減少動態 | 原 `GymCoreCanvas` 對應物件，不重新建立 |

反思時間由持續管理器控制，因此 `ThoughtBubbleUI.Display Duration` 仍只控制原普通內心話，沒有蓋掉反思的閱讀時長。

## 主場景與器材效果

- 原 `AnxietyEffectsController` 保持只在 `GymGameManager` 上訂閱渲染，場景上的同類元件仍是 Inspector 預設。相機渲染前暫時偏移矩陣、渲染後還原，不寫入永久 transform。
- **GymAnxietyCore → Anxiety Effects Controller → Shake Profile** 可調四級像素振幅、Pixel Limit、Response Seconds；Shake Frequency Hz 預設仍為 2。所有場景與 UI 玩法使用同一持續效果服務的偏移。
- 深蹲進入後，原 `GymGameManager/SquatMinigameUI/Panel/TimingBar` 在 Play 自動取得 `AnxietyGameplayMotion`；只移動玩法條，姓名、字幕、回數、按鍵及返回按鈕保持固定。高焦慮加快指針、縮小實際綠區，判定與顯示使用相同區域；不疊乘縮小、不修改五次目標或力竭恢復次數。
- 獨立跑步機保留 A／D、進度與重試；高焦慮體力流失倍率僅增加到 1.1。交替按錯鍵／失敗有小幅焦慮回饋，成功有小幅緩和。Retry 不清空焦慮。原進度條／體力條使用同一震動偏移，Start／Retry、說明固定。
- 跑步機在原 Canvas 補上／重用 `AnxietyStatus`、`ReduceMotion`、`AnxietyVignette`，沒有新增 Canvas。主場景與跑步機的 Reduce Motion 同步；它關閉震動，但不關閉難度倍率。
- 原暗角繼續作為不依賴額外 URP 套件的可用替代；未新增魚眼或修改渲染管線。
- `AnxietyManager.Current`、`GameplayModifiers`、`ShakeIntensity`、`DifficultyModifier` 與 `GameplayModifiersChanged` 提供共用接口。只有占位面板的器材沒有可調指針／節奏規則，保留接口待其玩法完成後接入，不捏造五種操作難度。

`AnxietyManager` 在 Play 的 Inspector 額外顯示交流次數、Reflecting／Relieving／Idle、難度倍率與目標震動強度。管理器仍位於 **DontDestroyOnLoad → GymGameManager**。

## 一位既有 NPC ＋一項深蹲：Game View 驗收

以下為人工操作步驟，**目前尚未實際操作 Game View**。

1. 開原 `Assets/Scenes/gym.unity` 按 Play。若有兩位老手，只選其中一位測試；也可在 Play 中停用另一位的 `GymVeteranNPC` 元件，保留其漫遊元件與 GameObject。不要新增／刪除 NPC，也不必存 Scene。
2. 開局貼近 NPC 不應邀請；先用原 `深蹲` 器材完成 5 次，返回健身房，確認原進度為 1/5。
3. 在 DontDestroyOnLoad 的 AnxietyManager Inspector 按 **70**，維持「暫時固定焦慮」。這只固定環境增減，不會阻止本次反思漸降，方便精確比較。
4. 靠近選定老手：先邀請，E 才出現友善台詞。尚未完成時交流次數保持 0；Q 婉拒／Esc 取消也保持 0。走開、等冷卻、重新進入再測接受。
5. 讀完 NPC 最後一頁按 E：NPC 離開，玩家可移動；原「心裡話」依序顯示兩句指定反思。**閱讀期間仍為 70**，字幕完成後約 3 秒漸降到 **45**，交流次數只增加到 1。
6. 同一 NPC 回家／冷卻後，先拉開感知範圍再靠近，完成第 2 次友善交流：出現「其實好像也沒想像中可怕。」；讀完後 **45 → 25**，次數為 2。快速連按不重複計次或額外減免。
7. 閱讀／漸降中暫停，數值和文字進度應停住；恢復後接續。在閱讀中進入深蹲，字幕收起，返回後接續；切換場景再返回也不能重開第一次或重扣一次。
8. 關掉固定焦慮。將焦慮設 100，再開原深蹲：玩法條震動、速度較快、綠區較窄，但黃區成功／力竭恢復仍可完成 5 次。勾選減少動態，震動停下而難度保留。
9. 用既有 Inspector 的測試切換按鈕進 `Treadmill`，確認同一焦慮值、條形玩法震動、暗角、固定按鈕及減少動態；返回 gym 不歸零。此測試切換不是新增正式器材跳轉／成功返回流程。
10. 測焦慮 0／100、反思期間停用／恢復 Thought UI、Q／Esc、NPC 停用、核心停用與重新開始。重新開始應清空交流次數／反思與進度，並再次要求先完成第一項器材。

## 自動驗證與實際限制

```sh
python3 Tests/run_anxiety_phase2_tests.py
python3 Tests/run_gym_core_tests.py
python3 Tests/run_squat_tests.py
python3 Tests/run_anxiety_update_tests.py
python3 Tests/run_npc_dialogue_tests.py
python3 Tests/run_overthinking_tests.py
python3 Tests/audit_npc_ui_scene.py
python3 Tests/verify_chinese_font.py
python3 Tests/compile_unity_scripts.py
```

新增純模型整合以一位 NPC、同一焦慮來源和一項深蹲驗證：接受不計次、先兩句反思後 -25、第二次 -20、後續不連續重句、唯一 token 去重、看不到 UI／暫停保留進度、佇列、不低於零、最大難度仍可過五次。這些是可執行的模型測試，**不代表 Unity Game View、物理碰撞、實際字幕渲染或 Scene 切換已實測**。

交流次數／反思進度跨 Scene 保留於同一次遊戲回合，不包含關閉程式後的存檔、結束 Play 或腳本熱重載。沒有新增磁碟存檔系統。

## 檔案修改

| 檔案 | 用途 |
| --- | --- |
| 新 `AnxietyPhase2Models.cs` | 可測試反思序列、去重／佇列、漸降與共用操作倍率。 |
| 新 `AnxietyGameplayMotion.cs` | 只震動原玩法 RectTransform，還原偏移，無累積漂移。 |
| `AnxietyManager.cs` | 原單一來源承接事件、持續回合資料、反思播放／漸降、遊戲回饋事件。 |
| `GymCoreModels.cs`、`AnxietyShakeProfile.cs`、`AnxietyHUD.cs` | 四級門檻、安全倍率、舊預設遷移與 HUD 顏色。 |
| `NPCDialogueController.cs`、`NPCOverheadDialogueView.cs` | 有效友善完成事件、互動 token、頁面呈現確認，取消直接扣 40。 |
| `GymGameBridge.cs`、`GymInnerThoughts.cs`、`ThoughtBubbleUI.cs` | 沿用場景接線／玩家內心話，管理器控制反思、可見字數與暫停，避免搶字幕。 |
| `SquatGameModel.cs`、`SquatMinigameController.cs`、`SquatMinigameView.cs` | 指針／綠區安全倍率、失誤／成功回饋、原 TimingBar 震動。 |
| `TreadmillGame.cs`、`TreadmillPresentationLayout.cs` | 共用數值、有限體力倍率、原玩法條震動、同 Canvas 的狀態與減少動態。 |
| `Assets/Editor/GymCoreMenu.cs` | 原 Inspector 顯示反思／交流／倍率；不新增完成交流的作弊入口。 |
| `Tests/AnxietyPhase2Tests.cs`、`run_anxiety_phase2_tests.py`、`AnxietyUpdateTests.cs`、`GymCoreModelTests.cs` | 新整合測試、四級震動邊界，以及移除立即減免後的緩衝期驗證。 |

新腳本附獨立 `.meta`，原 GUID 不變。沒有修改玩家控制、NPC 巡邏／生成、器材碰撞設定、Scene／Prefab、原字型、套件或 ProjectSettings。
