"""Compile project scripts against this Unity installation without opening/saving scenes.

Uses Unity-generated csproj references; open the project once if these are missing.
This checks C# compilation, not a full Player build or native Unity behaviour.
"""
from pathlib import Path
import os
import subprocess
import sys
import tempfile
import xml.etree.ElementTree as ET

project = Path(__file__).resolve().parents[1]
unity = Path(sys.argv[1]) if len(sys.argv) > 1 else Path(
    "/Applications/Unity/Hub/Editor/6000.0.43f1/Unity.app/Contents"
)
dotnet = unity / "NetCoreRuntime" / ("dotnet.exe" if os.name == "nt" else "dotnet")
output = Path(tempfile.mkdtemp(prefix="npc-unity-compile-"))
environment = os.environ.copy()
environment["DOTNET_CLI_HOME"] = str(output / "dotnet-home")
environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1"


def compile_project(name, editor=True, extra_references=()):
    tree = ET.parse(project / (name + ".csproj"))
    constants = tree.findtext(".//DefineConstants").split(";")
    if not editor:
        constants = [value for value in constants if not value.startswith("UNITY_EDITOR")]
    references = [project / element.text for element in tree.findall(".//Reference/HintPath")]
    references += list(extra_references)
    missing = [str(path) for path in references if not path.is_file()]
    if missing:
        raise SystemExit("Missing Unity references. Regenerate project files in Unity:\n" + "\n".join(missing))
    sources = {project / element.attrib["Include"] for element in tree.findall(".//Compile")
               if (project / element.attrib["Include"]).is_file()}
    # Include newly added project scripts even before Unity regenerates the csproj.
    sources.update((project / "Assets" / ("Editor" if name.endswith("Editor") else "script")).rglob("*.cs"))
    if not name.endswith("Editor"):
        sources.update((project / "Assets/music").rglob("*.cs"))
    target = output / ((name if editor else name + "-Player") + ".dll")
    arguments = [str(dotnet), str(unity / "DotNetSdkRoslyn/csc.dll"), "-nologo", "-noconfig",
                 "-nostdlib+", "-target:library", "-langversion:9", "-out:" + str(target),
                 "-define:" + ";".join(constants)]
    arguments += ["-r:" + str(path) for path in references]
    arguments += [str(path) for path in sorted(sources)]
    subprocess.run(arguments, check=True, env=environment, cwd=project)
    print(f"PASS: {target.name} ({len(sources)} C# files)", flush=True)
    return target


runtime = compile_project("Assembly-CSharp")
compile_project("Assembly-CSharp-Editor", extra_references=(runtime,))
compile_project("Assembly-CSharp", editor=False)
print("Compiled assemblies:", output)
