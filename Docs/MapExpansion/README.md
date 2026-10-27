# Philippine urban map update

The original city streets and scenario buildings remain. Two unused flyovers are retired and replaced by connected, ground-level market and barangay streets. Both courses extend through the new districts. Checkpoints are placed every 20 metres along each course, with a shorter final interval where needed.

Common urban situations added:
- School and market pedestrian crossings.
- People crossing near a jeepney loading bay.
- A signed service-road junction with traffic approaching from the right.
- Stop-controlled entry to a main road.
- Left turns that yield to main-road traffic.
- Residential and school speed limits, roadwork warnings and turn-signal checks.

Tutorial teaches these situations using short instructions with controls. Signs and Lights evaluates stop signs, signals, speed limits and indicators. People and Cars evaluates crossings and vehicle priority. Adaptive selects scenario groups for the skills being practised; unrelated assessment groups stay inactive.

## Manual reference and game severity

Reference: Filipino Driver's Manual, Volume 1, second edition, supplied PDF.
- PDF page 23 / printed page 17: light, less grave and grave tiers use 1, 3 and 5 demerit points.
- PDF page 66 / printed page 60: STOP, GIVE WAY and left-turn priority signs.
- PDF page 93 / printed page 87: road markings, crossings, bays and worksite devices.
- PDF page 115 / printed page 109: red, amber and green traffic-light duties.
- PDF page 120 / printed page 114: intersection and pedestrian priority.

The manual does not assign every mistake simulated here to a specific legal category. Therefore the game uses educational risk ratings, not claims about statutory fines or legal classifications:

| Game severity | Examples | Border | Risk points |
| --- | --- | --- | --- |
| Minor | Missing or wrong turn signal | Yellow, 3 flashes | 1 |
| Moderate | Exceeding a posted speed limit | Orange, 3 flashes | 3 |
| Serious | Red light, failure to stop/yield, collision | Red, 3 flashes | 5 |

Risk points explain severity. The restart limit counts separate violations: five violations end an evaluated attempt. Tutorial remains guided practice. Collisions trigger recovery, with the shared collision latch preventing repeat penalties from the same unresolved impact.

The district scenery polish replaces the sparse buildings with 71 reused original city buildings per module and the original road/sidewalk materials. See Docs/DistrictPolish for the current scenery and verification reports. The built game's available source assets were reused; this is an editable recovery, not a restoration of lost original FBX source files.

## Navigation HUD
All four driving modules have a bottom-left, north-up minimap. The white pointer shows player position and heading; cyan chevrons show upcoming road arrows and gold marks the next checkpoint. The map follows the player and switches with Route A/B. Speed is shown at the top centre in km/h. Pause and results hide this HUD. The map uses a baked street texture, so it adds no live camera render pass.

