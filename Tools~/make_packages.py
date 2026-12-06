"""Split selected assets of a Unity project into .unitypackage files, one per category.

Each package contains the chosen root assets plus everything they reference (materials, textures,
meshes, animations, scripts...), found by following the GUIDs in the YAML assets and their .meta files.
Usage: python3 -I make_packages.py <project_dir_containing_Assets> <output_dir>
"""
import io
import os
import re
import sys
import tarfile

GUID_RE = re.compile(rb"guid: ([0-9a-f]{32})")
BUILTIN = re.compile(r"^0{16}[0-9a-f]0{15}$")
TEXT_EXT = {".prefab", ".mat", ".asset", ".controller", ".overridecontroller", ".anim", ".unity",
            ".mask", ".physicmaterial", ".physicsmaterial", ".lighting", ".playable", ".shadergraph",
            ".shadersubgraph", ".spriteatlas", ".terrainlayer", ".mixer", ".preset", ".flare",
            ".renderTexture".lower(), ".cubemap", ".guiskin", ".fontsettings", ".inputactions"}

INFIMA = "Assets/Infima Games/Low Poly Shooter Pack - Free Sample"
INFIMA_CODE_DIRS = [INFIMA + "/Code", "Assets/Infima Games/Tools"]
DEEP = "Assets/Daniel Mistage/STYLIZED Fantasy Deep Sea Hunter's Station/Prefabs"
GRID = "Assets/Decimate/Grid Master/URP/Prefabs"

CATEGORIES = {
    "1_Patlayicilar": [
        INFIMA + "/Prefabs/Damageables/P_LPSP_DMG_Barrel.prefab",
        INFIMA + "/Prefabs/Damageables/P_LPSP_DMG_Barrel_Destroyed.prefab",
        INFIMA + "/Prefabs/Damageables/P_LPSP_DMG_Gas_Tank.prefab",
        INFIMA + "/Prefabs/Damageables/P_LPSP_DMG_Gas_Tank_Destroyed.prefab",
        INFIMA + "/Prefabs/Effects/Explosions",
        INFIMA + "/Prefabs/Effects/Demo/VFX_Explosion.prefab",
        INFIMA + "/Prefabs/Effects/Demo/VFX_Explosion_Barrel.prefab",
        INFIMA + "/Prefabs/Effects/Demo/VFX_Explosion_Gas_Tank.prefab",
        INFIMA + "/Code/Legacy/ExplosionScript.cs",
        INFIMA + "/Code/Legacy/ExplosiveBarrelScript.cs",
        INFIMA + "/Code/Legacy/GasTankScript.cs",
        DEEP + "/Other/Naval_Mine_001.prefab",
    ],
    "2_Silahlar": [
        INFIMA + "/Prefabs/Weapons",
        INFIMA + "/Prefabs/Projectiles",
        INFIMA + "/Prefabs/Casings",
        INFIMA + "/Prefabs/Effects/Particles",
        INFIMA + "/Prefabs/Effects/Impacts",
        INFIMA + "/Prefabs/P_LPSP_FP_CH.prefab",
        INFIMA + "/Input",
        DEEP + "/Harpoon/Harpoon_001.prefab",
        DEEP + "/Harpoon/Harpoon_002.prefab",
        DEEP + "/Harpoon/Harpoon_003.prefab",
        DEEP + "/Harpoon/Harpoon_004.prefab",
    ],
    "3_Asili_Zincirler": [
        DEEP + "/Chains",
        DEEP + "/Stands/Hook_001.prefab",
        DEEP + "/Stands/Hook_002.prefab",
        DEEP + "/Barrel and Box",
        "Assets/Scripts/BreakableChain.cs",
        "Assets/Scripts/HangingPayload.cs",
        "Assets/Editor/ChainSetupTool.cs",
    ],
    "4_Kesiciler": [
        DEEP + "/Tools/Knife_001.prefab",
        DEEP + "/Tools/Knife_002.prefab",
    ],
    "5_Rampalar": [
        GRID + "/GM-Ramp.prefab",
        GRID + "/GM-Slope.prefab",
        GRID + "/GM-Stairs.prefab",
        GRID + "/GM-Steps.prefab",
    ],
}

# Scripts that only compile together with the whole Low Poly Shooter Pack code.
NEEDS_INFIMA_CODE = ("Assets/Scripts/", "Assets/Editor/ChainSetupTool.cs", INFIMA + "/Code/")


def build_index(project):
    guid_to_path, path_to_guid = {}, {}
    assets = os.path.join(project, "Assets")
    for dirpath, dirnames, filenames in os.walk(assets):
        for name in filenames:
            if not name.endswith(".meta"):
                continue
            meta = os.path.join(dirpath, name)
            with open(meta, "rb") as f:
                m = GUID_RE.search(f.read(4096))
            if not m:
                continue
            rel = os.path.relpath(meta[:-5], project).replace(os.sep, "/")
            g = m.group(1).decode()
            guid_to_path[g] = rel
            path_to_guid[rel] = g
    return guid_to_path, path_to_guid


def refs_of(project, rel):
    found = set()
    full = os.path.join(project, rel)
    candidates = [full + ".meta"]
    if os.path.isfile(full) and os.path.splitext(rel)[1].lower() in TEXT_EXT:
        candidates.append(full)
    for path in candidates:
        try:
            with open(path, "rb") as f:
                data = f.read()
        except OSError:
            continue
        if path == full and not data.startswith(b"%YAML") and not rel.lower().endswith((".shadergraph", ".shadersubgraph", ".inputactions")):
            continue
        for m in GUID_RE.finditer(data):
            found.add(m.group(1).decode())
    return found


def expand_roots(project, roots):
    out = []
    for r in roots:
        full = os.path.join(project, r)
        if os.path.isdir(full):
            for dirpath, _, filenames in os.walk(full):
                for name in filenames:
                    if not name.endswith(".meta"):
                        out.append(os.path.relpath(os.path.join(dirpath, name), project).replace(os.sep, "/"))
        elif os.path.isfile(full):
            out.append(r)
        else:
            print("  ! missing root:", r)
    return out


def closure(project, roots, guid_to_path):
    todo, seen = list(roots), set()
    while todo:
        rel = todo.pop()
        if rel in seen:
            continue
        seen.add(rel)
        if rel.startswith(NEEDS_INFIMA_CODE):
            for extra in expand_roots(project, INFIMA_CODE_DIRS):
                if extra not in seen:
                    todo.append(extra)
        for g in refs_of(project, rel):
            if BUILTIN.match(g):
                continue
            p = guid_to_path.get(g)
            if p and p not in seen and os.path.isfile(os.path.join(project, p)):
                todo.append(p)
    return seen


def add_bytes(tar, name, data):
    info = tarfile.TarInfo(name)
    info.size = len(data)
    info.mode = 0o644
    tar.addfile(info, io.BytesIO(data))


def write_package(project, files, path_to_guid, out_path):
    entries = set(files)
    for rel in files:  # include parent folders so they keep their GUIDs
        parts = rel.split("/")
        for i in range(2, len(parts)):
            entries.add("/".join(parts[:i]))
    with tarfile.open(out_path, "w:gz") as tar:
        for rel in sorted(entries):
            g = path_to_guid.get(rel)
            if not g:
                continue
            full = os.path.join(project, rel)
            if os.path.isfile(full):
                with open(full, "rb") as f:
                    add_bytes(tar, g + "/asset", f.read())
            with open(full + ".meta", "rb") as f:
                add_bytes(tar, g + "/asset.meta", f.read())
            add_bytes(tar, g + "/pathname", rel.encode("utf-8"))


def main():
    project, out_dir = sys.argv[1], sys.argv[2]
    os.makedirs(out_dir, exist_ok=True)
    guid_to_path, path_to_guid = build_index(project)
    print("indexed", len(guid_to_path), "assets")
    for name, roots in CATEGORIES.items():
        root_files = expand_roots(project, roots)
        files = closure(project, root_files, guid_to_path)
        out = os.path.join(out_dir, name + ".unitypackage")
        write_package(project, files, path_to_guid, out)
        size = sum(os.path.getsize(os.path.join(project, f)) for f in files)
        prefabs = sorted(os.path.basename(f) for f in root_files if f.endswith(".prefab"))
        print(f"{name}: {len(root_files)} roots, {len(files)} files, {size/1e6:.1f} MB raw, "
              f"package {os.path.getsize(out)/1e6:.1f} MB")
        print("   prefabs:", ", ".join(prefabs))


if __name__ == "__main__":
    main()
