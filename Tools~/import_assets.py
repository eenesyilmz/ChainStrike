"""Copy the assets Chain Strike needs into a Unity project, keeping their GUIDs (.meta files).

1. From ChainStrikeAssets.unitypackage: chosen folders (the package was exported with a nested
   "Assets/Assets/" prefix, which is flattened to "Assets/").
2. From the full Infima Low Poly Shooter Pack folder: the first-person arms, the handgun animation set and
   controllers, plus everything they reference (followed through GUIDs), plus the pack's code.
Usage: python3 -I import_assets.py <unitypackage> <infima_root_dir> <project_dir> [<project_dir> ...]
"""
import os
import re
import shutil
import sys
import tarfile

PACKAGE_PREFIXES = [
    "Assets/Assets/Low Poly Pistol Weapon Pack 1/",
    "Assets/Assets/AssetsStore/Garage_props/",
    "Assets/Assets/NOT_Lonely/Anvil/",
    "Assets/wheel/",
    "Assets/AN Interactive Physical Door Pack/",
    "Assets/Assets/Decimate/Grid Master/FBX/",
    "Assets/Assets/Decimate/Grid Master/Textures/",
]

INFIMA = "Infima Games/Low Poly Shooter Pack - Free Sample"
INFIMA_ROOTS = [
    INFIMA + "/Art/Meshes/Character/SK_FP_CH_Default_Cubic.fbx",
    INFIMA + "/Prefabs/Weapons/P_LPSP_WEP_Handgun_03.prefab",
    INFIMA + "/Audio/SFX/Weapons",
    INFIMA + "/Code",
    "Infima Games/Tools",
]

GUID_RE = re.compile(rb"guid: ([0-9a-f]{32})")
TEXT_EXT = {".prefab", ".mat", ".asset", ".controller", ".overridecontroller", ".anim", ".mask", ".playable",
            ".physicmaterial", ".lighting", ".mixer"}


def fix_path(p):
    return "Assets/" + p[len("Assets/Assets/"):] if p.startswith("Assets/Assets/") else p


def copy_from_package(pkg, projects):
    t = tarfile.open(pkg)
    entries = {}
    for m in t.getmembers():
        parts = m.name.split("/")
        if len(parts) == 2:
            entries.setdefault(parts[0], {})[parts[1]] = m
    n = 0
    for guid, files in entries.items():
        if "pathname" not in files:
            continue
        path = t.extractfile(files["pathname"]).read().decode("utf-8").split("\n")[0]
        if not any(path.startswith(p) or (path + "/").startswith(p) for p in PACKAGE_PREFIXES):
            continue
        dest_rel = fix_path(path)
        asset = t.extractfile(files["asset"]).read() if "asset" in files else None
        meta = t.extractfile(files["asset.meta"]).read() if "asset.meta" in files else None
        for proj in projects:
            dest = os.path.join(proj, dest_rel)
            if asset is not None:
                os.makedirs(os.path.dirname(dest), exist_ok=True)
                open(dest, "wb").write(asset)
            else:
                os.makedirs(dest, exist_ok=True)
            if meta is not None:
                open(dest + ".meta", "wb").write(meta)
        n += 1
    print("package: copied", n, "entries")


def infima_index(root):
    g2p = {}
    for dirpath, _, files in os.walk(root):
        for f in files:
            if f.endswith(".meta"):
                full = os.path.join(dirpath, f)
                m = GUID_RE.search(open(full, "rb").read(4096))
                if m:
                    g2p[m.group(1).decode()] = os.path.relpath(full[:-5], root)
    return g2p


def refs(root, rel):
    out = set()
    full = os.path.join(root, rel)
    for path in (full + ".meta", full):
        if path == full and (not os.path.isfile(full) or os.path.splitext(rel)[1].lower() not in TEXT_EXT):
            continue
        try:
            data = open(path, "rb").read()
        except OSError:
            continue
        out.update(m.group(1).decode() for m in GUID_RE.finditer(data))
    return out


def expand(root, rel):
    full = os.path.join(root, rel)
    if os.path.isdir(full):
        res = []
        for dirpath, _, files in os.walk(full):
            res += [os.path.relpath(os.path.join(dirpath, f), root) for f in files if not f.endswith(".meta")]
        return res
    return [rel] if os.path.isfile(full) else []


def copy_from_infima(root, projects):
    g2p = infima_index(root)
    todo = [p for r in INFIMA_ROOTS for p in expand(root, r)]
    seen = set()
    while todo:
        rel = todo.pop()
        if rel in seen:
            continue
        seen.add(rel)
        for g in refs(root, rel):
            p = g2p.get(g)
            if p and p not in seen and os.path.isfile(os.path.join(root, p)):
                todo.append(p)
    # parent folders with their metas
    folders = set()
    for rel in seen:
        parts = rel.split(os.sep)
        for i in range(1, len(parts)):
            folders.add(os.sep.join(parts[:i]))
    for proj in projects:
        for rel in sorted(folders):
            os.makedirs(os.path.join(proj, "Assets", rel), exist_ok=True)
            src_meta = os.path.join(root, rel + ".meta")
            if os.path.isfile(src_meta):
                shutil.copy2(src_meta, os.path.join(proj, "Assets", rel + ".meta"))
        for rel in seen:
            dest = os.path.join(proj, "Assets", rel)
            os.makedirs(os.path.dirname(dest), exist_ok=True)
            shutil.copy2(os.path.join(root, rel), dest)
            shutil.copy2(os.path.join(root, rel + ".meta"), dest + ".meta")
    size = sum(os.path.getsize(os.path.join(root, r)) for r in seen)
    print(f"infima: copied {len(seen)} files ({size / 1e6:.1f} MB)")


if __name__ == "__main__":
    pkg, infima_root, projects = sys.argv[1], sys.argv[2], [os.path.join(p, "") for p in sys.argv[3:]]
    copy_from_package(pkg, projects)
    copy_from_infima(infima_root, projects)
