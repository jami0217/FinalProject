# NPC 頭頂 UI：引用、初始化與驗收

> 後續正式對話改用獨立 DialogueScene，原頭頂 UI 引用保留相容。新增 Scene／立繪設定請看 [視覺小說對話說明](VisualNovelDialogueSceneSetup.md)，以下保留原引用修復紀錄。

> 新的對話後反思及焦慮漸降請見 [第二階段設定](AnxietyPhase2Setup.md)；不需重建這份文件已接好的 UI。

這份文件對應目前 `Assets/Scenes/gym.unity` 的實際物件名稱。使用既有 `GymAnxietyCore` 與 `GymCoreCanvas`，不必再執行建立 Anxiety Core 的選單。

## 檢查結果與備份

本次修改前備份位於 `Backups/NPCUIWiring-20261202-020907/`，含當時 Scene、程式、設定及 SHA-256 清單。本次沒有直接改寫 `.unity`／`.prefab`；玩家 `Circle`、`NPCOverthinkingSystem`、五項器材、小遊戲與字型的現有設定保留。

磁碟上的 Scene 已有：

```text
GymAnxietyCore
  GymCoreCanvas
    FriendlyDialogue
      Title
      FriendlyText
      ContinueButton
        Label
    VeteranChoice
      ChoiceText
      TalkButton
        Label
      IgnoreButton
        Label
    ThoughtBubbleCanvas
    AnxietyVignette
```

`GymGameBridge.ui`、`GymCoreUI.overheadDialogue` 及頭頂顯示元件的四個 UI 欄位，在目前磁碟版本確實為空；必要的舊面板、文字及三個按鈕已有引用。磁碟中的 Gameplay Camera 也仍為空，與你在 Inspector 指定 Main Camera 的狀態可能不同；工具會保留並備份未儲存的 Inspector 設定，不會把它覆蓋成磁碟舊值。

## 哪些 None 可以留空

下表的「可留空」指 **Edit Mode、初始化前**；不是指 Play 後仍可以缺少實際物件。

| 元件／欄位 | Edit Mode 可留空？ | 自動處理／初始化後對應 |
| --- | --- | --- |
| Gym Game Bridge → Ui | 可以 | 先找子物件 GymCoreUI，再找同 Scene 唯一的 GymCoreUI；本場景為 `GymAnxietyCore/GymCoreCanvas`。找不到或不明確時報錯，不建立 Canvas。 |
| Gym Core UI → Overhead Dialogue | 可以 | 使用同一 `GymCoreCanvas` 上的 `NPCOverheadDialogueView`；沒有元件才在原 Canvas 加一份。 |
| NPC Overhead Dialogue View → Gameplay Camera | 可以 | 使用焦慮系統的遊戲相機，再備援 Main Camera；已指定 Main Camera 時保留。 |
| Speech Panel | 可以 | 綁定 `GymCoreUI.Dialogue Panel`，即 `FriendlyDialogue` 的 RectTransform。 |
| Speaker Name | 可以 | 重用 `FriendlyDialogue/Title` 的 TMP；缺少時才補建。 |
| Message | 可以 | 綁定 `GymCoreUI.Friendly Text`，即 `FriendlyDialogue/FriendlyText` 的 TMP。 |
| Fixed Controls | 可以 | 在原 Canvas 重用或補建 `NPCDialogueControls`，放原 `ContinueButton`。 |

`Speech Panel` 和 `Message` 的來源是 `GymCoreUI`；不要把它們另外指定成不同面板或文字。工具遇到這種衝突會先停止，不覆蓋現有引用。

以下 `GymCoreUI` 引用必須存在，否則對話控制器無法正常綁定；初始化工具可以重用同名物件補接，真的缺件才建立：

| 必要欄位 | 現有物件 |
| --- | --- |
| Choice Panel / Choice Text | `VeteranChoice` / `VeteranChoice/ChoiceText` |
| Talk Button / Ignore Button | `VeteranChoice/TalkButton` / `VeteranChoice/IgnoreButton` |
| Dialogue Panel / Friendly Text | `FriendlyDialogue` / `FriendlyDialogue/FriendlyText` |
| Dialogue Close Button | 原 `FriendlyDialogue/ContinueButton`；工具執行後移至 `NPCDialogueControls/ContinueButton`，仍為同一個 Button。 |

`Thought UI`、`Vignette`、焦慮／進度 HUD、字型、通關畫面等既有引用不會被工具改成其他物件。`Interaction Panel`、`Equipment Panel` 等器材顯示欄位仍依原 `GymCoreUI.EnsureViews()` 在 Play 準備，本次工具不重建或修改器材 UI。

## Unity Editor 操作

1. **停止 Play**，等待程式編譯完成，保留你目前 Inspector 中尚未儲存的設定；不需先把 Main Camera 清空。
2. 在 Hierarchy 選取 **`GymAnxietyCore`** 或其 **`GymCoreCanvas`**。不要選 Project 視窗中的 Prefab，也不要在 Prefab Mode 執行。
3. 執行 **`Tools > Gym > Initialize NPC Overhead UI (Reuse Existing)`**。也可選 `GymCoreCanvas`，在 `NPC Overhead Dialogue View` Inspector 按 **「備份並連接既有 NPC 頭頂 UI」**。
4. 工具先檢查引用與重複名稱，再建立 `Backups/NPCOverheadUI-…-UTC/`：
   - `OnDisk/gym.unity`：執行前磁碟版本及原 `.meta`。
   - `InEditor/gym.unity`：執行前編輯中的版本，包含尚未儲存的 Inspector 改動。
   - 如果任一必要備份失敗，停止初始化。
5. 查看 Console 的完成訊息與備份路徑。工具不會自動儲存或重載原 Scene，整次操作可用 **Edit > Undo Initialize NPC Overhead UI** 還原。
6. 選取 **`GymAnxietyCore`**：`Gym Game Bridge → Ui` 應為 `GymCoreCanvas (Gym Core UI)`；原 Player 應仍為 `Circle`，Stations 的五個 ID 與其他數值不變。
7. 選取 **`GymCoreCanvas`**，確認：
   - `Gym Core UI → Overhead Dialogue` 指向同物件的 `NPCOverheadDialogueView`。
   - `Speech Panel` → `FriendlyDialogue`。
   - `Speaker Name` → `FriendlyDialogue/Title` 的 TMP。
   - `Message` → `FriendlyDialogue/FriendlyText` 的 TMP。
   - `Fixed Controls` → `NPCDialogueControls`。
   - `Gameplay Camera` 保留你的 `Main Camera`，或在空白且只有一個 MainCamera 時補接。
8. 再執行相同工具一次，確認沒有出現第二份面板、文字或按鈕，接著自行 **Cmd+S** 儲存目前 Scene。

初始化後的新增／移動位置：

```text
GymAnxietyCore/GymCoreCanvas
  FriendlyDialogue                    ← 原面板
    RoundedSpeechBackground           ← 缺少才建立
    Title                             ← 原姓名文字
    FriendlyText                      ← 原訊息文字
  NPCDialogueControls                 ← 缺少才建立
    SpeakerAndPage
    ContinueButton                    ← 移動原按鈕，引用與事件保留
      Label
  NPCSpeakerMarker                    ← 一個 RectTransform，不是 Canvas
    Notice                            ← 「!」TMP
  VeteranChoice                       ← 原選項區
    ChoiceText
    TalkButton
    IgnoreButton
```

`FriendlyDialogue`、控制列、驚嘆號與選項預設隱藏，Play 時依狀態顯示，因此初始化後在 Scene View 看不到氣泡不代表沒有建立。

按鈕的 On Click 事件仍由 `NPCDialogueController.Bind()` 在 Play 註冊，不要額外手動加一次。工具不加第二個對話控制器，也不更換你既有的自訂按鍵；預設操作是 E 回應、Q 婉拒。

目前磁碟 Scene 原本有四個 Canvas：`GymCoreCanvas`、它下方的 `ThoughtBubbleCanvas`、`NPCOverthinkingSystem/ThoughtBubbleCanvas`、`NPCOverthinkingSystem/StoneTrigger/ExclamationCanvas`。這些是原有物件，不要為了「只留一個 Canvas」而刪除它們；本工具的要求是**不增加新的 Canvas**。

如果 Console 指出有多份 GymCoreUI／相同名稱，或不同欄位共用同一物件，請先明確指定／修正引用後再執行。工具不會自動刪除物件、Unpack Prefab 或重建核心。

## Play 測試

1. 按 Play，選 `GymCoreCanvas` 的 `NPC Overhead Dialogue View`：**IsBound / IsReady 都應為 True**，四個 UI 引用不應再是 None。元件、Canvas 及父物件的啟用狀態也需開啟。
2. 開局 0/5 時，接近老手也不應搭話。先完成任一項器材並返回健身房，再接近老手，確認 `!`、內心話、焦慮變化；等待時只顯示「想搭話」與 E／Q 選項，不先顯示友善台詞或對話框。
3. E 接受後才出現 NPC 姓名、友善台詞與對話框，原 `ContinueButton` 在固定控制列；E 翻頁／完成，Q 或 Esc 取消。若一開始按 Q 婉拒，不應顯示對話框。友善完成後先顯示玩家反思，再漸降焦慮。
4. 在器材旁測試：E 回應 NPC 時不開小遊戲；結束當幀也不開，之後新的 E 才使用器材。
5. Q 婉拒、直接走開、停用 NPC：氣泡與選項收起，玩家恢復操作；另一位 NPC 不會搶換說話者。
6. 測試長中文、長姓名、相機邊界與 1280×720／800×600，檢查換行／分頁與 HUD 避讓。
7. 測原五項器材進度與現有小遊戲，確認玩家 `Circle` 控制、器材／NPC 設定與原流程正常。
8. Console 不應再有 `Dialogue UI references are incomplete` 或 `NPC overhead UI could not bind`；若有，檢查上方必要引用和 IsBound，而不是再建立 Canvas。

本次另外修正初始化判斷：`GymGameBridge` 的較早執行順序可能在顯示元件完成啟用前綁定對話。現在 **IsBound** 表示接線成功，**IsReady** 表示接線完成且元件可顯示，控制器不再因為元件尚未啟用就永久判定引用不完整。

## 檢查工具與驗證範圍

- `Tools > Gym > Validate NPC UI Setup (Temporary Scenes)`：在新建的拋棄式附加 Scene 中檢查重複執行、缺件補建、Undo／Redo、相機引用保留、非作用中 Canvas、衝突引用與執行期 Bind。完成後關閉測試 Scene、回到原 Scene；不初始化或儲存原 Scene。
- `python3 Tests/audit_npc_ui_scene.py`：唯讀檢查磁碟 `gym.unity` 的必要引用與 Canvas／對話控制器數量；可帶其他 Scene 路徑。可選 None 不會被錯報為失敗，未儲存的 Inspector 修改不在此檢查範圍。
- `python3 Tests/compile_unity_scripts.py`：編譯 Runtime、Editor、移除 UNITY_EDITOR 的 Runtime，輸出在暫存目錄。

本次已完成磁碟 Scene 引用檢查及三組腳本編譯；必要引用有效。尚未在你目前開啟的 Unity 中執行上述 Editor 測試選單或操作 Game View，因此不把編譯成功當作實際 UI／Undo 驗收通過。
