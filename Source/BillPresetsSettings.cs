using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace Lilly.BillPresets
{
    public class BillPresetsSettings : ModSettings
    {
        public List<BillPreset> presets = new List<BillPreset>();
        public int MaximumBillAmount = 999999;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref presets, "presets", LookMode.Deep);
            Scribe_Values.Look(ref MaximumBillAmount, "maximumBillAmount", 999999);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
                EnsureValid();
        }

        public void EnsureValid()
        {
            MaximumBillAmount = Math.Max(1, MaximumBillAmount);
            presets ??= new List<BillPreset>();
            presets.RemoveAll(p => p == null);
            if (presets.Count == 0)
            {
                presets.Add(new BillPreset
                {
                    name = "기본 제작",
                    active = true,
                    repeatMode = 1,
                    amount = 10,
                    allWorkbenches = true
                });
            }

            foreach (BillPreset preset in presets)
            {
                if (string.IsNullOrWhiteSpace(preset.name))
                    preset.name = "새 프리셋";
                if (preset.repeatMode < 0 || preset.repeatMode > 2)
                    preset.repeatMode = 1;

                preset.amount = Math.Min(MaximumBillAmount, Math.Max(1, preset.amount));
                preset.workbenchDefNames ??= new List<string>();
                preset.recipeDefNames ??= new List<string>();
                preset.workbenchDefNames.RemoveAll(string.IsNullOrWhiteSpace);
                preset.recipeDefNames.RemoveAll(string.IsNullOrWhiteSpace);
                preset.workbenchDefNames = preset.workbenchDefNames.Distinct(StringComparer.Ordinal).ToList();
                preset.recipeDefNames = preset.recipeDefNames.Distinct(StringComparer.Ordinal).ToList();
            }
        }

        public bool ApplyToNewBill(ThingDef workbenchDef, Bill_Production bill)
        {
            if (bill == null || bill.recipe == null || presets == null || presets.Count == 0)
                return false;

            // Do not normalize or rebuild settings for every Bill insertion.
            // Settings are validated when loaded and when the user edits them.
            RecipeDef recipe = bill.recipe;

            // Recipe-specific rules are checked across the entire ordered preset list first.
            foreach (BillPreset preset in presets)
            {
                if (preset == null || !preset.active ||
                    !DefIdentity.Matches(preset.recipeDefNames, recipe))
                    continue;

                if (ApplyValues(preset, bill))
                    return true;
            }

            // Only if no recipe preset could be applied, fall back to workbench rules.
            if (workbenchDef == null || workbenchDef.AllRecipes == null ||
                workbenchDef.AllRecipes.Count == 0)
                return false;

            foreach (BillPreset preset in presets)
            {
                if (preset == null || !preset.active)
                    continue;

                bool matches = preset.allWorkbenches ||
                    DefIdentity.Matches(preset.workbenchDefNames, workbenchDef);

                if (!matches)
                    continue;

                if (ApplyValues(preset, bill))
                    return true;
            }

            return false;
        }

        private static bool ApplyValues(BillPreset preset, Bill_Production bill)
        {
            int amount = Math.Min(BillPresetsMod.SettingsData?.MaximumBillAmount ?? 999999, Math.Max(1, preset.amount));
            switch (preset.repeatMode)
            {
                case 0:
                    bill.repeatMode = BillRepeatModeDefOf.RepeatCount;
                    bill.repeatCount = amount;
                    return true;

                case 1:
                    if (bill.recipe.WorkerCounter == null ||
                        !bill.recipe.WorkerCounter.CanCountProducts(bill))
                        return false;

                    bill.repeatMode = BillRepeatModeDefOf.TargetCount;
                    bill.targetCount = amount;
                    bill.unpauseWhenYouHave = Math.Min(bill.unpauseWhenYouHave, bill.targetCount - 1);
                    return true;

                case 2:
                    bill.repeatMode = BillRepeatModeDefOf.Forever;
                    return true;

                default:
                    return false;
            }
        }
    }
}
