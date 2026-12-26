using HarmonyLib;
using System.Reflection;

#pragma warning disable IDE0051 // Remove unused private members

public partial class WayPointIcons : IModApi
{
    public void InitMod(Mod mod)
    {
        Log.Out("[OcbWayPointIcons] OCB Harmony Patch: " + GetType().ToString());
        Harmony harmony = new Harmony(GetType().ToString());
        harmony.PatchAll(Assembly.GetExecutingAssembly());
    }
}
