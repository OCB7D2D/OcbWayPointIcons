using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;

#pragma warning disable IDE0051 // Remove unused private members

public partial class WayPointIcons
{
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
}
