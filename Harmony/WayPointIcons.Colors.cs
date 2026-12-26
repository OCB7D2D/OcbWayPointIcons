using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

#pragma warning disable IDE0051 // Remove unused private members

public partial class WayPointIcons
{
    //*************************************************************************
    // Helper functions for the color code in front of waypoint names
    //*************************************************************************

    private static bool TryParseColor(string text, int offset, out Color32 color)
    {
        color = default(Color32);
        if (text == null || text.Length < offset + 8 || text[offset] != '[' || text[offset + 7] != ']') return false;
        // AllowHexSpecifier alone accepts neither whitespace nor a sign
        if (!int.TryParse(text.Substring(offset + 1, 6), NumberStyles.AllowHexSpecifier,
            CultureInfo.InvariantCulture, out int rgb)) return false;
        color = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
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
}
