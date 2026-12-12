@echo off
chcp 65001 >nul
 echo This file is a development specification for Codex. Do not execute it.
exit /b 0

========== 給 VS Code Codex 閱讀的開發需求：Gym絕內耗 - 角色成長變身系統 ==========

【任務目標】
遊戲「Gym絕內耗」有五項健身器材，玩家 Adam 每完成兩項不同器材，就播放一次變強壯的視覺特效，並永久（本次遊玩期間）切換到下一階段的角色外觀。
所有階段的角色圖片、動畫、特效，都要讓開發者在 Unity Inspector 自行拖入，不要寫死圖片路徑或角色外觀。

【最重要的安全要求】
1. 先檢查實際專案架構、Scene/Prefab/Player（目前可能叫 Circle）、現有五項進度管理器、器材完成事件、NPC 蛋白粉跳過器材邏輯、Animator 與 SpriteRenderer；先列出真正使用的元件名稱和資料流，避免憑空假定類別/API 存在。
2. 先備份會修改的 Scene、Prefab、腳本；保留既有 gym、DialogueScene、StartScene、IntroScene、五項器材小遊戲、角色移動、NPC FSM、焦慮值、對話、BGM 系統。
3. 不要重新建立第二個完成進度管理器，不要重設任務數量或小遊戲進度，不要改寫移動控制器。要訂閱既有的「器材完成」事件，或在完成事件真正發生的位置做最小修改。
4. 確定每項不同器材只計算一次；重玩同一項、反覆場景切換、OnEnable 重複訂閱不應重複增加或播放變身。

【變身階段與觸發條件】
第 0 階段：完成 0～1 項：維持原本 Adam 外觀。
第 1 階段：首次完成總進度 2/5：播放第 1 次變身特效，替換成稍微強壯的 Adam。
第 2 階段：首次完成總進度 4/5：播放第 2 次變身特效，替換成更強壯的 Adam。
完成第 5 項：保留第 2 階段外觀，照原本的 5/5 通關機制執行；可預留獨立勝利特效欄位但不要自動引入第三個變身階段。
不限定器材順序，判定以現有完成進度為準。若 NPC 的蛋白粉可直接將器材標記為完成，預設應跟官方進度保持一致；提供 Inspector 的 CountSkippedAsCompleted 開關（預設 true），如現有管理器無法區分跳過方式，先向開發者回報限制，不可自行破壞既有進度模型。

【Unity Inspector 必須能自訂】
請設計清楚的 Serializable 角色階段資料（例如 TransformationStage[] 或 stage0/stage1/stage2），在 Inspector 可直接拖入：
- Stage Name（初始、初階增肌、進階增肌）
- Appearance Sprite（Sprite：適用單張 PNG）
- Optional Animator Controller（RuntimeAnimatorController：適用各階段有走路/待機動畫的情況）
- Optional Visual-only Prefab（若專案使用每階段不同角色視覺 Prefab，應不含玩家碰撞與輸入控制）
- Transformation VFX Prefab / ParticleSystem（可為每階段指定不同變身粒子/閃光/光圈）
- Optional Transformation SFX（短音效，可留空）
- Effect Duration、Flash Duration、演出文字（例如 LEVEL UP / 力量提升）等可調數值。
- Player Visual SpriteRenderer / Animator 引用，必要時分離玩家邏輯主物件和純美術子物件。
不要強制所有欄位都必填。未指定 Stage Sprite、Animator 或 VFX 時要安全降級，不要報 NullReferenceException。

【外觀更新與 Animator 相容】
- 如果角色有 Animator，先確認原本的動畫是否每一幀覆寫 SpriteRenderer.sprite；不能僅在腳本設一次 sprite 卻立刻被動畫覆蓋。
- 有動畫素材時，優先切換對應的 RuntimeAnimatorController 或使用原有專案相容的 Sprite Library/Animator Override 方法；只有靜態圖則允許停用視覺 Animator / 使用單張 Sprite，但不可停用玩家移動邏輯。
- 動畫需維持 Idle、Walking 等原有功能（如果目前有），變身後也必須能正常走路。
- 不改變 Player 根物件 transform、Rigidbody2D、Collider2D、Trigger、Tag、Layer、NPC 與器材互動碰撞；如果要做放大動畫，僅縮放角色視覺子物件，避免影響物理判定。
- 正確保留 SpriteRenderer sorting layer/order、角色朝向、材質與層級。

【變身演出】
首次達成 2/5 或 4/5 時，在合適時機於玩家身上播放可視化變身演出（例如：閃光 -> 光圈粒子 -> 短暫角色放大回彈 -> 換成新外觀 -> 提示「Adam 變得更強壯了！」）。
- 尊重現有場景切換：如果器材完成事件在小遊戲 Scene 內發生，先記錄 PendingTransformation；返回 gym、玩家視覺物件已載入後再播放，不要在已卸載的場景上操作玩家。
- 播放過一次的階段不要在下一次進入 gym 時重新播放，但要套用正確階段的外觀。
- 演出期間避免因時間縮放 Time.timeScale、焦慮攝影機震動或對話而無法結束；UI 不可跟著攝影機亂晃。
- BGM 必須連續播放，不得停止或重播；變身 SFX 使用獨立音源或現有 SFX 管理器播放一次即可。
- 選擇適當的緩衝，避免立即和 NPC 對話窗、結算 UI、健身器材提示重疊。變身結束後正常回復玩家控制，不可卡住。

【跨場景與進度同步】
- 優先從現有單一事實來源取得已完成的器材 ID/數量，不建立另一份會和既有 5/5 不一致的進度。
- gym -> DialogueScene -> gym、gym -> 小遊戲 -> gym 往返時，外觀階段保持正確，不回到原本體型。
- 進入 StartScene/IntroScene 與開始新遊戲的重置時機須遵循現有流程；若有 New Game API，隨同其重置；不要把 PlayerPrefs 當成唯一資料來源，除非既有系統有存檔要求。
- 提供初始化 / 載入場景後 RestoreAppearanceSilently 與確實達門檻時 PlayTransformationOnce 的分離機制。

【測試 / 驗收】
1. 0/5 與 1/5：原外觀，沒有特效。
2. 2/5：只播放一次變身 1，顯示在 Inspector 指定的 Stage 1 圖片或動畫。
3. 3/5：維持 Stage 1，沒有再次變身。
4. 4/5：只播放一次變身 2，顯示 Stage 2 圖片或動畫。
5. 5/5：保留 Stage 2，原本通關功能正常。
6. 完成順序任意、重複完成同項、跳過器材（如有）、在場景中斷時不重複觸發。
7. 變身後 Player 正常移動，NPC、焦慮、器材 E 互動及 Collider 不受影響。
8. 跳過 Scene / 再次返回 gym，套用外觀但不重播特效。
9. Inspector 換成自己的 PNG、動畫 Controller 與 VFX Prefab 時，不需更改程式碼就能更換外觀。
10. 至少有安全的 Editor / Debug 測試方法模擬 2/5、4/5，不要永久篡改正式存檔和任務進度，正式版可關閉。

【交付方式】
- 請先列出真實的現有進度事件、Player 物件、SpriteRenderer/Animator、相關 Scene 與建議改動點，再進行最小幅度實作。
- 編譯檢查，不能將編譯成功宣稱成 Game View 實際驗收成功。
- 列出所有修改的腳本與 Inspector 必填/選填欄位。
- 用繁體中文按 Hierarchy -> Inspector 的操作順序，一步一步教我怎麼把自己準備的 Adam 三個階段 Sprite、Animator Controller、VFX 拖入欄位，並測試 2/5 與 4/5 變身。
- 若目前玩家的外觀由特定動畫架構控制，請先說明最佳整合方案，不要盲目直接設定 SpriteRenderer.sprite。

========== 規格結束 ==========
