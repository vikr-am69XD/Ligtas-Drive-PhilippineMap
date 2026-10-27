# District scenery polish

The four driving scenes now use tightly packed rows of the original city building meshes and their original materials. The sparse plain building blocks and temporary trees/walls have been hidden. The new streets use the original asphalt and concrete materials, with UV scale sampled from the original road and sidewalk meshes. Lane paint at junction mouths has been cleaned up.

The layout preserves:
- Both route control-point arrays and every checkpoint position.
- All assessment settings, trigger objects and activation states.
- Pedestrian and priority-vehicle start/end positions.
- Adaptive scenario pools and skill coverage.
- The player's car, cameras, mirrors, controls and navigation HUD.

Building placement leaves clear sidewalks and crossing/vehicle paths. Buildings reuse the existing model geometry, textures and materials. The minimap texture is regenerated for the populated streets.

Evidence: `polish-report.txt`, `gameplay-test.txt`, `navigation-test.txt`, and `Previews/`.

The saved scenes from before this update are retained under `BeforePolishScenes/` for recovery. The older full-project backup also remains separate.
