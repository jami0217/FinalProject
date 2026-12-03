"""Read-only audit of saved NPC UI references. Does not edit/open the Unity scene.

Zero on an optional auto-wired field is reported as optional, not as a failure.
Unsaved Inspector changes must be inspected in Unity instead of this disk audit.
"""
from pathlib import Path
import re
import sys

project = Path(__file__).resolve().parents[1]
path = Path(sys.argv[1]) if len(sys.argv) > 1 else project / "Assets/Scenes/gym.unity"
source = path.read_text()
blocks = {int(match[2]): (int(match[1]), match[3]) for match in re.finditer(
    r"^--- !u!(\d+) &(\d+)\n(.*?)(?=^--- !u!|\Z)", source, re.M | re.S)}


def ref(body, field):
    match = re.search(r"^  " + re.escape(field) + r": \{fileID: (\d+)\}", body, re.M)
    return int(match[1]) if match else 0


def guid(name):
    meta = (project / "Assets/script/GymCore" / (name + ".cs.meta")).read_text()
    return re.search(r"^guid: (\w+)$", meta, re.M)[1]


def components(name):
    token = "guid: " + guid(name)
    return [identifier for identifier, (kind, body) in blocks.items() if kind == 114 and token in body]


names = {identifier: re.search(r"^  m_Name: (.*)$", body, re.M)[1]
         for identifier, (kind, body) in blocks.items() if kind == 1}
transforms = {identifier: (ref(body, "m_GameObject"), ref(body, "m_Father"))
              for identifier, (kind, body) in blocks.items() if kind in (4, 224)}
by_game_object = {obj: identifier for identifier, (obj, _) in transforms.items()}


def object_path(obj):
    transform = by_game_object.get(obj)
    parent = transforms[transform][1] if transform else 0
    return (object_path(transforms[parent][0]) + "/" if parent else "") + names[obj]


def location(identifier):
    if not identifier:
        return "None (optional before Play)"
    assert identifier in blocks, f"Missing scene reference: {identifier}"
    kind, body = blocks[identifier]
    return object_path(identifier if kind == 1 else ref(body, "m_GameObject"))


cores = components("GymGameBridge")
uis = components("GymCoreUI")
assert len(cores) == 1, f"Expected one GymGameBridge, found {len(cores)}"
assert len(uis) == 1, f"Expected one GymCoreUI, found {len(uis)}"
core, ui = cores[0], uis[0]
body = blocks[ui][1]
ui_object = ref(body, "m_GameObject")
views = components("NPCOverheadDialogueView")
assert len(views) <= 1, f"Found duplicate overhead views: {len(views)}"
assert ref(blocks[core][1], "ui") in (0, ui), "Core references a different UI"
assert ref(body, "overheadDialogue") in (0, *views), "UI references a different overhead view"
print("Saved scene:", path)
print("Core Ui:", location(ref(blocks[core][1], "ui")))
print("Overhead Dialogue:", location(ref(body, "overheadDialogue")))
for field in ("choicePanel", "choiceText", "talkButton", "ignoreButton", "dialoguePanel", "friendlyText", "dialogueCloseButton"):
    identifier = ref(body, field)
    assert identifier, f"Missing required GymCoreUI.{field}; run the Editor setup tool"
    assert location(identifier).startswith(object_path(ui_object) + "/"), f"{field} points outside this Canvas"
    print(field + ":", location(identifier))

for view in views:
    view_body = blocks[view][1]
    assert ref(view_body, "m_GameObject") == ui_object, "Overhead view must be on the same Canvas"
    for field in ("gameplayCamera", "speechPanel", "speakerName", "message", "fixedControls"):
        print("overhead." + field + ":", location(ref(view_body, field)))
    assert ref(view_body, "speechPanel") in (0, by_game_object[ref(body, "dialoguePanel")]), "Conflicting speech panel references"
    assert ref(view_body, "message") in (0, ref(body, "friendlyText")), "Conflicting message references"

print("Canvas count (includes the existing ThoughtBubbleCanvas):", sum(kind == 223 for kind, _ in blocks.values()))
for identifier, (kind, _) in blocks.items():
    if kind == 223:
        print("  Canvas:", location(identifier))
print("NPCDialogueController count:", len(components("NPCDialogueController")))
assert len(components("NPCDialogueController")) == 1, "Expected the existing single dialogue controller"
print("PASS: required saved references are valid; optional None fields may be auto-wired in Play.")
