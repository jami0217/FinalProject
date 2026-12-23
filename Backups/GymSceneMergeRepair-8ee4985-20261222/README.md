# gym.unity：8ee4985 合併修復紀錄

修復只套用本機 `Assets/Scenes/gym.unity`；沒有提交、推送或改寫分支歷史。腳本及場景 .meta/GUID 保留。

## 原因與來源

- HEAD/main：`8ee49856ae2712e8ed8bbf8443551833128f1ea1`，Merge branch prettyeva。
- 第一父提交/main：`e91a8bc30f19c5faf37830471c6af9ab8d2c4bc6`，idk；場景沒有衝突標記。
- 第二父提交/prettyeva：`0f6044835f645a09342e672b7a7bb8f5e30206d9`，frameandnpctalk；場景已有 4 處 Updated upstream / Stashed changes 衝突。
- 共同祖先：`5dc639b9cd88b345b24c7dcdedabc7c26631c9ad`；場景也已有 2 處舊衝突。
- 修復前本機 gym 與 8ee4985、第二父提交的場景完全相同。因此不是只在本機發生的衝突，直接重新 checkout HEAD 仍會壞。

## 三方合併與保留內容

先整理共同祖先及 prettyeva 場景中的舊標記以建立可解析的輸入，再用 Unity 6000.0.43f1 的 UnityYAMLMerge 將共同祖先、main 父提交、frameandnpctalk 父提交三方合併。NPC C 名稱改用 Unity 慣用的 Unicode escape 表示，顯示文字不變。

- 保留 main 的玩家 Adam、動畫 visual、相機階層、Gym Room Prefab、地板、器材互動區與碰撞、UI/IntroStory 版面，以及 Amelia/Bob 的 NPC 動畫 Prefab 綁定。
- 保留 frameandnpctalk 的 3 位主動搭話者、4 秒冷卻、完成第一項器材解鎖、不必走出範圍、UI 字級與重新開始文案。
- 保留先前的 GymDepthSortingSetup；玩家腳底引用接回有效的 visual SpriteRenderer，補回指向 main 房間根的 stripped GameObject 引用。
- 成功標題保留 Stashed changes 的「達成傲人好身材！」，搭配 main 的既有版面與樣式。
- 啞鈴互動區及根物件清單沿用 main 已更新、能對應實際器材美術與階層的版本。舊場景中失效的房間、玩家引用不帶回。

結果包含 main 的全部 334 筆物件資料，加上排序初始化器與既有房間根引用，合計 336 筆唯一 fileID。NPC 搭話及排序腳本沒有回退或覆寫。

## 已完成驗證

- UnityYAMLMerge 三方合併及最終檔案解析通過。
- 無 <<<<<<<、=======、>>>>>>>；fileID、元件歸屬、父子雙向連結、SceneRoots 均有效。
- NPC UI、DialogueScene/Build Scenes/對話資產引用稽核通過。
- 核心 803 項、對話 1737 項模型檢查通過；Runtime、Editor、Player 腳本編譯通過。
- 在目前檔案的隔離副本以 Unity 6000.0.43f1 無畫面模式實際載入 gym：編輯模式 Hierarchy 有原玩家、相機、NPCSpawner、5 個器材互動物件，排序引用有效且沒有 Missing Script。
- Play Mode 成功初始化 5 位現有 NPC，其中 Peetaria、Alex、健身老手 C 3 位具有對話資料；玩家與全部 NPC 都建立腳底排序元件。見 unity-play-mode-result.txt。
- 此次驗證場景載入、階層及初始化，沒有人工檢視圖像遮擋或操作小遊戲。

## 回到 Unity

停止 Play。若目前記憶體中的 gym 是空場景，不要把空場景存回檔案；在外部修改提示按 Reload，或從 Project 重新開啟 Assets/Scenes/gym.unity。其他尚未儲存的有效編輯先另存副本。

確認 Adam（含 Main Camera）、Gym Room、GymAnxietyCore、NPCOverthinkingSystem 及器材都在 Hierarchy。NPC 由原 Spawner 在 Play 產生，編輯模式看不到 GymNPC_1 等執行期物件屬正常。

完成任一器材後回到 gym，保持 1/5 即可測 Peetaria、Alex、健身老手 C 的搭話、4 秒冷卻及單人對話；再走過跑步機或 NPC 的上下左右，檢查腳底遮擋與 E 互動。

本資料夾中的 *.unity 是刻意保留的修復前備份，仍含原始衝突，不要拿它們取代修復後的 Assets/Scenes/gym.unity。
