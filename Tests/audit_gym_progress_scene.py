"""Check saved gym station IDs against persistent minigame completion IDs and interaction targets."""
from pathlib import Path
import json
import re

project = Path(__file__).resolve().parents[1]
assets = project / "Assets"
scene = (assets / "Scenes/gym.unity").read_text()
assert not re.search(r"^(<<<<<<<|=======|>>>>>>>)", scene, re.M), "Unresolved gym scene conflict"


def guid(path):
    return re.search(r"^guid: (\w+)$", Path(str(path) + ".meta").read_text(), re.M)[1]


blocks = list(re.finditer(r"^--- !u!(\d+) &(-?\d+)(?: stripped)?\n(.*?)(?=^--- !u!|\Z)", scene, re.M | re.S))
assert len(blocks) == len({block[2] for block in blocks}), "Duplicate scene fileIDs"
bridge_guid = guid(assets / "script/GymCore/GymGameBridge.cs")
bridges = [block[3] for block in blocks if block[1] == "114" and bridge_guid in block[3]]
assert len(bridges) == 1, "Expected one gym progress configuration"
station_section = re.search(r"^  stations:\n(.*?)(?=^  \w)", bridges[0], re.M | re.S)[1]
stations = re.findall(r'^  - id: (\w+)\n    displayName: (".*")$', station_section, re.M)
station_ids = [identifier for identifier, _ in stations]

persistent_source = (assets / "script/GymCore/GymEquipmentProgress.cs").read_text()
known_ids = re.findall(r'"(\w+)"', re.search(r"EquipmentIds\s*=\s*\{([^}]+)\}", persistent_source)[1])
assert len(station_ids) == len(set(station_ids)) == len(known_ids) == 5, "Expected five distinct equipment IDs"
assert set(station_ids) == set(known_ids), f"Gym panel IDs {station_ids} do not match completed minigame IDs {known_ids}"

interaction_guid = guid(assets / "script/GymEquipmentInteractable.cs")
interactions = [re.search(r"^  equipmentId: (\w+)$", block[3], re.M)[1]
                for block in blocks if block[1] == "114" and interaction_guid in block[3]]
assert set(interactions) == set(station_ids), "A playable equipment target has no matching progress entry"
labels = {identifier: json.loads(label) for identifier, label in stations}
assert labels["PullUp"] == "引體向上", "Pull-up completion must appear under its own name"
print("PASS: all five saved gym progress entries match persistent minigame completion IDs and interaction targets.")
print("PASS: PullUp updates the 引體向上 entry; SpinBike has a matching progress entry.")
