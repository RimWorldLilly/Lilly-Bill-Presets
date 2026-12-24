# Lilly-Bill-Presets

A preset manager for default production Bill settings in RimWorld 1.7.

## Purpose

Adding a new production Bill at a workbench normally requires the player to configure its repeat mode and target amount. This mod aims to let players define presets in advance and automatically apply the matching preset when a new Bill is created.

## Planned features

- Create and manage multiple production-setting presets.
- Configure a repeat mode for each preset:
  - Do a specific number of times.
  - Do until you have a target amount.
  - Do forever.
- Configure the default target amount.
- Assign workbenches and recipes to each preset.
- Search and multi-select loaded workbenches and recipes.
- Group entries by mod, with per-mod select and deselect actions.
- Duplicate, rename, delete, enable, disable, and reorder presets.

## Preset priority

1. Recipe-specific presets take priority over workbench-targeted presets.
2. A recipe-specific preset applies to its selected recipe regardless of the workbench.
3. If no recipe-specific preset matches, workbench-targeted presets are checked.
4. If multiple presets match within the same priority type, the preset higher in the preset list wins.
5. If no preset matches, the game's default behavior is preserved.

The detailed matching rule when both workbenches and recipes are assigned to one preset, and the exact in-game evaluation point, remain subject to technical investigation. The confirmed priority is that recipe-specific presets outrank workbench-targeted presets.

## Scope and existing Bills

- Defaults are applied only when a new production Bill is added.
- Existing Bills are not modified.
- Changing a preset does not retroactively modify existing Bills.
- The design aims to support vanilla and modded workbenches and recipes.
- If a target Def cannot be resolved or no preset matches, the game default is preserved.

## Development status

This repository is currently in the planning and documentation stage. The Harmony patch target, Bill creation path, RimWorld 1.7 API signatures, and persistence design have not yet been investigated and verified. No in-game implementation or testing is claimed as complete.

See [plan.md](plan.md) for requirements, open technical questions, and the test plan.
