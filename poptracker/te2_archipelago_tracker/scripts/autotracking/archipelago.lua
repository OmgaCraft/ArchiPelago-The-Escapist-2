ScriptHost:LoadScript("scripts/autotracking/item_mapping.lua")
ScriptHost:LoadScript("scripts/autotracking/location_mapping.lua")

Tracker.AllowDeferredLogicUpdate = false

CURRENT_ITEM_INDEX = -1

local function stat_location_count(step)
    -- "<Stat>: Max" plus un check tous les `step` points entre 30 et 99 ; aucun si le pas vaut 0.
    if step == nil or step <= 0 then
        return 0
    end
    local count = 1
    local i = 30
    while i < 100 do
        count = count + 1
        i = i + step
    end
    return count
end

local function reset_locations()
    for _, paths in pairs(LOCATION_MAPPING) do
        for _, path in ipairs(paths) do
            local object = Tracker:FindObjectForCode(path)
            if object then
                object.AvailableChestCount = object.ChestCount
            end
        end
    end
end

local function reset_items()
    for _, mapping in pairs(ITEM_MAPPING) do
        local object = Tracker:FindObjectForCode(mapping[1])
        if object then
            if mapping[2] == "toggle" then
                object.Active = false
            else
                object.AcquiredCount = 0
            end
        end
    end
end

local function read_slot_data(slot_data)
    SLOT_LOADED = slot_data ~= nil
    ENABLED = {}
    STEP = { strength = 10, stamina = 10, intellect = 10 }
    MULTIPLAYER = false
    if not slot_data then
        return
    end
    for _, option in ipairs(PRISON_OPTIONS) do
        ENABLED[option] = (tonumber(slot_data[option]) or 0) ~= 0
    end
    STEP.strength = tonumber(slot_data["strength_step"]) or 10
    STEP.stamina = tonumber(slot_data["stamina_step"]) or 10
    STEP.intellect = tonumber(slot_data["intellect_step"]) or 10
    MULTIPLAYER = (tonumber(slot_data["multiplayer_escapes"]) or 0) ~= 0

    for stat, step in pairs(STEP) do
        local section = Tracker:FindObjectForCode("@Stats/" .. STAT_SECTION[stat])
        if section then
            local count = stat_location_count(step)
            section.ChestCount = count
            section.AvailableChestCount = count
        end
    end
end

function onClear(slot_data)
    Tracker.BulkUpdate = true
    CURRENT_ITEM_INDEX = -1
    reset_items()
    reset_locations()
    read_slot_data(slot_data)
    -- Un changement d'objet force le recalcul des règles de visibilité qui dépendent du slot_data.
    local loaded = Tracker:FindObjectForCode("ap_loaded")
    if loaded then
        loaded.Active = SLOT_LOADED
    end
    Tracker.BulkUpdate = false
end

function onItem(index, item_id, item_name, player_number)
    if index <= CURRENT_ITEM_INDEX then
        return
    end
    CURRENT_ITEM_INDEX = index

    local mapping = ITEM_MAPPING[item_id]
    if not mapping then
        return
    end
    local object = Tracker:FindObjectForCode(mapping[1])
    if not object then
        print("TE2 PopTracker : objet introuvable pour " .. mapping[1])
        return
    end
    if mapping[2] == "toggle" then
        object.Active = true
    else
        object.AcquiredCount = object.AcquiredCount + 1
    end
end

function onLocation(location_id, location_name)
    local paths = LOCATION_MAPPING[location_id]
    if not paths then
        return
    end
    for _, path in ipairs(paths) do
        local object = Tracker:FindObjectForCode(path)
        if object and object.AvailableChestCount > 0 then
            object.AvailableChestCount = object.AvailableChestCount - 1
        end
    end
end

Archipelago:AddClearHandler("TE2 Clear", onClear)
Archipelago:AddItemHandler("TE2 Item", onItem)
Archipelago:AddLocationHandler("TE2 Location", onLocation)
