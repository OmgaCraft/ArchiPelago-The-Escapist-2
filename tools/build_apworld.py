"""Empaquette apworld/the_escapists_2 en dist/the_escapists_2.apworld.

Ajoute au manifeste les champs "version" et "compatible_version" qu'Archipelago exige dans un .apworld
(le composant "Build APWorlds" d'Archipelago fait la même chose ; ce script évite d'avoir à cloner Archipelago).

Utilisation : python tools/build_apworld.py
"""
import json
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
WORLD = ROOT / "apworld" / "the_escapists_2"
OUTPUT = ROOT / "dist" / "the_escapists_2.apworld"
CONTAINER_VERSION = 7


def main() -> None:
    manifest = json.loads((WORLD / "archipelago.json").read_text(encoding="utf-8"))
    manifest["version"] = CONTAINER_VERSION
    manifest["compatible_version"] = CONTAINER_VERSION

    OUTPUT.parent.mkdir(parents=True, exist_ok=True)
    with zipfile.ZipFile(OUTPUT, "w", zipfile.ZIP_DEFLATED) as archive:
        for path in sorted(WORLD.rglob("*")):
            if path.is_dir() or "__pycache__" in path.parts or path.suffix == ".pyc":
                continue
            name = f"{WORLD.name}/{path.relative_to(WORLD).as_posix()}"
            if path.name == "archipelago.json":
                archive.writestr(name, json.dumps(manifest, indent=4))
            else:
                archive.write(path, name)
    print(f"{OUTPUT} (world_version {manifest.get('world_version')})")


if __name__ == "__main__":
    main()
