"""Read-only serialization/build-list audit; not a Unity scene-load or rendering test."""
from pathlib import Path
import json
import re

project = Path(__file__).resolve().parents[1]
assets = project / "Assets"
scene = assets / "Scenes/DialogueScene.unity"
source = scene.read_text()
parts = list(re.finditer(r"^--- !u!(\d+) &(-?\d+)\n(.*?)(?=^--- !u!|\Z)", source, re.M | re.S))
blocks = {int(m[2]): (int(m[1]), m[3]) for m in parts}
assert len(parts) == len(blocks), "Duplicate scene fileIDs"
for match in re.finditer(r"\{fileID: (-?\d+)\}", source):
    identifier = int(match[1])
    assert identifier == 0 or identifier in blocks, f"Broken local scene reference: {identifier}"


def guid(path):
    return re.search(r"^guid: (\w+)$", Path(str(path) + ".meta").read_text(), re.M)[1]


def script(name):
    return "guid: " + guid(assets / "script/GymCore" / (name + ".cs"))


def ref(body, field):
    match = re.search(r"^  " + field + r": \{fileID: (-?\d+)\}", body, re.M)
    return int(match[1]) if match else 0


views = [body for kind, body in blocks.values() if kind == 114 and script("VisualNovelDialogueView") in body]
assert len(views) == 1, "DialogueScene needs exactly one view"
canvases = [body for kind, body in blocks.values() if kind == 223]
assert len(canvases) == 1 and ref(canvases[0], "m_GameObject") == ref(views[0], "m_GameObject"), "DialogueScene needs one Canvas on the view"
assert re.search(r"^  m_RenderMode: 0$", canvases[0], re.M), "Dialogue UI must be screen-space overlay"
for name in ["GymGameBridge", "NPCDialogueController", "AnxietyManager"]:
    assert script(name) not in source, f"DialogueScene must reuse the existing {name}"
assert guid(assets / "script/GymGameManager.cs") not in source, "No additional persistent manager should be authored"
assert guid(assets / "script/Player.cs") not in source, "The existing player must remain in gym"

required = ["safeArea", "background", "portrait", "portraitPlaceholder", "npcPanel", "reflectionPanel", "choicePanel",
            "speakerName", "dialogueText", "continueHint", "continueButton", "friendlyButton", "declineButton", "reflectionUI",
            "anxietyFill", "anxietyText", "reduceMotion"]
linked = [ref(views[0], field) != 0 for field in required]
assert all(linked) or not any(linked), "Partially authored UI: run the DialogueScene repair tool to complete references"
assert ref(views[0], "dialogueCanvas") in blocks, "The scene must identify its own Canvas"
print("DialogueScene:", "authored UI references complete" if all(linked) else "bootstrap Canvas valid; UI is built by Awake or the Editor repair menu")

settings = (project / "ProjectSettings/EditorBuildSettings.asset").read_text()
for path in [assets / "Scenes/gym.unity", scene]:
    relative = path.relative_to(project).as_posix()
    pattern = r"- enabled: 1\n\s+path: " + re.escape(relative) + r"\n\s+guid: " + guid(path)
    assert re.search(pattern, settings), f"Missing enabled scene or incorrect GUID in global Build Scenes: {relative}"
assert settings.count("path: Assets/Scenes/DialogueScene.unity") == 1, "Duplicate DialogueScene build entry"
for path in sorted((assets / "Dialogue").glob("*.asset")):
    assert script("VisualNovelDialogueData") in path.read_text(), f"Dialogue data script GUID is invalid: {path}"
    assert "  entries:\n  - speaker:" in path.read_text(), f"Sample dialogue content is missing: {path}"
    guid(path)
    if path.stem in ("NPC_A", "NPC_B"):
        text = path.read_text()
        assert "  randomizeEntries: 1\n" in text, f"Random NPC entry selection is disabled: {path}"
        pairs = [(json.loads(prompt), json.loads(reply)) for prompt, reply in re.findall(
            r'^    text: (".*")\n    friendlyReply: (".*")$', text, re.M)]
        assert pairs == [("你的健身服很好看誒", "謝謝你 我也喜歡你的健身服"),
                         ("請問可以共用器材嗎？", "好呀，可以一起用"),
                         ("請問你還有幾組呢？我們可以一起用嗎？", "好呀，可以一起用")], f"NPC/reply pairs differ from the requested lines: {path}"

gym = (assets / "Scenes/gym.unity").read_text()
for field in ("firstThoughts", "secondThoughts", "laterThoughts"):
    match = re.search(r'^    ' + field + r':\n((?:    - .*\n)+)', gym, re.M)
    assert match, f"Missing saved reflection text: {field}"
    lines = [json.loads(line.removeprefix("    - ")) for line in match[1].splitlines()]
    assert lines == ["好像也沒那麼恐怖"], f"Saved reflection overrides the replacement text: {field}"
print("PASS: NPC A/B each have three random paired replies; saved first/second/later reflections use the requested replacement.")

new_guids = [guid(path) for path in list((assets / "script/GymCore").glob("VisualNovel*.cs"))
             + list((assets / "Editor").glob("VisualNovel*.cs")) + [scene] + list((assets / "Dialogue").glob("*.asset"))]
assert len(new_guids) == len(set(new_guids)), "New assets share GUIDs"
print("PASS: local scene fileIDs, single view/Canvas, retained-manager policy, sample asset GUIDs and enabled global build scenes are valid.")
print("Active custom Build Profile overrides and native scene import/rendering require the Unity menu/Play-mode checks.")
