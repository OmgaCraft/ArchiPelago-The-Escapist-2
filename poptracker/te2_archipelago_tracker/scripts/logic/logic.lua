-- Logique de The Escapists 2 (portage de apworld/the_escapists_2/rules.py).
-- Les fonctions esc_*, job_* et show_* appelées par les règles sont générées dans logic_gen.lua
-- (tools/build_poptracker.py) ; elles s'appuient sur les tables ESC, JOBS et JOB_PRISONS définies ici.

STEP = { strength = 10, stamina = 10, intellect = 10 }  -- remplacé par le slot_data
ENABLED = {}                                              -- option de prison -> activée dans la partie
MULTIPLAYER = false
SLOT_LOADED = false

function has(code)
    return Tracker:ProviderCountForCode(code) > 0
end

local function cnt(code)
    return Tracker:ProviderCountForCode(code)
end

-- Nombre d'objets "Progressive" nécessaires pour atteindre une valeur (get_items_required_for_stat_value).
function required_progressives(stat, value)
    local step = STEP[stat]
    if step == nil or step <= 0 then
        return 0
    end
    local needed = 0
    local i = 30
    while i < 100 do
        if i >= value then
            return needed
        end
        needed = needed + 1
        i = i + step
    end
    return needed
end

local function intel(value)
    return cnt("prog_intellect") >= required_progressives("intellect", value)
end

local function strong(value)
    return cnt("prog_strength") >= required_progressives("strength", value)
end

local function red_key()
    return has("bp_key_mould_red") and has("bp_plastic_red_key")
end

local function cyan_key()
    return has("bp_key_mould_cyan") and has("bp_plastic_cyan_key")
end

local function can_cut()
    return (has("bp_flimsy_cutters") and intel(40))
        or (has("bp_lightweight_cutters") and intel(50))
        or (has("bp_sturdy_cutters") and intel(60))
end

local function can_chip_or_dig()
    return ((has("bp_flimsy_pickaxe") or has("bp_flimsy_shovel")) and intel(40))
        or ((has("bp_lightweight_pickaxe") or has("bp_lightweight_shovel")) and intel(50))
        or ((has("bp_sturdy_pickaxe") or has("bp_sturdy_shovel")) and intel(60))
        or (has("bp_multitool") and intel(70))
end

local function perimeter()
    return can_chip_or_dig() or can_cut()
end

local function sturdy_tool()
    return ((has("bp_sturdy_pickaxe") or has("bp_sturdy_shovel")) and intel(60))
        or (has("bp_multitool") and intel(70))
end

-- Un check d'évasion : clé = code d'événement de data.py en minuscules (ex. "CP2.0 MTC" -> cp2_0_mtc).
ESC = {
    -- Center Perks 2.0
    cp2_0_pe = function() return perimeter() end,
    cp2_0_mtc = function() return has("bp_fake_audio_equipment") and intel(50) end,
    cp2_0_lp = function() return perimeter() end,
    -- Rattlesnake Springs
    rss_pe = function() return perimeter() end,
    rss_ziu = function() return has("bp_complete_crossbow") and red_key() and intel(70) end,
    rss_tott = function() return perimeter() end,
    -- K.A.P.O.W Camp
    kapow_pe = function() return perimeter() end,
    kapow_sm = function() return intel(40) and has("bp_makeshift_rocket_thruster") and has("bp_makeshift_ladder") end,
    kapow_gtv = function() return perimeter() end,
    -- H.M.P. Offshore
    hmpoff_pe = function() return perimeter() end,
    hmpoff_swd = function() return intel(70) and has("bp_fishing_rod") and red_key() end,
    hmpoff_tt = function() return intel(60) and has("bp_breathable_trash_bag") and red_key() end,
    hmpoff_bi = function() return perimeter() end,
    -- Fort Tundra (le marteau est obtenu par une quête)
    ft_pe = function() return perimeter() end,
    ft_rhhp = function() return can_cut() and intel(70) end,
    ft_fwj = function() return perimeter() end,
    -- Area 17
    a17_pe = function() return perimeter() end,
    a17_ioh = function() return intel(60) and has("bp_security_pass") and red_key() and cyan_key() end,
    a17_at = function() return perimeter() end,
    -- U.S.S. Anomaly
    ussa_pe = function() return perimeter() end,
    ussa_rfs = function() return intel(60) and has("bp_contraband_pouch") and red_key() end,
    ussa_piap = function() return perimeter() end,
    -- Cougar Creek Railroad
    ccr_mlp = function() return has("bp_pretend_carrot") and intel(30) end,
    ccr_hoy = function() return has("bp_grappling_hook") and intel(70) end,
    ccr_dtl = function() return true end,
    ccr_lc = function() return true end,
    -- H.M.S. Orca
    hmso_sd = function() return has("bp_makeshift_breathing_apparatus") and intel(60) end,
    hmso_wg = function() return true end,
    hmso_moi = function() return has("bp_gun_maker_kit") and has("bp_moulded_gun") and has("bp_fake_gun") end,
    hmso_tbc = function() return true end,
    -- Air Force Con
    afc_pc = function() return has("bp_makeshift_harness") and has("bp_parachute") and intel(30) end,
    afc_ptf = function() return has("bp_energy_module") and intel(60) end,
    afc_rc = function() return true end,
    afc_ps = function() return true end,
    -- Glorious Regime
    gr_pe = function() return (has("bp_grappling_hook") and intel(70)) or (has("bp_bed_dummy") and (can_cut() or sturdy_tool())) end,
    gr_cc = function() return has("bp_heart_rate_slower") and has("bp_infirmary_outfit") and intel(50) end,
    gr_gdc = function() return perimeter() end,
    -- Wicked Ward
    ww_pe = function() return has("bp_bed_dummy") and perimeter() end,
    ww_aga = function()
        return has("bp_pretend_flower") and has("bp_padded_inmate_outfit") and has("bp_axe") and red_key()
            and has("bp_flimsy_shovel") and has("bp_super_knuckle_duster") and intel(60)
    end,
    ww_mm = function() return perimeter() end,
    -- Santa's Shakedown
    ss_pe = function() return sturdy_tool() end,
    ss_tnl = function() return has("bp_mince_pie") and has("bp_pretend_carrot") and has("bp_letter_to_santa") and intel(40) end,
    ss_iby = function() return perimeter() end,
    -- Big Top Breakout
    bt_pe = function() return has("bp_bed_dummy") and (sturdy_tool() or (cyan_key() and has("bp_lightweight_cutters") and intel(50))) end,
    bt_als = function() return has("bp_makeshift_launcher") and has("bp_makeshift_helmet") and intel(60) end,
    bt_wum = function() return perimeter() end,
    -- Dungeons & Duct Tape
    ddt_pe = function() return sturdy_tool() and has("bp_wooden_oar") end,
    ddt_tbas = function()
        return has("bp_makeshift_sword") and has("bp_makeshift_helmet") and has("bp_makeshift_chest_plate")
            and has("bp_makeshift_greaves") and has("bp_makeshift_gauntlets") and has("bp_grappling_hook") and intel(70)
    end,
    ddt_std = function() return perimeter() end,
    -- Snow Way Out
    swo_pe = function() return has("bp_bed_dummy") and (sturdy_tool() or red_key() or (has("bp_grappling_hook") and intel(70))) end,
    swo_inat = function() return has("bp_cardboard_box") and intel(50) end,
    swo_bni = function() return perimeter() end,
}

-- Métiers : force et intellect requis, et prisons (options) où le métier existe.
JOBS = {
    woodwork = { s = 30, i = 40 }, shoemaker = { s = 40, i = 80 }, blacksmith = { s = 50, i = 80 },
    mining = { s = 70, i = 50 }, plumbing = { s = 40, i = 40 }, engineering = { s = 30, i = 80 },
    kitchen = { s = 30, i = 40 }, farming = { s = 30, i = 30 }, waste_disposal = { s = 60, i = 30 },
    mail_sorting = { s = 30, i = 40 }, canine_carer = { s = 30, i = 30 }, painting = { s = 40, i = 30 },
}

JOB_PRISONS = {
    woodwork = { "rattlesnake_springs", "hmp_offshore" },
    shoemaker = { "center_perks", "rattlesnake_springs" },
    blacksmith = { "hmp_offshore", "fort_tundra", "area_17" },
    mining = { "hmp_offshore", "uss_anomaly" },
    plumbing = { "kapow_camp", "fort_tundra", "area_17" },
    engineering = { "area_17", "uss_anomaly" },
    kitchen = { "kapow_camp", "uss_anomaly" },
    farming = { "kapow_camp", "uss_anomaly" },
    waste_disposal = { "center_perks", "rattlesnake_springs", "area_17" },
    mail_sorting = { "center_perks", "kapow_camp" },
    canine_carer = { "hmp_offshore", "fort_tundra" },
    painting = { "center_perks", "rattlesnake_springs", "fort_tundra" },
}

-- Prisons avec salle de sport et métiers (hors prisons de transport, DLC compris).
REGULAR_PRISONS = {
    "center_perks", "rattlesnake_springs", "kapow_camp", "hmp_offshore", "fort_tundra", "area_17", "uss_anomaly",
    "glorious_regime", "wicked_ward", "santas_shakedown", "big_top_breakout", "dungeons_and_duct_tape", "snow_way_out",
}

function prison_enabled(option)
    return (not SLOT_LOADED) or ENABLED[option] == true
end

function any_unlocked(options)
    for _, option in ipairs(options) do
        if has("unlock_" .. option) then
            return true
        end
    end
    return false
end

function job_access(job)
    local info = JOBS[job]
    return any_unlocked(JOB_PRISONS[job]) and strong(info.s) and intel(info.i)
end

function job_visible(job)
    if not SLOT_LOADED then
        return true
    end
    for _, option in ipairs(JOB_PRISONS[job]) do
        if ENABLED[option] == true then
            return true
        end
    end
    return false
end

function any_regular_unlocked()
    return any_unlocked(REGULAR_PRISONS)
end

function stat_visible(stat)
    return (not SLOT_LOADED) or (STEP[stat] or 0) > 0
end

function multiplayer_visible()
    return (not SLOT_LOADED) or MULTIPLAYER
end
