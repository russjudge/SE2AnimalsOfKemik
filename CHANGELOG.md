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
- Windmare gallop: stride doubled (`Art\stride.py`, run by `Art\build.ps1`); the gallop's step rate may go up to 3.2 times the recording, so hooves keep pace with the ground up to about 24 m/s.
- Vorathorn: the vine stretches to where its prey is and draws in together with its catch (the prey stays at the vine's tip).
- Far Windmares (over 250 m from the player) no longer measure the slope under them; near ones do it every third tick.
- Herd sizes: `WindmareHerd` 40 by default, `WindmareStampedeHerd` 150 for the contract's ride.
- Control + Numpad 2: test run in which the Leviathan dives and comes up in front of the player (`LeviathanBreachDistance`). The Leviathan keeps its back steady when it goes straight up or down.
- Riding: the player is seated in a stock passenger seat kept on the Windmare's back (`Game\Saddle.cs`, `SeatUp`, `SeatForward`); getting up with the game's own key dismounts; a seat left in a save is removed on load. Falls back to being carried if the game refuses.
- Skrillhop: the author's shriek (`bird_shriek.mp3`) and one thump per landing (`bird_hop.mp3`) in place of the kit's shriek and hop loop; short sounds may be `.mp3` now.
- Riding: holding Alt (`free_look`) looks about without steering; the view's place when the key is let go is straight ahead from then on.
- Leviathan: wings stay out until two seconds before the ground, stay folded while any of it is under the ground and open when the tail is out; the underground rumble loops and carries further; on the test run it rises in a straight line with its back to the player; `LeviathanBreachDistance` may be anything from 0; ground within 6 m of the player is never dug away.
- The seat's grid is removed when the animals stop or the world is left, and a seat left in a save is removed as soon as the world runs (not only on Kemik). After free look, steering waits until the view has come to rest.
- Leviathan: the pitch baked into its clips (86 degrees nose down with folded wings, 15 to 21 up in the climb) is taken out, so it goes where its path points and leaves the ground vertically; `LeviathanBreachDistance` counts from its back; `LeviathanDiveMinutes` 30 -> 12.
- Own blocks (`Art\blocks.ps1`, `blocks.py`, `BlockBuilder`, `blockdefs.py`, `Content\Kemik\blocks.txt`): "Windmare Saddle" and "Windmare Body", copies of the stock passenger seat's definitions with a box that is never drawn; not in the building menu.
- `Game\Bodies.cs` replaces `Game\Saddle.cs`: the Windmares nearest to the player are solid (`Bodies`, `BodyRange`); a saddled one's box is a seat that the game's interaction key gets you into (the area of the saddle) and out of; the chair is no longer seen.
- Seat: `SeatRight` (default -0.125), `SeatForward` default 0.2.
- The Windmare's boxes can't be damaged any more: own fragility definition (`Kemik_Fragility.def`), `DeformationResistance` 1, `DestructionThreshold` 0, and an own seat definition with `RequireFunctional` false. A box that is damaged all the same is replaced (logged). While riding only the mount is solid.
- Riding into another Windmare: above `WindmareThrowSpeed` (14 m/s) the rider is thrown, below it the mount slows down.
- Riding: the mouse's sideways movement turns the mount (`RideMouse`); it no longer follows the camera's direction.
- New feature "The view behind the rider" (`Game\RideCamera.cs`): the third-person camera while riding is behind the rider, a little over their head (`RideCameraBack`, `RideCameraHeight`, `RideCameraPitch`).
- Killed Windmares and Skrillhops keel over and killed Glimmerwings tumble to the ground; they lie for 40 s. `WindmareHealth` 300 (was 400).
- `VorathornMost` 15.
- Leviathan: flies between places anywhere within `LeviathanDistance` (now 3000 m, the farthest it goes) of the player, overhead included; spawns within a second when roaming is on, wherever on Kemik the player is.
