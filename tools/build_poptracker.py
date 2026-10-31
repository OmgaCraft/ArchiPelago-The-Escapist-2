"""Génère les fichiers dérivés du pack PopTracker (objets, locations, carte, icônes, tables d'identifiants)
à partir de l'APWorld, pour que le tracker ne puisse pas diverger des noms et des IDs réels.

Utilisation : python tools/build_poptracker.py
Nécessite Pillow (icônes et carte) : pip install pillow
"""
import importlib.util
import json
import re
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parent.parent
WORLD = ROOT / "apworld" / "the_escapists_2"
PACK = ROOT / "poptracker" / "te2_archipelago_tracker"
BASE = 80000

spec = importlib.util.spec_from_file_location("te2_data", WORLD / "data.py")
data = importlib.util.module_from_spec(spec)
sys.modules["te2_data"] = data
spec.loader.exec_module(data)


def slug(text: str) -> str:
    return re.sub(r"[^a-z0-9]+", "_", text.lower()).strip("_")


def write_json(path: Path, content) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(content, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")


def write_text(path: Path, content: str) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(content, encoding="utf-8", newline="\n")


# ------------------------------------------------------------------ données de l'APWorld
def read_locations() -> dict:
    source = (WORLD / "locations.py").read_text(encoding="utf-8-sig")
    ids = {}
    for name, expression in re.findall(r'^\s*"([^"]+)"\s*:\s*(BASE_LOCATION_ID[ +0-9]*),', source, re.M):
        ids[name] = eval(expression.replace("BASE_LOCATION_ID", str(BASE)), {"__builtins__": {}})
    for start, stop, name, offset in re.findall(
            r'for i in range ?\((\d+), ?(\d+)\): LOCATION_NAME_TO_ID\[f"(.+?) Desk \{i\}"\] = BASE_LOCATION_ID \+ (\d+) \+ i', source):
        for i in range(int(start), int(stop)):
            ids[f"{name} Desk {i}"] = BASE + int(offset) + i
    for name, offset in data.dlc_location_ids().items():
        ids[name] = BASE + offset
    for name, offset in data.MULTIPLAYER_ESCAPE_IDS.items():
        ids[name] = BASE + offset
    return ids


def read_items() -> dict:
    source = (WORLD / "items.py").read_text(encoding="utf-8-sig").split("DEFAULT_ITEM_CLASSIFICATIONS")[0]
    return {name: int(value) for name, value in re.findall(r'^\s*"([^"]+)"\s*:\s*(\d+)', source, re.M)}


LOCATIONS = read_locations()
ITEMS = read_items()
PRISONS = data.PRISONS

JOBS = ["Woodwork", "Shoemaker", "Blacksmith", "Mining", "Plumbing", "Engineering", "Kitchen", "Farming",
        "Waste Disposal", "Mail Sorting", "Canine Carer", "Painting"]
STATS = [("strength", "Strength"), ("stamina", "Stamina"), ("intellect", "Intellect")]

# ------------------------------------------------------------------ icônes
CATEGORY_COLORS = {
    "unlock": (46, 110, 168), "tool": (176, 112, 40), "key": (150, 130, 30), "escape": (110, 70, 150),
    "stat": (50, 140, 80), "misc": (90, 90, 100), "map": (40, 44, 52),
}


def font(size: int):
    for name in ("arialbd.ttf", "arial.ttf", "segoeuib.ttf"):
        try:
            return ImageFont.truetype("C:/Windows/Fonts/" + name, size)
        except OSError:
            continue
    return ImageFont.load_default()


def initials(label: str) -> str:
    words = [w for w in re.split(r"[^A-Za-z0-9]+", label) if w]
    if len(words) == 1:
        return words[0][:3].upper()
    return "".join(w[0] for w in words[:3]).upper()


def make_icon(path: Path, label: str, category: str) -> None:
    img = Image.new("RGBA", (48, 48), (0, 0, 0, 0))
    draw = ImageDraw.Draw(img)
    draw.rounded_rectangle((1, 1, 46, 46), radius=7, fill=CATEGORY_COLORS[category] + (255,), outline=(235, 235, 235, 255), width=2)
    text = initials(label)
    f = font(20 if len(text) <= 2 else 16)
    box = draw.textbbox((0, 0), text, font=f)
    draw.text(((48 - (box[2] - box[0])) / 2 - box[0], (48 - (box[3] - box[1])) / 2 - box[1]), text, font=f, fill=(255, 255, 255, 255))
    path.parent.mkdir(parents=True, exist_ok=True)
    img.save(path)


def blueprint_category(name: str) -> str:
    n = name.lower()
    if any(k in n for k in ("pickaxe", "shovel", "cutter", "multitool", "tool handle")):
        return "tool"
    if "key" in n or "mould" in n:
        return "key"
    return "escape"


# ------------------------------------------------------------------ objets
def build_items() -> dict:
    items = []
    codes = {}  # nom AP -> (code, type)

    def add_toggle(name, code, category, label=None):
        make_icon(PACK / "images" / "items" / f"{code}.png", label or name, category)
        items.append({"name": name, "type": "toggle", "img": f"images/items/{code}.png", "codes": code})

    for prison in PRISONS:
        add_toggle(prison.display + " : prison débloquée", "unlock_" + prison.option, "unlock", prison.display)
        codes[prison.unlock] = ("unlock_" + prison.option, "toggle")

    for key, label in STATS:
        code = "prog_" + key
        make_icon(PACK / "images" / "items" / f"{code}.png", label, "stat")
        items.append({"name": f"Progressive {label}", "type": "consumable", "allow_disabled": True, "min_quantity": 0,
                      "max_quantity": 70, "increment": 1, "decrement": 1, "initial_quantity": 0,
                      "img": f"images/items/{code}.png", "overlay_background": "#000000", "codes": code})
        codes[f"Progressive {label}"] = (code, "consumable")

    blueprints = sorted(n for n in ITEMS if n.startswith("Blueprint: "))
    for name in blueprints:
        short = name[len("Blueprint: "):]
        code = "bp_" + slug(short)
        add_toggle(short, code, blueprint_category(short))
        codes[name] = (code, "toggle")

    # Objet interne : bascule quand le slot_data est chargé, pour forcer le recalcul des règles de visibilité.
    make_icon(PACK / "images" / "items" / "ap_loaded.png", "AP", "misc")
    items.append({"name": "Partie Archipelago chargée", "type": "toggle", "img": "images/items/ap_loaded.png", "codes": "ap_loaded"})

    write_json(PACK / "items" / "items.json", items)
    return {"codes": codes, "blueprints": blueprints}


# ------------------------------------------------------------------ carte et locations
CELL_W, CELL_H, COLS = 200, 210, 6


def grid_positions():
    """Ordre des cases : prisons normales, transports, métiers, stats, puis DLC."""
    order = [p.option for p in PRISONS if not p.transport and not p.desks]
    order += [p.option for p in PRISONS if p.transport]
    order += ["_jobs", "_stats"]
    order += [p.option for p in PRISONS if p.desks]
    positions = {}
    for index, key in enumerate(order):
        col, row = index % COLS, index // COLS
        positions[key] = (col * CELL_W + CELL_W // 2, row * CELL_H + 78)
    return order, positions


def build_map(order, positions):
    rows = (len(order) + COLS - 1) // COLS
    img = Image.new("RGB", (COLS * CELL_W, rows * CELL_H), CATEGORY_COLORS["map"])
    draw = ImageDraw.Draw(img)
    title = font(17)
    labels = {p.option: p.display for p in PRISONS}
    labels["_jobs"] = "Métiers"
    labels["_stats"] = "Stats"
    for index, key in enumerate(order):
        col, row = index % COLS, index // COLS
        x0, y0 = col * CELL_W + 8, row * CELL_H + 8
        color = (58, 66, 80)
        if key in ("_jobs", "_stats"):
            color = (50, 78, 62)
        elif any(p.option == key and p.desks for p in PRISONS):
            color = (74, 58, 86)
        elif any(p.option == key and p.transport for p in PRISONS):
            color = (60, 72, 92)
        draw.rounded_rectangle((x0, y0, x0 + CELL_W - 16, y0 + CELL_H - 16), radius=12, fill=color, outline=(110, 120, 140), width=2)
        text = labels[key]
        box = draw.textbbox((0, 0), text, font=title)
        draw.text((x0 + (CELL_W - 16 - (box[2] - box[0])) / 2 - box[0], y0 + CELL_H - 58), text, font=title, fill=(235, 235, 240))
    (PACK / "images" / "maps").mkdir(parents=True, exist_ok=True)
    img.save(PACK / "images" / "maps" / "te2.png")
    write_json(PACK / "maps" / "maps.json", [{
        "name": "Prisons", "location_size": 40, "location_border_thickness": 3, "img": "images/maps/te2.png"}])


def clean_escape_name(location: str) -> str:
    inner = re.sub(r"^Escape: ", "", location)
    inner = re.sub(r"\s*\([^()]*\)\s*$", "", inner)
    return re.sub(r"\s+", " ", inner).strip()


def build_locations(order, positions):
    locations = []
    mapping = {}  # id -> [chemin]

    def pin(key):
        x, y = positions[key]
        return [{"map": "Prisons", "x": x, "y": y}]

    for prison in PRISONS:
        sections = []
        for escape in prison.escapes:
            name = clean_escape_name(escape.location)
            rule = f"unlock_{prison.option},$esc_{slug(escape.event)}"
            section = {"name": name, "access_rules": [rule]}
            if escape.multiplayer:
                section["visibility_rules"] = ["$show_mp"]
                section["name"] = name + " (coop)"
            sections.append(section)
            if escape.location in LOCATIONS:
                mapping[LOCATIONS[escape.location]] = [f"@{prison.display}/{section['name']}"]
        desk_names = [f"{prison.display} Desk {i}" for i in range(1, 80) if f"{prison.display} Desk {i}" in LOCATIONS]
        sections.append({"name": "Desks", "item_count": len(desk_names), "access_rules": [f"unlock_{prison.option}"]})
        for desk in desk_names:
            mapping[LOCATIONS[desk]] = [f"@{prison.display}/Desks"]
        locations.append({"name": prison.display, "visibility_rules": [f"$show_{prison.option}"],
                          "map_locations": pin(prison.option), "sections": sections})

    job_sections = []
    for job in JOBS:
        job_slug = slug(job)
        job_sections.append({"name": job, "access_rules": [f"$job_{job_slug}"], "visibility_rules": [f"$show_job_{job_slug}"]})
        mapping[LOCATIONS[f"Job: {job}"]] = [f"@Jobs/{job}"]
    locations.append({"name": "Jobs", "map_locations": pin("_jobs"), "sections": job_sections})

    stat_sections = []
    for key, label in STATS:
        stat_sections.append({"name": label, "item_count": 8, "access_rules": ["$any_regular"],
                              "visibility_rules": [f"$show_stat_{key}"]})
        for name, location_id in LOCATIONS.items():
            if name.startswith(f"{label} Stat: "):
                mapping[location_id] = [f"@Stats/{label}"]
    locations.append({"name": "Stats", "map_locations": pin("_stats"), "sections": stat_sections})

    write_json(PACK / "locations" / "locations.json", locations)
    return mapping


# ------------------------------------------------------------------ scripts générés
def lua_table_ids(name, mapping, formatter):
    lines = [f"{name} = {{"]
    for key in sorted(mapping):
        lines.append(f"    [{key}] = {formatter(mapping[key])},")
    lines.append("}")
    return "\n".join(lines) + "\n"


def build_scripts(item_info, location_mapping):
    item_mapping = {ITEMS[name]: value for name, value in item_info["codes"].items()}
    write_text(PACK / "scripts" / "autotracking" / "item_mapping.lua",
               "-- Généré par tools/build_poptracker.py : ne pas modifier à la main.\n" +
               lua_table_ids("ITEM_MAPPING", item_mapping, lambda v: '{"%s", "%s"}' % v))
    write_text(PACK / "scripts" / "autotracking" / "location_mapping.lua",
               "-- Généré par tools/build_poptracker.py : ne pas modifier à la main.\n" +
               lua_table_ids("LOCATION_MAPPING", location_mapping, lambda v: "{" + ", ".join('"%s"' % p for p in v) + "}"))

    lines = ["-- Généré par tools/build_poptracker.py : ne pas modifier à la main.", "",
             "PRISON_OPTIONS = {" + ", ".join(f'"{p.option}"' for p in PRISONS) + "}",
             'STAT_SECTION = { strength = "Strength", stamina = "Stamina", intellect = "Intellect" }', ""]
    for prison in PRISONS:
        lines.append(f'function show_{prison.option}() return prison_enabled("{prison.option}") end')
        for escape in prison.escapes:
            key = slug(escape.event)
            lines.append(f'function esc_{key}() return ESC["{key}"]() end')
    for job in JOBS:
        job_slug = slug(job)
        lines.append(f'function job_{job_slug}() return job_access("{job_slug}") end')
        lines.append(f'function show_job_{job_slug}() return job_visible("{job_slug}") end')
    for key, _ in STATS:
        lines.append(f'function show_stat_{key}() return stat_visible("{key}") end')
    lines.append("function show_mp() return multiplayer_visible() end")
    lines.append("function any_regular() return any_regular_unlocked() end")
    write_text(PACK / "scripts" / "logic" / "logic_gen.lua", "\n".join(lines) + "\n")

    # Chaque événement d'évasion doit avoir sa règle dans logic.lua.
    logic = (PACK / "scripts" / "logic" / "logic.lua").read_text(encoding="utf-8")
    missing = [slug(e.event) for p in PRISONS for e in p.escapes if f"    {slug(e.event)} = function" not in logic]
    if missing:
        raise SystemExit("Règles manquantes dans logic.lua : " + ", ".join(missing))


# ------------------------------------------------------------------ mise en page
def build_layouts(item_info):
    unlock_codes = ["unlock_" + p.option for p in PRISONS]
    rows_unlock = [unlock_codes[i:i + 4] for i in range(0, len(unlock_codes), 4)]
    blueprint_codes = [item_info["codes"][name][0] for name in item_info["blueprints"]]
    rows_bp = [blueprint_codes[i:i + 10] for i in range(0, len(blueprint_codes), 10)]
    grid = {"type": "itemgrid", "item_size": "44,44", "item_margin": "2,2", "h_alignment": "center", "item_h_alignment": "center"}
    write_json(PACK / "layouts" / "items.json", {
        "unlocks_layout": dict(grid, rows=rows_unlock),
        "stats_layout": dict(grid, rows=[["prog_strength", "prog_stamina", "prog_intellect"]]),
        "blueprints_layout": dict(grid, rows=rows_bp),
    })
    write_json(PACK / "layouts" / "tracker.json", {"tracker_default": {
        "type": "container", "background": "#000000",
        "content": {"type": "dock", "dropshadow": True, "content": [
            {"type": "dock", "dock": "left", "content": [
                {"type": "group", "header": "Prisons", "dock": "top", "margin": "0,0,3,3",
                 "content": {"type": "layout", "h_alignment": "center", "key": "unlocks_layout"}},
                {"type": "group", "header": "Stats", "dock": "top", "margin": "0,0,3,3",
                 "content": {"type": "layout", "h_alignment": "center", "key": "stats_layout"}},
            ]},
            {"type": "tabbed", "tabs": [
                {"title": "Carte", "content": {"type": "map", "maps": ["Prisons"]}},
                {"title": "Plans", "content": {"type": "layout", "h_alignment": "center", "v_alignment": "top", "key": "blueprints_layout"}},
            ]},
        ]},
    }})


def main():
    PACK.mkdir(parents=True, exist_ok=True)
    item_info = build_items()
    order, positions = grid_positions()
    build_map(order, positions)
    location_mapping = build_locations(order, positions)
    build_scripts(item_info, location_mapping)
    build_layouts(item_info)
    import zipfile
    archive = ROOT / "dist" / "te2_archipelago_tracker.zip"
    archive.parent.mkdir(exist_ok=True)
    with zipfile.ZipFile(archive, "w", zipfile.ZIP_DEFLATED) as z:
        for path in sorted(PACK.rglob("*")):
            if path.is_file():
                z.write(path, path.relative_to(PACK).as_posix())
    print(f"{len(item_info['codes'])} objets suivis, {len(location_mapping)} locations suivies, "
          f"{len(PRISONS)} prisons -> {PACK}")


if __name__ == "__main__":
    main()
