using HarmonyLib;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using UnityEngine;

#pragma warning disable IDE0051 // Remove unused private members

public class WayPointIcons : IModApi
{
    public void InitMod(Mod mod)
    {
        Log.Out("[OcbWayPointIcons] OCB Harmony Patch: " + GetType().ToString());
        Harmony harmony = new Harmony(GetType().ToString());
        harmony.PatchAll(Assembly.GetExecutingAssembly());
    }

    [HarmonyPatch(typeof(XUiC_MapSubPopupList))]
    [HarmonyPatch(nameof(XUiC_MapSubPopupList.Init))]
    public class XUiC_MapSubPopupList_Init
    {
        static void Prefix(XUiC_MapSubPopupList __instance, out string[] __state)
        {
            __state = null;
            if (__instance.GetParentByType<XUiC_CustomWayPointIcons>() == null) return;
            var entries = __instance.GetChildrenByType<XUiC_MapSubPopupEntry>();
            __state = new string[entries.Length];
            for (int i = 0; i < entries.Length; i++)
            {
                foreach (var child in entries[i].Parent.Children)
                {
                    if (child.ViewComponent is XUiV_Sprite sprite && sprite.ID.EqualsCaseInsensitive("icon"))
                    {
                        __state[i] = sprite.SpriteName;
                        break;
                    }
                }
            }
        }

        static void Postfix(XUiC_MapSubPopupList __instance, string[] __state)
        {
            if (__state == null) return;
            var entries = __instance.GetChildrenByType<XUiC_MapSubPopupEntry>();
            for (int i = 0; i < entries.Length; i++)
            {
                if (i < __state.Length && __state[i] != null) entries[i].SetSpriteName(__state[i]);
                entries[i].SetIndex(i);
            }
            XUiC_CustomWayPointIcons.SetIconCount(entries.Length);
            if (__instance.ViewComponent is XUiV_Grid grid)
            {
                grid.Columns = XUiC_CustomWayPointIcons.Cols;
                grid.Rows = XUiC_CustomWayPointIcons.Rows;
            }
        }
    }

    [HarmonyPatch(typeof(XUiC_MapSubPopupList))]
    [HarmonyPatch("ResetList")]
    public class XUiC_MapSubPopupList_ResetList
    {
        static bool Prefix(XUiC_MapSubPopupList __instance)
        {
            return __instance.GetParentByType<XUiC_CustomWayPointIcons>() == null || __instance.Children.Count > 0;
        }
    }

    private static Vector2i ClampPopup(Vector2i position, Vector2i screen, int left, int right, int top, int bottom)
    {
        int minX = -screen.x / 2 + left;
        int maxX = screen.x - screen.x / 2 - right;
        int minY = -screen.y / 2 + bottom;
        int maxY = screen.y - screen.y / 2 - top;
        return new Vector2i(Math.Max(minX, Math.Min(position.x, maxX)),
            Math.Min(maxY, Math.Max(position.y, minY)));
    }

    [HarmonyPatch(typeof(XUiC_MapArea))]
    [HarmonyPatch("OpenWaypointPopup")]
    public class XUiC_MapArea_OpenWaypointPopup
    {
        static void Postfix(XUiC_MapArea __instance)
        {
            var window = __instance.xui.GetWindow("mapAreaSetWaypoint");
            if (window == null) return;
            window.Position = ClampPopup(window.Position, __instance.xui.GetXUiScreenSize(), 0, window.Size.x, 0, window.Size.y);
        }
    }

    [HarmonyPatch(typeof(XUiC_MapPopupList))]
    [HarmonyPatch("onPressEntry2")]
    public class XUiC_MapPopupList_onPressEntry2
    {
        static void Postfix(XUiC_MapPopupList __instance)
        {
            var window = __instance.xui.GetWindow("mapAreaChooseWaypoint");
            if (window == null) return;
            var screen = __instance.xui.GetXUiScreenSize();
            var position = window.Position;
            if (position.x + window.Size.x > screen.x - screen.x / 2)
            {
                var setWaypoint = __instance.xui.GetWindow("mapAreaSetWaypoint");
                if (setWaypoint != null)
                    position.x = setWaypoint.Position.x - window.Size.x;
            }
            window.Position = ClampPopup(position, screen, 0, window.Size.x, 0, window.Size.y);
        }
    }

    [HarmonyPatch(typeof(XUiC_MapSubPopupEntry))]
    [HarmonyPatch(nameof(XUiC_MapSubPopupEntry.onPressed))]
    public class XUiC_MapSubPopupEntry_onPressed
    {
        static void Postfix(XUiC_MapSubPopupEntry __instance)
        {
            if (__instance.GetParentByType<XUiC_CustomWayPointIcons>() == null) return;
            int y = __instance.index % XUiC_CustomWayPointIcons.Rows;
            int x = __instance.index / XUiC_CustomWayPointIcons.Rows + 1;
            var window = __instance.xui.GetWindow("mapAreaEnterWaypointName");
            var chooser = __instance.xui.GetWindow("mapAreaChooseWaypoint");
            if (window == null || chooser == null) return;
            var screen = __instance.xui.GetXUiScreenSize();
            var position = new Vector2i(x * 43, y * -43) + chooser.Position;
            int leftPosition = chooser.Position.x + (x - 1) * 43 - 217;
            if (position.x + 217 > screen.x - screen.x / 2 && leftPosition - 47 >= -screen.x / 2)
                position.x = leftPosition;
            // Include the color picker and its pointer, which extend beyond the name window.
            window.Position = ClampPopup(position, screen, 47, 217, 11, 265);
        }
    }

    //*************************************************************************
    // Helper functions to parse color hexlets
    // Or which utils function did I miss? :)
    //*************************************************************************

    static private bool ParseHexlet(char low, out byte value)
    {
        switch (low)
        {
            case '0': value = 0; return true;
            case '1': value = 1; return true;
            case '2': value = 2; return true;
            case '3': value = 3; return true;
            case '4': value = 4; return true;
            case '5': value = 5; return true;
            case '6': value = 6; return true;
            case '7': value = 7; return true;
            case '8': value = 8; return true;
            case '9': value = 9; return true;
            case 'A': case 'a': value = 10; return true;
            case 'B': case 'b': value = 11; return true;
            case 'C': case 'c': value = 12; return true;
            case 'D': case 'd': value = 13; return true;
            case 'E': case 'e': value = 14; return true;
            case 'F': case 'f': value = 15; return true;
            default: value = 0; return false;
        }
    }

    static private bool ParseHexByte(char hi, char low, out byte value)
    {
        value = 0;
        if (!ParseHexlet(low, out byte l)) return false;
        if (!ParseHexlet(hi, out byte h)) return false;
        value = (byte)(l + h * 16);
        return true;
    }

    private static bool TryParseColor(string text, int offset, out Color32 color)
    {
        color = default(Color32);
        if (text == null || text.Length < offset + 8 || text[offset] != '[' || text[offset + 7] != ']') return false;
        if (!ParseHexByte(text[offset + 1], text[offset + 2], out byte r) ||
            !ParseHexByte(text[offset + 3], text[offset + 4], out byte g) ||
            !ParseHexByte(text[offset + 5], text[offset + 6], out byte b)) return false;
        color = new Color32(r, g, b, 255);
        return true;
    }

    private static bool WaypointNameContains(string text, string search)
    {
        int offset = TryParseColor(text, 0, out _) ? 8 : 0;
        return text.IndexOf(search, offset, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static string UnescapeWaypointColor(string text)
    {
        const string escape = "[/c]";
        if (text == null || text.Length < 12 || text[0] != '[' ||
            string.CompareOrdinal(text, 1, escape, 0, escape.Length) != 0) return text;
        string unescaped = text.Remove(1, escape.Length);
        return TryParseColor(unescaped, 0, out _) ? unescaped : text;
    }

    private static void ColorizeWaypoint(Waypoint wp)
    {
        if (wp?.navObject == null || wp.navObject.UseOverrideColor ||
            !TryParseColor(wp.name?.Text, 0, out var color)) return;
        wp.navObject.OverrideColor = color;
        wp.navObject.UseOverrideColor = true;
    }

    private static void FilterWaypointName(EntityPlayer player, Waypoint waypoint)
    {
        var nav = waypoint.navObject;
        var authoredText = waypoint.name;
        var text = authoredText.Text;
        GeneratedTextManager.GetDisplayText(authoredText, filtered =>
        {
            if (waypoint.navObject == nav && ReferenceEquals(waypoint.name, authoredText) && authoredText.Text == text &&
                player.Waypoints.Collection.list.Exists(w => ReferenceEquals(w, waypoint)))
                nav.name = filtered;
        }, true, false, GeneratedTextManager.TextFilteringMode.FilterWithSafeString);
    }

    private static void GuardMapWaypointName(AuthoredText authoredText, Action<string> callback,
        bool runIfReady, bool checkBlockState, GeneratedTextManager.TextFilteringMode filteringMode,
        GeneratedTextManager.BbCodeSupportMode bbCodeMode, XUiC_MapArea map)
    {
        var player = map.xui.playerUI.entityPlayer;
        var waypoint = player.Waypoints.Collection.list.Find(w => ReferenceEquals(w.name, authoredText));
        if (waypoint == null || waypoint.navObject == null)
        {
            Log.Warning("[OcbWayPointIcons] Cannot filter map waypoint name: waypoint or marker is no longer available");
            return;
        }
        var nav = waypoint.navObject;
        var text = authoredText.Text;
        GeneratedTextManager.GetDisplayText(authoredText, filtered =>
        {
            if (ReferenceEquals(waypoint.navObject, nav) && ReferenceEquals(waypoint.name, authoredText) &&
                authoredText.Text == text && player.Waypoints.Collection.list.Exists(w => ReferenceEquals(w, waypoint)))
                callback(filtered);
        }, runIfReady, checkBlockState, filteringMode, bbCodeMode);
    }

    [HarmonyPatch(typeof(XUiC_MapArea))]
    public class XUiC_MapArea_GuardWaypointNames
    {
        static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(XUiC_MapArea), "initExistingWaypoints");
            yield return AccessTools.Method(typeof(XUiC_MapArea), "OnWaypointCreated");
        }

        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod)
        {
            var code = instructions.ToList();
            var original = AccessTools.Method(typeof(GeneratedTextManager), "GetDisplayText", new[] {
                typeof(AuthoredText), typeof(Action<string>), typeof(bool), typeof(bool),
                typeof(GeneratedTextManager.TextFilteringMode), typeof(GeneratedTextManager.BbCodeSupportMode) });
            var matches = code.Where(instruction => instruction.Calls(original)).ToList();
            if (matches.Count != 1)
            {
                Log.Warning("[OcbWayPointIcons] Could not guard waypoint name callback in " + __originalMethod.Name + ": found " + matches.Count + " calls");
                return code;
            }
            var call = matches[0];
            var loadMap = new CodeInstruction(OpCodes.Ldarg_0);
            loadMap.labels.AddRange(call.labels);
            call.labels.Clear();
            code.Insert(code.IndexOf(call), loadMap);
            call.operand = AccessTools.Method(typeof(WayPointIcons), nameof(GuardMapWaypointName));
            return code;
        }
    }

    [ThreadStatic]
    private static XUiController refreshingWaypointList;

    [ThreadStatic]
    private static HashSet<NavObject> claimedWaypointMarkers;

    private static HashSet<NavObject> BeginWaypointRegistration(EntityPlayer player, bool loading = false)
    {
        var previous = claimedWaypointMarkers;
        claimedWaypointMarkers = null;
        if (player is EntityPlayerLocal)
        {
            claimedWaypointMarkers = new HashSet<NavObject>();
            if (!loading && player.Waypoints?.Collection?.list != null)
                foreach (var waypoint in player.Waypoints.Collection.list)
                    if (waypoint.navObject != null) claimedWaypointMarkers.Add(waypoint.navObject);
        }
        return previous;
    }

    private static void EndWaypointRegistration(HashSet<NavObject> previous)
    {
        claimedWaypointMarkers = previous;
    }

    private static bool IsAvailableWaypointPosition(NavObject nav, Vector3 position)
    {
        return (claimedWaypointMarkers == null || !claimedWaypointMarkers.Contains(nav)) && nav.IsTrackedPosition(position);
    }

    [HarmonyPatch(typeof(NavObjectManager), "RegisterNavObject", new[] {
        typeof(string), typeof(Vector3), typeof(string), typeof(bool), typeof(int), typeof(Entity) })]
    public class NavObjectManager_RegisterWaypoint
    {
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var code = instructions.ToList();
            var original = AccessTools.Method(typeof(NavObject), "IsTrackedPosition", new[] { typeof(Vector3) });
            var matches = code.Where(instruction => instruction.Calls(original)).ToList();
            if (matches.Count != 1)
            {
                Log.Warning("[OcbWayPointIcons] Could not isolate same-position waypoint markers: found " + matches.Count + " position checks");
                return code;
            }
            matches[0].opcode = OpCodes.Call;
            matches[0].operand = AccessTools.Method(typeof(WayPointIcons), nameof(IsAvailableWaypointPosition));
            return code;
        }

        static void Postfix(string className, NavObject __result)
        {
            if (className == "waypoint" && claimedWaypointMarkers != null && __result != null)
                claimedWaypointMarkers.Add(__result);
        }
    }

    [HarmonyPatch(typeof(XUiC_MapArea))]
    public class XUiC_MapArea_WaypointRegistration
    {
        static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(XUiC_MapArea), "OnWaypointCreated");
            yield return AccessTools.Method(typeof(XUiC_MapArea), "RefreshVehiclePositionWaypoint");
            yield return AccessTools.Method(typeof(XUiC_MapArea), "RefreshAnimalPositionWaypoint");
            yield return AccessTools.Method(typeof(XUiC_MapArea), "RefreshDronePositionWaypoint", new[] { typeof(EntityDrone), typeof(bool) });
            yield return AccessTools.Method(typeof(XUiC_MapArea), "RefreshDronePositionWaypoint", new[] { typeof(int), typeof(Vector3i), typeof(bool) });
        }

        [HarmonyPriority(Priority.First)]
        static void Prefix(XUiC_MapArea __instance, out HashSet<NavObject> __state)
            => __state = BeginWaypointRegistration(__instance.xui.playerUI.entityPlayer);

        static void Finalizer(HashSet<NavObject> __state) => EndWaypointRegistration(__state);
    }

    [HarmonyPatch(typeof(EntityPlayer), "onNewPrefabEntered")]
    public class EntityPlayer_WaypointRegistration
    {
        static void Prefix(EntityPlayer __instance, out HashSet<NavObject> __state)
            => __state = BeginWaypointRegistration(__instance);

        static void Finalizer(HashSet<NavObject> __state) => EndWaypointRegistration(__state);
    }

    [HarmonyPatch(typeof(POIWaypoint), "TrySet")]
    public class POIWaypoint_WaypointRegistration
    {
        static void Prefix(EntityPlayer player, out HashSet<NavObject> __state)
            => __state = BeginWaypointRegistration(player);

        static void Finalizer(HashSet<NavObject> __state) => EndWaypointRegistration(__state);
    }

    //*************************************************************************
    // Below are the hooks to colorize way-points (incubating feature)
    //*************************************************************************

    // Upgrade navigation object color if name is colored
    // By "abusing" the name we solve the persisting issue
    // This is the hook when way-points are loaded from disk
    [HarmonyPatch(typeof(PlayerDataFile))]
    [HarmonyPatch(nameof(PlayerDataFile.ToPlayer))]
    public class PlayerDataFile_ToPlayer
    {
        static void Prefix(EntityPlayer _player, out HashSet<NavObject> __state)
            => __state = BeginWaypointRegistration(_player, true);

        static void Postfix(EntityPlayer _player)
        {
            if (!(_player is EntityPlayerLocal) || _player.Waypoints?.Collection?.list == null) return;
            foreach (var wp in _player.Waypoints.Collection.list)
            {
                ColorizeWaypoint(wp);
                if (wp.navObject != null && !wp.bIsAutoWaypoint && !wp.bUsingLocalizationId)
                    FilterWaypointName(_player, wp);
            }
        }

        static void Finalizer(HashSet<NavObject> __state) => EndWaypointRegistration(__state);
    }

    // This is the hook when way-points are newly created
    // The hook below is the one that colorizes the name
    [HarmonyPatch(typeof(XUiC_MapWaypointList))]
    [HarmonyPatch("UpdateWaypointsList")]
    public class XUiC_MapWaypointList_UpdateWaypointsList
    {
        static void Prefix(XUiC_MapWaypointList __instance, Waypoint _selectThisWaypoint, out XUiController __state)
        {
            __state = refreshingWaypointList;
            refreshingWaypointList = __instance;
            __instance.SelectedWaypoint = null;
            __instance.SelectedWaypointEntry = null;
            if (_selectThisWaypoint != null) ColorizeWaypoint(_selectThisWaypoint);
        }

        static void Postfix(XUiC_MapWaypointList __instance)
        {
            __instance.SelectedWaypoint = __instance.SelectedWaypointEntry?.Waypoint;
        }

        static void Finalizer(XUiController __state) => refreshingWaypointList = __state;

        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var code = instructions.ToList();
            var contains = AccessTools.Method(typeof(Extensions), "ContainsCaseInsensitive", new[] { typeof(string), typeof(string) });
            var search = AccessTools.Method(typeof(WayPointIcons), nameof(WaypointNameContains));
            var matches = code.Where(instruction => instruction.Calls(contains)).ToList();
            if (matches.Count != 2)
            {
                Log.Warning("[OcbWayPointIcons] Waypoint name search could not be updated: expected two search calls, found " + matches.Count);
                return code;
            }
            foreach (var instruction in matches) instruction.operand = search;

            var removeAt = AccessTools.Method(typeof(List<Waypoint>), "RemoveAt");
            var clamps = new List<CodeInstruction>();
            for (int i = 0; i + 9 < code.Count; i++)
            {
                // Accept short and long opcode forms, Harmony may use either
                if (code[i].Calls(removeAt) && code[i + 1].IsLdloc() &&
                    code[i + 2].LoadsConstant(1) && code[i + 3].opcode == OpCodes.Sub &&
                    code[i + 4].IsStloc() && code[i + 5].IsLdloc() &&
                    code[i + 6].LoadsConstant(0) &&
                    (code[i + 7].opcode == OpCodes.Bge || code[i + 7].opcode == OpCodes.Bge_S) &&
                    code[i + 8].LoadsConstant(0) && code[i + 9].IsStloc() &&
                    Equals(code[i + 1].operand, code[i + 4].operand) &&
                    Equals(code[i + 1].operand, code[i + 5].operand) &&
                    Equals(code[i + 1].operand, code[i + 9].operand))
                    clamps.Add(code[i + 6]);
            }
            // The loop increment must return to index zero after removing its first entry.
            if (clamps.Count == 1)
            {
                clamps[0].opcode = OpCodes.Ldc_I4_M1;
                clamps[0].operand = null;
            }
            else
                Log.Warning("[OcbWayPointIcons] Waypoint search pagination could not be updated: found " + clamps.Count + " index clamps");
            return code;
        }
    }

    [HarmonyPatch(typeof(XUiC_MapWaypointList))]
    public class XUiC_MapWaypointList_SelectWaypoint
    {
        static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(XUiC_MapWaypointList), "SelectWaypoint", new[] { typeof(Waypoint) });
            yield return AccessTools.Method(typeof(XUiC_MapWaypointList), "SelectWaypoint", new[] { typeof(NavObject) });
        }

        static void Postfix(XUiC_MapWaypointList __instance)
        {
            __instance.SelectedWaypoint = __instance.SelectedWaypointEntry?.Waypoint;
        }
    }

    [HarmonyPatch(typeof(XUiC_MapInvitesList))]
    [HarmonyPatch("UpdateInvitesList")]
    public class XUiC_MapInvitesList_UpdateInvitesList
    {
        static void Prefix(XUiC_MapInvitesList __instance, out XUiController __state)
        {
            __state = refreshingWaypointList;
            refreshingWaypointList = __instance;
            if (__instance.SelectedInviteEntry != null)
                __instance.SelectedInviteEntry.Selected = false;
            __instance.SelectedInvite = null;
            __instance.SelectedInviteEntry = null;
        }

        static void Finalizer(XUiController __state) => refreshingWaypointList = __state;
    }

    [HarmonyPatch(typeof(GeneratedTextManager), "GetDisplayText", new[] {
        typeof(AuthoredText), typeof(Action<string>), typeof(bool), typeof(bool),
        typeof(GeneratedTextManager.TextFilteringMode), typeof(GeneratedTextManager.BbCodeSupportMode) })]
    public class GeneratedTextManager_GetDisplayText
    {
        static void Prefix(AuthoredText _authoredText, ref Action<string> _textReadyCallback)
        {
            if (refreshingWaypointList == null || _textReadyCallback == null) return;
            foreach (var child in refreshingWaypointList.Children)
            {
                if (child is XUiC_MapWaypointListEntry entry && ReferenceEquals(entry.Waypoint?.name, _authoredText))
                {
                    var waypoint = entry.Waypoint;
                    var callback = _textReadyCallback;
                    var text = _authoredText.Text;
                    _textReadyCallback = filtered =>
                    {
                        if (ReferenceEquals(entry.Waypoint, waypoint) && ReferenceEquals(waypoint.name, _authoredText) && waypoint.name.Text == text)
                            callback(filtered);
                    };
                    return;
                }
                if (child is XUiC_MapInvitesListEntry invite && ReferenceEquals(invite.Waypoint?.name, _authoredText))
                {
                    var waypoint = invite.Waypoint;
                    var callback = _textReadyCallback;
                    var text = _authoredText.Text;
                    _textReadyCallback = filtered =>
                    {
                        if (ReferenceEquals(invite.Waypoint, waypoint) && ReferenceEquals(waypoint.name, _authoredText) && waypoint.name.Text == text)
                            callback(filtered);
                    };
                    return;
                }
            }
        }
    }

    // Hook to add color to the name from UI color picker
    [HarmonyPatch(typeof(XUiC_MapArea))]
    [HarmonyPatch("OnWaypointCreated")]
    public class XUiC_MapArea_OnWaypointCreated
    {
        static bool Prefix(XUiC_MapArea __instance, ref string _name)
        {
            if (__instance.Parent.GetChildById("navIconColor") is XUiC_ColorPicker picker)
            {
                _name = string.Format("[{0:x2}{1:x2}{2:x2}]{3}",
                    (byte)(picker.SelectedColor.r * 255),
                    (byte)(picker.SelectedColor.g * 255),
                    (byte)(picker.SelectedColor.b * 255),
                    _name);
            }
            var waypoint = new Waypoint
            {
                pos = World.worldToBlockPos(__instance.screenPosToWorldPos(__instance.nextMarkerMousePosition, true)),
                icon = __instance.currentWaypointIconChosen
            };
            waypoint.name.Update(_name, null);
            if (!__instance.xui.playerUI.entityPlayer.Waypoints.ContainsWaypoint(waypoint)) return true;
            Log.Warning("[OcbWayPointIcons] Cannot create waypoint: an equivalent waypoint already exists");
            Audio.Manager.PlayInsidePlayerHead("ui_denied");
            return false;
        }
    }

    [HarmonyPatch(typeof(NavObject))]
    [HarmonyPatch("DisplayName")]
    [HarmonyPatch(MethodType.Getter)]
    public class NavObject_DisplayName_Get
    {
        static void Postfix(NavObject __instance, ref string __result)
        {
            string type = __instance.NavObjectClass?.NavObjectClassName;
            if (type == "waypoint" || type == "waypoint_invite")
                __result = UnescapeWaypointColor(__result);
        }
    }

    [HarmonyPatch(typeof(XUiV_Label))]
    [HarmonyPatch("Text")]
    [HarmonyPatch(MethodType.Setter)]
    public class XUiV_Label_Text_Set
    {
        static void Prefix(XUiV_Label __instance, ref string value)
        {
            if (value == null || !value.StartsWith("[[/c]", System.StringComparison.Ordinal)) return;
            var parent = __instance.Controller?.Parent;
            if ((parent is XUiC_MapWaypointListEntry waypoint && waypoint.Name == __instance) ||
                (parent is XUiC_MapInvitesListEntry invite && invite.Name == __instance))
                value = UnescapeWaypointColor(value);
        }
    }

    [HarmonyPatch(typeof(XUiC_MapInvitesListEntry))]
    [HarmonyPatch("Selected")]
    [HarmonyPatch(MethodType.Setter)]
    public class XUiC_MapInvitesListEntry_Selected_Set
    {
        static void Postfix(XUiC_MapInvitesListEntry __instance, bool value)
        {
            if (!value) return;
            var waypoint = __instance.Waypoint;
            ColorizeWaypoint(waypoint);
            if (waypoint?.navObject == null || waypoint.bIsAutoWaypoint || waypoint.bUsingLocalizationId) return;
            var nav = waypoint.navObject;
            GeneratedTextManager.GetDisplayText(waypoint.name, filtered =>
            {
                if (__instance.Selected && ReferenceEquals(__instance.Waypoint, waypoint) && waypoint.navObject == nav)
                    nav.name = filtered;
            }, true, false, GeneratedTextManager.TextFilteringMode.FilterWithSafeString);
        }
    }

    [HarmonyPatch(typeof(XUiC_MapInvitesList))]
    [HarmonyPatch("onInviteAddToWaypoints")]
    public class XUiC_MapInvitesList_AddWaypoint
    {
        static bool Prefix(XUiC_MapInvitesList __instance)
        {
            var waypoint = __instance.SelectedInvite;
            if (waypoint == null) return false;
            var player = __instance.xui.playerUI.entityPlayer;
            if (player.Waypoints.ContainsWaypoint(waypoint))
            {
                Log.Warning("[OcbWayPointIcons] Cannot accept waypoint invite: an equivalent waypoint already exists");
                Audio.Manager.PlayInsidePlayerHead("ui_denied");
                return false;
            }
            player.WaypointInvites.Remove(waypoint);
            player.Waypoints.Collection.Add(waypoint);
            __instance.SelectedInviteEntry.Selected = false;
            var previous = BeginWaypointRegistration(player);
            NavObject nav;
            try
            {
                nav = NavObjectManager.Instance.RegisterNavObject("waypoint", waypoint.pos.ToVector3(), waypoint.icon);
            }
            finally
            {
                EndWaypointRegistration(previous);
            }
            waypoint.navObject = nav;
            nav.IsActive = false;
            nav.usingLocalizationId = waypoint.bUsingLocalizationId;
            ColorizeWaypoint(waypoint);
            FilterWaypointName(player, waypoint);
            var window = __instance.xui.GetWindow("mapTracking");
            if (window != null && window.IsVisible)
                ((XUiC_MapWaypointList)window.Controller.GetChildById("waypointList")).UpdateWaypointsList();
            __instance.SelectedInvite = null;
            __instance.SelectedInviteEntry = null;
            __instance.UpdateInvitesList();
            return false;
        }
    }

    [HarmonyPatch(typeof(XUiC_ColorPicker))]
    [HarmonyPatch("Init")]
    public class XUiC_ColorPicker_Init
    {
        static void Postfix(XUiC_ColorPicker __instance)
        {
            if (!IsWaypointColorPicker(__instance)) return;
            __instance.SelectedColor = Color.white;
            // The icon chooser is below the picker and must not show through it
            foreach (var id in new[] { "selectedColor", "selectedColorSVPointer", "svPicker", "hPicker" })
                if (__instance.GetChildById(id)?.ViewComponent is XUiV_ImageBased view)
                    view.GlobalOpacityModifier = 0f;
        }
    }

    private static bool IsWaypointColorPicker(XUiC_ColorPicker picker)
    {
        return string.Equals(picker.ViewComponent?.ID, "navIconColor", StringComparison.OrdinalIgnoreCase) &&
            string.Equals(picker.GetParentWindow()?.ID, "mapAreaEnterWaypointName", StringComparison.OrdinalIgnoreCase);
    }

    // Mouse position within a view, from 0,0 (top left) to 1,1 (bottom right)
    private static Vector2 GetMouseFraction(XUiView view)
    {
        var cursor = view.xui.playerUI.CursorController.GetScreenPosition();
        var world = view.xui.playerUI.camera.ScreenToWorldPoint(cursor);
        var local = view.UiTransform.InverseTransformPoint(world);
        return new Vector2(Mathf.Clamp01(local.x / view.Size.x), Mathf.Clamp01(-local.y / view.Size.y));
    }

    // The game picks colors by reading back the screen pixel under the mouse,
    // which is off whenever the picker is not drawn with its exact colors.
    // Derive the values from the mouse position instead.
    [HarmonyPatch(typeof(XUiC_ColorPicker), "setSatVal")]
    public class XUiC_ColorPicker_SetSatVal
    {
        static bool Prefix(XUiC_ColorPicker __instance, ref IEnumerator __result)
        {
            if (!IsWaypointColorPicker(__instance)) return true;
            var mouse = GetMouseFraction(__instance.svPicker);
            __instance.saturation = mouse.x;
            __instance.vibrance = mouse.y;
            var position = Vector2.Scale(mouse, new Vector2(__instance.svPicker.Size.x, -__instance.svPicker.Size.y));
            var pointer = __instance.selectedColorSatValPointerSprite;
            pointer.IsVisible = true;
            pointer.Position = new Vector2i((int)position.x, (int)position.y);
            pointer.UiTransform.localPosition = position;
            __instance.isLocalDirty = true;
            __result = Enumerable.Empty<object>().GetEnumerator();
            return false;
        }
    }

    [HarmonyPatch(typeof(XUiC_ColorPicker), "setHue")]
    public class XUiC_ColorPicker_SetHue
    {
        static bool Prefix(XUiC_ColorPicker __instance, ref IEnumerator __result)
        {
            if (!IsWaypointColorPicker(__instance)) return true;
            // Hue runs from 0 at the bottom to 360 at the top
            __instance.hue = (1f - GetMouseFraction(__instance.hPicker).y) * 360f;
            var previous = __instance.svPicker.Texture;
            __instance.setupSaturationVibranceTexture();
            // Every call creates a new texture; keep the old one until the view was updated
            if (previous != null) UnityEngine.Object.Destroy(previous, 1f);
            __instance.isLocalDirty = true;
            __result = Enumerable.Empty<object>().GetEnumerator();
            return false;
        }
    }

}
