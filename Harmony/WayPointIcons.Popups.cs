using HarmonyLib;
using System;

#pragma warning disable IDE0051 // Remove unused private members

public partial class WayPointIcons
{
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
}
