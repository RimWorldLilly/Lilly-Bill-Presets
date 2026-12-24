using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace Lilly.BillPresets
{
    public class DefSelectionWindow : Window
    {
        private sealed class ModGroup
        {
            public string key;
            public string label;
            public readonly List<Def> defs = new List<Def>();
        }

        private readonly BillPreset preset;
        private readonly bool recipes;
        private readonly BillPresetsMod mod;
        private readonly List<ModGroup> groups;
        private readonly HashSet<string> selected;
        private readonly HashSet<string> collapsed = new HashSet<string>();
        private Vector2 scrollPosition;
        private string search = string.Empty;

        public override Vector2 InitialSize => new Vector2(760f, 680f);

        public DefSelectionWindow(BillPreset preset, bool recipes, BillPresetsMod mod)
        {
            this.preset = preset;
            this.recipes = recipes;
            this.mod = mod;
            selected = new HashSet<string>(recipes ? preset.recipeDefNames : preset.workbenchDefNames);
            groups = BuildGroups();
            // Older versions stored only defName. Expand those entries to stable
            // packageId + defName keys so same-named Defs from different mods no longer collide.
            DefIdentity.MigrateLegacyKeys(selected, groups.SelectMany(group => group.defs));

            doCloseX = true;
            closeOnClickedOutside = false;
            absorbInputAroundWindow = true;
            draggable = true;
        }

        private List<ModGroup> BuildGroups()
        {
            IEnumerable<Def> defs;
            if (recipes)
            {
                defs = DefDatabase<RecipeDef>.AllDefsListForReading.Cast<Def>();
            }
            else
            {
                defs = DefDatabase<ThingDef>.AllDefsListForReading
                    .Where(d => d.AllRecipes != null && d.AllRecipes.Count > 0)
                    .Cast<Def>();
            }

            return defs
                .GroupBy(d => d.modContentPack != null ? d.modContentPack.PackageId : "unknown")
                .Select(g =>
                {
                    ModGroup group = new ModGroup
                    {
                        key = g.Key,
                        label = g.First().modContentPack != null ? g.First().modContentPack.Name : "Unknown"
                    };
                    group.defs.AddRange(g.OrderBy(d => d.LabelCap.ToString()).ThenBy(d => d.defName));
                    return group;
                })
                .OrderBy(g => g.label, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        public override void DoWindowContents(Rect inRect)
        {
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(0f, 0f, inRect.width, 32f),
                recipes ? "LillyBillPresets_RecipeSelector".Translate() : "LillyBillPresets_WorkbenchSelector".Translate());
            Text.Font = GameFont.Small;

            Widgets.Label(new Rect(0f, 38f, 58f, 28f), "LillyBillPresets_Search".Translate());
            search = Widgets.TextField(new Rect(62f, 38f, inRect.width - 70f, 28f), search ?? string.Empty);

            List<(ModGroup group, List<Def> defs)> visible = new List<(ModGroup, List<Def>)>();
            string query = (search ?? string.Empty).Trim();
            foreach (ModGroup group in groups)
            {
                List<Def> filtered = group.defs.Where(d =>
                    query.Length == 0 ||
                    d.defName.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    d.LabelCap.ToString().IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    group.label.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0).ToList();

                if (filtered.Count > 0)
                    visible.Add((group, filtered));
            }

            float contentHeight = 0f;
            foreach (var item in visible)
                contentHeight += 30f + (collapsed.Contains(item.group.key) ? 0f : item.defs.Count * 28f);

            Rect outRect = new Rect(0f, 72f, inRect.width, inRect.height - 116f);
            Rect viewRect = new Rect(0f, 0f, outRect.width - 16f, Math.Max(outRect.height, contentHeight));
            Widgets.BeginScrollView(outRect, ref scrollPosition, viewRect);

            float y = 0f;
            foreach (var item in visible)
            {
                ModGroup group = item.group;
                List<Def> defs = item.defs;
                Rect header = new Rect(0f, y, viewRect.width, 28f);
                Widgets.DrawMenuSection(header);

                float selectWidth = 72f;
                float deselectWidth = 72f;
                Rect groupButton = new Rect(header.x + 4f, header.y + 1f,
                    header.width - selectWidth - deselectWidth - 16f, 26f);
                string arrow = collapsed.Contains(group.key) ? "▶ " : "▼ ";
                if (Widgets.ButtonText(groupButton, arrow + group.label + " (" + defs.Count + ")"))
                {
                    if (!collapsed.Add(group.key))
                        collapsed.Remove(group.key);
                }

                if (Widgets.ButtonText(new Rect(header.xMax - selectWidth - deselectWidth - 4f,
                    header.y + 1f, selectWidth, 26f), "LillyBillPresets_SelectAll".Translate()))
                {
                    foreach (Def def in defs)
                        selected.Add(DefIdentity.GetKey(def));
                }
                if (Widgets.ButtonText(new Rect(header.xMax - deselectWidth - 2f,
                    header.y + 1f, deselectWidth, 26f), "LillyBillPresets_Clear".Translate()))
                {
                    foreach (Def def in defs)
                        selected.Remove(DefIdentity.GetKey(def));
                }

                y += 30f;
                if (collapsed.Contains(group.key))
                    continue;

                foreach (Def def in defs)
                {
                    Rect row = new Rect(8f, y, viewRect.width - 12f, 26f);
                    bool isSelected = selected.Contains(DefIdentity.GetKey(def));
                    Widgets.CheckboxLabeled(row, def.LabelCap + "  [" + def.defName + "]", ref isSelected);
                    if (isSelected)
                        selected.Add(DefIdentity.GetKey(def));
                    else
                        selected.Remove(DefIdentity.GetKey(def));
                    y += 28f;
                }
            }

            Widgets.EndScrollView();

            Widgets.Label(new Rect(0f, inRect.height - 38f, 220f, 28f),
                "LillyBillPresets_SelectedCount".Translate(selected.Count));
            if (Widgets.ButtonText(new Rect(inRect.width - 220f, inRect.height - 38f, 100f, 32f),
                "LillyBillPresets_Apply".Translate()))
            {
                List<string> target = recipes ? preset.recipeDefNames : preset.workbenchDefNames;
                target.Clear();
                target.AddRange(selected.OrderBy(x => x, StringComparer.OrdinalIgnoreCase));
                mod.SaveSettings();
                Close();
            }
            if (Widgets.ButtonText(new Rect(inRect.width - 110f, inRect.height - 38f, 100f, 32f),
                "LillyBillPresets_Cancel".Translate()))
            {
                Close();
            }
        }
    }
}
