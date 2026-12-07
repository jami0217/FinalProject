"""Read-only audit of the saved audio wiring, not a native playback test."""
from pathlib import Path
import re

root = Path(__file__).resolve().parents[1]
assets = root / "Assets"


def guid(path):
    return re.search(r"^guid: (\w+)", Path(str(path) + ".meta").read_text(), re.M)[1]


def parse(path):
    return {int(m[2]): (int(m[1]), m[3]) for m in re.finditer(
        r"^--- !u!(\d+) &(-?\d+)\n(.*?)(?=^--- !u!|\Z)", path.read_text(), re.M | re.S)}


def ref(body, field):
    return int(re.search(r"^  " + field + r": \{fileID: (-?\d+)\}", body, re.M)[1])


manager_guid = guid(assets / "script/GymAudioManager.cs")
legacy_guid = guid(assets / "music/AudioController.cs")
assert not (assets / "music/music.cs").exists(), "Old filename remains alongside AudioController.cs"
assert legacy_guid == "d8fed122130994b5b9ff21e20e2b37c3", "Existing AudioController scene GUID must be preserved"
locations = []
for path in list((assets / "Scenes").glob("*.unity")) + list(assets.rglob("*.prefab")):
    count = path.read_text().count("guid: " + manager_guid)
    if count:
        locations.append((path.relative_to(root).as_posix(), count))
assert locations == [("Assets/Scenes/gym.unity", 1)], f"Expected one saved manager on gym's existing audio root: {locations}"
blocks = parse(assets / "Scenes/gym.unity")
manager = next(body for kind, body in blocks.values() if kind == 114 and manager_guid in body)
owner = ref(manager, "m_GameObject")
assert "  m_Name: BGMmanager\n" in blocks[owner][1], "Manager must reuse BGMmanager"
transform = next(body for kind, body in blocks.values() if kind == 4 and ref(body, "m_GameObject") == owner)
assert ref(transform, "m_Father") == 0, "DontDestroyOnLoad requires the dedicated root"
assert "  m_Enabled: 1\n" in manager
bgm, voice, heartbeat = (ref(manager, field) for field in ("bgmSource", "voiceSource", "heartbeatSource"))
assert len({bgm, voice, heartbeat}) == 3 and all(blocks[i][0] == 82 for i in (bgm, voice, heartbeat))
transforms = {i: (ref(body, "m_GameObject"), ref(body, "m_Father")) for i, (kind, body) in blocks.items() if kind == 4}
by_object = {obj: i for i, (obj, _) in transforms.items()}
def in_audio_root(obj):
    while obj != owner:
        parent = transforms[by_object[obj]][1]
        if parent == 0:
            return False
        obj = transforms[parent][0]
    return True
for identifier in (bgm, voice, heartbeat):
    body = blocks[identifier][1]
    assert in_audio_root(ref(body, "m_GameObject")), "Sources must persist with the audio root (NPCVoice may be a child)"
    assert "  m_PlayOnAwake: 0\n" in body and "  Mute: 0\n" in body
assert "  Loop: 1\n" in blocks[bgm][1] and "  Loop: 0\n" in blocks[voice][1]
assert "  m_Volume: 0.6\n" in blocks[bgm][1]
assert "  Loop: 0\n" in blocks[heartbeat][1] and "  heartbeatVolume: 0.5\n" in manager
assert "  normalBgmVolume: 0.6\n" in manager and "  dialogueVolumeRatio: 0.3\n" in manager
assert "  dialogueSceneName: DialogueScene\n" in manager and "  logDiagnostics: 1\n" in manager
for field in ("bgmClip", "npcBeepClip", "heartbeatClip"):
    clip_guid = re.search(r"^  " + field + r": .*guid: (\w+)", manager, re.M)[1]
    matches = [p for p in (assets / "music").glob("*.mp3") if guid(p) == clip_guid]
    assert len(matches) == 1 and matches[0].stat().st_size > 0, f"Missing {field} audio asset"
legacy = next(body for kind, body in blocks.values() if kind == 114 and legacy_guid in body)
assert "  m_Enabled: 0\n" in legacy, "Legacy playback remains disabled in the saved scene"
print("PASS: one GymAudioManager, separate BGM/voice/heartbeat sources, valid clips, preserved NPCVoice hierarchy and 0.6 -> 0.18 mix settings.")
print("Live duplicate instances, event logs and actual audibility must be checked with Log Audio State in Play mode.")
