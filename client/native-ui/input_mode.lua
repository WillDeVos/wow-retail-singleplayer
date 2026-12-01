-- Original source-only mode detection adapter. NOT INSTALLED IN WOW.
-- The client build, permitted APIs, and ConsolePort integration need verification.
local InputMode = {}
local currentMode = "keyboard-mouse"
local onChanged = nil
local frame = nil

local function hasController()
    if not C_GamePad or type(C_GamePad.IsEnabled) ~= "function" or
       type(C_GamePad.GetAllDeviceIDs) ~= "function" then
        return false
    end
    if not C_GamePad.IsEnabled() then return false end
    local ids = C_GamePad.GetAllDeviceIDs()
    return type(ids) == "table" and next(ids) ~= nil
end

function InputMode.Refresh()
    local nextMode = hasController() and "controller" or "keyboard-mouse"
    if nextMode ~= currentMode then
        currentMode = nextMode
        if type(onChanged) == "function" then onChanged(nextMode) end
    end
    return currentMode
end

function InputMode.GetMode()
    return currentMode
end

-- Integration callback can change only user-visible UI layout/glyphs.
-- It MUST NOT send protected spells, input or privileged server actions.
function InputMode.Initialize(callback)
    onChanged = callback
    if not frame and type(CreateFrame) == "function" then
        frame = CreateFrame("Frame")
        frame:RegisterEvent("PLAYER_ENTERING_WORLD")
        frame:RegisterEvent("GAME_PAD_CONNECTED")
        frame:RegisterEvent("GAME_PAD_DISCONNECTED")
        frame:RegisterEvent("GAME_PAD_CONFIGS_CHANGED")
        frame:SetScript("OnEvent", function() InputMode.Refresh() end)
    end
    return InputMode.Refresh()
end

return InputMode