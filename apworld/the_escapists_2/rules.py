from __future__ import annotations

import logging
from typing import TYPE_CHECKING

from BaseClasses import CollectionState
from rule_builder.rules import And, Has, HasAny, Or, Rule, True_

from . import data
from .options import Goal

if TYPE_CHECKING:
    from .world import TheEscapists2World

def set_all_rules(world: TheEscapists2World) -> None:
    set_all_entrance_rules(world)
    set_all_location_rules(world)
    set_completion_condition(world)

CP2_Unlock = "Center Perks 2.0 Prison Unlock"
RSS_Unlock = "Rattlesnake Springs Prison Unlock"
KAPOW_Unlock = "K.A.P.O.W Camp Prison Unlock"
HMPOFF_Unlock = "H.M.P. Offshore Prison Unlock"
FT_Unlock = "Fort Tundra Prison Unlock"
A17_Unlock = "Area 17 Prison Unlock"
USSA_Unlock = "U.S.S. Anomaly Prison Unlock"
CCR_Unlock = "Cougar Creek Railroad Prison Unlock"
HMSO_Unlock = "H.M.S. Orca Prison Unlock"
AFC_Unlock = "Air Force Con Prison Unlock"

def can_do_perimeter_breakout(world: TheEscapists2World) -> Has:
    items_for_40_intellect = get_items_required_for_stat_value(world, "Intellect", 40)
    items_for_50_intellect = get_items_required_for_stat_value(world, "Intellect", 50)
    items_for_60_intellect = get_items_required_for_stat_value(world, "Intellect", 60)
    items_for_70_intellect = get_items_required_for_stat_value(world, "Intellect", 70)

    CAN_DO_CHIP = (Has("Blueprint: Flimsy Pickaxe") & Has("Progressive Intellect", items_for_40_intellect)) | (Has( "Blueprint: Flimsy Shovel") & Has("Progressive Intellect", items_for_40_intellect)) | (Has( "Blueprint: Lightweight Pickaxe") & Has("Progressive Intellect", items_for_50_intellect)) | (Has( "Blueprint: Lightweight Shovel") & Has("Progressive Intellect", items_for_50_intellect)) | (Has( "Blueprint: Sturdy Pickaxe") & Has("Progressive Intellect", items_for_60_intellect)) | (Has( "Blueprint: Sturdy Shovel") & Has("Progressive Intellect", items_for_60_intellect)) | (Has( "Blueprint: Multitool") & Has("Progressive Intellect", items_for_70_intellect))
    CAN_DO_CUT = (Has("Blueprint: Flimsy Cutters") & Has("Progressive Intellect", items_for_40_intellect)) | (Has( "Blueprint: Lightweight Cutters") & Has("Progressive Intellect", items_for_50_intellect)) | (Has( "Blueprint: Sturdy Cutters") & Has("Progressive Intellect", items_for_60_intellect))
    CAN_DO_DIG = (Has("Blueprint: Flimsy Shovel") & Has("Progressive Intellect", items_for_40_intellect)) | (Has( "Blueprint: Flimsy Pickaxe") & Has("Progressive Intellect", items_for_40_intellect)) | (Has( "Blueprint: Lightweight Shovel") & Has("Progressive Intellect", items_for_50_intellect)) | (Has( "Blueprint: Lightweight Pickaxe") & Has("Progressive Intellect", items_for_50_intellect)) | (Has( "Blueprint: Sturdy Shovel") & Has("Progressive Intellect", items_for_60_intellect)) | (Has( "Blueprint: Sturdy Pickaxe") & Has("Progressive Intellect", items_for_60_intellect)) | (Has( "Blueprint: Multitool") & Has("Progressive Intellect", items_for_70_intellect))
    can_do_perimeter = CAN_DO_CHIP | CAN_DO_CUT | CAN_DO_DIG
    return can_do_perimeter

def can_do_cut(world: TheEscapists2World) -> Has:
    items_for_40_intellect = get_items_required_for_stat_value(world, "Intellect", 40)
    items_for_50_intellect = get_items_required_for_stat_value(world, "Intellect", 50)
    items_for_60_intellect = get_items_required_for_stat_value(world, "Intellect", 60)

    CAN_DO_CUT = (Has("Blueprint: Flimsy Cutters") & Has("Progressive Intellect", items_for_40_intellect)) | (Has("Blueprint: Lightweight Cutters") & Has("Progressive Intellect", items_for_50_intellect)) | (Has("Blueprint: Sturdy Cutters") & Has("Progressive Intellect", items_for_60_intellect))
    return CAN_DO_CUT

#TODO: CHECK IF REQUIRED BEFORE RELEASE
def get_current_stat_value(world: TheEscapists2World, state: CollectionState, stat_to_check) -> None:
    if stat_to_check == "Strength":
        option_step = world.options.strength_step
        progressive_item = "Progressive Strength"
    elif stat_to_check == "Stamina" :
        option_step = world.options.stamina_step
        progressive_item = "Progressive Stamina"
    elif stat_to_check == "Intellect":
        option_step = world.options.intellect_step
        progressive_item = "Progressive Intellect"
    else:
        raise KeyError("Stat Value check not valid, value provided did not match a stat type.")

    num_of_progressives_received = state.count_from_list(progressive_item, world.player)

    current_stat_value = 30 + (num_of_progressives_received * option_step)

    if current_stat_value > 100:
        return 100

    else:
        return current_stat_value

def get_items_required_for_stat_value(world: TheEscapists2World, stat_to_check, value_to_get) -> int:
    if stat_to_check == "Strength":
        option_step = world.options.strength_step
    elif stat_to_check == "Stamina":
        option_step = world.options.stamina_step
    elif stat_to_check == "Intellect":
        option_step = world.options.intellect_step
    else:
        raise KeyError("Stat Value check not valid, value provided did not match a stat type. Can't return the items required for this stat value.")

    if option_step == 0:
        return 0

    items_required = 0
    for i in range(30, 100, option_step):
        if i >= value_to_get:
            return items_required
        items_required += 1
    return items_required


def build_escape_rules(world: TheEscapists2World) -> dict[str, Rule]:
    """Logic for every escape location, solo and multiplayer."""
    def intellect(value: int) -> Rule:
        return Has("Progressive Intellect", get_items_required_for_stat_value(world, "Intellect", value))

    red_key = Has("Blueprint: Key Mould Red") & Has("Blueprint: Plastic Red Key")
    cyan_key = Has("Blueprint: Key Mould Cyan") & Has("Blueprint: Plastic Cyan Key")
    perimeter = can_do_perimeter_breakout(world)
    # Sturdy tools reach 60 intellect; the Multitool needs 70 (rules of the original author).
    sturdy_tool = ((Has("Blueprint: Sturdy Pickaxe") | Has("Blueprint: Sturdy Shovel")) & intellect(60)) | (Has("Blueprint: Multitool") & intellect(70))

    return {
        # Center Perks 2.0
        "Escape: Perimeter Breakout (Center Perks 2.0)": perimeter,
        "Escape: Meet the Crew (Center Perks 2.0)": Has("Blueprint: Fake Audio Equipment") & intellect(50),
        # Rattlesnake Springs
        "Escape: Perimeter Breakout (Rattlesnake Springs)": perimeter,
        "Escape: Zip It Up (Rattlesnake Springs)": Has("Blueprint: Complete Crossbow") & red_key & intellect(70),
        # K.A.P.O.W Camp
        "Escape: Perimeter Breakout (K.A.P.O.W Camp)": perimeter,
        "Escape: Speed McQueen (K.A.P.O.W Camp)": intellect(40) & Has("Blueprint: Makeshift Rocket Thruster") & Has("Blueprint: Makeshift Ladder"),
        # H.M.P. Offshore
        "Escape: Perimeter Breakout (H.M.P. Offshore)": perimeter,
        "Escape: Swimming With Dolphins  (H.M.P. Offshore)": intellect(70) & Has("Blueprint: Fishing Rod") & red_key,
        "Escape: Trash Talk  (H.M.P. Offshore)": intellect(60) & Has("Blueprint: Breathable Trash Bag") & red_key,
        # Fort Tundra (the Rock Hammer is acquired via a quest)
        "Escape: Perimeter Breakout (Fort Tundra)": perimeter,
        "Escape: Rock-hammer Hard Place (Fort Tundra)": can_do_cut(world) & intellect(70),
        # Area 17
        "Escape: Perimeter Breakout (Area 17)": perimeter,
        "Escape: I'm Only Human (Area 17)": intellect(60) & Has("Blueprint: Security Pass") & red_key & cyan_key,
        # U.S.S. Anomaly
        "Escape: Perimeter Breakout (U.S.S. Anomaly)": perimeter,
        "Escape: Race From Space (U.S.S. Anomaly)": intellect(60) & Has("Blueprint: Contraband Pouch") & red_key,
        # Cougar Creek Railroad
        "Escape: My Little Phoney (Cougar Creek Railroad)": Has("Blueprint: Pretend Carrot") & intellect(30),
        "Escape: Hooked On You (Cougar Creek Railroad)": Has("Blueprint: Grappling Hook") & intellect(70),
        # H.M.S. Orca (Wave Goodbye needs nothing crafted)
        "Escape: Scuba Doo (H.M.S. Orca)": Has("Blueprint: Makeshift Breathing Apparatus") & intellect(60),
        "Escape: Wave Goodbye (H.M.S. Orca)": True_(),
        # Air Force Con
        "Escape: Plane Crazy (Air Force Con)": Has("Blueprint: Makeshift Harness") & Has("Blueprint: Parachute") & intellect(30),
        "Escape: Passport To Freedom (Air Force Con)": Has("Blueprint: Energy Module") & intellect(60),

        # DLC prisons (spreadsheet "Solo Unique" / "PB" columns). Intellect values are the recipes' own requirements.
        "Escape: Perimeter Breakout (Glorious Regime)": (Has("Blueprint: Grappling Hook") & intellect(70)) | (Has("Blueprint: Bed Dummy") & (can_do_cut(world) | sturdy_tool)),
        "Escape: Cold Case (Glorious Regime)": Has("Blueprint: Heart Rate Slower") & Has("Blueprint: Infirmary Outfit") & intellect(50),
        "Escape: Perimeter Breakout (Wicked Ward)": Has("Blueprint: Bed Dummy") & perimeter,
        "Escape: A Grave Affair (Wicked Ward)": Has("Blueprint: Pretend Flower") & Has("Blueprint: Padded Inmate Outfit") & Has("Blueprint: Axe") & red_key & Has("Blueprint: Flimsy Shovel") & Has("Blueprint: Super Knuckle Duster") & intellect(60),
        "Escape: Perimeter Breakout (Santa's Shakedown)": sturdy_tool,
        "Escape: Top Of The Naughty List (Santa's Shakedown)": Has("Blueprint: Mince Pie") & Has("Blueprint: Pretend Carrot") & Has("Blueprint: Letter To Santa") & intellect(40),
        "Escape: Perimeter Breakout (Big Top Breakout)": Has("Blueprint: Bed Dummy") & (sturdy_tool | (cyan_key & Has("Blueprint: Lightweight Cutters") & intellect(50))),
        "Escape: It's A Long Shot (Big Top Breakout)": Has("Blueprint: Makeshift Launcher") & Has("Blueprint: Makeshift Helmet") & intellect(60),
        "Escape: Perimeter Breakout (Dungeons & Duct Tape)": sturdy_tool & Has("Blueprint: Wooden Oar"),
        "Escape: Tis But A Scratch (Dungeons & Duct Tape)": Has("Blueprint: Makeshift Sword") & Has("Blueprint: Makeshift Helmet") & Has("Blueprint: Makeshift Chest Plate") & Has("Blueprint: Makeshift Greaves") & Has("Blueprint: Makeshift Gauntlets") & Has("Blueprint: Grappling Hook") & intellect(70),
        "Escape: Perimeter Breakout (Snow Way Out)": Has("Blueprint: Bed Dummy") & (sturdy_tool | red_key | (Has("Blueprint: Grappling Hook") & intellect(70))),
        "Escape: It's Not A Toy (Snow Way Out)": Has("Blueprint: Cardboard Box") & intellect(50),
        # Multiplayer escapes of DLC prisons: not in the spreadsheet yet, perimeter tools as a placeholder.
        "Escape: Get To Da' Chopper (Glorious Regime)": perimeter,
        "Escape: Monster Mash (Wicked Ward)": perimeter,
        "Escape: It's Behind You (Santa's Shakedown)": perimeter,
        "Escape: Wind Up Merchant (Big Top Breakout)": perimeter,
        "Escape: Siege The Day (Dungeons & Duct Tape)": perimeter,
        "Escape: Batteries Not Included (Snow Way Out)": perimeter,

        # Multiplayer escapes. Requirements for regular prisons are not mapped yet (spreadsheet columns empty):
        # a working perimeter toolset is used as a placeholder until they are.
        "Escape: Last Post (Center Perks 2.0)": perimeter,
        "Escape: Take Out The Trash (Rattlesnake Springs)": perimeter,
        "Escape: Glide To Victory (K.A.P.O.W Camp)": perimeter,
        "Escape: Bad Intentions (H.M.P. Offshore)": perimeter,
        "Escape: Fun With Jeeps (Fort Tundra)": perimeter,
        "Escape: Alien Technology (Area 17)": perimeter,
        "Escape: Peas In A Pod (U.S.S. Anomaly)": perimeter,
        # Transport prisons, from the spreadsheet: crowbars / oxygen tanks are found, not crafted.
        "Escape: Do The Locomotive (Cougar Creek Railroad)": True_(),
        "Escape: Loose Caboose (Cougar Creek Railroad)": True_(),
        "Escape: Masters Of Illusion (H.M.S. Orca)": Has("Blueprint: Gun Maker Kit") & Has("Blueprint: Moulded Gun") & Has("Blueprint: Fake Gun"),
        "Escape: Taking Back Control (H.M.S. Orca)": True_(),
        "Escape: Regain Control (Air Force Con)": True_(),
        "Escape: Plane Sailing (Air Force Con)": True_(),
    }


def set_all_entrance_rules(world: TheEscapists2World) -> None:
    escape_rules = build_escape_rules(world)
    goal = world.options.goal.value
    for prison in data.enabled_prisons(world):
        world.set_rule(world.get_entrance(f"Menu to {prison.region}"), Has(prison.unlock))
        rules = []
        for escape in data.active_escapes(world, prison):
            rule = escape_rules[escape.location]
            rules.append(rule)
            world.set_rule(world.get_location(escape.location), rule)
            world.set_rule(world.get_location(escape.event), rule)
        if goal == Goal.option_different_prisons:
            world.set_rule(world.get_location(f"{prison.display} Escaped"), Or(*rules))
        elif goal == Goal.option_complete_prisons:
            world.set_rule(world.get_location(f"{prison.display} Completed"), And(*rules))


def set_all_location_rules(world: TheEscapists2World) -> None:
#    logging.warning("Job locations currently disabled for fuzz testing. Please notify the dev (BigCelery842906) if you get this notification")
    if world.options.rattlesnake_springs or world.options.hmp_offshore:
        items_for_30_strength = get_items_required_for_stat_value(world, "Strength", 30)
        items_for_40_intellect = get_items_required_for_stat_value(world, "Intellect", 40)
        world.set_rule(world.get_location("Job: Woodwork"), HasAny(RSS_Unlock, HMPOFF_Unlock) & Has("Progressive Strength", items_for_30_strength) & Has("Progressive Intellect", items_for_40_intellect))

    if world.options.center_perks or world.options.rattlesnake_springs:
        items_for_40_strength = get_items_required_for_stat_value(world, "Strength", 40)
        items_for_80_intellect = get_items_required_for_stat_value(world, "Intellect", 80)
        world.set_rule(world.get_location("Job: Shoemaker"), HasAny(CP2_Unlock, RSS_Unlock) & Has("Progressive Strength", items_for_40_strength) & Has("Progressive Intellect", items_for_80_intellect))

    if world.options.hmp_offshore or world.options.fort_tundra or world.options.area_17:
        items_for_50_strength = get_items_required_for_stat_value(world, "Strength", 50)
        items_for_80_intellect = get_items_required_for_stat_value(world, "Intellect", 80)
        world.set_rule(world.get_location("Job: Blacksmith"), HasAny(HMPOFF_Unlock, FT_Unlock, A17_Unlock) & Has("Progressive Strength", items_for_50_strength) & Has("Progressive Intellect", items_for_80_intellect))

    if world.options.hmp_offshore or world.options.uss_anomaly:
        items_for_70_strength = get_items_required_for_stat_value(world, "Strength", 70)
        items_for_50_intellect = get_items_required_for_stat_value(world, "Intellect", 50)
        world.set_rule(world.get_location("Job: Mining"), HasAny(HMPOFF_Unlock, USSA_Unlock) & Has("Progressive Strength", items_for_70_strength) & Has("Progressive Intellect", items_for_50_intellect))

    if world.options.kapow_camp or world.options.fort_tundra or world.options.area_17:
        items_for_40_strength = get_items_required_for_stat_value(world, "Strength", 40)
        items_for_40_intellect = get_items_required_for_stat_value(world, "Intellect", 40)
        world.set_rule(world.get_location("Job: Plumbing"), HasAny(KAPOW_Unlock, FT_Unlock, A17_Unlock) & Has("Progressive Strength", items_for_40_strength) & Has("Progressive Intellect", items_for_40_intellect))

    if world.options.area_17 or world.options.uss_anomaly:
        items_for_30_strength = get_items_required_for_stat_value(world, "Strength", 30)
        items_for_80_intellect = get_items_required_for_stat_value(world, "Intellect", 80)
        world.set_rule(world.get_location("Job: Engineering"), HasAny(A17_Unlock, USSA_Unlock) & Has("Progressive Strength", items_for_30_strength) & Has("Progressive Intellect", items_for_80_intellect))

    if world.options.kapow_camp or world.options.uss_anomaly:
        items_for_30_strength = get_items_required_for_stat_value(world, "Strength", 30)
        items_for_40_intellect = get_items_required_for_stat_value(world, "Intellect", 40)
        world.set_rule(world.get_location("Job: Kitchen"), HasAny(KAPOW_Unlock, USSA_Unlock) & Has("Progressive Strength", items_for_30_strength) & Has("Progressive Intellect", items_for_40_intellect))
        items_for_30_intellect = get_items_required_for_stat_value(world, "Intellect", 30)
        world.set_rule(world.get_location("Job: Farming"), HasAny(KAPOW_Unlock, USSA_Unlock) & Has("Progressive Strength", items_for_30_strength) & Has("Progressive Intellect", items_for_30_intellect))

    if world.options.center_perks or world.options.rattlesnake_springs or world.options.area_17:
        items_for_60_strength = get_items_required_for_stat_value(world, "Strength", 60)
        items_for_30_intellect = get_items_required_for_stat_value(world, "Intellect", 30)
        world.set_rule(world.get_location("Job: Waste Disposal"), HasAny(CP2_Unlock, RSS_Unlock, A17_Unlock) & Has("Progressive Strength", items_for_60_strength) & Has("Progressive Intellect", items_for_30_intellect))

    if world.options.center_perks or world.options.kapow_camp:
        items_for_30_strength = get_items_required_for_stat_value(world, "Strength", 30)
        items_for_40_intellect = get_items_required_for_stat_value(world, "Intellect", 40)
        world.set_rule(world.get_location("Job: Mail Sorting"), HasAny(CP2_Unlock, KAPOW_Unlock) & Has("Progressive Strength", items_for_30_strength) & Has("Progressive Intellect", items_for_40_intellect))

    if world.options.hmp_offshore or world.options.fort_tundra:
        items_for_30_strength = get_items_required_for_stat_value(world, "Strength", 30)
        items_for_30_intellect = get_items_required_for_stat_value(world, "Intellect", 30)
        world.set_rule(world.get_location("Job: Canine Carer"), HasAny(HMPOFF_Unlock, FT_Unlock) & Has("Progressive Strength", items_for_30_strength) & Has("Progressive Intellect", items_for_30_intellect))

    if world.options.center_perks or world.options.rattlesnake_springs or world.options.fort_tundra:
        items_for_40_strength = get_items_required_for_stat_value(world, "Strength", 40)
        items_for_30_intellect = get_items_required_for_stat_value(world, "Intellect", 30)
        world.set_rule(world.get_location("Job: Painting"), HasAny(CP2_Unlock, RSS_Unlock, FT_Unlock) & Has("Progressive Strength", items_for_40_strength) & Has("Progressive Intellect", items_for_30_intellect))

    options = world.options
    if data.regular_prisons(world):
        temp_locations = []

        increment = world.options.strength_step
        if increment != 0:
            temp_locations.append("Strength Stat: Max")
            for i in range(30, 100, increment):
                temp_locations.append(f"Strength Stat: {i}")

        increment = world.options.stamina_step
        if increment != 0:
            temp_locations.append("Stamina Stat: Max")
            for i in range(30, 100, increment):
                temp_locations.append(f"Stamina Stat: {i}")

        increment = world.options.intellect_step
        if increment != 0:
            temp_locations.append("Intellect Stat: Max")
            for i in range(30, 100, increment):
                temp_locations.append(f"Intellect Stat: {i}")

        for i in range(0, len(temp_locations)):
            world.set_rule(world.get_location(temp_locations[i]), HasAny(*[prison.unlock for prison in data.regular_prisons(world)]))

def set_completion_condition(world: TheEscapists2World) -> None:
    prisons = data.enabled_prisons(world)
    goal = world.options.goal.value
    if goal == Goal.option_unique_escapes:
        total = sum(len(data.active_escapes(world, prison)) for prison in prisons)
        required = min(int(world.options.unique_escapes_required), total)
        if required != int(world.options.unique_escapes_required):
            logging.warning(f"The Escapists 2 - Slot {world.player_name} has too many required escapes, reducing to the max available given options provided (No action required)")
            world.options.unique_escapes_required.value = required
        world.set_completion_rule(Has("Unique Escapes", count=required))
        return

    required = min(int(world.options.prisons_required), len(prisons))
    if required != int(world.options.prisons_required):
        logging.warning(f"The Escapists 2 - Slot {world.player_name} requires more prisons than enabled, reducing to {required} (No action required)")
        world.options.prisons_required.value = required
    event_item = "Prison Escaped" if goal == Goal.option_different_prisons else "Prison Completed"
    world.set_completion_rule(Has(event_item, count=required))
