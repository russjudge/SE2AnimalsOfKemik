# Changelog

## Unreleased

- Art pipeline (`Art\build.ps1`): the ten models, their movements, textures, materials and 72 sounds converted into `Content\Kemik`.
- The six animals: Tricheliped, Vorathorn, Windmare, Skrillhop, Glimmerwing, Kemik Leviathan (first version).
- Animal trap, animal containment, saddle and riding, on test keys (first version).
- Test keys Numpad 2, 3, 4, 6, 9 and Decimal; `tuning.json`.
- The plugin log reports the cost of the animals per tick and the frame rate against the number of models drawn.
- Vorathorn: only one goes for a target at a time; its vine pulls the catch in instead of holding it; the catch then has a few seconds of grace (`VorathornPullSeconds`, `VorathornDamage`, `VorathornGraceSeconds`). The real `sprout.wav` / `ungrow.wav` are in.
- Windmare: stands on the slope under its front and back (no hooves in the ground); herd members keep 3.2 m apart; gait and step rate follow the recorded strides (walk 0.54, trot 1.25, gallop 3.8 m/s); neck and tail bend in turns.
- Riding: the Windmare goes where the rider looks; seat moved to the saddle; dismount puts the rider down on its left.
- New: Control + Numpad 6 takes the saddle off (wild again); Shift + Numpad 6 ties a saddled Windmare to a standing grid within 12 m, or unties it.
- Skrillhop flocks are 2 to 4 (`SkrillhopFlockMin`, `SkrillhopFlockMax`).
- Trap: holds 120 s, catches once; when it lets go or has been emptied into a containment its field drops and it is gone. Caught and contained animals make no sound.
- Saddled Windmares only attack people hostile to the player.
