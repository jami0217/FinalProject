"""Compile real growth session/progress/model with component lifetime doubles; no native rendering."""
from pathlib import Path
import json
import os
import subprocess
import sys
import tempfile

project = Path(__file__).resolve().parents[1]
unity = Path(sys.argv[1]) if len(sys.argv) > 1 else Path(
    "/Applications/Unity/Hub/Editor/6000.0.43f1/Unity.app/Contents")
dotnet = unity / "NetCoreRuntime" / ("dotnet.exe" if os.name == "nt" else "dotnet")
runtime = sorted((unity / "NetCoreRuntime/shared/Microsoft.NETCore.App").iterdir())[-1]
output = Path(tempfile.mkdtemp(prefix="adam-transformation-tests-"))
assembly = output / "AdamTransformationTests.dll"
arguments = [str(dotnet), str(unity / "DotNetSdkRoslyn/csc.dll"), "-nologo", "-target:exe", "-out:" + str(assembly)]
arguments += ["-r:" + str(path) for path in sorted(runtime.glob("*.dll"))]
arguments += [str(project / path) for path in [
    "Assets/script/GymCore/GymCoreModels.cs", "Assets/script/GymCore/AnxietyPhase2Models.cs", "Assets/script/GymCore/GymProgressManager.cs",
    "Assets/script/GymCore/AdamTransformationModel.cs", "Assets/script/GymCore/AdamGrowthSession.cs", "Assets/script/TreadmillGame.cs",
    "Tests/AdamTransformationTests.cs"]]
environment = os.environ.copy()
environment["DOTNET_CLI_HOME"] = str(output / "dotnet-home")
environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1"
subprocess.run(arguments, check=True, env=environment)
(output / "AdamTransformationTests.runtimeconfig.json").write_text(json.dumps({"runtimeOptions": {
    "tfm": "net6.0", "framework": {"name": "Microsoft.NETCore.App", "version": runtime.name}}}))
subprocess.run([str(dotnet), str(assembly)], check=True, env=environment)
