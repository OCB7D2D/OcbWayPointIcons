using HarmonyLib;
using System;
using System.Collections;
using System.Linq;
using UnityEngine;

#pragma warning disable IDE0051 // Remove unused private members

public partial class WayPointIcons
{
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
