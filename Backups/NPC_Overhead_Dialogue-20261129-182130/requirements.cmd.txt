@echo off
REM =====================================================================
REM Unity 2D gym game - NPC overhead dialogue UI update (Codex specification)
REM This .cmd file is a REQUIREMENTS DOCUMENT for Codex to READ, NOT TO RUN.
REM DO NOT execute it. UTF-8 encoding. All REM lines are human-readable specs.
REM =====================================================================
REM
REM PROJECT BACKGROUND
REM Existing Unity 2D gym game: player movement, five gym equipment minigames,
REM roaming friendly veteran NPCs, anxiety bar, thought text and NPC conversations.
REM Scenes were merged with teammates: preserve all existing scenes and references.
REM
REM GOAL
REM When NPC starts speaking, show WHICH NPC is talking, using a compact speech
REM bubble ABOVE THAT NPC'S HEAD, not a large fullscreen dialogue box.
REM The speech bubble must move with the NPC and be readable without blocking play.
REM
REM TASK 1 - DISCOVER CURRENT IMPLEMENTATION BEFORE CHANGING CODE
REM Inspect actual existing scripts/scenes/prefabs for NPC dialogue, NPC identities,
REM anxiety system, thought messages, input/interactions and UI. Reuse existing APIs.
REM Report relevant objects/scripts found; avoid duplicate dialogue managers.
REM Back up affected .unity, .prefab and C# files or provide diff before changes.
REM Do not overwrite/recreate the team merged scene, player controller, equipment
REM minigames, anxiety state or scene transition logic.
REM
REM TASK 2 - CLEAR NPC IDENTITY
REM Each NPC has a configurable display name (e.g. 健身老手 A, 健身老手 B)
REM stored on their component / inspector, independent of GameObject name.
REM When one NPC speaks, render its display name in the bubble header and show
REM that NPC's words in the bubble; optionally a subtle indicator over its head.
REM Ensure text belongs to the specific NPC who triggered the dialogue.
REM
REM TASK 3 - COMPACT OVERHEAD SPEECH BUBBLE
REM Replace ONLY the existing fullscreen NPC speech presentation with a small
REM bubble anchored above the NPC head; don't delete the underlying dialogue data.
REM Suggested approach: reusable world-space Canvas + TextMeshPro bubble prefab,
REM or a shared screen-space overlay positioned using Camera.WorldToScreenPoint.
REM Choose the approach compatible with the project and explain the choice.
REM NPC head offset editable in Inspector. Bubble tracks NPC as it moves and
REM follows camera motion; keep correct sorting order, scale and pixel clarity.
REM Add a rounded bubble/panel, NPC name line, dialogue content, optional tail.
REM Use TextMeshPro auto-wrapping, sufficient padding, max width and max lines,
REM readable font sizing, and dynamic sizing. No dialogue across whole screen.
REM Hide or clamp bubble when NPC is off-screen to avoid floating misplaced UI.
REM Support multiple resolutions and camera zoom; avoid overlap with anxiety bar,
REM minigame HUD, thought bubbles, other NPC speech and player interaction hints.
REM For multiple NPCs speaking, show at most one active conversational bubble by
REM default, using a queue / explicit priority. Clean up/reuse UI objects.
REM
REM TASK 4 - NPC DIALOGUE FLOW AND PLAYER CHOICES
REM Preserve the existing friendly dialogue lines such as:
REM 健身老手 A: 「請問可以共用器材嗎？」
REM 健身老手 B: 「你的健身服真好看！」
REM Preserve existing Talk/Decline behavior and anxiety reduction after talking.
REM Present Talk/Decline choices as a SMALL UI near the NPC or in a fixed compact
REM unobtrusive region; do not cover the entire screen. UI choices must remain
REM clickable / keyboard accessible and not follow camera shake.
REM Do not trigger repeated bubbles every frame; handle NPC entry/exit, cooldown,
REM choice and dialogue completion; ensure correct NPC ownership in callbacks.
REM NPC head speech bubble should stay attached to speaker, but fixed interaction
REM controls and anxiety bar should remain stable during screen shake.
REM
REM TASK 5 - PLAYER'S INTERNAL THOUGHTS ARE DISTINCT
REM Player thoughts (e.g. 「他為什麼一直看我？」) must appear as player thoughts,
REM not as NPC words: separate visual style / location, preferably above player
REM head or compact stable HUD, and no confusion about who is speaking.
REM Existing anxiety triggers, shaking, vignette and effects must keep working.
REM Don't introduce conflicts with minigame scene transitions or the 5 tasks.
REM
REM TASK 6 - ROBUSTNESS / TESTS
REM Test at least two NPCs at different positions, including while moving;
REM approach NPC A -> shows A's name and A's text above A; approach NPC B -> B.
REM NPC speech follows head while moving and follows camera; no fullscreen box.
REM Overlap handling works, long dialogue wraps, UI remains readable at varied
REM resolutions, and UI doesn't cover the anxiety bar or button prompts.
REM Talking still lowers anxiety; declining doesn't block gym completion.
REM No missing references, missing scripts, duplicate managers or Console errors.
REM Test that shaking in the main gym AND minigame scenes still works.
REM
REM DELIVERABLES
REM 1. Edit/create the minimum necessary C# scripts and reusable prefab/UI.
REM 2. List exact files changed and why; preserve existing APIs where possible.
REM 3. Provide step-by-step instructions IN TRADITIONAL CHINESE for Unity
REM    Hierarchy, Inspector references, Canvas, TMP, prefab setup and testing.
REM 4. If scene/prefab edits require manual work, state exactly what to drag where.
REM 5. If scene files are unsafe to edit automatically, create scripts/prefab
REM    instructions first, clearly identify remaining manual wiring.
REM
REM IMPORTANT: This file is documentation for Codex to read, not a script to run.
echo This file is a Codex requirements document. Do not execute it.
