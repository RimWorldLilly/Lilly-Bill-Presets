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

        private sealed class CategoryEntry
        {
            public string key;
            public string label;
            public int depth;
            public ThingCategoryDef category;
            public bool isUncategorized;
            public readonly HashSet<RecipeDef> recipes = new HashSet<RecipeDef>();
        }

        private const string NoCategoryKey = "__lilly_bill_presets_no_category__";

        private readonly BillPreset preset;
        private readonly bool recipes;
        private readonly BillPresetsMod mod;
        private readonly List<ModGroup> groups;
        private readonly List<CategoryEntry> categories;
        private readonly HashSet<string> selected;
        private readonly HashSet<string> collapsed = new HashSet<string>();

        private Vector2 modScrollPosition;
        private Vector2 categoryScrollPosition;
        private Vector2 listScrollPosition;
        private string selectedModKey;
        private string selectedCategoryKey;
        private string search = string.Empty;

        // 0 = all, 1 = selected, 2 = unselected
        private int selectionFilter;

        public override Vector2 InitialSize => recipes ? new Vector2(1220f, 700f) : new Vector2(850f, 700f);

        public DefSelectionWindow(BillPreset preset, bool recipes, BillPresetsMod mod)
        {
            this.preset = preset;
            this.recipes = recipes;
            this.mod = mod;
            selected = new HashSet<string>(recipes ? preset.recipeDefNames : preset.workbenchDefNames);
            groups = BuildGroups();
            categories = recipes ? BuildCategories() : new List<CategoryEntry>();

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

        private List<CategoryEntry> BuildCategories()
        {
            Dictionary<string, CategoryEntry> byCategory = new Dictionary<string, CategoryEntry>();
            HashSet<RecipeDef> uncategorizedRecipes = new HashSet<RecipeDef>();

            foreach (RecipeDef recipe in DefDatabase<RecipeDef>.AllDefsListForReading)
            {
                HashSet<string> recipeCategoryKeys = new HashSet<string>();

                if (recipe.products != null)
                {
                    foreach (ThingDefCountClass product in recipe.products)
                    {
                        if (product == null || product.thingDef == null || product.thingDef.thingCategories == null)
                            continue;

                        foreach (ThingCategoryDef directCategory in product.thingDef.thingCategories)
                        {
                            // Include the product category and each ancestor so selecting a
                            // parent category also includes recipes producing child categories.
                            for (ThingCategoryDef category = directCategory;
                                category != null && category != ThingCategoryDefOf.Root;
                                category = category.parent)
                            {
                                string key = DefIdentity.GetKey(category);
                                if (!byCategory.TryGetValue(key, out CategoryEntry entry))
                                {
                                    entry = new CategoryEntry
                                    {
                                        key = key,
                                        label = category.LabelCap.ToString(),
                                        category = category
                                    };
                                    byCategory.Add(key, entry);
                                }

                                entry.recipes.Add(recipe);
                                recipeCategoryKeys.Add(key);
                            }
                        }
                    }
                }

                // Special-product recipes and recipes without categorized products are
                // kept discoverable instead of being silently omitted from category browsing.
                if (recipeCategoryKeys.Count == 0)
                    uncategorizedRecipes.Add(recipe);
            }

            List<CategoryEntry> result = new List<CategoryEntry>();
            HashSet<string> added = new HashSet<string>();

            void AddCategory(CategoryEntry entry, int depth)
            {
                if (entry == null || !added.Add(entry.key))
                    return;

                entry.depth = depth;
                result.Add(entry);

                foreach (CategoryEntry child in byCategory.Values
                    .Where(candidate => candidate.category.parent == entry.category)
                    .OrderBy(candidate => candidate.label, StringComparer.OrdinalIgnoreCase))
                {
                    AddCategory(child, depth + 1);
                }
            }

            foreach (CategoryEntry rootChild in byCategory.Values
                .Where(entry => entry.category.parent == ThingCategoryDefOf.Root || entry.category.parent == null)
                .OrderBy(entry => entry.label, StringComparer.OrdinalIgnoreCase))
            {
                AddCategory(rootChild, 0);
            }

            // Preserve modded category chains even if their parent chain is not rooted
            // under the vanilla ThingCategoryDefOf.Root node.
            foreach (CategoryEntry remaining in byCategory.Values
                .Where(entry => !added.Contains(entry.key))
                .OrderBy(entry => entry.label, StringComparer.OrdinalIgnoreCase))
            {
                AddCategory(remaining, 0);
            }

            if (uncategorizedRecipes.Count > 0)
            {
                CategoryEntry uncategorized = new CategoryEntry
                {
                    key = NoCategoryKey,
                    label = "LillyBillPresets_NoCategory".Translate().ToString(),
                    isUncategorized = true
                };
                foreach (RecipeDef recipe in uncategorizedRecipes)
                    uncategorized.recipes.Add(recipe);
                result.Add(uncategorized);
            }

            return result;
        }

        public override void DoWindowContents(Rect inRect)
        {
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(0f, 0f, inRect.width, 32f),
                recipes ? "LillyBillPresets_RecipeSelector".Translate() : "LillyBillPresets_WorkbenchSelector".Translate());
            Text.Font = GameFont.Small;

            float contentX;
            if (recipes)
            {
                const float modColumnWidth = 220f;
                const float categoryColumnWidth = 250f;
                const float columnGap = 12f;
                float columnHeight = inRect.height - 82f;

                DrawModColumn(new Rect(0f, 38f, modColumnWidth, columnHeight));
                DrawCategoryColumn(new Rect(modColumnWidth + columnGap, 38f,
                    categoryColumnWidth, columnHeight));

                contentX = modColumnWidth + columnGap + categoryColumnWidth + columnGap;
            }
            else
            {
                float modColumnWidth = Mathf.Clamp(inRect.width * 0.27f, 190f, 235f);
                DrawModColumn(new Rect(0f, 38f, modColumnWidth, inRect.height - 82f));
                contentX = modColumnWidth + 12f;
            }
            float contentWidth = inRect.width - contentX;

            Widgets.Label(new Rect(contentX, 38f, 58f, 28f), "LillyBillPresets_Search".Translate());
            string updatedSearch = Widgets.TextField(new Rect(contentX + 62f, 38f, contentWidth - 70f, 28f), search ?? string.Empty);
            if (!string.Equals(updatedSearch, search, StringComparison.Ordinal))
                listScrollPosition = Vector2.zero;
            search = updatedSearch;

            string[] filterLabels =
            {
                "LillyBillPresets_FilterAll".Translate(),
                "LillyBillPresets_FilterSelected".Translate(),
                "LillyBillPresets_FilterUnselected".Translate()
            };
            float filterGap = 6f;
            float filterWidth = (contentWidth - filterGap * 2f) / 3f;
            for (int i = 0; i < filterLabels.Length; i++)
            {
                Rect filterRect = new Rect(contentX + i * (filterWidth + filterGap), 70f, filterWidth, 28f);
                if (selectionFilter == i)
                    Widgets.DrawHighlightSelected(filterRect);
                if (Widgets.ButtonText(filterRect, filterLabels[i]) && selectionFilter != i)
                {
                    selectionFilter = i;
                    listScrollPosition = Vector2.zero;
                }
            }

            Rect sidebarRect = new Rect(0f, 38f, sidebarWidth, inRect.height - 82f);
            DrawSidebar(sidebarRect);

            List<(ModGroup group, List<Def> defs)> visible = BuildVisibleGroups();
            float contentHeight = 0f;
            foreach (var item in visible)
                contentHeight += 30f + (collapsed.Contains(item.group.key) ? 0f : item.defs.Count * 28f);
            if (visible.Count == 0)
                contentHeight = 34f;

            Rect outRect = new Rect(contentX, 104f, contentWidth, inRect.height - 148f);
            Rect viewRect = new Rect(0f, 0f, outRect.width - 16f, Math.Max(outRect.height, contentHeight));
            Widgets.BeginScrollView(outRect, ref listScrollPosition, viewRect);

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
                int selectedInGroup = defs.Count(def => selected.Contains(DefIdentity.GetKey(def)));
                string groupSummary = group.label + " (" + selectedInGroup + "/" + defs.Count + ")";
                if (Widgets.ButtonText(groupButton, arrow + groupSummary))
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

            if (visible.Count == 0)
                Widgets.Label(new Rect(8f, 4f, viewRect.width - 16f, 28f),
                    "LillyBillPresets_NoMatchingDefs".Translate());

            Widgets.EndScrollView();

            int visibleSelectedCount = visible.Sum(item =>
                item.defs.Count(def => selected.Contains(DefIdentity.GetKey(def))));
            Widgets.Label(new Rect(0f, inRect.height - 38f, 220f, 28f),
                "LillyBillPresets_SelectedCount".Translate(selected.Count));
            Widgets.Label(new Rect(225f, inRect.height - 38f, 250f, 28f),
                "LillyBillPresets_VisibleSelectedCount".Translate(visibleSelectedCount));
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

        private void DrawModColumn(Rect rect)
        {
            Widgets.DrawMenuSection(rect);

            float innerX = rect.x + 5f;
            float innerWidth = rect.width - 10f;
            Widgets.Label(new Rect(innerX, rect.y + 2f, innerWidth, 22f),
                "LillyBillPresets_Mods".Translate());

            Rect modeOutRect = new Rect(innerX, rect.y + 24f,
                innerWidth, Math.Max(24f, rect.height - 29f));
            float totalDefs = groups.Sum(group => group.defs.Count);
            float totalSelected = groups.Sum(group =>
                group.defs.Count(def => selected.Contains(DefIdentity.GetKey(def))));
            float modeContentHeight = 26f * (groups.Count + 1);
            Rect modeViewRect = new Rect(0f, 0f, modeOutRect.width - 16f,
                Math.Max(modeOutRect.height, modeContentHeight));

            Widgets.BeginScrollView(modeOutRect, ref modScrollPosition, modeViewRect);
            float modeY = 0f;
            DrawModeButton(new Rect(0f, modeY, modeViewRect.width, 25f), null,
                "LillyBillPresets_AllMods".Translate(), (int)totalSelected, (int)totalDefs);
            modeY += 26f;

            foreach (ModGroup group in groups)
            {
                int selectedCount = group.defs.Count(def => selected.Contains(DefIdentity.GetKey(def)));
                DrawModeButton(new Rect(0f, modeY, modeViewRect.width, 25f), group.key,
                    group.label, selectedCount, group.defs.Count);
                modeY += 26f;
            }
            Widgets.EndScrollView();
        }

        private void DrawCategoryColumn(Rect rect)
        {
            Widgets.DrawMenuSection(rect);

            float innerX = rect.x + 5f;
            float innerWidth = rect.width - 10f;
            Widgets.Label(new Rect(innerX, rect.y + 2f, innerWidth, 22f),
                "LillyBillPresets_Categories".Translate());

            Rect categoryOutRect = new Rect(innerX, rect.y + 24f,
                innerWidth, Math.Max(24f, rect.height - 29f));
            float categoryContentHeight = 26f * (categories.Count + 1);
            Rect categoryViewRect = new Rect(0f, 0f, categoryOutRect.width - 16f,
                Math.Max(categoryOutRect.height, categoryContentHeight));
            Widgets.BeginScrollView(categoryOutRect, ref categoryScrollPosition, categoryViewRect);

            int allRecipeCount = DefDatabase<RecipeDef>.AllDefsListForReading.Count;
            int allSelectedRecipes = selected.Count;
            float categoryY = 0f;
            DrawCategoryButton(new Rect(0f, categoryY, categoryViewRect.width, 25f),
                null, "LillyBillPresets_AllCategories".Translate(),
                allSelectedRecipes, allRecipeCount);
            categoryY += 26f;

            foreach (CategoryEntry entry in categories)
            {
                int selectedCount = entry.recipes.Count(recipe =>
                    selected.Contains(DefIdentity.GetKey(recipe)));
                string indent = new string(' ', Math.Min(entry.depth, 8) * 2);
                DrawCategoryButton(new Rect(0f, categoryY, categoryViewRect.width, 25f),
                    entry.key, indent + entry.label, selectedCount, entry.recipes.Count);
                categoryY += 26f;
            }

            Widgets.EndScrollView();
        }

        private void DrawModeButton(Rect rect, string key, string label, int selectedCount, int totalCount)
        {
            bool active = selectedModKey == key;
            if (active)
                Widgets.DrawHighlightSelected(rect);

            string text = label + " (" + selectedCount + "/" + totalCount + ")";
            if (Widgets.ButtonText(rect, text) && selectedModKey != key)
            {
                selectedModKey = key;
                listScrollPosition = Vector2.zero;
            }
        }

        private void DrawCategoryButton(Rect rect, string key, string label, int selectedCount, int totalCount)
        {
            bool active = selectedCategoryKey == key;
            if (active)
                Widgets.DrawHighlightSelected(rect);

            string text = label + " (" + selectedCount + "/" + totalCount + ")";
            if (Widgets.ButtonText(rect, text) && selectedCategoryKey != key)
            {
                selectedCategoryKey = key;
                listScrollPosition = Vector2.zero;
            }
        }

        private List<(ModGroup group, List<Def> defs)> BuildVisibleGroups()
        {
            List<(ModGroup group, List<Def> defs)> visible = new List<(ModGroup, List<Def>)>();
            string query = (search ?? string.Empty).Trim();

            foreach (ModGroup group in groups)
            {
                if (selectedModKey != null && !string.Equals(group.key, selectedModKey, StringComparison.Ordinal))
                    continue;

                List<Def> filtered = group.defs.Where(def =>
                    query.Length == 0 ||
                    def.defName.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    def.LabelCap.ToString().IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    group.label.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                    .Where(MatchesSelectedCategory)
                    .Where(def => selectionFilter == 0 ||
                        (selectionFilter == 1 && selected.Contains(DefIdentity.GetKey(def))) ||
                        (selectionFilter == 2 && !selected.Contains(DefIdentity.GetKey(def))))
                    .ToList();

                if (filtered.Count > 0)
                    visible.Add((group, filtered));
            }

            return visible;
        }

        private bool MatchesSelectedCategory(Def def)
        {
            if (!recipes || selectedCategoryKey == null)
                return true;

            CategoryEntry category = categories.FirstOrDefault(entry => entry.key == selectedCategoryKey);
            if (category == null)
                return true;

            return category.recipes.Contains(def as RecipeDef);
        }
    }
}