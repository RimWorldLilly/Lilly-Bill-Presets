using UnityEngine;
using Verse;

namespace Lilly.BillPresets
{
    public class BillPresetsMod : Mod
    {
        public static BillPresetsMod Instance { get; private set; }
        public static BillPresetsSettings SettingsData { get; private set; }

        private Vector2 presetScroll;
        private int selectedPresetIndex;
        private string amountBuffer = "10";

        public BillPresetsMod(ModContentPack content) : base(content)
        {
            Instance = this;
            SettingsData = GetSettings<BillPresetsSettings>();
            SettingsData.EnsureValid();
            MyLog.DebugEnabledProvider = () => false;
        }

        public override string SettingsCategory()
        {
            return "LillyBillPresets_SettingsCategory".Translate();
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            SettingsData.EnsureValid();
            selectedPresetIndex = Mathf.Clamp(selectedPresetIndex, 0, SettingsData.presets.Count - 1);

            float leftWidth = Mathf.Clamp(inRect.width * 0.34f, 190f, 260f);
            Rect leftRect = new Rect(inRect.x, inRect.y, leftWidth, inRect.height);
            Rect rightRect = new Rect(leftRect.xMax + 10f, inRect.y, inRect.width - leftWidth - 10f, inRect.height);

            DrawPresetList(leftRect);
            DrawPresetDetails(rightRect, SettingsData.presets[selectedPresetIndex]);
        }

        private void DrawPresetList(Rect rect)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(8f);
            Widgets.Label(new Rect(inner.x, inner.y, inner.width, 26f), "LillyBillPresets_Presets".Translate());

            Rect listRect = new Rect(inner.x, inner.y + 28f, inner.width, inner.height - 78f);
            float viewHeight = SettingsData.presets.Count * 34f;
            Rect viewRect = new Rect(0f, 0f, listRect.width - 16f, viewHeight);
            Widgets.BeginScrollView(listRect, ref presetScroll, viewRect);

            for (int i = 0; i < SettingsData.presets.Count; i++)
            {
                Rect row = new Rect(0f, i * 34f, viewRect.width, 30f);
                if (i == selectedPresetIndex)
                    Widgets.DrawHighlightSelected(row);

                string label = SettingsData.presets[i].name;
                if (!SettingsData.presets[i].active)
                    label += " (" + "LillyBillPresets_Disabled".Translate() + ")";

                if (Widgets.ButtonText(row, label))
                {
                    selectedPresetIndex = i;
                    amountBuffer = SettingsData.presets[i].amount.ToString();
                }
            }

            Widgets.EndScrollView();

            float buttonY = inner.yMax - 42f;
            float gap = 4f;
            float buttonWidth = (inner.width - gap * 3f) / 4f;
            if (Widgets.ButtonText(new Rect(inner.x, buttonY, buttonWidth, 32f), "+"))
                AddPreset();
            if (Widgets.ButtonText(new Rect(inner.x + buttonWidth + gap, buttonY, buttonWidth, 32f), "↑"))
                MovePreset(-1);
            if (Widgets.ButtonText(new Rect(inner.x + (buttonWidth + gap) * 2f, buttonY, buttonWidth, 32f), "↓"))
                MovePreset(1);
            if (Widgets.ButtonText(new Rect(inner.x + (buttonWidth + gap) * 3f, buttonY, buttonWidth, 32f), "−"))
                RemovePreset();
        }

        private void DrawPresetDetails(Rect rect, BillPreset preset)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(10f);
            float y = inner.y;

            Widgets.Label(new Rect(inner.x, y, inner.width, 26f), "LillyBillPresets_SelectedPreset".Translate());
            y += 32f;

            Widgets.Label(new Rect(inner.x, y, 82f, 28f), "LillyBillPresets_Name".Translate());
            preset.name = Widgets.TextField(new Rect(inner.x + 86f, y, inner.width - 86f, 28f), preset.name);
            y += 36f;

            Widgets.CheckboxLabeled(new Rect(inner.x, y, inner.width, 28f),
                "LillyBillPresets_Enabled".Translate(), ref preset.active);
            y += 34f;

            Widgets.Label(new Rect(inner.x, y, inner.width, 24f), "LillyBillPresets_RepeatMode".Translate());
            y += 26f;

            float radioWidth = (inner.width - 12f) / 3f;
            if (Widgets.RadioButtonLabeled(new Rect(inner.x, y, radioWidth, 28f),
                "LillyBillPresets_RepeatCount".Translate(), preset.repeatMode == 0))
                preset.repeatMode = 0;
            if (Widgets.RadioButtonLabeled(new Rect(inner.x + radioWidth + 6f, y, radioWidth, 28f),
                "LillyBillPresets_TargetCount".Translate(), preset.repeatMode == 1))
                preset.repeatMode = 1;
            if (Widgets.RadioButtonLabeled(new Rect(inner.x + (radioWidth + 6f) * 2f, y, radioWidth, 28f),
                "LillyBillPresets_Forever".Translate(), preset.repeatMode == 2))
                preset.repeatMode = 2;
            y += 36f;

            if (preset.repeatMode != 2)
            {
                Widgets.Label(new Rect(inner.x, y, 100f, 28f), "LillyBillPresets_Amount".Translate());
                string next = Widgets.TextField(new Rect(inner.x + 104f, y, 110f, 28f), amountBuffer);
                if (next != amountBuffer)
                {
                    amountBuffer = next;
                    if (int.TryParse(amountBuffer, out int parsed))
                        preset.amount = Mathf.Clamp(parsed, 1, 999999);
                }
                y += 38f;
            }

            Widgets.Label(new Rect(inner.x, y, inner.width, 24f), "LillyBillPresets_Targets".Translate());
            y += 28f;

            Widgets.CheckboxLabeled(new Rect(inner.x, y, inner.width, 28f),
                "LillyBillPresets_AllWorkbenches".Translate(), ref preset.allWorkbenches);
            y += 34f;

            float half = (inner.width - 8f) / 2f;
            string workbenchLabel = "LillyBillPresets_SelectWorkbenches".Translate(preset.workbenchDefNames.Count);
            if (Widgets.ButtonText(new Rect(inner.x, y, half, 36f), workbenchLabel))
                Find.WindowStack.Add(new DefSelectionWindow(preset, false, this));
            string recipeLabel = "LillyBillPresets_SelectRecipes".Translate(preset.recipeDefNames.Count);
            if (Widgets.ButtonText(new Rect(inner.x + half + 8f, y, half, 36f), recipeLabel))
                Find.WindowStack.Add(new DefSelectionWindow(preset, true, this));
            y += 44f;

            Widgets.Label(new Rect(inner.x, y, inner.width, 48f),
                "LillyBillPresets_RecipePriorityNote".Translate());
            y += 52f;

            Widgets.Label(new Rect(inner.x, y, inner.width, 42f),
                "LillyBillPresets_PresetOrderNote".Translate());
            y += 46f;

            if (Widgets.ButtonText(new Rect(inner.x, inner.yMax - 36f, 150f, 32f),
                "LillyBillPresets_Save".Translate()))
            {
                preset.amount = Mathf.Clamp(preset.amount, 1, 999999);
                SaveSettings();
            }
        }

        private void AddPreset()
        {
            BillPreset preset = new BillPreset
            {
                name = "새 프리셋 " + (SettingsData.presets.Count + 1),
                active = true,
                repeatMode = 1,
                amount = 10,
                allWorkbenches = false
            };
            SettingsData.presets.Insert(0, preset);
            selectedPresetIndex = 0;
            amountBuffer = preset.amount.ToString();
        }

        private void RemovePreset()
        {
            if (SettingsData.presets.Count <= 1)
                return;

            SettingsData.presets.RemoveAt(selectedPresetIndex);
            selectedPresetIndex = Mathf.Clamp(selectedPresetIndex, 0, SettingsData.presets.Count - 1);
            amountBuffer = SettingsData.presets[selectedPresetIndex].amount.ToString();
        }

        private void MovePreset(int direction)
        {
            int target = selectedPresetIndex + direction;
            if (target < 0 || target >= SettingsData.presets.Count)
                return;

            BillPreset preset = SettingsData.presets[selectedPresetIndex];
            SettingsData.presets.RemoveAt(selectedPresetIndex);
            SettingsData.presets.Insert(target, preset);
            selectedPresetIndex = target;
        }

        public void SaveSettings()
        {
            SettingsData.EnsureValid();
            WriteSettings();
        }
    }
}
