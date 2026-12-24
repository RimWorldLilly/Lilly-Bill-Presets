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

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref presets, "presets", LookMode.Deep);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
                EnsureValid();
        }

        public void EnsureValid()
        {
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
                preset.amount = Math.Max(1, preset.amount);
                preset.workbenchDefNames ??= new List<string>();
                preset.recipeDefNames ??= new List<string>();
            }
        }

        public bool ApplyToNewBill(ThingDef workbenchDef, Bill_Production bill)
        {
            if (bill == null || bill.recipe == null)
                return false;

            EnsureValid();
            string recipeName = bill.recipe.defName;

            // Recipe-specific rules are checked across the entire ordered preset list first.
            foreach (BillPreset preset in presets)
            {
                if (!preset.active || preset.recipeDefNames == null ||
                    !preset.recipeDefNames.Contains(recipeName))
                    continue;

                if (ApplyValues(preset, bill))
                    return true;
            }

            // Only if no recipe preset could be applied, fall back to workbench rules.
            if (workbenchDef == null)
                return false;

            bool isWorkbench = workbenchDef.AllRecipes != null && workbenchDef.AllRecipes.Count > 0;
            if (!isWorkbench)
                return false;

            foreach (BillPreset preset in presets)
            {
                if (!preset.active)
                    continue;

                bool matches = preset.allWorkbenches ||
                    (preset.workbenchDefNames != null && preset.workbenchDefNames.Contains(workbenchDef.defName));

                if (!matches)
                    continue;

                if (ApplyValues(preset, bill))
                    return true;
            }

            return false;
        }

        private static bool ApplyValues(BillPreset preset, Bill_Production bill)
        {
            switch (preset.repeatMode)
            {
                case 0:
                    bill.repeatMode = BillRepeatModeDefOf.RepeatCount;
                    bill.repeatCount = Math.Max(1, preset.amount);
                    return true;

                case 1:
                    if (!bill.recipe.WorkerCounter.CanCountProducts(bill))
                        return false;

                    bill.repeatMode = BillRepeatModeDefOf.TargetCount;
                    bill.targetCount = Math.Max(1, preset.amount);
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
