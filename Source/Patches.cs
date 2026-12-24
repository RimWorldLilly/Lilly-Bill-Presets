using System.Runtime.CompilerServices;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Lilly.BillPresets
{
    internal static class PendingBillDefaults
    {
        private sealed class Marker { }
        private static readonly ConditionalWeakTable<Bill, Marker> Pending = new ConditionalWeakTable<Bill, Marker>();

        public static void Mark(Bill bill)
        {
            if (bill == null)
                return;

            Pending.GetValue(bill, _ => new Marker());
        }

        public static void ApplyIfPending(BillStack stack, Bill bill)
        {
            if (bill == null || !Pending.TryGetValue(bill, out _))
                return;

            Pending.Remove(bill);

            Bill_Production production = bill as Bill_Production;
            if (production == null || stack == null)
                return;

            Thing giver = stack.billGiver as Thing;
            if (giver == null)
                return;

            BillPresetsSettings settings = BillPresetsMod.SettingsData;
            if (settings == null)
                return;

            settings.ApplyToNewBill(giver.def, production);
        }
    }

    [HarmonyPatch(typeof(BillUtility), nameof(BillUtility.MakeNewBill))]
    internal static class BillUtility_MakeNewBill_Patch
    {
        [HarmonyPostfix]
        private static void Postfix(Bill __result)
        {
            PendingBillDefaults.Mark(__result);
        }
    }

    [HarmonyPatch(typeof(BillStack), nameof(BillStack.AddBill))]
    internal static class BillStack_AddBill_Patch
    {
        [HarmonyPrefix]
        private static void Prefix(BillStack __instance, Bill bill)
        {
            PendingBillDefaults.ApplyIfPending(__instance, bill);
        }
    }
}
