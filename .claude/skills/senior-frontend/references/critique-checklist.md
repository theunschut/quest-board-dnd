# Visual critique checklist

Work through this with real screenshots in front of you (desktop about 1440 px, phone about 390 px, plus zoomed crops). Not every item applies every time; skip what does not.

## 1. First impression

- Squint (or look at a small thumbnail). What reads first? Is that what should read first?
- In one second, does it read as the intended thing (a wooden cabinet, a card table, a printed page)? If not, which cue is missing?

## 2. Reference fidelity

- List the cues of the real-world reference (see Designer mode). Mark each present, weak or missing.
- What would a real one have that this does not? This is usually the answer to "it looks plain".

## 3. Light and depth

- One light direction everywhere? Highlights on the lit edges, shadows on the far side?
- Do recessed things look recessed and raised things look raised?
- Are shadows tinted and soft, or black and harsh?
- Does anything float when it should rest (missing contact shadow)?

## 4. Hierarchy and focus

- Content should come forward and furniture or chrome should recede. Is the contrast budget spent on the right things?
- Are there competing focal points?

## 5. Colour

- Does the palette feel related (shared hue family or deliberate contrast), or random?
- Dark-on-dark and light-on-light: does anything disappear?
- Text contrast measured, not guessed: at least 4.5:1 for normal text.

## 6. Typography

- Legible at phone width? Smallest text size inside the scene?
- Truncation: do shortened labels still identify the item? Are ellipses placed sensibly?
- Vertical text: consistent direction, readable baseline.

## 7. Rhythm, spacing and alignment

- Consistent gutters and thicknesses? Things that should line up, line up.
- Optical balance: does anything look off-centre even if it is mathematically centred?

## 8. Density and emptiness

- Too sparse in one area and crowded in another?
- Empty states: deliberate and calm, or broken-looking?

## 9. Responsiveness

- Is the phone layout designed, or just squashed? Any horizontal scroll?
- Tap targets at least 24 px (44 px preferred)?

## 10. States

- Hover, `:focus-visible` (visible on every surface, not clipped), active, loading, error, empty.
- Reduced motion honoured?

## 11. Detail crops

- Corners, joins, edges, where two materials meet. Realism usually breaks here first.
- Any 1 px gaps, double borders, misaligned seams, blurry edges from fractional scaling?

## 12. Performance smell

- Count heavy effects per repeated node (multiple shadows, filters, multi-layer gradients). Richness belongs on containers.
- Any animation of properties other than `transform` and `opacity`?

## Writing the review

1. **Top three:** the issues that hurt the overall impression most. For each, give what is wrong, why it matters, and a concrete fix at the level of properties and values.
2. **Smaller items:** a short list.
3. **What works:** one or two lines, so good choices survive the next iteration.
4. **Taste calls:** things that are a matter of preference, presented as choices for the user rather than as defects.
