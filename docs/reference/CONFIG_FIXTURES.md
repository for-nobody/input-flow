# Configuration golden fixtures

> Document type: reference
>
> Fixture directory: `fixtures/config/`

The UTF-8 JSON files under `fixtures/config/` are the cross-language contract
for Rust and the C# settings DTOs.

- `fixtures/config/v1-valid.json` freezes the legacy string-key representation. Rust must keep
  loading it and migrate it in memory without changing the rule meaning.
- `fixtures/config/v2-valid.json` freezes the explicit logical/physical key representation.
  Rust and C# migrate it to v4 without losing the match mode, scan code, or
  extended bit; existing rules become enabled.
- `fixtures/config/v3-valid.json` freezes persistent per-rule `enabled`. Rust and C# migrate it
  to v4 without changing rule order, identity, action, or enablement.
- `fixtures/config/v4-valid.json` freezes the public preview write contract. It adds keyboard-activated
  mouse-direction rules with direction, screen-pixel distance, monotonic time
  window, and off-axis tolerance. Rust and C# round-trip the same shape.
- `fixtures/config/v8-panel-diagonal.json` exercises the experimental panel write contract,
  with stable IDs and a diagonal between two keyboard actions.
- Schema v9 adds the required `input_rules_enabled` flag. Migration defaults it to
  true. The master switch leaves per-rule enablement and touchpad mode bindings intact.
- `fixtures/config/panel-geometry.json` is shared by the Rust and C# geometry tests and
  covers a concave outline, shared gaps and unassigned background.
- `fixtures/config/v2-phase-b-manual-acceptance.json` is a deliberately narrow live-input
  acceptance configuration. A physical `Oem1` or logical `CapsLock` starts a
  candidate, `F9` completes it, and a successful match emits `C`. Releasing the
  first key without `F9` exercises lossless scan-code replay; `F12` remains the
  emergency bypass key.

Unknown fields, unknown logical names, physical scan code zero, a physical
emergency key, mixed key shapes, missing v3/v4 enablement, invalid direction
fields or ranges, and unsupported schema versions are
invalid rather than silently coerced.
