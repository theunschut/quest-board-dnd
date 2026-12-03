# Materials, light and depth in CSS

Recipes for making flat UI read as physical objects using only CSS (gradients, shadows, borders, custom properties). Everything here works under a strict CSP and without bitmap textures. Tune the numbers; the structure is the point.

## Contents

1. The lighting model
2. Shadow anatomy
3. Choosing a viewpoint
4. Boards with thickness (shelves, dividers, frames)
5. Wood grain without textures
6. Recesses (cubbies, drawers, insets)
7. Furniture anatomy cues
8. Card, paper and printed boxes
9. Other materials (felt, metal)
10. Real-world proportions
11. Pitfalls

## 1. The lighting model

Pick one light and obey it everywhere. Consistency matters more than any single effect; mixed light directions are the fastest way to make something look fake.

- Default: soft light from above and slightly left.
- Surfaces facing the light (top edges, left edges) get a lighter edge or highlight. Surfaces facing away get darker.
- Shadows fall down and slightly right, away from the light.
- Things further back (back panels, recesses) are darker and less saturated than things in front.
- Use tinted darks for shadows (the base colour pushed darker, or a dark brown for wood scenes) rather than pure black, which looks dirty on warm materials.

## 2. Shadow anatomy

A believable shadow is usually two shadows: a tight, dark **contact** shadow where the object touches the surface, and a wide, faint **ambient** shadow.

```css
.object {
  box-shadow:
    0 1px 1px rgb(25 12 4 / 0.45),
    0 8px 18px -6px rgb(25 12 4 / 0.40);
}
```

- Negative spread on the ambient shadow keeps it from bleeding sideways.
- Raised objects: larger offset and blur. Resting objects: mostly contact shadow.
- Recessed areas use `inset` shadows from the side the occluder is on (a shelf above casts an inset shadow from the top).
- Express sizes in the scene's unit (for example `calc(6 * var(--u))` when `--u` is pixels per millimetre) so shadows scale with the object.

## 3. Choosing a viewpoint

Decide where the viewer stands, then draw only what they could see.

- **Straight on, at eye level** (orthographic front view): no top surfaces are visible. Depth comes from shading, edge highlights and cast shadows only. Simplest and very clean.
- **Slightly above**: every horizontal board shows a thin, lighter top face, and every box shows a sliver of its top. This is a big realism win, but it must be consistent across every shelf and box, which costs more markup or pseudo-elements.
- **Slight perspective** (`perspective` plus a small `rotateY`): dramatic, but expensive on many nodes and hard to keep consistent. Reserve it for one active element, such as a box being pulled out.

## 4. Boards with thickness

Front edges are what make a board read as a board rather than a stripe. The front face of a shelf or divider, seen straight on:

```css
.board {
  background-color: var(--board-tone);
  background-image:
    linear-gradient(to bottom,
      rgb(255 245 230 / 0.16) 0 1px,
      rgb(255 245 230 / 0.06) 1px 18%,
      transparent 45%,
      rgb(20 10 4 / 0.22) 100%);
  box-shadow: inset 0 -1px 0 rgb(20 10 4 / 0.35);
}
```

- A 1 px light line at the top edge is the arris catching the light.
- A darker bottom line separates the board from the recess below.
- A soft bevel: `border-radius` of about 1 px plus the highlight. Larger radii read as plastic.
- Where a divider meets a shelf, a 1 px darker seam sells the construction. Pick butt joints or mitred corners for the outer frame and use the same everywhere.
- Side panels and the top are usually thicker than inner shelves. Equal thickness everywhere reads as a moulded plastic grid.

## 5. Wood grain without textures

Real grain is irregular lines that follow the length of the board, with slow tone variation along it and occasional arches (flat-sawn figure). Fake it with layered gradients whose periods do not divide evenly into each other, so the pattern does not visibly repeat.

Horizontal board (grain runs left to right, so the stripes stack top to bottom):

```css
.board--h {
  --grain: rgb(40 20 8 / 0.07);
  --grain-light: rgb(255 240 220 / 0.04);
  background-color: var(--board-tone);
  background-image:
    repeating-linear-gradient(to bottom, var(--grain) 0 1px, transparent 1px 7px),
    repeating-linear-gradient(to bottom, var(--grain) 0 1px, transparent 1px 11px),
    repeating-linear-gradient(to bottom, var(--grain-light) 0 2px, transparent 2px 17px),
    repeating-radial-gradient(ellipse 420% 70% at var(--figure-x, 30%) 160%,
      transparent 0 9px, rgb(40 20 8 / 0.05) 9px 10px),
    linear-gradient(to right,
      rgb(0 0 0 / 0.07), transparent 30%,
      rgb(255 255 255 / 0.04) 55%, rgb(0 0 0 / 0.06));
  background-position: 0 var(--grain-y, 0), 0 0, 0 0, 0 0, 0 0;
}
```

- The three repeating linear layers (7, 11 and 17 px periods) create irregular fine grain.
- The very flat repeating radial layer draws long arches, like flat-sawn figure. Move `--figure-x` per board so the arches do not line up.
- The final linear layer is the slow tone sweep along the board.
- Vertical boards (dividers, side panels) use the same recipe rotated: `to right` stripes and an ellipse that is tall rather than wide.
- **Per-board variation:** give each board its own `--board-tone`, `--figure-x` and `--grain-y` from a stable hash. Tone variation of about ±3 to 6 percent lightness is enough. With relative colour syntax: `oklch(from var(--wood) calc(l + var(--tone-shift)) c h)`; or `color-mix(in oklch, var(--wood), black var(--shade))`.
- Scale grain with the scene. If everything else is in millimetres, express periods with the unit too, or the grain will be coarse on phones and too fine on large screens.
- Keep it subtle. Grain you notice from across the room reads as fake. Check at 100 percent and at phone size.
- End grain (the cut end of a board, if the viewpoint shows it) is darker and has no long lines.
- These layers belong on the few large boards, not on hundreds of small items.

## 6. Recesses

A cubby or drawer opening is a box seen from the front: darker back, shadow from the shelf above, darker side walls near the edges, and a lit front lip at the bottom.

```css
.cubby {
  background-color: var(--back-panel);
  background-image:
    linear-gradient(to bottom, rgb(10 5 2 / 0.55), transparent 24%),
    linear-gradient(to right,
      rgb(10 5 2 / 0.30), transparent 7%,
      transparent 93%, rgb(10 5 2 / 0.30));
  box-shadow: inset 0 -1px 0 rgb(255 230 200 / 0.18);
}
```

- The top gradient is the shadow cast by the shelf above, and the most important cue.
- The side gradients suggest the inner walls of the cubby.
- The inset bottom line is light catching the front of the shelf below.
- Back panel planks: faint vertical seams every 100 to 150 mm, for example `repeating-linear-gradient(to right, transparent 0 calc(120 * var(--u)), rgb(0 0 0 / 0.25) calc(120 * var(--u)) calc(121 * var(--u)))`. The back is usually a different, often warmer and darker, tone than the frame.
- Objects inside the recess should be slightly darker near the top (the same occlusion), which a shared overlay pseudo-element on the cubby can provide cheaply.

## 7. Furniture anatomy cues

A frame of boards looks like a grid. These cues make it look like a piece of furniture:

- **Plinth or kick:** a band at the bottom, set back from the front, darker (it is in shadow) with a shadow under the bottom shelf. Or feet with gaps between them.
- **Top:** a thicker top board that overhangs the sides slightly and casts a small shadow onto the side panels.
- **Side panels:** thicker than inner shelves, running full height.
- **Floor contact:** a wide, soft shadow under the whole piece where it meets the floor, plus a tight dark line at the contact point.
- **Hardware and imperfection** (optional, use sparingly): a hinge, a label holder, slightly uneven wear on the front edge of the most-used shelf.
- **Wall and floor context** (optional): a hint of wall behind and floor below separates the furniture from a flat page background.

## 8. Card, paper and printed boxes

- Corner radius of 1 to 2 px. Card is not sharp, but it is not rounded either.
- 1 px light inset on the top and left edges, a slightly darker right edge, and a contact shadow underneath.
- Matte print: no highlight band. Gloss: one soft diagonal band, for example `linear-gradient(105deg, transparent 40%, rgb(255 255 255 / 0.10) 48%, transparent 56%)`. A single gradient per box is cheap, but the effect gets tiresome if every box has it.
- Spines: thin horizontal rules near the top and bottom, the title along the length, and the publisher-style band in a contrasting tone.
- Boxes standing side by side should not be identical heights. Real collections vary.
- Dark boxes on a dark back panel disappear. The light edge and contact shadow are what keep them visible.

## 9. Other materials

- **Felt or baize:** fine noise is hard without textures. Use a very low-contrast repeating radial or conic pattern at a 2 to 3 px period, plus soft vignetting at the edges.
- **Brushed metal:** fine `repeating-linear-gradient` stripes along one axis at 1 to 2 percent alpha, plus a broad highlight band. **Polished metal:** high-contrast gradient bands. Both need a crisp 1 px highlight edge.
- **Glass:** a slightly lighter, slightly blue surface with a diagonal highlight; avoid `backdrop-filter` on many nodes.

## 10. Real-world proportions

Approximate, for keeping proportions believable when the scene uses millimetres:

| Part | Typical size |
|------|--------------|
| Inner shelf or divider board | 16 to 25 mm thick |
| Side panel, top board | 18 to 30 mm thick |
| Top overhang past the sides | 10 to 20 mm |
| Plinth or kick height | 60 to 100 mm |
| Back panel plank width | 90 to 150 mm |
| Board game box (large) | about 300 x 300 x 70 mm |
| Board game box (small card game) | about 90 x 130 x 30 mm |

## 11. Pitfalls

- Everything at the same contrast: no focal point, looks flat. Let the frame recede and the content come forward.
- Too much grain or too many knots: noisy and fake. If you notice it immediately, halve the alpha.
- Pure black shadows on warm materials: dirty. Tint them.
- Gradient banding on large areas: lower the contrast, add stops, or let a fine grain layer dither it.
- Heavy backgrounds or multiple shadows on hundreds of nodes: slow scrolling on phones. Move richness to the containers.
- Effects that only look right at one size: check desktop, phone and a zoomed crop.
- Blank areas in headless full-page screenshots: `content-visibility: auto` skips painting off-screen elements, and a full-page capture does not scroll them into view. Grow the viewport to the document height before capturing (the bundled `shoot.mjs` does), or a review misses whole sections.
- Shadows or overhangs cut off with a hard edge: `content-visibility: auto`, `contain: paint` and `overflow: hidden` all clip painting at the element's box. Keep a margin inside the contained element for the shadow, overhang or legs, or paint them on an inner element.
- Light or shade overlays that fall across text: re-measure label contrast with the overlay applied, and cap the overlay strength where labels can sit.
