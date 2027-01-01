# RELAY–07 · Game integration

## Import

- `relay-07.glb`: digital hero prop, 26,238 triangles, meter units, Y up, front along +Z. Footprint: 1.000 × 1.000 m. Height: 1.989 m. The origin is centered at floor level. GLB includes its textures and both clips.
- `active-hum.wav`: seamless 16-second mono PCM loop (48 kHz, 16-bit). Import as a positional sound if the relay lives in a 3D level. Audio is separate from the GLB by design.
- For a simple gameplay collider, use a box about 1.00 m wide × 1.00 m deep × 1.99 m high, with its center 0.995 m above the prop origin. Adjust to your gameplay needs; no collision mesh is embedded.

## Drive the states together

| Game state | GLB clip | Audio |
| --- | --- | --- |
| Active | Switch to `Activate` and loop it (~6 s). The single bezel reads **Active** while the status lights chase and flash. | Start or resume one looping instance of `active-hum.wav`. |
| Disabled (default) | Switch to `Disabled` (1 s) and hold it. The bezel reads **Disabled**, active lights are off, and a small standby indicator is steady. | Stop or quickly fade out the hum. |

Use a **hard cut** between the clips. The screen and indicators use ordinary node-scale animation so the clips can switch between visibility states without animated materials. Keep node animation and the hidden-at-rest nodes enabled on import; crossfading can briefly show both screen faces. Emissive materials supply the bright surfaces; optional bloom or a nearby light in your scene can add a halo or light spill.

For the audio loop, use the entire WAV, disable play-on-awake, and avoid stacking a new voice on repeated Activate events. If re-encoding, verify that the engine does not add silence at the loop seam. Model, clip data, and WAV were verified independently; target-engine import has not been tested.
