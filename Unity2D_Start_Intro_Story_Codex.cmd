# Unity 2D 健身遊戲：Start 畫面與圖片劇情開場（給 Codex 閱讀，請勿直接執行）
# 本檔是 UTF-8 中文需求文件；副檔名 .cmd 只為延續既有交付方式，不是可執行 Windows 批次指令。

【目前專案】
- Unity 2D 遊戲，主要場景名稱為 gym，另有 DialogueScene 與五項器材小遊戲場景。
- 已有玩家移動、NPC FSM/對話、焦慮系統、健身進度、BGMManager/GymAudioManager 與 NPC Voice 等系統。
- 部分音訊系統曾發生衝突，請保留目前已經能播放的 BGM 與對話時音量降低、回 gym 恢復音量、跨場景不重播的行為。
- 使用者要開場：啟動遊戲先顯示 Start 封面（遊戲名稱、開始遊戲），接著以連續圖片與短文字介紹主角背景，播放完才切換到 gym 正式遊玩。

【第一階段：先檢查與保護】
1. 列出實際 Scene 與 Scene List、目前啟動場景、常駐管理器及所有相關腳本。
2. 檢查 Git 狀態；備份預計修改的 Scene、Prefab、腳本，保留 .meta/GUID，不覆蓋團隊現有內容。
3. 在既有場景上做最小修改，優先新增獨立 StartScene（或 MainMenuScene）和 IntroScene；如果單場景多 Panel 更適合既有架構，請解釋並採用一致方案。
4. 不要修改玩家移動、NPC 行為、焦慮運作、小遊戲操作或 DialogueScene。

【啟動畫面 StartScene】
1. 用 Canvas + TextMeshPro 建立簡潔的開始頁面，包含：遊戲名稱（暫用「勇敢踏出第一步」；容易從 Inspector 修改）、副標「不要讓別人的眼光阻止你」、按鈕「開始遊戲」。
2. 可加入背景圖與按鈕操作提示（滑鼠點擊；Enter/Space 可選），但不需要在本階段製作美術素材。預留可以拖入背景圖片、Logo 的 Inspector 欄位。
3. 加入正確的 Canvas Scaler，參考 1920×1080、Match Width Or Height，能在 16:9、較窄視窗正常顯示，不讓文字超出邊界。
4. 開始按鈕只可觸發一次，按下後淡出畫面再進入背景劇情頁。

【角色背景圖片 IntroScene】
1. 用資料驅動方式（序列化陣列或 ScriptableObject，依現有專案選擇）定義 4～6 個故事畫面，每頁包含 Sprite、說明文字、可選顯示秒數。
2. 一頁一張主要圖片和一句到兩句精簡文字，使用者之後可以自行將 Assets 中圖片拖進 Inspector；沒有圖片時顯示不報錯的佔位底色/文字，不憑空生成素材。
3. 預設劇情文案（可直接在 Inspector 編輯）：
   (1)「我一直想變得更有自信，也想擁有理想的好身材。」
   (2)「可是，每次想到健身房裡的陌生人，我就有點害怕。」
   (3)「他們會不會覺得我很奇怪？會不會嘲笑我的動作？」
   (4)「我站在健身房門口，猶豫了很久……」
   (5)「但如果永遠不開始，就永遠不會知道自己能走多遠。」
   (6)「今天，我決定先踏出第一步。」
4. 預設採玩家點擊「下一頁」/按 Space 推進；可選自動播放，預設每頁 3～5 秒，並提供 Skip Intro 略過；要支援快速切換且避免連按造成同時多次切場景。
5. 每頁進出淡入淡出（約 0.3～0.5 秒，可調）；可加頁數進度如 1/6；文字需支援繁體中文 TMP 字型，不要使中文顯示方框。
6. 最後一頁按「進入健身房」或自動播放完畢，載入 gym；不能直接跳入 DialogueScene 或小遊戲。

【遊戲狀態與音效整合】
1. Start/Intro 為一局遊戲的新開始；只在玩家按「開始遊戲」時建立/重設一局必要的狀態，避免回到 gym 時再次清除器材進度、玩家位置或焦慮值。不要擅自清除持久化存檔。
2. 根據目前 GymAudioManager 的真實 API 整合，不要憑空假設方法存在。保留唯一 BGMManager，不建立第二個常駐 AudioManager，也不要在 Start/Intro 中重複播放相同 BGM。
3. 若專案從 gym 啟動才建立 BGMManager，需要設計最小安全調整，使從 StartScene 正常啟動時仍可播放背景音樂（可在 StartScene 建立/引用唯一管理器，避免 gym 再產生重複），或明確說明 Inspector/Prefab 如何設定。
4. Intro 換場景時 BGM 不應意外中斷或從頭播放；進 DialogueScene 時既有 ducking 還要正常，回 gym 音量恢復。
5. NPC Voice 與此功能無關，請勿修改 NPC 逐字音效除非發現啟動流程造成的直接錯誤。

【場景清單與編輯器交付】
1. 在 Unity 6 的 Build Profiles > Scene List（舊版為 Build Settings > Scenes In Build）加入並啟用 StartScene、IntroScene、gym、DialogueScene 及既有小遊戲場景。
2. 建議順序：StartScene 索引 0、IntroScene 索引 1、gym 索引 2；但場景切換應使用名稱，避免其他既有場景 index 改變導致錯誤。不要移除或停用團隊原有場景。
3. 若無法安全地以程式配置場景 UI/Prefab，請提供精確逐步 Unity Hierarchy / Inspector 指南，包括 Button OnClick、圖片 Sprite 欄位、TMP Font Asset、Canvas Scaler、Scene List；不可聲稱已自動配置但實際未完成。

【驗收測試】
A. 從 StartScene 按 Play：看到名稱、開始按鈕。
B. 點開始：進入 IntroScene，圖片＋文字按順序顯示。
C. 下一頁、返回上一頁（可選）、略過及連點不會導致錯誤或重複載入。
D. 最後進入 gym：玩家與 NPC、五項器材、焦慮值、操作正常。
E. BGM 保持正常；從 gym 切 DialogueScene 仍可降低音量，返回恢復，小遊戲不重播。
F. 遊戲從場景清單索引 0 建置後也能正常啟動（不能只測 Editor 直接打開 gym）。
G. Console 無因新功能造成的紅色錯誤，UI 文字不重疊、圖片未指定也不崩潰。

【工作方式】
- 先回報實際找到的程式、場景及最小修改計畫，再開始實作。
- 實作後附上新增/修改檔案清單與繁體中文 Unity Inspector 操作步驟。
- 如果只能靜態檢查或編譯，請明確說明未實際執行 Unity Game View，不得宣稱已完成實測。
