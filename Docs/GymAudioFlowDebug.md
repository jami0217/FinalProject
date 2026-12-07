# BGM 淡降與 NPC 逐字音效：實際問題、修正及診斷

## 內心話心跳音效

最新規則：**內心話出現，或 AnxietyManager 的實際焦慮值增加時，播放 heartbeats.mp3 並同步壓低 BGM**。一般音量 0.6，心跳期間倍率 0.3，目標為 **0.18**，沿用原 0.7 秒淡變。

焦慮持續上升會讓心跳持續播放／循環；數值每幀更新只延長效果，不會重播開頭。最後一次上升後預設保留 1 秒再停止，避免短暫無變化造成斷音。數值下降、持平或重新開始回合不會觸發新的上升效果；ResetRound 會清除上升效果。

BGM 現在合併「對話場景、內心話面板、焦慮上升」三種理由，取目前需要的最低倍率，不會相乘變成幾乎靜音。內心話結束但焦慮仍上升、或心跳結束但仍在對話中，都維持低音量；所有條件結束後才淡回 0.6。

設定位置為 **BGMmanager → GymAudioManager → Inner Thought Heartbeat**：Heartbeat Volume 控制心跳音量（0.5）、Heartbeat Bgm Volume Ratio 控制音樂倍率（0.3）、Anxiety Heartbeat Hold Seconds 控制停止上升後的保留時間（1 秒）。現有心跳與 NPCVoice 音源、歌曲、Scene 路徑不變。備份：`Backups/HeartbeatBgmDuck-20261207-105155-UTC/`。

本次測試共 **107 項音訊整合斷言通過**，包含真正 AnxietyManager 的 SetValue 通知、連續上升不重播、下降／重設不誤觸發，以及三種壓低理由重疊時的正確恢復。另跑對話與焦慮回歸測試、C# 編譯；沒有操作 Game View 聽測。

已連接 `Assets/music/heartbeats.mp3`。主場景的一般內心話，以及對話完成後的反思，皆由原 `ThoughtBubbleUI` 在文字出現時啟動心跳與 BGM 壓低；文字收起／元件停用時解除該面板的效果，其他有效理由仍會保留。反思的 `ShowManaged` 每幀更新只調整字數，不會每幀重播心跳。原內心話仍不播放對話逐字短音。

使用原 **BGMmanager** 上獨立的 Heartbeat Source，與 BGM／NPCVoice 分開，不會切斷 NPC 或玩家的對話音效。已補存 **Heartbeat Clip = heartbeats.mp3**、**Heartbeat Volume = 0.5**，無需另建音樂管理器。停止 Play，保存未存修改的副本後重新開啟 `gym` 即可測試；音量可在 **BGMmanager → GymAudioManager → Inner Thought Heartbeat → Heartbeat Volume** 調整。

新增的音檔 `.meta` 及 gym 接線只增加心跳資產引用與一個 AudioSource，既有 NPCVoice 子物件、BGM／語音來源、對話資料及器材設定保留。備份：`Backups/InnerThoughtHeartbeat-20261207-103653-UTC/`。

測試時先在主場景觸發內心話，再完成一次友善交流看反思；兩者出現時應有心跳及較低的 BGM；收起且焦慮不再上升後才停止並恢復音量。Console 搜尋 `Heartbeat started` 可查看播放者／音源。切換面板時，舊面板 Hide 不會誤停新面板的心跳；對話的 0.6 → 0.18 → 0.6 與 NPC／玩家逐字音效保留；現在一般內心話與焦慮上升也會壓低音樂。下方「內心話靜音」的歷史說明僅指不播放對話短音，現在另有心跳效果。

音訊整合測試目前共 **85 項斷言通過**，涵蓋一般內心話、反思每幀刷新不重播、收起／停用停止、面板擁有權、獨立音源及 BGM 回歸；另有 1,737 項對話模型斷言及 C# 編譯通過。尚未實際操作 Game View 聽測。

這次沿用 `GymAudioManager`、原 `BGMmanager`、原 BGM 檔及 DialogueScene 流程，沒有建立另一套音樂系統、AudioMixer 或 Canvas。修改前備份：`Backups/GymAudioFlow-20261205-105718-UTC/`，附原始檔案、SHA256、差異與驗證紀錄。

## NPCVoice 逐字事件接線更新

目前 NPC 與玩家回答**共用同一個 NPCVoice 音源、同一份短 PCM 音效與每三字一次的頻率**。標點、空白及內心話保持靜音；快轉補字不連發音效。無需更改 Inspector，停止 Play、等待編譯完成再測即可。本次只調整對話事件與 View 接線，未改音樂管理器、音量或 Scene；備份為 `Backups/PlayerDialogueAudio-20261207-102431-UTC/`。

### 最新：播放請求有觸發，但對話仍聽不到聲音

最近 Editor.log 已記錄 `source=NPCVoice`、`eligibleCharacters=16 beeps=5`，所以事件與音源引用已到達播放函式。原播放方式卻是每次從約 2.184 秒素材的開頭播放、80ms 後強制 Stop，下一次再 Stop／重播開頭；有播放請求不代表這段截取真的可聽。

現在 `GymAudioManager` 會把原素材讀成 PCM，由 `NpcVoiceBlipBuilder` 選出能量較高的短片段、調整峰值並加短淡入淡出，再播放這個記憶體中的短音。移除時間到就 Stop 的計時器，讓短片段在音訊執行緒自然播完；它仍在播放時不再把它截斷重播。若來源無法讀取或全為靜音，使用非靜音的短提示音備援，避免只有成功 Log。

原素材、NPCVoice 引用、每三個有效字元的頻率、標點與內心話過濾都保留。BGM 混音方法、場景切換及任何 Scene 檔沒有改動，不需要重新設定 Inspector。停止 Play、等編譯完成後再進 NPC 對話即可。備份：`Backups/NpcVoiceAudibility-20261205-123851-UTC/`。

Console 現在應顯示 `VoicePCM prepared`（含截取位置、duration、RMS、peak、是否 fallback），以及 `Beep PCM playback requested`。這些資料可確認送出的音訊含有效波形；它仍不等同已驗證你的實際喇叭輸出。本次未操作 Game View 聽測。

真正顯示 NPC 文字的是 `DialogueScene/DialogueCanvas` 上的 **VisualNovelDialogueView**，其 Dialogue Text 指向 `SafeArea/DialoguePanel/DialogueText`。它透過 **VisualNovelDialogueModel.Tick** 推進字數，原玩家內心話則使用 ThoughtBubbleUI，並非同一條打字路徑。

最近的既有 Editor.log 曾記錄 `eligibleCharacters=9 beeps=3`，證明先前有執行到音效通知；但更晚一次 Init 為 `voice=NONE`。因此不能把目前問題說成完全沒有通知。此次改用明確事件接線，並補上現成 NPCVoice 的空引用處理，保留已正常運作的 BGM。

```text
VisualNovelDialogueModel.Tick：在 NPC 或玩家台詞自然打字時發 DialogueCharactersRevealed(first, end)
    → VisualNovelDialogueView.OnDialogueCharactersRevealed
    → 套用可見字數、使用 TMP 完整排版時快取的字元
    → GymAudioManager.NotifyNpcCharacterRevealed(character)
    → 略過標點／空白／控制字，每 3 個有效字播放一次短音
```

View 在接線時訂閱、停用時解除，重複 Wire 不會重複訂閱。內心話、暫停、未呈現的頁面及 E／Space 補完整句都不發打字事件；玩家回覆與 NPC 台詞走相同事件；翻頁使用各自的 TMP 字元索引，不重播前頁聲音。

若已把確認可播放的 **NPCVoice AudioSource** 拖到 GymAudioManager 的 **Voice Source**，程式保留該引用。若留空，會尋找目前已存在、名稱恰為 `NPCVoice` 的唯一音源，不另建音源、不改它的階層；找到多個時會警告並要求明確指定。只有 NPC Beep Clip 留空時，才採用該音源已有的 Clip。新的 `VoiceBinding reused existing NPCVoice` Log 可確認接到哪個音源 ID。

本次更新不修改任何 Scene、BGM 音源／歌曲、音量淡變或場景事件方法。備份為 `Backups/NpcTypingAudio-20261205-120056-UTC/`。停止 Play、等待編譯後重新測試即可，不必重跑音樂或對話 UI 初始化工具。Console 搜尋 `GymAudio`，應可看到 Typing notification、VoiceBinding（僅空引用補接時）及 Beep played。實際聽感仍需在 Unity 驗證。

## 修正前確認的問題

| 查到的證據 | 對執行流程的影響 |
| --- | --- |
| 磁碟 `gym.unity`：`BGMmanager` 有一個 AudioSource，Play On Awake 開、Loop 開、Volume = 1；舊 AudioController 已停用。所有 Scene／Prefab 都沒有 GymAudioManager 引用。 | 音樂由 AudioSource 自動播放，這份存檔沒有執行音量淡降的管理器。只新增 C# 檔案不會自動執行它。 |
| 最近 Editor.log 兩次出現 `DontDestroyOnLoad only works for root GameObjects or components on root GameObjects.`，堆疊指向 `GymAudioManager.Awake` 原第 36 行。 | 最近 Play 的確執行過管理器，但掛在子物件。這與磁碟 Scene 不同，不能把兩者當作同一份已保存設定。 |
| VisualNovelDialogueView 更新 `maxVisibleCharacters`，但完全沒有呼叫 `NotifyNpcCharacterRevealed`。 | NPC 台詞會逐字出現，音效 API 卻永遠收不到通知。 |
| 管理器只訂閱 `sceneLoaded`。Coordinator 採 Additive 載入、SetActiveScene，返回時只 UnloadSceneAsync(DialogueScene)。 | 返回不會重新觸發 gym 的 sceneLoaded，因此缺少恢復 BGM 的路徑；載入別的附加 Scene 還可能錯誤恢復。 |
| 原 AudioController.Start 設 clip、loop、Play、DontDestroyOnLoad，沒有任何 volume 寫入，也沒有實例防護。 | 沒有證據證明舊程式每幀覆蓋音量；但同時啟用／反覆載入時可能重播或多一個播放來源。不能只因看見兩種腳本就斷言已經同時播放。 |
| `Assets/music/music.cs` 定義的類名卻是 AudioController。 | 檔名不一致會妨礙 Unity 的 MonoBehaviour 資產識別。已更名 AudioController.cs，保留原 `.meta` GUID 和引用。 |

Editor.log 也有實際載入 DialogueScene 的紀錄，所以不能宣稱 Scene 完全沒載入。修正前沒有 callback 診斷 Log，無法從舊 Log 證明當時哪個實例訂閱了事件、操作了哪個 AudioSource。新 Log 會顯示實例 ID、音源 ID、事件、目前值與目標值。

## 最小接線修正

- 在原 **BGMmanager 根物件** 加上同一支 GymAudioManager，保留原 BGM AudioSource 與歌曲。只增加一個獨立語音 AudioSource，兩者隨同一音樂根物件保存。
- 原 AudioController 保持停用；即使誤啟用，它也會把播放權交給 GymAudioManager。重複管理器會記錄雙方 ID、停止自己獨立的播放來源並移除重複元件，不會刪除其所在的玩家／相機／UI 物件。
- 監聽 `sceneLoaded`、`sceneUnloaded`、`activeSceneChanged`，依「是否仍有載入的 DialogueScene」計算混音。音量以 unscaled time 淡變，正常 0.6、對話倍率 0.3，故目標是 **0.6 → 0.18 → 0.6**，淡變 0.7 秒；不重播 BGM。
- 逐字顯示對 NPC 與玩家新出現的 TMP 字元共用同一音效通知；內心話不播放。標點／空白略過，每 3 個有效字播放一次。E／Space 補完整句不會一次噴出整串音效，換頁重設計數，返回／停用即停止語音。
- 語音沿用專案的 `freesound_community-weird-alien-talking-102375.mp3`（約 2.184 秒），從有聲波形建立約 0.08 秒的短 PCM，交給音源自然播完，不再以 80ms 計時器強制中止；沒有改寫原音檔。另一份 8.098 秒素材未改動。
- 缺少 Voice Source／NPC Beep Clip 會明確警告，但不再連帶停用 BGM 淡降。缺 BGM Source／BGM Clip 則報錯並停用管理器。
- 音量若被 Inspector 或其他程式改掉，會出現 `VolumeChanged`，不會用每幀強制覆寫來掩蓋衝突。

NPC FSM、對話選項、指定的三組台詞／玩家回覆、反思先顯示再降焦慮、玩家控制與器材小遊戲未改寫。DialogueScene 資產本身沒有變更，只補上它所用 View 的音效呼叫。

## Inspector 確認

停止 Play。若 Editor 還有尚未儲存的修改，先另外保存副本，再重新開啟磁碟的 `Assets/Scenes/gym.unity`，避免把舊的暫存音樂設定存回去。這次只局部更新 BGMmanager 的元件與音源，不需重建其他系統。

選 **BGMmanager**，應看到：

| 欄位／元件 | 目前設定 |
| --- | --- |
| Transform | 位於 Hierarchy 根層，不在 GymAnxietyCore 或 DialogueCanvas 底下。 |
| AudioController | 停用，保留舊引用。 |
| GymAudioManager | 啟用，只留這一份；其他物件上的暫存副本請移除該元件。 |
| BGM Source | 原本帶歌曲的第一個 AudioSource。 |
| Voice Source | 同一物件上第二個 AudioSource，與 BGM Source 不同。 |
| BGM Clip | 原 `ファミコン風…Otona Blue 8bit…mp3`。 |
| NPC Beep Clip | `freesound_community-weird-alien-talking-102375.mp3`。 |
| Normal Bgm Volume / Dialogue Volume Ratio / Fade Seconds | 0.6 / 0.3 / 0.7。 |
| Dialogue Scene Name | `DialogueScene`，名稱須與場景一致。 |
| NPC Beep Volume / Characters Per Beep / NPC Beep Seconds | 0.5 / 3 / 0.08，可自行微調聲音長短與音量。 |
| Log Diagnostics | 開啟，驗收後可關掉一般 Log；必要錯誤／警告仍會顯示。 |
| 兩個 AudioSource | 啟用、Mute 關、Play On Awake 關；原 BGM Loop 開、Voice Loop 關，執行時設為 2D。Voice 的 Source Clip 可以為 None，因為由 PlayOneShot 指定素材。 |

不要再在 DialogueScene 新增音樂管理器或 AudioListener；正常沿用保留的 gym Main Camera 上的 AudioListener。

## Play 與 Console 驗收

1. **從 gym 開始 Play**，清空 Console，搜尋 `GymAudio`。應看到 Init，root 是 BGMmanager、BGM／voice 各有不同 ID，音量 0.600，以及已訂閱三種 Scene 事件的紀錄。不應再有原生 DontDestroyOnLoad 子物件警告。
2. Play 中選 DontDestroyOnLoad 下的 **BGMmanager → GymAudioManager**，元件選單執行 **Log Audio State**。會列管理器、舊 AudioController、所有 AudioSource、AudioListener 的 volume／pause。應只有一個有效管理器、一個播放 BGM 的循環音源。
3. 用原流程完成一項器材，接受 NPC 邀請。Console 應依序出現 `sceneLoaded name=DialogueScene mode=Additive`、`Mix dialogue=True … target=0.180`、`Fade complete volume=0.180`。activeSceneChanged 也會記錄，但不會重開同一淡變。
4. 等 NPC 自然打字，應看到 `Typing notification received`、第一次建立片段時的 `VoicePCM prepared`，以及 `Beep PCM playback requested …`。不逐字刷 Log；每頁只記第一個通知／第一聲及換頁統計。少於 3 個有效字沒有聲音是目前頻率設定。
5. 玩家回覆應有和 NPC 相同的逐字音效，內心話則保持靜音；快速補完整句不應密集播放。原三組台詞配對與「好像也沒那麼恐怖」先讀完才降焦慮的流程保留。
6. 返回時先看到 activeSceneChanged 回 gym，此時 DialogueScene 尚在載入清單，音量可以暫留 0.18；接著 `sceneUnloaded name=DialogueScene`、`target=0.600`、`Fade complete volume=0.600` 才是完整返回流程。BGM 不應重頭播放。
7. **Test NPC Beep** 使用和對話完全相同的短 PCM。若見 `BeepBlocked`，檢查元件啟用、Voice Source、Clip、Mute、NPC Beep Volume。檢查 `VoicePCM prepared` 的 RMS／peak 應大於零，再對照 Log Audio State 的 Source 音量、AudioListener.pause／volume，以及 Editor 的 Mute Audio 與電腦輸出裝置。僅看見 playback requested 仍不能證明喇叭有聲音。
8. 若出現 `Duplicate`，點 Log 查看重複物件與實例 ID；若出現 `Legacy fallback`，代表沒有 GymAudioManager；若出現 `VolumeChanged`，用 source ID 對照 Inspector，追查改寫者。不要同時開兩套音源來補救。

## 已驗證與限制

```sh
python3 Tests/run_gym_audio_tests.py
python3 Tests/audit_gym_audio_scene.py
python3 Tests/run_visual_novel_tests.py
python3 Tests/audit_visual_novel_scene.py
python3 Tests/compile_unity_scripts.py
```

音訊測試執行的是本專案真正的 GymAudioManager／AudioController／VisualNovelDialogueModel／NpcVoiceBlipBuilder，使用模擬 Unity Scene 與 AudioSource API，**71 項斷言**通過。測試包含 NPC／玩家共用同一音源及同一份 PCM、玩家每三字觸發一次而內心話靜音；除原混音、字元頻率與事件接線外，也包含「前 80ms 全靜音」素材的非靜音截取、自然播完不被 Stop、保留原音檔資料、單聲道靜音／右聲道有聲、無資料備援等檢查。這次測了送出的波形內容，仍不等於實際喇叭聽測。

87 個 runtime、7 個 Editor、移除 UNITY_EDITOR 的 87 個 Player 腳本已使用本機 Unity DLL 編譯通過。這些不等於完整 Player Build、原生事件順序或實際聽感驗證；本次未操作 Unity Game View／音效輸出，需依上方步驟確認新 Log 與聽感。

修改檔案：`Assets/script/GymAudioManager.cs`、`Assets/script/GymCore/VisualNovelDialogueView.cs`、`Assets/Scenes/gym.unity`（只限 BGMmanager 的音訊區塊）、`Tests/compile_unity_scripts.py`。原 `Assets/music/music.cs`／`.meta` 更名為 `AudioController.cs`／`.meta`，GUID 不變。新增 `Tests/GymAudioFlowTests.cs`、`run_gym_audio_tests.py`、`audit_gym_audio_scene.py` 及本說明。原音檔、其餘 Scene、Prefab、玩家、NPC FSM、器材腳本與 Build Settings 保留。
