"""Guard treadmill controller lifetime and saved references; does not simulate Unity input/rendering."""
from pathlib import Path
import re
import sys

project = Path(__file__).resolve().parents[1]
path = Path(sys.argv[1]) if len(sys.argv) > 1 else project / "Assets/Scenes/Treadmill.unity"
source = path.read_text()
assert not re.search(r"^(<<<<<<<|=======|>>>>>>>)", source, re.M), "Unresolved treadmill scene conflict"
matches = list(re.finditer(r"^--- !u!(\d+) &(-?\d+)(?: stripped)?\n(.*?)(?=^--- !u!|\Z)", source, re.M | re.S))
blocks = {int(m[2]): (int(m[1]), m[3]) for m in matches}
assert len(matches) == len(blocks), "Duplicate treadmill fileIDs"


def ref(body, field):
    match = re.search(r"^  " + re.escape(field) + r": \{fileID: (-?\d+)\}", body, re.M)
    return int(match[1]) if match else 0


script_guid = re.search(r"^guid: (\w+)$", (project / "Assets/script/TreadmillGame.cs.meta").read_text(), re.M)[1]
controllers = [body for kind, body in blocks.values() if kind == 114 and script_guid in body]
assert len(controllers) == 1, "Expected one treadmill controller"
controller = controllers[0]
assert re.search(r"^  targetCombo: 15$", controller, re.M), "Treadmill must complete at the agreed 15 consecutive hits"
assert "15 Combo" in source, "Start instructions must state the combo completion goal"
objects = {identifier: body for identifier, (kind, body) in blocks.items() if kind == 1}
transforms = {identifier: body for identifier, (kind, body) in blocks.items() if kind in (4, 224)}
by_object = {ref(body, "m_GameObject"): identifier for identifier, body in transforms.items()}
current = by_object[ref(controller, "m_GameObject")]
ancestors = []
while current:
    assert current not in ancestors, "Cyclic treadmill hierarchy"
    ancestors.append(current)
    transform = transforms[current]
    obj = objects[ref(transform, "m_GameObject")]
    assert re.search(r"^  m_IsActive: 1$", obj, re.M), "Treadmill controller is under an inactive object and cannot receive E"
    parent = ref(transform, "m_Father")
    if parent:
        assert re.search(r"^  - \{fileID: " + str(current) + r"\}$", transforms[parent], re.M), "Parent/child link mismatch"
    current = parent

for field in ("startPanel", "resultPanel", "retryButton"):
    obj = ref(controller, field)
    if obj:
        assert by_object[obj] not in ancestors, f"Hiding {field} would also stop the treadmill controller"
for field in ("startPanel", "resultPanel", "resultText", "staminaBar", "progressBar", "timerText", "speedText", "distanceText", "comboText", "keySequence"):
    assert ref(controller, field) in blocks, f"Missing treadmill reference: {field}"
for match in re.finditer(r"\{fileID: (-?\d+)\}", source):
    assert int(match[1]) == 0 or int(match[1]) in blocks, f"Broken local fileID: {match[1]}"
print("PASS: treadmill controller is active independently of start/result/retry panels; saved UI and hierarchy references are valid.")
print("PASS: the saved treadmill goal and start instructions use 15 Combo.")
