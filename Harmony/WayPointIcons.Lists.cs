using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;

#pragma warning disable IDE0051 // Remove unused private members

public partial class WayPointIcons
{
    [ThreadStatic]
    private static XUiController refreshingWaypointList;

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
}
