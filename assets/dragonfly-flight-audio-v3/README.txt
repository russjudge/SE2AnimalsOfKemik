ALIEN DRAGONFLY — FLIGHT AUDIO V3: THIN ATMOSPHERE
For alien-dragonfly-v10.glb / alien-dragonfly-v10-steady.glb

Revision: powered wing loops are 14 dB below v2; the dive is 20 dB below v2 and glides 26 dB below v2. Wing resonance is roughly an octave lower than v2. Air is intentionally faint, and the optional pulse remains very quiet. The preview uses the delivered cue levels without boosting them.

Contents: 9 flight loops, 3 flight transitions, 1 optional pulse loop, a listening reel,
and cues.json. All effects are original procedural synthesis, with no external samples,
voice, music, or reverb. Wing sound intensity follows the six exported wing rotations;
air and body layers follow the maneuver. Files are mono PCM WAV, 48 kHz, 24-bit.

FLIGHT LOOPS (2 seconds each)
Hover             Dry, low thumps under a restrained papery flutter.
Forward_Flight    Tighter, muted wingbeats with very little air.
Bank_Left/Right   A loaded wing and air swell, each matched to its own animation.
Climb_Flight      Heavier strokes pitched up into the climb.
Dive_Flight       Wingbeats fall back into a faint low-pressure rush.
Glide_Flight      Almost silent; no powered buzz.
Glide_Bank_Left/Right    A faint air movement without flapping.
The L/R cues are dry mono; pan/spatialize their shared emitter in the game, not in the WAV.

TRANSITION ONE-SHOTS (do not loop)
Hover (0.0 s)       -> Hover_To_Glide (2.0 s) -> Glide_Flight (0.0 s)
Glide_Flight (0.0 s)-> Glide_To_Hover (2.0 s)-> Hover (0.0 s)
Dive_Flight (1.0 s) -> Dive_To_Glide (1.0 s)  -> Glide_Flight (0.0 s)
Time in parentheses at the entry/exit identifies a point in that animation and loop cue.
The first and last 10 ms of each transition match the source/destination sample streams.
At these exact handoffs, use a single continuous channel or precisely schedule the switch;
do not fade the end to silence. For an interrupt at another phase, crossfade over roughly
60–100 ms and verify in the engine. Do not stack two full-strength flight-state cues.

INTEGRATION
- Use one spatial mono emitter attached to the creature body. Wave files have no fixed pan.
- Start audio and motion together, at the same phase. Do not randomize pitch on synced cues.
- Loop start is sample 0, end-exclusive is sample 96000. WAV smpl tags also store that loop
  with an inclusive last sample of 95999. Use the full-file repeat if a loader ignores smpl.
- Optional: layer Pulse_Sync_Optional at low gain. The red cycle is two seconds; photophores
  peak at 0.68 s and eyes at 0.98 s. Start the layer at phase 0 when the visual cycle starts.
  If entering Dive_To_Glide from the dive at 1.0 s, leave the pulse clock running rather
  than restarting it. The cue works as an optional effect even with the steady-glow GLB.
- Adjust distance rolloff, occlusion, number of simultaneous emitters, and final gain in the
  game's mix. No engine-specific import or in-game listening has been done.

LISTENING REEL (Flight_Audio_Preview.wav)
00:00.00–00:11.00   Hover > glide > glide bank > hover.
00:11.45–00:13.45   Climb.
00:13.90–00:17.90   Dive > pullout > glide.
00:18.35–00:22.35   Optional pulse alone, at its delivered level.


