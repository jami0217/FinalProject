# 震動太快與中文字缺字修正

修改前備份：`Backups/ShakeSpeed_ChineseFont-20261127-172833/`，包含當時的腳本、Scene、Prefab、字型資產與完整 SHA-256 清單。沒有重設前一次已完成的功能，也沒有改寫 Scene、Prefab、原字型檔或全域 TMP Settings。

## 原因與處理

- 舊 Scene 存著 `shakeFrequency: 12`。只更改程式的初始值，Unity 仍會讀回 12。因此改用新序列化欄位 **Shake Frequency Hz = 2**，約為前版速度的六分之一；振幅、焦慮分級與遊戲判定維持原值。
- 核心 Canvas 有指定 Noto，但其他介面不一定繼承；跑步機多個文字仍使用 LiberationSans，無法顯示繁體中文。新建 UI 在套用字型前也曾先指定 LiberationSans。
- Noto TMP 字庫為 1024×1024、90 點、Dynamic，卻未開啟 Multi Atlas；填入更多中文字時有容量不足的風險。
- 現在由共用字型服務引用**專案既有** Noto OTF，在 Play 建立私有的 Dynamic TMP 字庫，啟用 Multi Atlas、預先驗證繁體中文字元。各畫面使用同一個字庫；場景卸載不會提早銷毀小遊戲還在使用的字型／材質。系統字型僅作最後備援。

## 修改檔案

| 檔案 | 修改 |
| --- | --- |
| `Assets/script/GymCore/AnxietyEffectsController.cs` | 新增 2 Hz 的 `Shake Frequency Hz`，取代 Scene 儲存的舊 12 Hz 欄位，保留強度與相機還原邏輯。 |
| `Assets/script/GymCore/ChineseFontProvider.cs`（新增） | 共用字型來源、CJK 驗證、私有動態圖集及生命週期管理；切換字型時也更新文字材質。 |
| `Assets/Resources/GymChineseFont.asset`（新增） | 連到原有 Noto OTF／TMP Asset，讓主畫面與獨立小遊戲都能讀取，不需要複製 16 MB 的字型檔。 |
| `Assets/script/GymCore/GymCoreUI.cs` | 核心 Canvas 改用共用字型，移除局部產生／銷毀系統字型的流程。 |
| `Assets/script/NPC/ThoughtBubbleUI.cs` | NPC 內心話共用字型與材質，顯示時不再改回不同的系統字型。 |
| `Assets/script/Squat/SquatMinigameController.cs` | 僅修改字型取得與釋放方式；原計分、輸入、五次完成規則不變。 |
| `Assets/script/Squat/SquatMinigameView.cs` | 套用字型時同步更新相符的材質。 |
| `Assets/script/GymCore/TreadmillPresentationLayout.cs` | 修正中文文字的字型；保留有效的 Cubic 11 中文字型及英文文字原樣式。 |
| `Assets/script/GymCore/GymCoreFactory.cs` | 建立文字時先指定中文字型，再設定文字。 |
| `Assets/script/NPC/NPCOverthinkingFactory.cs` | NPC／石頭提示的 TMP 文字建立時使用共用字型。 |
| `Assets/script/Squat/SquatMinigameUIFactory.cs` | 深蹲文字建立時使用共用字型。 |
| `Assets/script/GymEquipmentInteractable.cs` | 舊 OnGUI 器材標籤明確指定 Noto 原字型。 |
| `Assets/script/GymGameManager.cs` | 舊 OnGUI 備援提示／按鈕指定中文字型，不修改器材完成事件。 |
| `Tests/verify_chinese_font.py`（新增） | 直接讀取 OTF 的 Unicode cmap，檢查現有腳本／Scene 用到的中文字及 Resources 引用是否有效。不是 Game View 渲染測試。 |

新增腳本、Resources 資料夾與設定資產均有自己的 `.meta`；既有 GUID 不變。

## Unity 操作

1. **先停止 Play**，等 Unity 完成重新編譯與匯入，再按 Play，讓新的序列化欄位與共用字庫重新初始化。
2. 選取 `GymAnxietyCore → AnxietyEffectsController`，確認 **Shake Frequency Hz = 2**。還想更慢，可設為 **1**。不要再找舊的 Shake Frequency = 12。
3. Play 中即時調整請選 `DontDestroyOnLoad → GymGameManager → AnxietyEffectsController`；要保存速度，退出 Play 後把同樣數字填回原 `GymAnxietyCore` 元件。
4. 在 Project 選取 `Assets/Resources/GymChineseFont.asset`，Inspector 應有：
   - **Source Font**：`Assets/TextMesh Pro/Fonts/NotoSansCJKtc-Regular.otf`。
   - **Font Asset**：`Assets/TextMesh Pro/Fonts/NotoSansCJKtc-Regular SDF.asset`。
   這兩項已接好；若匯入尚未完成，請等候，不必重建場景或重新下載字型。
5. `GymCoreCanvas → GymCoreUI → Chinese Font` 可以保留原 Noto TMP `.asset`，留空也會用共用設定。深蹲與內心話不用逐個重新拖拉字型。
6. 在 **Game View／Play 模式**檢查「焦慮、完成器材、深蹲、返回健身房、心裡話」；再切換跑步機確認中文規則。檢查新產生的文字、打開對話與完成進度時是否也正常。
7. 可清除 Console 的歷史訊息後重新測試，區分改動前留下的 LiberationSans 缺字警告。不要只看舊警告判斷新執行結果。

本次是 Play 模式的共用字型修正，沒有把 Scene 中每個 TMP 欄位永久重存。因此編輯模式的 Scene View 若仍沿用舊文字字型，不能代表 Play 模式仍然缺字；請用上述 Game View 測試。

## 驗證範圍

已檢查 Resources 的字型、TMP Asset、腳本 GUID 與原始 Font Data 引用，並執行 Unity DLL 編譯及既有模型測試。實際相機速度觀感、TMP 材質顯示及 Game View 輸出仍需在 Unity 依上述步驟確認；未宣稱已實際操作 Game View。
