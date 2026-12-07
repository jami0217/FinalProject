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
bgm, voice = ref(manager, "bgmSource"), ref(manager, "voiceSource")
assert bgm != voice and blocks[bgm][0] == blocks[voice][0] == 82
for identifier in (bgm, voice):
    body = blocks[identifier][1]
    assert ref(body, "m_GameObject") == owner, "Both sources must persist with the audio root"
    assert "  m_PlayOnAwake: 0\n" in body and "  Mute: 0\n" in body
assert "  Loop: 1\n" in blocks[bgm][1] and "  Loop: 0\n" in blocks[voice][1]
assert "  m_Volume: 0.6\n" in blocks[bgm][1]
assert "  m_audioClip: {fileID: 0}\n" in blocks[voice][1], "OneShot voice clip is supplied by the manager"
assert "  normalBgmVolume: 0.6\n" in manager and "  dialogueVolumeRatio: 0.3\n" in manager
assert "  dialogueSceneName: DialogueScene\n" in manager and "  logDiagnostics: 1\n" in manager
for field in ("bgmClip", "npcBeepClip"):
    clip_guid = re.search(r"^  " + field + r": .*guid: (\w+)", manager, re.M)[1]
    matches = [p for p in (assets / "music").glob("*.mp3") if guid(p) == clip_guid]
    assert len(matches) == 1 and matches[0].stat().st_size > 0, f"Missing {field} audio asset"
legacy = next(body for kind, body in blocks.values() if kind == 114 and legacy_guid in body)
assert "  m_Enabled: 0\n" in legacy, "Legacy playback remains disabled in the saved scene"
print("PASS: one GymAudioManager on existing BGMmanager root; distinct configured BGM/voice sources, preserved legacy GUID, valid clips and 0.6 -> 0.18 mix settings.")
print("Live duplicate instances, event logs and actual audibility must be checked with Log Audio State in Play mode.")
