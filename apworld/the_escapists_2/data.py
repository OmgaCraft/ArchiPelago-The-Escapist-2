from __future__ import annotations

from typing import TYPE_CHECKING, NamedTuple

if TYPE_CHECKING:
    from .world import TheEscapists2World


class Escape(NamedTuple):
    location: str
    event: str
    multiplayer: bool


class Prison(NamedTuple):
    option: str
    region: str
    display: str
    unlock: str
    transport: bool
    escapes: tuple[Escape, ...]
    desks: int = 0   # > 0 : DLC prison, handled generically (desk count, id block)
    block: int = 0


# Escape lists come from the game's own milestone text (Text.Milestone.<Prison>.EscapeN).
# Multiplayer escapes (co-op only) are only created when the multiplayer_escapes option is on.
PRISONS: tuple[Prison, ...] = (
    Prison("center_perks", "Center Perks", "Center Perks 2.0", "Center Perks 2.0 Prison Unlock", False, (
        Escape("Escape: Perimeter Breakout (Center Perks 2.0)", "CP2.0 PE", False),
        Escape("Escape: Meet the Crew (Center Perks 2.0)", "CP2.0 MTC", False),
        Escape("Escape: Last Post (Center Perks 2.0)", "CP2.0 LP", True),
    )),
    Prison("rattlesnake_springs", "Rattlesnake Springs", "Rattlesnake Springs", "Rattlesnake Springs Prison Unlock", False, (
        Escape("Escape: Perimeter Breakout (Rattlesnake Springs)", "RSS PE", False),
        Escape("Escape: Zip It Up (Rattlesnake Springs)", "RSS ZIU", False),
        Escape("Escape: Take Out The Trash (Rattlesnake Springs)", "RSS TOTT", True),
    )),
    Prison("kapow_camp", "KAPOW Camp", "K.A.P.O.W Camp", "K.A.P.O.W Camp Prison Unlock", False, (
        Escape("Escape: Perimeter Breakout (K.A.P.O.W Camp)", "KAPOW PE", False),
        Escape("Escape: Speed McQueen (K.A.P.O.W Camp)", "KAPOW SM", False),
        Escape("Escape: Glide To Victory (K.A.P.O.W Camp)", "KAPOW GTV", True),
    )),
    Prison("hmp_offshore", "HMP Offshore", "H.M.P. Offshore", "H.M.P. Offshore Prison Unlock", False, (
        Escape("Escape: Perimeter Breakout (H.M.P. Offshore)", "HMPOff PE", False),
        Escape("Escape: Swimming With Dolphins  (H.M.P. Offshore)", "HMPOff SWD", False),
        Escape("Escape: Trash Talk  (H.M.P. Offshore)", "HMPOff TT", False),
        Escape("Escape: Bad Intentions (H.M.P. Offshore)", "HMPOff BI", True),
    )),
    Prison("fort_tundra", "Fort Tundra", "Fort Tundra", "Fort Tundra Prison Unlock", False, (
        Escape("Escape: Perimeter Breakout (Fort Tundra)", "FT PE", False),
        Escape("Escape: Rock-hammer Hard Place (Fort Tundra)", "FT RHHP", False),
        Escape("Escape: Fun With Jeeps (Fort Tundra)", "FT FWJ", True),
    )),
    Prison("area_17", "Area 17", "Area 17", "Area 17 Prison Unlock", False, (
        Escape("Escape: Perimeter Breakout (Area 17)", "A17 PE", False),
        Escape("Escape: I'm Only Human (Area 17)", "A17 IOH", False),
        Escape("Escape: Alien Technology (Area 17)", "A17 AT", True),
    )),
    Prison("uss_anomaly", "USS Anomaly", "U.S.S. Anomaly", "U.S.S. Anomaly Prison Unlock", False, (
        Escape("Escape: Perimeter Breakout (U.S.S. Anomaly)", "USSA PE", False),
        Escape("Escape: Race From Space (U.S.S. Anomaly)", "USSA RFS", False),
        Escape("Escape: Peas In A Pod (U.S.S. Anomaly)", "USSA PIAP", True),
    )),
    Prison("cougar_creek_railroad", "Cougar Creek", "Cougar Creek Railroad", "Cougar Creek Railroad Prison Unlock", True, (
        Escape("Escape: My Little Phoney (Cougar Creek Railroad)", "CCR MLP", False),
        Escape("Escape: Hooked On You (Cougar Creek Railroad)", "CCR HOY", False),
        Escape("Escape: Do The Locomotive (Cougar Creek Railroad)", "CCR DTL", True),
        Escape("Escape: Loose Caboose (Cougar Creek Railroad)", "CCR LC", True),
    )),
    Prison("hms_orca", "HMS Orca", "H.M.S. Orca", "H.M.S. Orca Prison Unlock", True, (
        Escape("Escape: Scuba Doo (H.M.S. Orca)", "HMSO SD", False),
        Escape("Escape: Wave Goodbye (H.M.S. Orca)", "HMSO WG", False),
        Escape("Escape: Masters Of Illusion (H.M.S. Orca)", "HMSO MOI", True),
        Escape("Escape: Taking Back Control (H.M.S. Orca)", "HMSO TBC", True),
    )),
    Prison("air_force_con", "Air Force Con", "Air Force Con", "Air Force Con Prison Unlock", True, (
        Escape("Escape: Passport To Freedom (Air Force Con)", "AFC PTF", False),
        Escape("Escape: Plane Crazy (Air Force Con)", "AFC PC", False),
        Escape("Escape: Regain Control (Air Force Con)", "AFC RC", True),
        Escape("Escape: Plane Sailing (Air Force Con)", "AFC PS", True),
    )),

    # --- DLC prisons (each is an option, off by default). Desk counts come from the game's asset bundles minus the
    # one desk that does not exist in a single-player game; they are verified in game with the F8 desk dump.
    Prison("glorious_regime", "Glorious Regime", "Glorious Regime", "Glorious Regime Prison Unlock", False, (
        Escape("Escape: Perimeter Breakout (Glorious Regime)", "GR PE", False),
        Escape("Escape: Cold Case (Glorious Regime)", "GR CC", False),
        Escape("Escape: Get To Da' Chopper (Glorious Regime)", "GR GDC", True),
    ), 38, 11),
    Prison("wicked_ward", "Wicked Ward", "Wicked Ward", "Wicked Ward Prison Unlock", False, (
        Escape("Escape: Perimeter Breakout (Wicked Ward)", "WW PE", False),
        Escape("Escape: A Grave Affair (Wicked Ward)", "WW AGA", False),
        Escape("Escape: Monster Mash (Wicked Ward)", "WW MM", True),
    ), 31, 12),
    Prison("santas_shakedown", "Santas Shakedown", "Santa's Shakedown", "Santa's Shakedown Prison Unlock", False, (
        Escape("Escape: Perimeter Breakout (Santa's Shakedown)", "SS PE", False),
        Escape("Escape: Top Of The Naughty List (Santa's Shakedown)", "SS TNL", False),
        Escape("Escape: It's Behind You (Santa's Shakedown)", "SS IBY", True),
    ), 28, 13),
    Prison("big_top_breakout", "Big Top Breakout", "Big Top Breakout", "Big Top Breakout Prison Unlock", False, (
        Escape("Escape: Perimeter Breakout (Big Top Breakout)", "BT PE", False),
        Escape("Escape: It's A Long Shot (Big Top Breakout)", "BT ALS", False),
        Escape("Escape: Wind Up Merchant (Big Top Breakout)", "BT WUM", True),
    ), 37, 14),
    Prison("dungeons_and_duct_tape", "Dungeons And Duct Tape", "Dungeons & Duct Tape", "Dungeons & Duct Tape Prison Unlock", False, (
        Escape("Escape: Perimeter Breakout (Dungeons & Duct Tape)", "DDT PE", False),
        Escape("Escape: Tis But A Scratch (Dungeons & Duct Tape)", "DDT TBAS", False),
        Escape("Escape: Siege The Day (Dungeons & Duct Tape)", "DDT STD", True),
    ), 52, 15),
    Prison("snow_way_out", "Snow Way Out", "Snow Way Out", "Snow Way Out Prison Unlock", False, (
        Escape("Escape: Perimeter Breakout (Snow Way Out)", "SWO PE", False),
        Escape("Escape: It's Not A Toy (Snow Way Out)", "SWO INAT", False),
        Escape("Escape: Batteries Not Included (Snow Way Out)", "SWO BNI", True),
    ), 30, 16),
)

# Location IDs for multiplayer escapes: prison block + 150 + n (solo escapes use + 100 + n).
MULTIPLAYER_ESCAPE_IDS: dict[str, int] = {
    "Escape: Last Post (Center Perks 2.0)": 1000 + 151,
    "Escape: Take Out The Trash (Rattlesnake Springs)": 2000 + 151,
    "Escape: Glide To Victory (K.A.P.O.W Camp)": 3000 + 151,
    "Escape: Bad Intentions (H.M.P. Offshore)": 4000 + 151,
    "Escape: Fun With Jeeps (Fort Tundra)": 5000 + 151,
    "Escape: Alien Technology (Area 17)": 6000 + 151,
    "Escape: Peas In A Pod (U.S.S. Anomaly)": 7000 + 151,
    "Escape: Do The Locomotive (Cougar Creek Railroad)": 8000 + 151,
    "Escape: Loose Caboose (Cougar Creek Railroad)": 8000 + 152,
    "Escape: Masters Of Illusion (H.M.S. Orca)": 9000 + 151,
    "Escape: Taking Back Control (H.M.S. Orca)": 9000 + 152,
    "Escape: Regain Control (Air Force Con)": 10000 + 151,
    "Escape: Plane Sailing (Air Force Con)": 10000 + 152,
}


def enabled_prisons(world: TheEscapists2World) -> list[Prison]:
    return [prison for prison in PRISONS if getattr(world.options, prison.option)]


def active_escapes(world: TheEscapists2World, prison: Prison) -> list[Escape]:
    """Escapes that exist as locations for this world (multiplayer ones only if enabled)."""
    include_multiplayer = bool(world.options.multiplayer_escapes)
    return [escape for escape in prison.escapes if include_multiplayer or not escape.multiplayer]


def dlc_prisons() -> tuple[Prison, ...]:
    return tuple(prison for prison in PRISONS if prison.desks)


def regular_prisons(world: TheEscapists2World) -> list[Prison]:
    """Enabled prisons that are not transport prisons (they have a gym, library and jobs)."""
    return [prison for prison in enabled_prisons(world) if not prison.transport]


def dlc_location_ids() -> dict[str, int]:
    """IDs for every DLC escape (solo block + 100 + n, multiplayer block + 150 + n) and desk (block + n)."""
    ids: dict[str, int] = {}
    for prison in dlc_prisons():
        solo = multi = 0
        for escape in prison.escapes:
            if escape.multiplayer:
                multi += 1
                ids[escape.location] = prison.block * 1000 + 150 + multi
            else:
                solo += 1
                ids[escape.location] = prison.block * 1000 + 100 + solo
        for i in range(1, prison.desks + 1):
            ids[f"{prison.display} Desk {i}"] = prison.block * 1000 + i
    return ids
