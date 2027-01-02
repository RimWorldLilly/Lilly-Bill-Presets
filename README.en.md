# Lilly-Bill-Presets

A production Bill defaults preset mod for RimWorld 1.7.

## Features

When a new production Bill is added through the standard workbench UI, the matching preset automatically supplies its repeat mode and amount.

- Batch controls below the workbench bill list to apply quantities to all or selected bills and change their repeat mode
- Create, duplicate, rename, delete, enable, and disable presets
- Configure each preset to do a fixed number of times, until a target count, or forever
- Set the repeat count or target count
- Apply to all workbenches or selected workbenches
- Assign recipe-specific targets
- Order presets to determine priority within the same matching category
- Left-side mod navigation for workbench and recipe selectors
- The recipe selector also has a product-category list; mod and category filters can be combined
- Recipe categories are derived from product ThingCategoryDefs, with recipes lacking categorized products shown separately
- Search, multi-selection, and select/clear all for the currently filtered group
- Filter entries by all, selected, or unselected without losing selection state
- Show selected counts for each group and for the current filtered view
- Clearly show preset activation state and workbench target scope
- Store target selections using both mod package ID and Def name to distinguish same-named Defs from different mods
- Convert legacy Def-name-only selections when opening the selector
- Save and restore settings

## Matching priority

1. Recipe-targeted presets are checked first in preset-list order and apply regardless of workbench.
2. If no applicable recipe preset matches, workbench-targeted presets are checked in list order.
3. A workbench preset matches all workbenches or its selected workbench Defs.
4. If a recipe cannot use target-count mode, that preset is skipped and the next candidate is checked.
5. If no preset matches, the vanilla default behavior is preserved.

The first preset in the list wins within the same matching category. Newly created presets are inserted at the top.

## Default preset

A first-run preset is created with:
- Name: Default Production
- Mode: Do until you have
- Target count: 10
- Target: All workbenches

You can edit this preset or create additional overrides.

## Scope

- Applies when a new Bill is created through the standard production UI and added to a workbench.
- Existing Bills are not modified.
- Bills duplicated through copy/paste retain their original settings.
- Vanilla and modded workbench and recipe Defs can be selected.
- Missing targets or unmatched Bills fall back to vanilla behavior.

## Installation and dependency

- RimWorld 1.7
- Harmony (Steam Workshop: [2009463077](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077))

## Development and validation status

The Windows/.NET SDK 10 Release build succeeded in GitHub Actions, and the generated mod DLL was committed to the repository. Actual game loading and in-game behavior tests have not yet been performed.

See [AI_WORK_GUIDE.md](AI_WORK_GUIDE.md) and [plan.md](plan.md) for implementation details and outstanding validation.
