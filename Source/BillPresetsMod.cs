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
        private string maximumBillAmountBuffer = string.Empty;
        private bool confirmDelete;
        private BillPreset pendingDeletePreset;

        public BillPresetsMod(ModContentPack content) : base(content)
        {
            Instance = this;
            SettingsData = GetSettings<BillPresetsSettings>();
            // Validate once during initialization; never normalize the full preset
            // collection on every Mod Options GUI frame.
            SettingsData.EnsureValid();
            maximumBillAmountBuffer = SettingsData.MaximumBillAmount.ToString();
            MyLog.DebugEnabledProvider = () => false;
        }

        public override string SettingsCategory()
        {
            return "LillyBillPresets_SettingsCategory".Translate();
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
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

            Rect listRect = new Rect(inner.x, inner.y + 28f, inner.width, inner.height - 116f);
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

            float rowY = inner.yMax - 76f;
            float firstWidth = (inner.width - 4f) / 2f;
            if (Widgets.ButtonText(new Rect(inner.x, rowY, firstWidth, 32f), "+"))
                AddPreset();
            if (Widgets.ButtonText(new Rect(inner.x + firstWidth + 4f, rowY, firstWidth, 32f),
                "LillyBillPresets_Duplicate".Translate()))
                DuplicatePreset();

            rowY += 36f;
            float buttonGap = 4f;
            float buttonWidth = (inner.width - buttonGap * 2f) / 3f;
            if (Widgets.ButtonText(new Rect(inner.x, rowY, buttonWidth, 32f), "↑"))
                MovePreset(-1);
            if (Widgets.ButtonText(new Rect(inner.x + buttonWidth + buttonGap, rowY, buttonWidth, 32f), "↓"))
                MovePreset(1);
            if (Widgets.ButtonText(new Rect(inner.x + (buttonWidth + buttonGap) * 2f, rowY, buttonWidth, 32f), "−"))
                RequestRemovePreset();
        }

        private void DrawPresetDetails(Rect rect, BillPreset preset)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(10f);
            float y = inner.y;

            Widgets.Label(new Rect(inner.x, y, inner.width, 26f), "LillyBillPresets_SelectedPreset".Translate());
            y += 32f;

            Widgets.Label(new Rect(inner.x, y, 190f, 28f),
                "LillyBillPresets_MaximumBillAmount".Translate());
            Rect maximumAmountRect = new Rect(inner.x + 194f, y, 110f, 28f);
            if (string.IsNullOrEmpty(maximumBillAmountBuffer))
                maximumBillAmountBuffer = SettingsData.MaximumBillAmount.ToString();
            Widgets.TextFieldNumeric<int>(
                maximumAmountRect,
                ref SettingsData.MaximumBillAmount,
                ref maximumBillAmountBuffer,
                1,
                int.MaxValue);
            SettingsData.MaximumBillAmount = Mathf.Max(1, SettingsData.MaximumBillAmount);
            if (preset.amount > SettingsData.MaximumBillAmount)
            {
                preset.amount = SettingsData.MaximumBillAmount;
                amountBuffer = preset.amount.ToString();
            }
            y += 34f;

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
                        preset.amount = Mathf.Clamp(parsed, 1, SettingsData.MaximumBillAmount);
                }
                y += 38f;
            }

            Widgets.Label(new Rect(inner.x, y, inner.width, 24f), "LillyBillPresets_Targets".Translate());
            y += 28f;

            Widgets.CheckboxLabeled(new Rect(inner.x, y, inner.width, 28f),
                "LillyBillPresets_AllWorkbenches".Translate(), ref preset.allWorkbenches);
            y += 30f;

            string workbenchSummary = preset.allWorkbenches
                ? "LillyBillPresets_AllWorkbenchesSummary".Translate()
                : "LillyBillPresets_SelectedWorkbenchesSummary".Translate(preset.workbenchDefNames.Count);
            string targetSummary = workbenchSummary + "   |   " +
                "LillyBillPresets_SelectedRecipesSummary".Translate(preset.recipeDefNames.Count);
            Widgets.Label(new Rect(inner.x, y, inner.width, 24f), targetSummary);
            y += 30f;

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

            if (confirmDelete)
            {
                float confirmY = inner.yMax - 72f;
                Widgets.Label(new Rect(inner.x, confirmY, inner.width, 28f),
                    "LillyBillPresets_ConfirmDelete".Translate(preset.name));
                float confirmWidth = (inner.width - 8f) / 2f;
                if (Widgets.ButtonText(new Rect(inner.x, confirmY + 30f, confirmWidth, 32f),
                    "LillyBillPresets_Delete".Translate()))
                    RemovePreset();
                if (Widgets.ButtonText(new Rect(inner.x + confirmWidth + 8f, confirmY + 30f, confirmWidth, 32f),
                    "LillyBillPresets_Cancel".Translate()))
                {
                    confirmDelete = false;
                    pendingDeletePreset = null;
                }
            }
            else if (Widgets.ButtonText(new Rect(inner.x, inner.yMax - 36f, 150f, 32f),
                "LillyBillPresets_Save".Translate()))
            {
                preset.amount = Mathf.Clamp(preset.amount, 1, SettingsData.MaximumBillAmount);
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

        private void DuplicatePreset()
        {
            BillPreset copy = SettingsData.presets[selectedPresetIndex].Copy();
            SettingsData.presets.Insert(0, copy);
            selectedPresetIndex = 0;
            amountBuffer = copy.amount.ToString();
            confirmDelete = false;
            pendingDeletePreset = null;
        }

        private void RequestRemovePreset()
        {
            if (SettingsData.presets.Count > 1)
            {
                pendingDeletePreset = SettingsData.presets[selectedPresetIndex];
                confirmDelete = true;
            }
        }

        private void RemovePreset()
        {
            if (SettingsData.presets.Count <= 1)
            {
                confirmDelete = false;
                return;
            }

            int deleteIndex = SettingsData.presets.IndexOf(pendingDeletePreset);
            if (deleteIndex < 0)
            {
                confirmDelete = false;
                pendingDeletePreset = null;
                return;
            }

            SettingsData.presets.RemoveAt(deleteIndex);
            selectedPresetIndex = Mathf.Clamp(
                selectedPresetIndex > deleteIndex ? selectedPresetIndex - 1 : selectedPresetIndex,
                0, SettingsData.presets.Count - 1);
            amountBuffer = SettingsData.presets[selectedPresetIndex].amount.ToString();
            confirmDelete = false;
            pendingDeletePreset = null;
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
            if (selectedPresetIndex >= 0 && selectedPresetIndex < SettingsData.presets.Count)
            {
                BillPreset preset = SettingsData.presets[selectedPresetIndex];
                if (int.TryParse(amountBuffer, out int parsed))
                    preset.amount = Mathf.Clamp(parsed, 1, SettingsData.MaximumBillAmount);

                amountBuffer = preset.amount.ToString();
            }

            SettingsData.EnsureValid();
            WriteSettings();
        }
    }
}
