using System.Collections.Generic;
using Verse;

namespace Lilly.BillPresets
{
    public class BillPreset : IExposable
    {
        public string name = "새 프리셋";
        public bool active = true;
        // 0 = RepeatCount, 1 = TargetCount, 2 = Forever
        public int repeatMode = 1;
        public int amount = 10;
        public bool allWorkbenches;
        public List<string> workbenchDefNames = new List<string>();
        public List<string> recipeDefNames = new List<string>();

        public void ExposeData()
        {
            Scribe_Values.Look(ref name, "name", "새 프리셋");
            Scribe_Values.Look(ref active, "active", true);
            Scribe_Values.Look(ref repeatMode, "repeatMode", 1);
            Scribe_Values.Look(ref amount, "amount", 10);
            Scribe_Values.Look(ref allWorkbenches, "allWorkbenches", false);
            Scribe_Collections.Look(ref workbenchDefNames, "workbenchDefNames", LookMode.Value);
            Scribe_Collections.Look(ref recipeDefNames, "recipeDefNames", LookMode.Value);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (string.IsNullOrWhiteSpace(name))
                    name = "새 프리셋";
                if (repeatMode < 0 || repeatMode > 2)
                    repeatMode = 1;
                amount = amount < 1 ? 1 : amount;
                workbenchDefNames ??= new List<string>();
                recipeDefNames ??= new List<string>();
            }
        }

        public BillPreset Copy()
        {
            return new BillPreset
            {
                name = name + " 복사",
                active = active,
                repeatMode = repeatMode,
                amount = amount,
                allWorkbenches = allWorkbenches,
                workbenchDefNames = new List<string>(workbenchDefNames ?? new List<string>()),
                recipeDefNames = new List<string>(recipeDefNames ?? new List<string>())
            };
        }
    }
}
