"""Source-only checks. This does NOT compile Unity code or run the game.
Run from any folder: python checks/check_source.py
Dependencies: python -m pip install -r checks/requirements.txt
"""
from pathlib import Path
import json
import re

from tree_sitter import Language, Parser
import tree_sitter_c_sharp

ROOT = Path(__file__).resolve().parents[1]
results = []


def check(name, condition, detail):
    print(f"{'PASS' if condition else 'FAIL'}: {name} — {detail}")
    results.append((name, bool(condition), detail))


def read(relative):
    return (ROOT / relative).read_text(encoding="utf-8")


parser = Parser(Language(tree_sitter_c_sharp.language()))
cs_files = sorted((ROOT / "Assets").rglob("*.cs"))
for path in cs_files:
    tree = parser.parse(path.read_bytes())
    check(f"C# syntax: {path.relative_to(ROOT)}", not tree.root_node.has_error,
          "Tree-sitter syntax parse only; no Unity API/type resolution.")
check("C# source inventory", len(cs_files) == 2,
      "One runtime script and one editor-only setup/build script.")

manifest = json.loads(read("Packages/manifest.json"))
expected = {"com.unity.modules.imgui": "1.0.0",
            "com.unity.modules.inputlegacy": "1.0.0",
            "com.unity.modules.textrendering": "1.0.0"}
check("Package manifest", manifest.get("dependencies") == expected,
      "Valid JSON; only the three intended built-in modules.")
check("Editor version", read("ProjectSettings/ProjectVersion.txt").strip()
      == "m_EditorVersion: 6000.0.62f1", "Pinned to 6000.0.62f1.")

asset_paths = [p for p in (ROOT / "Assets").rglob("*") if p.suffix != ".meta"]
missing = [str(p.relative_to(ROOT)) for p in asset_paths if not Path(str(p) + ".meta").is_file()]
meta_paths = sorted((ROOT / "Assets").rglob("*.meta"))
guids = []
for path in meta_paths:
    match = re.search(r"^guid: ([a-f0-9]{32})$", path.read_text(), re.M)
    if match:
        guids.append(match.group(1))
check("Asset metadata", not missing and len(guids) == len(meta_paths)
      and len(set(guids)) == len(guids),
      f"{len(meta_paths)} metadata files; valid unique GUIDs; missing metadata: {missing}.")

scene = read("Assets/Scenes/Main.unity")
script_guid = re.search(r"guid: ([a-f0-9]{32})", read("Assets/Scripts/SpaceShooterGame.cs.meta")).group(1)
check("Scene script wiring", f"fileID: 11500000, guid: {script_guid}, type: 3" in scene,
      "Main scene references the actual runtime script GUID.")
anchors = set(re.findall(r"^--- !u!\d+ &(\d+)$", scene, re.M))
local_refs = set(re.findall(r"\{fileID: (\d+)\}", scene)) - {"0"}
check("Scene local references", local_refs <= anchors and len(anchors) == 4,
      "All local file IDs resolve; GameObject, Transform, game component and SceneRoots exist. Not a Unity import test.")
scene_guid = re.search(r"guid: ([a-f0-9]{32})", read("Assets/Scenes/Main.unity.meta")).group(1)
build = read("ProjectSettings/EditorBuildSettings.asset")
check("Enabled build scene", "enabled: 1\n    path: Assets/Scenes/Main.unity" in build
      and f"guid: {scene_guid}" in build,
      "Build settings contain the enabled Main scene and matching asset GUID.")

settings = read("ProjectSettings/ProjectSettings.asset")
check("Desktop player defaults", all(s in settings for s in (
    "activeInputHandler: 0", "Standalone: 0", "fullscreenMode: 3",
    "defaultScreenWidth: 960", "defaultScreenHeight: 720")),
    "Source specifies legacy input, Mono and a 960 x 720 window.")
runtime = read("Assets/Scripts/SpaceShooterGame.cs")
shader = read("Assets/Resources/Shape.shader")
check("Shader resource wiring", 'Resources.Load<Shader>("Shape")' in runtime
      and '_Color' in shader and '#pragma vertex vert' in shader
      and '#pragma fragment frag' in shader and shader.count('{') == shader.count('}'),
      "Shader resource path, colour property, entry points and brace count checked; shader NOT compiled.")
editor = read("Assets/Editor/SpaceShooterSetup.cs")
check("Windows build command", all(s in editor for s in (
    "RuntimePlatform.WindowsEditor", "BuildTarget.StandaloneWindows64",
    "NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x",
    "BuildPipeline.BuildPlayer", "BuildResult.Succeeded", '"SpaceShooter.exe"')),
    "Explicit Windows host guard, x64 target, Mono backend and build-result handling present.")
check("Requested gameplay source paths", all(s in runtime for s in (
    "Input.GetKey(KeyCode.Space)", "KeyCode.W", "KeyCode.UpArrow",
    "MoveBodies(enemies, -EnemySpeed * dt)", "SweptHit(", "score += 10;",
    'EndGame("Your ship was hit.")', 'EndGame("An enemy got past you.")',
    '"GAME OVER"', "KeyCode.R", "RestartGame();", "ClearBodies(bullets);",
    "ClearBodies(enemies);", "score = 0;", "Mathf.Min(Time.deltaTime, 0.05f)")),
    "Movement, shooting, downward enemies, collision, scoring, both loss paths, restart and dt clamp present; not behavioural execution.")
all_code = runtime + editor + shader
check("No unfinished implementation markers", not re.search(
    r"\b(TODO|FIXME|NotImplementedException)\b", all_code),
    "No TODO/FIXME/NotImplementedException markers in shipped code.")
check("No sound or web implementation", not re.search(
    r"AddComponent\s*<\s*(AudioSource|AudioListener)\s*>|UnityWebRequest|WebGL", all_code)
    and not list((ROOT / "Assets").rglob("*.wav"))
    and not list((ROOT / "Assets").rglob("*.mp3")),
    "No audio components/assets, HTTP client or WebGL target in shipped source.")

passed = sum(ok for _, ok, _ in results)
report = ["### Source validation", "",
          f"**Result: {passed}/{len(results)} source checks passed.**", "",
          "These checks ran on the Linux authoring machine. They are not Unity compilation, scene import, shader compilation, a Windows build or gameplay verification.", "",
          "| Check | Result | Scope |", "|---|---|---|"]
for name, ok, detail in results:
    report.append(f"| {name} | {'PASS' if ok else 'FAIL'} | {detail} |")
report += ["", "### Not verified", "",
           "- Unity C# compiler/API compatibility and asset/scene import.",
           "- Shader compilation and rendered appearance.",
           "- Movement, collision, score, game-over, focus handling and restart in a running player.",
           "- Windows executable build, launch and exit.", "",
           "Unity was not installed or launched. No Windows runtime, web deployment or GPU game test was attempted. This deliverable is source, not a verified executable.", "",
           "### Reproduce the source checks", "", "```text",
           "python -m pip install -r checks/requirements.txt",
           "python checks/check_source.py", "```", "",
           "See README.md for Windows Unity setup/build steps and the manual smoke-test checklist.", ""]
(ROOT / "VALIDATION.md").write_text("\n".join(report), encoding="utf-8")
print(f"\n{passed}/{len(results)} SOURCE checks passed. Unity compile/runtime verification: NOT RUN.")
raise SystemExit(0 if passed == len(results) else 1)
