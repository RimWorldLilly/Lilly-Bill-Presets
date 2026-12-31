using System;
using System.Reflection;
using HarmonyLib;
using Verse;

namespace Lilly.BillPresets
{
    [StaticConstructorOnStartup]
    public static class Startup
    {
        static Startup()
        {
            try
            {
                Harmony harmony = new Harmony("Lilly.BillPresets");
                harmony.PatchAll(Assembly.GetExecutingAssembly());
                BillTabBulkUI.ApplyWindowLayoutAdjustments();
                MyLog.Message("Harmony patches applied.");
            }
            catch (Exception exception)
            {
                Log.Error("[Lilly-Bill-Presets] Failed to apply Harmony patches: " + exception);
            }
        }
    }
}
