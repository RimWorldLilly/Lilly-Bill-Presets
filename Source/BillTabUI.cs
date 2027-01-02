using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace Lilly.BillPresets
{
    internal static class BillTabBulkUI
    {
        public const float ToolbarHeight = 28f;
        public const float ToolbarGap = 8f;
        public const float ExtraToolbarHeight = ToolbarHeight + ToolbarGap;
        private const float WindowBottomPadding = 10f;

        private sealed class TabLayoutTrace
        {
            public bool WindowSizeLogged;
            public bool LayoutLogged;
            public string LastLayout;
        }

        private static readonly FieldInfo InstanceSizeField =
            AccessTools.Field(typeof(InspectTabBase), "size");
        private static readonly FieldInfo VanillaWinSizeField =
            AccessTools.Field(typeof(ITab_Bills), "WinSize");
        private static readonly ConditionalWeakTable<ITab_Bills, TabLayoutTrace> LayoutTraces =
            new ConditionalWeakTable<ITab_Bills, TabLayoutTrace>();

        private static bool _missingSizeFieldLogged;
        private static bool _missingWinSizeFieldLogged;
        private static bool _missingCurrentTabLogged;

        public static int GetMaxBillAmount()
        {
            return Math.Max(1, BillPresetsMod.SettingsData?.MaximumBillAmount ?? 999999);
        }

        public static void EnsureExpandedWindow(ITab_Bills tab, string source)
        {
            if (tab == null)
                return;

            if (InstanceSizeField == null)
            {
                if (!_missingSizeFieldLogged)
                {
                    _missingSizeFieldLogged = true;
                    Log.Error("[Lilly-Bill-Presets] UI layout: InspectTabBase.size field was not found. The Bills tab cannot be resized.");
                }
                return;
            }

            if (VanillaWinSizeField == null)
            {
                if (!_missingWinSizeFieldLogged)
                {
                    _missingWinSizeFieldLogged = true;
                    Log.Error("[Lilly-Bill-Presets] UI layout: ITab_Bills.WinSize field was not found. The Bills tab cannot be resized.");
                }
                return;
            }

            Vector2 vanillaSize = (Vector2)VanillaWinSizeField.GetValue(null);
            Vector2 before = (Vector2)InstanceSizeField.GetValue(tab);
            float requiredHeight = vanillaSize.y + ExtraToolbarHeight;
            Vector2 after = before;

            if (after.y < requiredHeight)
            {
                after.y = requiredHeight;
                InstanceSizeField.SetValue(tab, after);
            }

            TabLayoutTrace trace = LayoutTraces.GetValue(tab, _ => new TabLayoutTrace());
            if (!trace.WindowSizeLogged || after.y != before.y)
            {
                Log.Message(
                    "[Lilly-Bill-Presets] UI layout: Bills tab instance resized. " +
                    "source=" + source +
                    ", type=" + tab.GetType().FullName +
                    ", vanilla=" + FormatVector(vanillaSize) +
                    ", before=" + FormatVector(before) +
                    ", after=" + FormatVector(after) +
                    ", requiredHeight=" + requiredHeight.ToString("F1") +
                    ", toolbar=" + ToolbarHeight.ToString("F1") +
                    ", gap=" + ToolbarGap.ToString("F1"));
                trace.WindowSizeLogged = true;
            }
        }

        public static Rect CreateToolbarRect(ITab_Bills tab, Rect listingRect, BillStack stack)
        {
            if (tab == null)
            {
                if (!_missingCurrentTabLogged)
                {
                    _missingCurrentTabLogged = true;
                    Log.Warning("[Lilly-Bill-Presets] UI layout: batch toolbar was called without the active ITab_Bills instance; using the listing rectangle as a fallback.");
                }

                return new Rect(
                    listingRect.x,
                    listingRect.yMax + ToolbarGap,
                    listingRect.width,
                    ToolbarHeight);
            }

            EnsureExpandedWindow(tab, "FillTab");
            Vector2 windowSize = ReadInstanceSize(tab);
            float toolbarY = windowSize.y > 0f
                ? windowSize.y - WindowBottomPadding - ToolbarHeight
                : listingRect.yMax + ToolbarGap;

            Rect toolbarRect = new Rect(
                listingRect.x,
                toolbarY,
                listingRect.width,
                ToolbarHeight);

            bool insideWindow =
                toolbarRect.xMin >= 0f &&
                toolbarRect.yMin >= 0f &&
                toolbarRect.xMax <= windowSize.x + 0.1f &&
                toolbarRect.yMax <= windowSize.y + 0.1f;
            bool hasListGap = toolbarRect.yMin >= listingRect.yMax + ToolbarGap - 0.1f;

            string layout =
                "window=" + FormatVector(windowSize) +
                ", listing=" + FormatRect(listingRect) +
                ", toolbar=" + FormatRect(toolbarRect) +
                ", insideWindow=" + insideWindow +
                ", listGapOK=" + hasListGap +
                ", billCount=" + (stack?.Bills?.Count ?? -1);

            TabLayoutTrace trace = LayoutTraces.GetValue(tab, _ => new TabLayoutTrace());
            if (!trace.LayoutLogged || !string.Equals(trace.LastLayout, layout, StringComparison.Ordinal))
            {
                string message =
                    "[Lilly-Bill-Presets] UI layout: " + layout +
                    ", tabType=" + tab.GetType().FullName;

                if (!insideWindow || !hasListGap)
                    Log.Warning(message);
                else
                    Log.Message(message);

                trace.LayoutLogged = true;
                trace.LastLayout = layout;
            }

            return toolbarRect;
        }

        private static Vector2 ReadInstanceSize(ITab_Bills tab)
        {
            if (tab == null || InstanceSizeField == null)
                return Vector2.zero;

            return (Vector2)InstanceSizeField.GetValue(tab);
        }

        private static string FormatVector(Vector2 value)
        {
            return "(" + value.x.ToString("F1") + ", " + value.y.ToString("F1") + ")";
        }

        private static string FormatRect(Rect value)
        {
            return "(x=" + value.x.ToString("F1") +
                   ", y=" + value.y.ToString("F1") +
                   ", w=" + value.width.ToString("F1") +
                   ", h=" + value.height.ToString("F1") + ")";
        }
    }

    internal static class BillNumericBuffers
    {
        private sealed class BufferState
        {
            public string text = "";
            public int lastValue = int.MinValue;
            public BillRepeatModeDef lastMode;
        }

        private static readonly ConditionalWeakTable<Bill, BufferState> Buffers =
            new ConditionalWeakTable<Bill, BufferState>();

        public static void SyncAndDrawNumeric(
            Rect rect,
            Bill_Production bill,
            ref int value,
            int maxAmount,
            Action onChanged = null)
        {
            BufferState state = Buffers.GetValue(bill, _ => new BufferState());

            if (state.lastMode != bill.repeatMode || state.lastValue != value)
            {
                state.lastMode = bill.repeatMode;
                state.lastValue = value;
                state.text = value.ToString();
            }

            int before = value;
            Widgets.TextFieldNumeric(rect, ref value, ref state.text, 1f, maxAmount);

            if (value < 1)
                value = 1;
            else if (value > maxAmount)
                value = maxAmount;

            state.lastValue = value;

            if (value != before)
            {
                onChanged?.Invoke();
            }
        }
    }

    internal static class BillSelectionState
    {
        public static BillStack ActiveStack { get; private set; }
        public static readonly HashSet<Bill> SelectedBills = new HashSet<Bill>();
        public static readonly Dictionary<Bill, Rect> BillRects = new Dictionary<Bill, Rect>();

        public static bool IsDragging { get; set; }
        public static bool DragSelectValue { get; set; } = true;
        public static int LastFillTabFrame { get; set; } = -100;
        public static bool InsideITabBills { get; set; }
        public static ITab_Bills CurrentBillsTab { get; set; }

        public static int BatchAmount = 10;
        public static string BatchAmountBuffer = "10";

        public static bool IsActive => ActiveStack != null;

        public static bool IsActiveFor(BillStack stack)
        {
            return stack != null && ReferenceEquals(ActiveStack, stack);
        }

        public static void EnterSelection(BillStack stack)
        {
            if (stack == null)
                return;

            ActiveStack = stack;
            SelectedBills.Clear();
            BillRects.Clear();
            IsDragging = false;
            SoundDefOf.Click.PlayOneShotOnCamera();
        }

        public static void ExitSelection()
        {
            ActiveStack = null;
            SelectedBills.Clear();
            BillRects.Clear();
            IsDragging = false;
        }

        public static void PruneInvalidBills(BillStack stack)
        {
            if (stack == null)
            {
                SelectedBills.Clear();
                return;
            }

            SelectedBills.RemoveWhere(b => b == null || b.DeletedOrDereferenced || !stack.Bills.Contains(b));
        }

        public static int ApplyAmountToAll(BillStack stack, int amount)
        {
            if (stack == null)
                return 0;

            return ApplyAmount(stack.Bills, amount);
        }

        public static int ApplyAmountToSelected(BillStack stack, int amount)
        {
            if (stack == null)
                return 0;

            PruneInvalidBills(stack);
            int applied = ApplyAmount(SelectedBills, amount);
            ExitSelection();
            return applied;
        }

        private static int ApplyAmount(IEnumerable<Bill> bills, int amount)
        {
            int max = BillTabBulkUI.GetMaxBillAmount();
            int clamped = Mathf.Clamp(amount, 1, max);
            int count = 0;

            foreach (Bill bill in bills)
            {
                if (!(bill is Bill_Production prod) || prod.DeletedOrDereferenced)
                    continue;

                if (prod.repeatMode == BillRepeatModeDefOf.TargetCount)
                {
                    prod.targetCount = clamped;
                    prod.unpauseWhenYouHave = Math.Min(prod.unpauseWhenYouHave, Math.Max(0, prod.targetCount - 1));
                    count++;
                }
                else if (prod.repeatMode == BillRepeatModeDefOf.RepeatCount)
                {
                    prod.repeatCount = clamped;
                    count++;
                }
            }

            if (count > 0)
            {
                SoundDefOf.Tick_High.PlayOneShotOnCamera();
                Messages.Message(
                    "LillyBillPresets_AppliedQtyMsg".Translate(clamped, count),
                    MessageTypeDefOf.TaskCompletion,
                    historical: false);
            }
            else
            {
                SoundDefOf.ClickReject.PlayOneShotOnCamera();
            }

            return count;
        }

        public static int ApplyRepeatMode(IEnumerable<Bill> bills, BillRepeatModeDef mode)
        {
            if (mode == null || bills == null)
                return 0;

            int max = BillTabBulkUI.GetMaxBillAmount();
            int count = 0;

            foreach (Bill bill in bills)
            {
                if (!(bill is Bill_Production prod) || prod.DeletedOrDereferenced)
                    continue;

                if (mode == BillRepeatModeDefOf.TargetCount)
                {
                    if (prod.recipe?.WorkerCounter == null || !prod.recipe.WorkerCounter.CanCountProducts(prod))
                        continue;

                    prod.repeatMode = BillRepeatModeDefOf.TargetCount;
                    prod.targetCount = Mathf.Clamp(prod.targetCount, 1, max);
                    prod.unpauseWhenYouHave = Math.Min(prod.unpauseWhenYouHave, Math.Max(0, prod.targetCount - 1));
                    count++;
                }
                else if (mode == BillRepeatModeDefOf.RepeatCount)
                {
                    prod.repeatMode = BillRepeatModeDefOf.RepeatCount;
                    prod.repeatCount = Mathf.Clamp(prod.repeatCount, 1, max);
                    count++;
                }
                else if (mode == BillRepeatModeDefOf.Forever)
                {
                    prod.repeatMode = BillRepeatModeDefOf.Forever;
                    count++;
                }
            }

            if (count > 0)
            {
                SoundDefOf.Tick_High.PlayOneShotOnCamera();
                Messages.Message(
                    "LillyBillPresets_AppliedModeMsg".Translate(mode.LabelCap, count),
                    MessageTypeDefOf.TaskCompletion,
                    historical: false);
            }
            else
            {
                SoundDefOf.ClickReject.PlayOneShotOnCamera();
            }

            return count;
        }

        public static void DrawToolbar(Rect barRect, BillStack stack)
        {
            if (stack == null)
                return;

            int maxAmount = BillTabBulkUI.GetMaxBillAmount();
            BatchAmount = Mathf.Clamp(BatchAmount, 1, maxAmount);

            bool selecting = IsActiveFor(stack);
            if (selecting)
                PruneInvalidBills(stack);

            float gap = 4f;
            float x = barRect.x;
            float y = barRect.y;
            float h = barRect.height;

            // 1. Batch amount numeric input box
            float inputW = 64f;
            Rect inputRect = new Rect(x, y, inputW, h);
            Widgets.TextFieldNumeric(inputRect, ref BatchAmount, ref BatchAmountBuffer, 1f, maxAmount);
            BatchAmount = Mathf.Clamp(BatchAmount, 1, maxAmount);
            TooltipHandler.TipRegion(inputRect, "LillyBillPresets_BatchAmountTip".Translate());
            x += inputW + gap;

            // Remaining width split across 3 buttons (+ optional tiny cancel button when selecting)
            float cancelW = selecting ? h : 0f;
            float cancelGap = selecting ? gap : 0f;
            float remainingW = barRect.xMax - x - cancelW - cancelGap;
            float btnW = Mathf.Max(48f, (remainingW - gap * 2f) / 3f);

            // 2. Apply Qty to ALL bills
            Rect allRect = new Rect(x, y, btnW, h);
            if (Widgets.ButtonText(allRect, "LillyBillPresets_ApplyAllQty".Translate()))
            {
                ApplyAmountToAll(stack, BatchAmount);
            }
            TooltipHandler.TipRegion(allRect, "LillyBillPresets_ApplyAllQtyTip".Translate());
            x += btnW + gap;

            // 3. Select / Apply Qty to SELECTED bills
            Rect selRect = new Rect(x, y, btnW, h);
            if (selecting)
            {
                Color prevColor = GUI.color;
                GUI.color = new Color(0.55f, 0.9f, 1f);
                bool applyClicked = Widgets.ButtonText(
                    selRect,
                    "LillyBillPresets_SelectApplyQtyActive".Translate(SelectedBills.Count));
                GUI.color = prevColor;

                if (applyClicked)
                {
                    if (SelectedBills.Count > 0)
                        ApplyAmountToSelected(stack, BatchAmount);
                    else
                        ExitSelection();
                }
            }
            else
            {
                if (Widgets.ButtonText(selRect, "LillyBillPresets_SelectApplyQty".Translate()))
                {
                    EnterSelection(stack);
                }
            }
            TooltipHandler.TipRegion(selRect, "LillyBillPresets_SelectApplyQtyTip".Translate());
            x += btnW + gap;

            if (selecting)
            {
                Rect cancelRect = new Rect(x, y, cancelW, h);
                if (Widgets.ButtonImage(cancelRect, TexButton.CloseXSmall))
                {
                    ExitSelection();
                    SoundDefOf.Click.PlayOneShotOnCamera();
                }
                TooltipHandler.TipRegion(cancelRect, "LillyBillPresets_Cancel".Translate());
                x += cancelW + cancelGap;
            }

            // 4. Change repeat mode (applies to selected bills if selection mode has selections, otherwise all)
            float modeW = Mathf.Max(48f, barRect.xMax - x);
            Rect modeRect = new Rect(x, y, modeW, h);
            if (Widgets.ButtonText(modeRect, "LillyBillPresets_ChangeMode".Translate()))
            {
                bool useSelected = selecting && SelectedBills.Count > 0;
                List<FloatMenuOption> options = new List<FloatMenuOption>
                {
                    new FloatMenuOption(
                        BillRepeatModeDefOf.RepeatCount.LabelCap,
                        () =>
                        {
                            IEnumerable<Bill> targets = useSelected ? (IEnumerable<Bill>)SelectedBills : stack.Bills;
                            ApplyRepeatMode(targets, BillRepeatModeDefOf.RepeatCount);
                        }),
                    new FloatMenuOption(
                        BillRepeatModeDefOf.TargetCount.LabelCap,
                        () =>
                        {
                            IEnumerable<Bill> targets = useSelected ? (IEnumerable<Bill>)SelectedBills : stack.Bills;
                            ApplyRepeatMode(targets, BillRepeatModeDefOf.TargetCount);
                        }),
                    new FloatMenuOption(
                        BillRepeatModeDefOf.Forever.LabelCap,
                        () =>
                        {
                            IEnumerable<Bill> targets = useSelected ? (IEnumerable<Bill>)SelectedBills : stack.Bills;
                            ApplyRepeatMode(targets, BillRepeatModeDefOf.Forever);
                        })
                };

                Find.WindowStack.Add(new FloatMenu(options));
            }
            TooltipHandler.TipRegion(
                modeRect,
                (selecting && SelectedBills.Count > 0)
                    ? "LillyBillPresets_ChangeModeTipSelected".Translate(SelectedBills.Count)
                    : "LillyBillPresets_ChangeModeTipAll".Translate());
        }
    }

    [HarmonyPatch(typeof(ITab_Bills), "FillTab")]
    internal static class ITab_Bills_FillTab_Patch
    {
        private static readonly MethodInfo SelTableGetter = AccessTools.PropertyGetter(typeof(ITab_Bills), "SelTable");

        [HarmonyPrefix]
        private static void Prefix(ITab_Bills __instance)
        {
            BillSelectionState.InsideITabBills = true;
            BillSelectionState.CurrentBillsTab = __instance;
            BillTabBulkUI.EnsureExpandedWindow(__instance, "FillTab");
            BillSelectionState.LastFillTabFrame = Time.frameCount;

            Building_WorkTable table = SelTableGetter?.Invoke(__instance, null) as Building_WorkTable;
            BillStack currentStack = table?.billStack;

            if (BillSelectionState.IsActive && !ReferenceEquals(BillSelectionState.ActiveStack, currentStack))
            {
                BillSelectionState.ExitSelection();
            }

            if (BillSelectionState.IsActiveFor(currentStack))
            {
                Event ev = Event.current;
                if (ev != null)
                {
                    if (ev.type == EventType.MouseUp && ev.button == 0)
                    {
                        BillSelectionState.IsDragging = false;
                    }
                    else if (ev.type == EventType.KeyDown && ev.keyCode == KeyCode.Escape)
                    {
                        BillSelectionState.ExitSelection();
                        SoundDefOf.Click.PlayOneShotOnCamera();
                        ev.Use();
                    }
                    else if (ev.type == EventType.KeyDown &&
                             (ev.keyCode == KeyCode.Return || ev.keyCode == KeyCode.KeypadEnter))
                    {
                        if (BillSelectionState.SelectedBills.Count > 0)
                            BillSelectionState.ApplyAmountToSelected(currentStack, BillSelectionState.BatchAmount);
                        else
                            BillSelectionState.ExitSelection();
                        ev.Use();
                    }
                }
            }
        }

        [HarmonyFinalizer]
        private static void Finalizer()
        {
            BillSelectionState.InsideITabBills = false;
            BillSelectionState.CurrentBillsTab = null;
        }
    }

    // ITab_Bills copies its static WinSize into the InspectTabBase instance
    // during construction. Resize that instance after the constructor instead
    // of only changing the Rect returned by TabRect.
    [HarmonyPatch(typeof(ITab_Bills), MethodType.Constructor)]
    internal static class ITab_Bills_Constructor_Patch
    {
        [HarmonyPostfix]
        private static void Postfix(ITab_Bills __instance)
        {
            BillTabBulkUI.EnsureExpandedWindow(__instance, "constructor");
        }
    }

    [HarmonyPatch(typeof(BillStack), nameof(BillStack.DoListing))]
    internal static class BillStack_DoListing_Patch
    {
        // InspectTabBase_TabRect_Patch expands the outer Bills tab window.
        // Keep the vanilla listing rectangle at its original height and draw the
        // batch toolbar in the additional area below it.
        [HarmonyPostfix]
        private static void Postfix(BillStack __instance, Rect rect)
        {
            if (!BillSelectionState.InsideITabBills)
                return;

            // DoListing has ended its GUI group, so draw in the parent tab's coordinates.
            // Anchor to the bottom of the actual expanded tab instance, not to
            // the unchanged vanilla WinSize-based listing rectangle.
            Rect toolbarRect = BillTabBulkUI.CreateToolbarRect(
                BillSelectionState.CurrentBillsTab,
                rect,
                __instance);

            GameFont prevFont = Text.Font;
            TextAnchor prevAnchor = Text.Anchor;
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleCenter;

            try
            {
                BillSelectionState.DrawToolbar(toolbarRect, __instance);
            }
            finally
            {
                Text.Anchor = prevAnchor;
                Text.Font = prevFont;
            }
        }
    }

    [HarmonyPatch(typeof(Bill), nameof(Bill.DoInterface))]
    internal static class Bill_DoInterface_Patch
    {
        private static readonly Color SelectedFill = new Color(0.25f, 0.78f, 1f, 0.22f);
        private static readonly Color SelectedBorder = new Color(0.45f, 0.9f, 1f, 0.95f);
        private static readonly Color HoverFill = new Color(1f, 1f, 1f, 0.10f);

        [HarmonyPrefix]
        private static void Prefix(Bill __instance)
        {
            if (__instance == null || !BillSelectionState.IsActiveFor(__instance.billStack))
                return;

            Event ev = Event.current;
            if (ev == null)
                return;

            if (ev.type == EventType.MouseDown && ev.button == 1)
            {
                BillSelectionState.ExitSelection();
                SoundDefOf.Click.PlayOneShotOnCamera();
                ev.Use();
                return;
            }

            if (!BillSelectionState.BillRects.TryGetValue(__instance, out Rect savedRect))
                return;

            if (!Mouse.IsOver(savedRect))
                return;

            if (ev.type == EventType.MouseDown && ev.button == 0)
            {
                bool nextState = !BillSelectionState.SelectedBills.Contains(__instance);
                BillSelectionState.IsDragging = true;
                BillSelectionState.DragSelectValue = nextState;

                if (nextState)
                    BillSelectionState.SelectedBills.Add(__instance);
                else
                    BillSelectionState.SelectedBills.Remove(__instance);

                SoundDefOf.Tick_Tiny.PlayOneShotOnCamera();
                ev.Use();
            }
            else if (ev.type == EventType.MouseDrag && ev.button == 0 && BillSelectionState.IsDragging)
            {
                bool changed = BillSelectionState.DragSelectValue
                    ? BillSelectionState.SelectedBills.Add(__instance)
                    : BillSelectionState.SelectedBills.Remove(__instance);

                if (changed)
                    SoundDefOf.Tick_Tiny.PlayOneShotOnCamera();

                ev.Use();
            }
        }

        [HarmonyPostfix]
        private static void Postfix(Bill __instance, Rect __result)
        {
            if (__instance == null || !BillSelectionState.IsActiveFor(__instance.billStack))
                return;

            BillSelectionState.BillRects[__instance] = __result;

            bool isSelected = BillSelectionState.SelectedBills.Contains(__instance);
            if (isSelected)
            {
                Widgets.DrawBoxSolid(__result, SelectedFill);
                Color prevColor = GUI.color;
                GUI.color = SelectedBorder;
                Widgets.DrawBox(__result, 2);
                GUI.color = prevColor;
            }
            else if (Mouse.IsOver(__result))
            {
                Widgets.DrawBoxSolid(__result, HoverFill);
            }
        }
    }

    [HarmonyPatch(typeof(Bill_Production), "DoConfigInterface")]
    internal static class Bill_Production_DoConfigInterface_Patch
    {
        [HarmonyPrefix]
        private static bool Prefix(Bill_Production __instance, Rect baseRect)
        {
            if (__instance == null)
                return true;

            int maxAmount = BillTabBulkUI.GetMaxBillAmount();
            float rowY = 32f;

            // Right-to-left buttons matching vanilla order: Details..., RepeatMode, +, -
            WidgetRow widgetRow = new WidgetRow(baseRect.xMax, rowY, UIDirection.LeftThenUp, 99999f, 4f);

            if (widgetRow.ButtonText("Details".Translate() + "..."))
            {
                MethodInfo getDialog = AccessTools.Method(typeof(Bill_Production), "GetBillDialog");
                if (getDialog?.Invoke(__instance, null) is Window dialog)
                {
                    Find.WindowStack.Add(dialog);
                }
            }

            if (widgetRow.ButtonText(__instance.repeatMode.LabelCap.Resolve().PadRight(20)))
            {
                BillRepeatModeUtility.MakeConfigFloatMenu(__instance);
            }

            if (widgetRow.ButtonIcon(TexButton.Plus))
            {
                if (__instance.repeatMode == BillRepeatModeDefOf.Forever)
                {
                    __instance.repeatMode = BillRepeatModeDefOf.RepeatCount;
                    __instance.repeatCount = 1;
                }
                else if (__instance.repeatMode == BillRepeatModeDefOf.TargetCount)
                {
                    int delta = __instance.recipe.targetCountAdjustment * GenUI.CurrentAdjustmentMultiplier();
                    __instance.targetCount = Math.Min(maxAmount, __instance.targetCount + delta);
                    __instance.unpauseWhenYouHave = Math.Min(maxAmount, __instance.unpauseWhenYouHave + delta);
                }
                else if (__instance.repeatMode == BillRepeatModeDefOf.RepeatCount)
                {
                    int delta = GenUI.CurrentAdjustmentMultiplier();
                    __instance.repeatCount = Math.Min(maxAmount, __instance.repeatCount + delta);
                }

                SoundDefOf.DragSlider.PlayOneShotOnCamera();
                if (TutorSystem.TutorialMode && __instance.repeatMode == BillRepeatModeDefOf.RepeatCount)
                {
                    TutorSystem.Notify_Event(__instance.recipe.defName + "-RepeatCountSetTo-" + __instance.repeatCount);
                }
            }

            if (widgetRow.ButtonIcon(TexButton.Minus))
            {
                if (__instance.repeatMode == BillRepeatModeDefOf.Forever)
                {
                    __instance.repeatMode = BillRepeatModeDefOf.RepeatCount;
                    __instance.repeatCount = 1;
                }
                else if (__instance.repeatMode == BillRepeatModeDefOf.TargetCount)
                {
                    int delta = __instance.recipe.targetCountAdjustment * GenUI.CurrentAdjustmentMultiplier();
                    __instance.targetCount = Mathf.Max(1, __instance.targetCount - delta);
                    __instance.unpauseWhenYouHave = Mathf.Max(0, __instance.unpauseWhenYouHave - delta);
                }
                else if (__instance.repeatMode == BillRepeatModeDefOf.RepeatCount)
                {
                    int delta = GenUI.CurrentAdjustmentMultiplier();
                    __instance.repeatCount = Mathf.Max(1, __instance.repeatCount - delta);
                }

                SoundDefOf.DragSlider.PlayOneShotOnCamera();
                if (TutorSystem.TutorialMode && __instance.repeatMode == BillRepeatModeDefOf.RepeatCount)
                {
                    TutorSystem.Notify_Event(__instance.recipe.defName + "-RepeatCountSetTo-" + __instance.repeatCount);
                }
            }

            // Directly to the left of the '-' button: numeric input replacing the target count label.
            float minusLeft = widgetRow.FinalX;
            float minX = 28f;
            float availableW = minusLeft - minX - 4f;
            float inputW = Mathf.Clamp(availableW, 48f, 92f);
            Rect inputRect = new Rect(Mathf.Max(minX, minusLeft - inputW), rowY, inputW, 24f);

            // Vanilla RepeatInfoText for TargetCount is "current/target". The
            // numeric input now shows the editable target value, so keep only
            // the current count in the original label position (28, 32).
            Rect labelRect = new Rect(28f, rowY, 100f, 30f);

            if (__instance.repeatMode == BillRepeatModeDefOf.TargetCount)
            {
                int haveCount = __instance.recipe?.WorkerCounter?.CountProducts(__instance) ?? 0;

                GameFont prevFont = Text.Font;
                TextAnchor prevAnchor = Text.Anchor;
                Color prevColor = GUI.color;
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = new Color(1f, 1f, 1f, 0.65f);
                Widgets.Label(labelRect, haveCount.ToString());
                GUI.color = prevColor;
                Text.Anchor = prevAnchor;
                Text.Font = prevFont;

                BillNumericBuffers.SyncAndDrawNumeric(
                    inputRect,
                    __instance,
                    ref __instance.targetCount,
                    maxAmount,
                    () =>
                    {
                        __instance.unpauseWhenYouHave = Math.Min(
                            __instance.unpauseWhenYouHave,
                            Math.Max(0, __instance.targetCount - 1));
                    });

                TooltipHandler.TipRegion(
                    inputRect,
                    "LillyBillPresets_CurrentHaveCountTip".Translate(haveCount, __instance.targetCount));
            }
            else if (__instance.repeatMode == BillRepeatModeDefOf.RepeatCount)
            {
                BillNumericBuffers.SyncAndDrawNumeric(
                    inputRect,
                    __instance,
                    ref __instance.repeatCount,
                    maxAmount);
            }
            else
            {
                GameFont prevFont = Text.Font;
                TextAnchor prevAnchor = Text.Anchor;
                Color prevColor = GUI.color;
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.MiddleRight;
                GUI.color = new Color(1f, 1f, 1f, 0.65f);
                Widgets.Label(inputRect, "Forever".Translate());
                GUI.color = prevColor;
                Text.Anchor = prevAnchor;
                Text.Font = prevFont;
            }

            return false;
        }
    }

    [HarmonyPatch(typeof(UIRoot_Play), nameof(UIRoot_Play.UIRootOnGUI))]
    internal static class UIRoot_Play_UIRootOnGUI_Patch
    {
        [HarmonyPostfix]
        private static void Postfix()
        {
            if (!BillSelectionState.IsActive)
                return;

            // Automatically exit selection mode if the Bills tab is no longer open.
            if (Time.frameCount - BillSelectionState.LastFillTabFrame > 2)
            {
                BillSelectionState.ExitSelection();
                return;
            }

            if (Event.current == null || Event.current.type != EventType.Repaint)
                return;

            string line1 = "LillyBillPresets_SelectModeTip".Translate();
            string line2 = "LillyBillPresets_SelectModeCount".Translate(BillSelectionState.SelectedBills.Count);
            string line3 = "LillyBillPresets_SelectModeCancel".Translate();
            string text = line1 + "\n" + line2 + "\n" + line3;

            GameFont prevFont = Text.Font;
            TextAnchor prevAnchor = Text.Anchor;
            Color prevColor = GUI.color;

            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.UpperLeft;

            Vector2 textSize = Text.CalcSize(text);
            float padX = 8f;
            float padY = 6f;
            float boxW = textSize.x + padX * 2f;
            float boxH = textSize.y + padY * 2f;

            Vector2 mouse = UI.MousePositionOnUIInverted;
            float x = mouse.x + 18f;
            float y = mouse.y + 18f;

            if (x + boxW > UI.screenWidth - 4f)
                x = mouse.x - boxW - 10f;
            if (y + boxH > UI.screenHeight - 4f)
                y = mouse.y - boxH - 10f;

            Rect boxRect = new Rect(x, y, boxW, boxH);
            GUI.color = new Color(0.08f, 0.12f, 0.16f, 0.92f);
            GUI.DrawTexture(boxRect, BaseContent.WhiteTex);
            GUI.color = new Color(0.45f, 0.9f, 1f, 0.95f);
            Widgets.DrawBox(boxRect, 1);
            GUI.color = Color.white;

            Rect textRect = new Rect(x + padX, y + padY, textSize.x + 4f, textSize.y + 4f);
            Widgets.Label(textRect, text);

            GUI.color = prevColor;
            Text.Anchor = prevAnchor;
            Text.Font = prevFont;
        }
    }
}
