ENABLE_DEBUG_LOG = false

ScriptHost:LoadScript("scripts/logic/logic.lua")
ScriptHost:LoadScript("scripts/logic/logic_gen.lua")

Tracker:AddItems("items/items.json")
Tracker:AddMaps("maps/maps.json")
Tracker:AddLocations("locations/locations.json")
Tracker:AddLayouts("layouts/items.json")
Tracker:AddLayouts("layouts/tracker.json")

print("The Escapists 2 PopTracker chargé")

if PopVersion and PopVersion >= "0.18.0" then
    AUTOTRACKER_ENABLE_DEBUG_LOGGING = ENABLE_DEBUG_LOG
    ScriptHost:LoadScript("scripts/autotracking/archipelago.lua")
end
