@echo off
chcp 65001 >nul
REM This CMD file is a UTF-8 specification for Codex to READ, not a script to execute.
REM =====================================================================
REM Unity 2D Gym Game - Visual Novel Dialogue Scene Integration
REM =====================================================================
REM USER INTENT: Replace current overhead NPC dialogue during conversations
REM with a separate visual-novel-style DialogueScene, with NPC portrait above
REM and a large dialogue textbox across the lower portion of the screen.
REM Reference image: https://img.1shop.tw/B9rGMnDaXRagOzz0Ozo1ZlWE/DoBrmR7Vlwx1AwrbN8wbGZKL/original.jpg
REM Use as layout inspiration ONLY. Do not copy copyrighted characters/art.
REM Communicate final implementation instructions in Traditional Chinese.
REM =====================================================================
REM 0. SAFETY / AUDIT FIRST
REM - Inspect current scene(s), Unity version, scene-loading architecture,
REM   NPC FSM, NPCOverheadDialogue, GymCoreUI, GymGameBridge, anxiety system,
REM   GymInnerThoughts, minigames, Player controller and scene references.
REM - Back up all scenes and prefabs that will change. Check git status.
REM - Preserve existing assets, NPCs, exercise stations, movement and FSM.
REM - Do not overwrite or reconstruct merged 'gym' Scene.
REM - Do not silently create duplicate Canvas/EventSystem/manager singletons.
REM - Identify where E/Q key events are currently handled and avoid double input.
REM - Inspect the existing implementation before selecting architecture.
REM - Report a concise change plan, then implement minimal changes.
REM
REM 1. REQUIRED PLAYER EXPERIENCE
REM - NPC naturally approaches the player in the gym through existing FSM.
REM - Pre-dialogue exclamation and anxious thoughts remain in gym as before.
REM - When the NPC offers conversation and player agrees (or conversation
REM   starts under the current approved flow), transition to DialogueScene.
REM - DialogueScene is a dedicated cinematic/visual novel UI: background from
REM   gym or a separately configured gym background, one visible portrait of
REM   the *specific* NPC who initiated the conversation, and a readable large
REM   bottom textbox (about bottom 25-35 percent of screen), with speaker name.
REM - Include optional player portrait and expressions only if easily supported.
REM - NPC portrait changes according to speaker/expression when assets exist;
REM   use safe placeholder sprites until proper portrait art is supplied.
REM - Text types in, with E/Space/left click to finish typing then advance.
REM   These inputs must NOT also activate gym equipment while dialogue is open.
REM - Offer explicit 'friendly reply' / 'decline' dialogue choices with UI
REM   buttons and keyboard mappings; visual focus clearly indicates choice.
REM - Do not allow game-world movement or NPC approach AI to run while talking.
REM - Allow return to gym after dialogue and reflections end.
REM
REM 2. SCENE TRANSITION AND STATE PERSISTENCE
REM - Implement an NPC dialogue request/return coordinator based on existing
REM   managers; avoid duplicate DontDestroyOnLoad objects.
REM - Carry exact initiating NPC identity, dialogue content, conversation
REM   history (successful chat count), and selected choice across scene change.
REM - Preserve player world position, facing, active scene, current anxiety,
REM   station completion progress, NPC cooldown/state, and other game progress.
REM - After return, player resumes in the same place; initiating NPC is nearby
REM   without repeatedly triggering immediate re-entry into DialogueScene.
REM - Ensure relevant Scene assets are included in active Build Profiles/Scenes
REM   in Build and transition paths work in Editor and builds.
REM - Prevent duplicate dialogue on button press or on scene load.
REM - Handle missing portrait/text references without null exceptions.
REM - Ensure pause/timeScale state is restored correctly and never stranded.
REM
REM 3. DIALOGUE / REFLECTION / ANXIETY ORDER (CRITICAL)
REM - NO immediate anxiety deduction on pressing E or choosing a friendly reply.
REM - First successful friendly chat: NPC dialogue -> player's reflective lines
REM     '他剛剛是在幫我加油嗎？'
REM     '原來不是來嘲笑我的嗎？'
REM   -> THEN smoothly deduct anxiety (test default 25, adjustable in Inspector).
REM - Second successful friendly chat (global count across veteran NPCs):
REM   NPC dialogue -> player's reflective line
REM     '其實好像也沒想像中可怕。'
REM   -> THEN smoothly deduct anxiety (test default 20, configurable).
REM - Later chats: use increasingly positive, nonrepetitive reflection lines,
REM   smaller configurable reductions (test default 10).
REM - Reflections are visually distinct from NPC lines: speaker '內心話',
REM   different textbox/italic or toned styling; may use player portrait.
REM - Never count a declined/ignored interaction as successful friendly chat.
REM - Upon decline, NPC politely accepts, no reward; gym remains completable.
REM - Keep anxiety effects and minigame modifiers interoperable with the
REM   current Phase 2 anxiety system. No rewrite of 5 individual minigames.
REM - Show smoothly updating anxiety HUD upon return (or in dialogue if useful).
REM
REM 4. UI LAYOUT AND ACCESSIBILITY
REM - Make a responsive Canvas using CanvasScaler 'Scale With Screen Size'
REM   and proper RectTransform anchors/safe margins; test at 16:9 and 16:10.
REM - A central/side NPC portrait occupies upper area, not covering textbox.
REM - Semi-transparent bottom dialogue panel with speaker name, dialogue text,
REM   continue hint, choice buttons, sensible layering and font sizes.
REM - Use TMP with valid Traditional Chinese font asset or fallback; avoid tofu.
REM - Do not place full-screen solid dialogue panel blocking portrait.
REM - Avoid overlapping name, dialogue, choice buttons and inner thoughts.
REM - Keep important text legible and anchored; camera shake MUST NOT shake
REM   text UI, cause clipping, or destroy input readability.
REM - Do not reproduce the example image's copyrighted art. Layout only.
REM - Provide portrait Sprite fields per NPC in Inspector and optional basic
REM   name and expression map. Use fallback when portraits are absent.
REM
REM 5. UNITY IMPLEMENTATION EXPECTATIONS
REM - Reuse current NPC FSM, GymCoreUI, NPCOverheadDialogue, GymInnerThoughts,
REM   anxiety managers, rather than replacing them blindly.
REM - In gym, overhead dialogue can remain for pre-conversation prompt, but
REM   actual multi-line conversations MUST happen in DialogueScene.
REM - Use events or clean API to request, complete, and return from dialogue.
REM - Provide scriptable dialogue data or configurable serializable entries;
REM   no hardcoded NPC-only coupling preventing expansion.
REM - Add scene object and serialized references safely. Where Editor tools are
REM   used for creation, ensure idempotence and document their menu paths.
REM - No destructive scene merges, removing objects, or auto-changing other
REM   minigame scenes. Preserve team members' modifications.
REM
REM 6. TESTS / ACCEPTANCE CRITERIA
REM A. Enter gym, approach NPC A, see ! and anxious thoughts.
REM B. Accept NPC A dialogue, enter correct DialogueScene with NPC A portrait
REM    and NPC A name above bottom dialogue box, no full-screen overlay.
REM C. First friendly chat: two specified reflection lines, THEN smooth
REM    anxiety drop; second friendly chat: specified single reflection,
REM    THEN drop. Prevent early reduction.
REM D. Decline Q: polite response, no success count or anxiety bonus.
REM E. Return to gym at exact prior position, with anxiety/station progress
REM    intact; E press does not retrigger dialogue or gym equipment.
REM F. Talk to a different NPC; portrait/name/dialogue change correctly.
REM G. Verify text doesn't overlap at 16:9, 16:10, low/high anxiety.
REM H. Existing NPC wandering, gym interactions, squat and other minigames
REM    still work; no duplicated singleton managers or repeated loading.
REM I. Confirm Unity Console has no new errors and describe anything that
REM    cannot be verified without actually running the Editor/Game View.
REM
REM 7. FINAL DELIVERY
REM - List exactly which files / scenes were added or changed.
REM - Give detailed Chinese Unity Editor Inspector setup steps for actual
REM   Hierarchy names found in THIS project, and portrait asset assignment.
REM - Show how to test A-I in Play mode, and all remaining manual actions.
REM - If an existing system makes safe changes impossible, explain and use
REM   the smallest feasible staged implementation rather than pretending done.
