# Design QA

## Comparison Target

- Source visual truth: `/Users/ts/.codex/generated_images/019f34ad-be71-7352-9720-80a97eb0be5c/exec-f42c0b74-1225-4586-8da0-3de2f6b12144.png`
- Implementation: `/Users/ts/Othre/yukaze-ranch-webgame/Screenshots/windlit-mobile-final-drag.png`
- Full-view comparison: `/Users/ts/Othre/yukaze-ranch-webgame/Screenshots/windlit-reference-comparison-final.png`
- Additional states: `Screenshots/windlit-mobile-final-initial.png`, `Screenshots/windlit-mobile-final-progress.png`, `Screenshots/windlit-mobile-final-result.png`, `Screenshots/windlit-mobile-final-replay.png`, and `Screenshots/windlit-desktop-final.png`
- Viewport: `390 x 844` for mobile; `1280 x 720` for the desktop responsive check
- State: active play with one lantern lit and a visible drawn wind path

## Full-View Evidence

The side-by-side comparison confirms the same primary hierarchy: sunset mountain basin, house at upper right, water and bridge through the left/center route, sheep between player and home, illuminated wind feedback, compact status HUD, and two thumb controls. The Unity implementation is intentionally flatter and less densely dressed than the concept painting, but the playable spatial story and visual route are preserved.

Focused crops were not needed. The original 390 x 844 captures were inspected at 1:1 for the top HUD, river/bridge/house region, wind path and sheep silhouettes, bottom controls, and result/replay state; all primary text and controls are readable without overlap or clipping.

## Findings

- No actionable P0, P1, or P2 findings remain.
- [P3] The reference has denser distant village lights and foliage. The real-time mobile scene keeps lower prop density for WebGL clarity and performance.
- [P3] The thumb controls are more utilitarian than the ornamental reference controls, but remain stable, legible, and reachable at 390 x 844.
- [P3] Unity reports unused unsupported URP shader variants during WebGL startup. Browser page errors are zero and the active render path, post-process grade, input, and game loop are unaffected.

## Required Fidelity Surfaces

- Fonts and typography: Kosugi Maru and the display face retain the compact Japanese game hierarchy; no clipping or negative letter spacing is present.
- Spacing and layout rhythm: HUD, timer, score, message strip, and thumb controls remain separated at 390 x 844 and 1280 x 720.
- Colors and visual tokens: warm dusk sky, cool creek, dark green terraces, red roof, gold scoring, and mint wind feedback match the selected direction.
- Image and asset fidelity: the scene uses Blender-authored FBX geometry and Unity materials rather than placeholder or code-drawn scenery.
- Copy and content: objectives, progress, score, combo, result rank, and replay text match the implemented game loop.

## Comparison History

1. Earlier P1: the creek and banks were absent in Unity because the Blender ribbon faces pointed away from the camera. Fix: reversed the mesh winding, made the water material opaque and brighter, then re-exported the FBX. Post-fix evidence: `Screenshots/windlit-mobile-final-initial.png` and `Screenshots/windlit-desktop-final.png`.
2. Earlier P2: the portrait camera framed the player and house too tightly, hiding the route, windmill, bridge, and terraces. Fix: increased portrait distance, height, and field of view, then strengthened objective-aware camera focus. Post-fix evidence: `Screenshots/windlit-reference-comparison-final.png`.
3. Earlier P2: an empty WebGL warning block and gameplay HUD remained visible over the result state. Fix: hid the warning block until populated and made the result screen own the full gameplay UI state. Post-fix evidence: `Screenshots/windlit-mobile-final-result.png`.

## Primary Interactions Tested

- Drag to draw a wind path and ignite a lantern.
- Tap the wind control repeatedly to connect all six lanterns.
- Guide all six sheep through the herd gate.
- Reach the S-rank result state.
- Tap replay and verify timer, score, lanterns, sheep, and wind state reset.
- Browser page errors checked: none.

## Implementation Checklist

- [x] Mobile and desktop responsive framing
- [x] Complete lantern and herding loop
- [x] Result and replay states
- [x] Source/implementation side-by-side comparison
- [x] Unity MCP validation and WebGL build

## Follow-up Polish

- Optional future pass: add distant village window lights and a dedicated illustrated wind-button sprite without changing the current gameplay layout.

final result: passed
