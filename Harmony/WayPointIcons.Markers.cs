using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using UnityEngine;

#pragma warning disable IDE0051 // Remove unused private members

public partial class WayPointIcons
{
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
}
