# EmberWick environment art pipeline: shared map (single source)

Every environment skill points here instead of repeating ownership, file locations or the order of work.
Biome-agnostic: Çürükorman (forest) is the first biome; Batık Mahzenler, Kül Derinlikleri reuse the same pipeline with their own catalog sheets, art-rules section and layouts folder.

## Skills and ownership
| Skill | Role | Owns (writes) | Never does |
|---|---|---|---|
| `emberwick-art-director` | Coordinator: plans, delegates, reviews, signs off | the plan, review notes, final sign-off in the QA report | does not place tiles itself or change thresholds to make work pass |
| `ew-art-direction` | Rules gate: style, palette, light language, sorting targets | `Data/Environment/Catalog/art-rules.json`, its references | layouts, tiles |
| `ew-pixel-art-artist` | Pixel craft: asset acceptance, sheet reading, tile connectivity, palette/density coherence, variation, pixel QA | review notes, `Docs/ASSET_REQUESTS.md` entries, PixelLab prompts | Unity setup, room layouts |
| `ew-tileset-analysis` | Tool: evidence + catalog entries | `Data/Environment/Catalog/<sheet>.catalog.json`, `Docs/Environment/Catalog/evidence/` | guessing roles |
| `ew-tile-relations` | Tool: adjacency + coverage + constraints | `tile-relations.json`, `Docs/Environment/Catalog/RELATIONS.md`, `CONSTRAINTS.md` | inventing missing pieces |
| `ew-room-design` | Gameplay skeleton (room brief) | brief → layout `zones`, `markers`, `doors` | art |
| `ew-env-storytelling` | Story, hero object, clusters | layout `story`, prop groups | placement details |
| `ew-env-composition` | Layered layout | `Data/Environment/Layouts/<Biome>/<Room>.layout.json`, previews | Unity objects |
| `ew-unity-technical-artist` | Unity implementation + technical validation | importers, RuleTiles, builders/LayoutImporter, prefabs, sorting, colliders, camera, perf | art decisions |
| `ew-visual-qa` | Measurement + checklist | `Docs/QA/visual-qa-report.*`, `Docs/QA/RoomBaselines/` | fixing rooms |

## Order of work (new room or biome)
```mermaid
flowchart LR
  A[art-director: plan] --> B[pixel-art-artist + tileset-analysis: assets & catalog]
  B --> C[tile-relations: constraints]
  C --> D[room-design: brief]
  D --> E[env-storytelling: story]
  E --> F[env-composition: layout + preview]
  F --> G[unity-technical-artist: build in Unity]
  G --> H[visual-qa: score + baselines]
  H --> I{art-director review}
  I -- rework --> F
  I -- approved --> J[done]
```

## Data and contracts (paths from repo root; Unity project = `2D Top Down RPG/`)
| What | Path |
|---|---|
| Binding art direction (human) | `Docs/ART_DIRECTION.md` |
| Audit + roadmap | `Docs/ENVIRONMENT_AUDIT.md` |
| Machine rules | `2D Top Down RPG/Assets/_Project/Data/Environment/Catalog/art-rules.json` (C#: `Scripts/Editor/Environment/VisualQa/QaContracts.cs` → `ArtRules`) |
| Tile catalog | `.../Data/Environment/Catalog/*.catalog.json` (schema: `.claude/skills/ew-tileset-analysis/references/catalog-schema.md`) |
| Tile constraints C1–C11 | `Docs/Environment/Catalog/CONSTRAINTS.md` |
| Layout format | `.claude/skills/ew-env-composition/references/layout-format.md` |
| Layouts | `.../Data/Environment/Layouts/<Biome>/<Room>.layout.json` |
| Asset gaps / PixelLab queue | `Docs/ASSET_REQUESTS.md` |
| QA report + baselines | `Docs/QA/` |

## Light budget (one rule, used by composition, Unity and QA)
`art-rules.json` `lighting.pointLightsMin..Max` counts EVERY point light in the finished room, including the lights that come with exit architecture (gate/pier torches) and torch props. Layouts list only focal/accent/ambient lights; exit lights are counted from the exit count (1 per exit after Faz 5; the old builder adds 2–3 per exit, which is why current rooms fail `lighting.point_count`).

## Gates
1. Asset gate (pixel-art-artist + art-direction): style screen passed, catalog verified.
2. Layout gate (composition): `render_layout.py --validate` 0 errors.
3. Room gate (visual-qa): no Fail, score ≥ 80, checklist walked with screenshots.
4. Sign-off (art-director): the review in `emberwick-art-director/SKILL.md`.
