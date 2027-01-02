# The Animals of Kemik (SE2AnimalsOfKemik)

Space Engineers 2 prototype plugin: six alien animals for the planet Kemik, an animal trap, an animal
containment and a saddle, and (in work) the contract "Animal Research Station" that introduces them.

## Before you run it

This is a prototype plugin, not part of the game. A plugin is code that runs inside Space
Engineers 2 with the same access to your PC as any program you start, and it is not signed or
checked by anyone. Only run it if you trust the person who gave you this zip, and back up any
save you care about first.

## Try it

1. Unzip anywhere.
2. Double-click `launch.cmd`. It finds Space Engineers 2 through Steam and starts it with the plugin.
   If it can't find Steam, run `.\find-game.ps1 -SteamDir "<folder containing steam.exe>"` once in PowerShell.
3. Load a world and stand on the ground of Kemik. Press Numpad 2 to call the animals one kind after the
   other, or Numpad Decimal to let them live there by themselves.
4. Trap, containment and saddle are items: make them in a Gear Forge (Tools tab), or press Numpad 4 and Numpad 9 to
   have some put into your inventory. Take one in the hands as you would a grenade; the left mouse button uses it.
5. Riding: put the saddle on a Windmare (saddle in the hands, F on the Windmare), look at the saddle and press F to
   get on. On foot it follows you; look at its head and press F to have it stay.
6. The contract (its first two stations): at Dustspire Junction look for the "Side Contracts" kiosk on
   the outside wall by the ground entrance and press F on its display. The game's terminal opens on the tab
   "Side Contracts": select the contract under Available and press Accept. Or press Control + Numpad Decimal
   anywhere to accept it for a test. See "The contract" below.
7. To look at the containment centre without the trip: on Kemik press Control + Numpad Decimal twice (accept; as if
   a datapad had been read), then Shift + Numpad Decimal: it is put up 380 m ahead of you, which takes a few
   seconds.

Prefer starting from Steam? Add this to the game's Launch Options instead:
`-plugins:"C:\full\path\to\SE2AnimalsOfKemik.dll"`

## State of the work

| Part | State |
|---|---|
| Models, movements, sounds converted for the game (`Art\build.ps1` -> `Content\Kemik`) | done |
| The six animals and how they behave | in play-testing (several rounds of changes so far) |
| Trap, containment, saddle, riding - on test keys, drawn by the plugin | in play-testing; riding uses a seat of the game on the Windmare |
| The three items as real inventory items made in the Gear Forge | in play-testing ("looking very good and seems to be working well", 2027-01-01). Not locked behind the contract yet |
| Contract "Animal Research Station" | first objective passed play-testing (2027-01-01: "The first station is very good", "this first objective passes" - the station on its rise of rock, lockers, screen, datapads, specimen, the second objective once a datapad is read). Seen in the game 2027-01-02: the Side Contracts terminal's place ("good"), its dialog, the landing pad of 20 m by 20 m ("looks good now"). Changed since and not yet seen in the game: the terminal's new model, its screen as the place where the game's own key opens the terminal screen on a "Side Contracts" tab (Available, Active, Failed, Completed), and the station's screen worked by seven buttons and seven timers with no code of the plugin. The next two bases are to be dramatically larger than the first, with several levels. The second and third base, the ride, the finale and the reward: not started |
| Synapsis Inhibitor Relay block | tested in the game 2027-01-01 ("all looks good"); its lights now move - that part is not yet seen in the game. Not locked behind the contract yet |
| Saved games | saddled Windmares, standing containments (with their animal) and whether animals roam come back after loading (seen in the log of 2027-01-01). The contract's progress is written the same way; not yet seen in the game |
| Containment centre (the contract's second station) | built 2027-01-02: 2,052 blocks on two storeys, six rooms of animals behind glass and locked doors, its own buttons, timers and signs. Checked without the game only; not yet seen in the game |
| Sealed rooms with their own air (Air Vent prototype) | not started - the animals' rooms are closed rooms of blocks, but air is not counted anywhere yet, except that the Tricheliped run can be purged (the plugin's own doing, on a timer of the station) |
| Languages | not started |

## The animals

- **Tricheliped** - three-legged, crab-like. Lives under the ground, hears steps (the faster you go, the further),
  shots, a Skrillhop landing and a Windmare's stomp, comes up where it last heard something, walks slowly and
  leaps at people. One strong hit or two hits kill it. After a kill it digs in and is gone. When animals roam by
  themselves they come as a pack of 2 to 4 (`TrichelipedPackMin` / `TrichelipedPackMax`); once the whole pack is dead
  or gone, none come for about 15 minutes (`TrichelipedBreakMinutes`).
- **Vorathorn** (the tree) - grows out of the ground, waits, grabs whoever comes within 15 m (people and animals,
  not its own kind), pulls them in and lets go; its catch then has a few seconds before any Vorathorn tries again.
  Only one of them goes for a target at a time. Hurt, it goes under and comes up again within 30 m of
  the one who hurt it. Left alone, a grove grows one by one up to 30 (`VorathornMost`), each new one 5 to 14 m from
  another (`VorathornSpreadMin` / `VorathornSpreadMax`).
- **Windmare** - herds that graze, wander and once in a long while stampede (for no reason about every 20 minutes,
  `WindmareStampedeMinutes`; they go around you). Saddled, one follows
  you, crushes Trichelipeds (it stomps to call them up), bites hostile people and stands between you and
  a Vorathorn. It can be ridden.
- **Skrillhop** (the one-legged bird) - small flocks (2 to 4; `SkrillhopFlockMin` / `SkrillhopFlockMax` in tuning) that hop about, shriek, and eat Trichelipeds out of the ground. When animals roam by themselves one flock is about at a time (`SkrillhopHerds`); it stays some five minutes and hops off (`SkrillhopStayMinutes`), and the next comes some six minutes later (`SkrillhopMinutes`).
- **Glimmerwing** (the six-winged dragonfly) - always flying, harmless; it fits in the trap.
- **Kemik Leviathan** - one. While you are on Kemik it is always somewhere within `LeviathanDistance` (3000 m) of
  you, straight overhead as well as far off; rarely it dives through the ground and leaves a tunnel. With roaming on
  it is there within a second of a game being loaded.

A killed Tricheliped lies on its back. A killed Windmare or Skrillhop keels over and a killed Glimmerwing tumbles to the
ground; they lie there for 40 seconds, as the Tricheliped does. A Vorathorn goes back into the ground.

The trap holds a Tricheliped or a Glimmerwing (the ones that fit its 1 m sphere) for two minutes. It catches once:
when it lets go, or when its catch has been moved into a containment, its field drops and the trap is gone.

## The three items

Animal Trap, Animal Containment and Windmare Saddle are items of the game (their definitions: `Art\itemdefs.py`,
listed in `Content\Kemik\items.txt`). They go where a rifle goes in the inventory, and a Gear Forge makes them, on its
Tools tab, from steel plates, construction components and steel tubes.

- **Animal Trap** - held in the hand and thrown as the game's frag grenade is: hold the left mouse button and the
  game's own line shows where it will land, let go and it is thrown. Nothing else is in your hands meanwhile. Its
  field is up from the moment it leaves the hand: it takes the first small animal (Tricheliped, Glimmerwing) that
  comes within its reach, in the air or lying, and holds it for a minute. F on an empty trap on the ground puts it
  back into your inventory. F on a full one picks it up: that one you carry in front of you, to a containment.
  A **Skrillhop** is too big for it - but if one comes into the field, the trap springs at it as at any animal,
  holds nothing and is spent, and from then on that Skrillhop and every other Skrillhop within 50 m of the trap
  (`SkrillhopHushReach`) shrieks with a soft voice (`unshriek.wav`) in place of the abrasive one, for as long as
  it lives. A note says so the first time.
- **Animal Containment** - in the hand it is folded, a tenth of its size. "Thrown" the same way, with a throw so
  short that no line is drawn, it unfolds a few steps ahead of you (never nearer than 2.6 m), hatch towards you and
  shut. It is solid. Its hatch and the rest of it are two things to aim at, and the prompt by the crosshair says
  which you have: F on the hatch opens and closes it; F on the rest takes it along - an empty one folds up into your
  inventory, one with an animal in it can't be folded and is carried in front of you. F with a full trap, anywhere on
  a shut and empty containment, moves the animal in.
- **Windmare Saddle** - held in both hands (the game's hold for its hand drill). With it in your hands, a Windmare
  without a saddle that you aim at, within 5 m, lights up whole and F puts the saddle on it (the prompt by the
  crosshair says so). The left mouse button does the same for the Windmare nearest to you, within 6 m. Taking the
  saddle off a Windmare gives it back.
- **Carrying** - a full trap or a containment that you carry needs your hands: what you held is put away when you
  pick it up. The key for empty hands (0) puts it down, and so does taking a tool into your hands, or getting into
  a saddle or a seat.

Neither can be destroyed, which is what the game does with a rifle that lies on the ground: bullets go through a
dropped item and an explosion only pushes it.

Away from the ground of Kemik the trap and the containment are not thrown: they stay in the hand and a message says
why. Messages of the plugin ("You need a Windmare Saddle in your inventory") come up as the game's own notifications
and are written to the log.

If a game update takes away one of the grenade's definitions the items are built from, they are left out (the log says
which is gone) and Numpad 4 / Numpad 9 throw a trap and place a containment as before.

## The block

**Synapsis Inhibitor Relay** - in the building menu under Decor > Interior, free to build in survival (6 steel
plates, 8 construction components, 10 electronics, 2 glass). 1 m by 1 m, 2 m high, stands on its base and attaches
by its underside. It is for show. With power (10 W) its lights chase round the rings and it hums; switched off or
without power the lights are out but for the standby light, and it is silent. While it is being welded it is raw
metal and has no lights; from 60 % on it looks as it should.

How it moves: a block's own model cannot move, so the block is the cabinet alone, and the lights are a second model
that the plugin draws on every relay (the same way it draws the animals).

## The contract

**Animal Research Station** - "An animal research station has gone silent. You are tasked to investigate what
happened and ensure that all specimens remain contained." Offered at Dustspire Junction. This is the first part of
it; the plugin runs the contract itself (see the known limits: it is not on the station's own contract board).

**The Side Contracts terminal.** A block of the plugin's own, with the author's model ("Side Contracts Kiosk.glb"):
a kiosk 0.7 m wide, 1.5 m high and 0.5 m deep with a display, a keyboard and a header. It collides as the author's
own box ("Side Contracts Kiosk-box-collision.glb"). Its status lights blink: a block's own model cannot move, so
the lights are a second model the plugin draws over every such terminal while it has power (as on the relay). The
display, which the model leaves blank, shows a board painted for it (`Art\kiosk.py`): INDEPENDENT CONTRACT BOARD -
DUSTSPIRE JUNCTION, the listing ANIMAL RESEARCH STATION, and OPEN. It is smaller than the game's
contract terminal and is only for contracts that plugins bring. It is not in any build menu and cannot be damaged.
The plugin puts one up at Dustspire Junction the first time you come within 80 m of the station's own contract
terminal: against the outside wall beside the lowest door of the station that leads out of doors. It is a grid of
its own that stands still and is kept in the saved game.

Its **display** is where it is used. Around the display is the interaction window: a box as wide as the display
(and 3 cm more each side), from just under it to 17 cm above it, reaching from 7 cm in front of the terminal back
to behind the glass. Look at the display from within 5 m and press F - the game's own key and hint, as at the
game's contract terminal. (Until 2027-01-02 that window lay behind the front of the block's own collision box,
where the game's line of sight never reaches: F did nothing.) That window is not seen; what the game lights up
while you look through it is the display alone - a section of the block's mesh named "Display", which the window
names (without one the game lights up the whole terminal, as it did at first). The plugin's own dialog with
Accept / Close is shown only where the game's terminal screen has no "Side Contracts" tab to open on (for a
day it also came up 0.6 s after the key as a stand-in, and so on top of the tab: taken out). The lettering
"Side Contracts" over the display, the picture on the display, the touch keyboard on the shelf under it and the
strip "SERVICE TERMINAL" were missing in the game until 2027-01-02 through a fault of the converter
(`Art\kemik.py`): a picture that fills its piece from edge to edge has corners at exactly 1.0 of the picture's
width, and the converter folded 1.0 back to 0.0, so every such piece showed a single column of its picture - a
black display, a smeared keyboard, a blank header. Corners from 0 to 1 are now left as they are.
(`Art\meshlook.py` draws the converted model from the converted file, which is how this was found: Blender's own
view of the model never showed it. The pieces are also moved 3 mm out of the cabinet - `proud` - from the first,
mistaken, explanation; that does no harm.) The game's terminal screen opens on a tab of the plugin's, **Side Contracts**, next to the
game's Contracts tab. It is the game's own contracts view, with the same four lists:

- **Available** - the contracts offered. They are listed only where the terminal screen was opened at a Side
  Contracts terminal. Select one to read it; **Accept** asks once (the game's own question), then it is yours.
- **Active** - the contracts accepted: the text again, what is done, what is to do now and how far that is from
  the terminal. **Abandon** asks once, then takes down what was put up for the contract and offers it anew. The
  other button (Track / Untrack) takes the objective's marker away and puts it back.
- **Failed** and **Completed** - empty for now: this contract cannot fail, and its end is not built yet.

The tab is in the terminal screen wherever you open it, so an accepted contract can be read anywhere. The credits
are shown with the game's own reward list; the rest of the reward is in the text.

Where the tab can't be made in a game build (the plugin log then says `Feature "Side Contracts tab in the terminal
screen": OFF`), F on the terminal shows the plugin's earlier dialog instead: Accept / Close, and once accepted
Close / Abandon.

More side contracts can be added without touching the tab: a contract puts a `Listing` (number, title, text, place,
giver, credits, how it stands) on `Board.Listings` and answers what the tab's buttons ask for its number on
`Board.SideOrders` (`Contract.List` and `Contract.Side` are the example; `Game\SideTab.cs` is the tab).

So the contract's text can be read again at any time. If the plugin put the terminal in a bad place, stand in front
of the wall you want it on, look at the wall from within 8 m and press Shift + Numpad 6: it is moved there, its back
to the wall, and stays there in the saved game. The plugin log says where it was put and why.

1. **Accept.** At the Side Contracts terminal: F on its screen, select the contract under Available, Accept. (Where no Side Contracts terminal stands - the
   plugin found no wall for it, or its block is missing - stand within 6 m of the station's own contract terminal
   and press Numpad 6, as before.) For a test without the trip: Control + Numpad Decimal accepts it wherever you are.
2. **"Investigate research station."** An orange marker with that name is put on a place on Kemik at least 21 km
   from the terminal: of 36 places round about, the one with the most level ground. If you are not at Kemik when you
   accept, the place is chosen when you get there.
3. **Research Station KR-1** is put up as soon as its place is chosen, so it is there to be seen on the way in.
   First rock is raised for it: a flat-topped rise whose top (46 m by 28 m) is two metres above the highest ground
   there, with four metres to walk around the station and sides that fall away to the ground at about 27 degrees.
   Then the station is put on it: 178
   of the game's blocks in one grid that stands still, its foundation slab in the rock. A landing pad of 20 m by 20 m with nine beacon lights (its corners, the middle of three sides, and both sides of the walkway's mouth) and some crates; a walkway with cover; a
   hall of 12.5 m by 7.5 m with its west wall open, its north wall breached, its windows cracked and a third of its
   roof gone; an antenna mast. Inside:
   - four lockers on the south wall: medkits, suit power, oxygen, six animal traps, two animal containments;
   - between them the screen ("Research Log") and, in a row under it, seven buttons - one for each of its entries,
     from left to right: Trap and Containment, Tricheliped, Vorathorn, Windmare, Skrillhop, Glimmerwing, Kemik
     Leviathan. The name shows by the crosshair when you look at a button; F (the game's own key for a button)
     puts that entry on the screen, each animal but the Leviathan with its picture. Under each button stands its
     timer block, named the same. All of this is the game's own block logic, set up once when the station is put
     up and saved with the world; no code of the plugin takes part after that. In the grid's control panel it
     reads: the button's action is "Trigger" on its timer; the timer's actions are, on the screen, set Text, set
     the selected shown picture to the first, Remove Image, set the selected available picture to the entry's,
     Add Image. You may change any of it;
   - in the middle the dissection table, with a dead Tricheliped on it, laptops and tube racks;
   - three datapads in three places: the container in the north-west corner (Dr. R. Kellisburg), the locker at the
     east end of the south wall (Dr. D. Malcom) and the locker at its west end (J.S.);
   - in the north-east corner the battery that powers it all; a bed, a sink, a bin.
4. **"Investigate containment center."** As soon as you open one of the three datapads, the game's own "objective
   completed" notice and jingle come, then the new objective, and the marker moves to a place at least 11 km further
   on and farther from Dustspire Junction (of 36 places, the most level one over about 130 m by 40 m).
5. **Containment Centre KC-2** is put up as soon as its place is chosen, on a rise of rock of its own (a top of
   128 m by 41 m). It is in good repair: 2,052 of the game's blocks in one grid, 120 m long with its landing pad
   and 32 m wide. The marker is before its main door. From west to east:
   - a **landing pad** of 20 m by 20 m with beacons, and a walkway to the main door;
   - the **airlock** (two doors): the survival kit - you come back here if you die - and two lockers;
   - the **lobby**, 7 m wide and 20 m long, with stairs to the gallery above it. Through glass on both storeys you
     look north into the **Glimmerwing aviary** (10 m by 10 m, 5.25 m high, eight of them flying) and the
     **Skrillhop hall** (20 m by 10 m, four), south into the **laboratory** and the **Tricheliped hatchery**
     (20 m by 10 m, sixteen). A directory screen is by the airlock door; every room of animals has its name on a
     large screen on its far wall;
   - at the lobby's end the **Tricheliped run**, 12 m by 7 m, across the whole width of the building: the only way
     on, with twelve Trichelipeds in it and both its doors locked. They can't burrow here. They go for you only
     when you are in the room with them;
   - upstairs, over the run, **atmospheric control**: three buttons under a screen that says what they do -
     release the run's doors, flood the run with oxygen, vent the run to vacuum. Either purge kills every
     Tricheliped in the run within a few seconds (the hatchery's are not touched). Or release the doors and fight
     your way through;
   - beyond the run the **east hall** with the second stairs; north of it the **Vorathorn grove** (15 m by 10 m,
     five of them, fully grown - they stay as they are, and take you only if you go into their room), south the
     **armoury** (three rocket launchers, twenty rockets, two saddles, medkits, oxygen, suit power) with the
     quarters above it;
   - on the second gallery a window into the hall and the button that releases its door; and last, through that
     door, the **Windmare hall**: 30 m by 27.5 m and 8 m high, twenty-four Windmares walking and standing about.
     They keep six metres clear of its far wall.

   Also there: a power room (two charged batteries), a store, a records room, a medical bay, an office. Lockers
   and containers hold medkits, oxygen, suit power, ten traps and three containments, and four **datapads**: Dr.
   Z. Doomsayr's (the laboratory's container), Dr. Katherine Harbinger's (a locker in the quarters), J.S.'s last
   one (the office's locker), and an unsigned one about the noise of the Skrillhops and what a trap might do
   about it (a locker in the laboratory).

   **Locked doors.** The seven doors into rooms of animals (the aviary's, the Skrillhop hall's, the hatchery's and
   the grove's - each behind a narrow lock chamber off the lobby or the east hall -, the run's two and the
   Windmare hall's) are shut and switched off when the station is put up: a door that is off opens neither to F
   nor to anything else. Beside each (for the run: in atmospheric control; for the hall: on the gallery) is a
   button. All of it is the game's own block logic, set up once and saved with the world: the button's action is
   "Trigger" on a timer; that timer's actions are Enabled on, on each of its doors, and Restart on a second timer
   beside it, which a second later does Open on each door (a door that has just been switched on is not working
   yet in that same instant, and a door that is not working does not open). In the grid's control
   panel the doors, buttons and timers are named ("Release the run's doors", "Release the run's doors: open",
   "Tricheliped run, west door", ...),
   and you may change any of it - switching a door on in the control panel opens the way just as well.
   The two purge buttons trigger timers too ("Purge the run: flood with oxygen", "... vent to vacuum"); what those
   two timers then do to the run's air is the plugin's, since the game has no block for that yet.

   **The animals in the rooms** are kept by the plugin: each stays on its room's floor, inside its walls, and none
   goes into the ground. They are there while you are within 260 m. One that dies stays dead, one caught in a
   trap or saddled is yours and no longer the room's. A Skrillhop in its hall can be silenced with a trap as
   anywhere else - the unsigned datapad suggests it.

   When you step into the Windmare hall a note says that the contract goes on from there in the next part.

Test keys: Control + Numpad Decimal takes the contract one step on (accept; as if a datapad had been read; start
over, which takes the stations down). Shift + Numpad Decimal puts the current objective ahead of you - the research
station 300 m, the containment centre (which is 120 m long) 380 m -, so you need not fly 20 km to look at a station.

The contract's step and its places are in the saved game, and the stations are grids of the world like any other.
That the run was purged is in the saved game too; which other animals of the rooms have died is not (after
loading they are all there again).
A saved game whose research station is of an earlier plan (the small landing pad) has it taken down and put up anew
by the current plan - once you are more than 300 m from it and nothing of yours (a ship, a rover) stands within
about 140 m of it. Until then the old one stays and works; a note says so when you come near.

## Keys

| Default | What it does | id |
|---|---|---|
| Numpad 2 | The next kind of animal, ahead of you (Tricheliped, Vorathorn, Windmare herd, Skrillhop flock, Glimmerwings, Leviathan; with a Leviathan in the sky: it dives) | `summon` |
| Control + Numpad 2 | Test run: the Leviathan dives into the ground off to your right and comes up in front of you (`LeviathanBreachDistance`, 150 m; any distance from 0), its back that far from you, on its way back to the sky. About 45 seconds from the key to the breach. | `unsaddle_with` (the key held with `summon`) |
| Numpad 3 | All animals and things gone | `clear` |
| Numpad 4 | Test: three animal traps into your inventory (where the items are left out: throws a trap) | `trap` |
| Left mouse button | With a trap or a containment in the hand: hold to aim (the trap shows a line to where it lands), let go to throw. With the saddle in the hands: puts it on the Windmare before you. This is the game's own key for the tool in your hands. | the game's |
| Numpad 6 | Use what is near: pick up / put down a trap, dock a full trap to a containment, open / close a containment. (It no longer saddles, mounts or dismounts: that is all on F, at the Windmare.) | `use` |
| 0 | Put down the full trap or the containment you carry. (It is the game's key for empty hands; the plugin only reads it while you carry something.) | `drop` |
| F on a saddled Windmare's head and neck, or its hindquarters | "Stay here": it stays where it stands (nothing to tie it to is needed; it is kept in saved games). On one that stays: "Follow me". A prompt by the crosshair says which. On the saddle between them F is the game's own: it sits you down. | `interact` |
| Control + F on a saddled Windmare's head or hindquarters | Take the saddle off: it is wild again, the saddle is back in your inventory | `unsaddle_with` (the key held with `interact`) |
| Numpad 9 | Test: an animal containment and a saddle into your inventory (where the items are left out: puts a containment in front of you) | `containment` |
| F | Use the trap or the containment you aim at, within 5 m: it lights up and a prompt by the crosshair says what F does. A trap on the ground: pick it up (an empty one goes back into the inventory, a full one is carried). A containment's hatch: open or close it. The rest of a containment: take it along (empty: folded into the inventory; with an animal inside: carried). With a full trap, a shut and empty containment: the animal goes into it. With the saddle in your hands, a Windmare without one: the saddle goes onto it. | `interact` |
| Numpad Decimal | Animals live on Kemik by themselves: on / off | `roam` |
| F on the screen of the Side Contracts terminal | Opens the game's terminal screen on the tab "Side Contracts": Available, Active, Failed, Completed, with Accept, Abandon and Track as in the game's Contracts tab. This is the game's own key for a terminal; the plugin does not read it there. (Where the tab can't be made: the plugin's dialog, with `interact`.) | the game's |
| Shift + Numpad 6, looking at a wall from within 8 m | Puts the Side Contracts terminal against that wall, where you look (it is moved if it stands somewhere else). For when the plugin's own choice of place is a bad one. | `hitch_with` (the key held with `use`) |
| Numpad 6 at the station's own contract terminal of Dustspire Junction | Only where no Side Contracts terminal stands: accept the contract "Animal Research Station" (a prompt by the crosshair shows within 6 m) | `use` |
| F on a button under the research station's screen | Puts that button's entry on the screen (the button's name shows by the crosshair). This is the game's own key for a button; the plugin does not read it there. | the game's |
| Control + Numpad Decimal | Contract test: the next step without doing what it asks - accept from anywhere; as if a datapad had been read; start over (the stations are taken down) | `unsaddle_with` (the key held with `roam`) |
| Shift + Numpad Decimal | Contract test: the current objective ahead of you - the research station 300 m, the containment centre 380 m (it is taken down and put up there) | `hitch_with` (the key held with `roam`) |
| W S A D, mouse | While riding: faster, slower / back, left, right; moving the mouse left or right turns the Windmare, gently and never faster than the keys do (`RideMouse` in tuning: radians per count of the mouse, 0.0008; 0 turns it off) | `ride_forward`, `ride_back`, `ride_left`, `ride_right` |
| Alt (held) | While riding: look about without steering (the mouse is the view's alone). Set it to the game's own free-look key if you changed that. | `free_look` |

To rebind, create `keys.json` next to `SE2AnimalsOfKemik.dll`, e.g. `{"summon": "Keyboard::F6"}`.
`interact` is meant to be the game's own key for using things (F). The plugin reads the key itself, so if you changed
that key in the game's settings, change `interact` to match. What you carry is put down with 0 (`drop`; Numpad 6
does it too).

**Your Windmare.** Saddled, it follows you while you are on foot and within 120 m (`WindmareFollowRange`). If you fly
or drive off, or go further, it waits where it is until you are back. It does not go into anything built - a base, a
station, a landed ship: it stops at the edge, or goes round if you are on the other side. If you get off it inside a
hangar it waits there. Look at its head and press F to have it stay.

## Tuning

`tuning.json` next to the DLL is read again whenever it changes, e.g.
`{"AnyPlanet": true, "WindmareHerd": 40, "VorathornSpawnRadius": 50}`. All names are in `Tuning.cs`.
`AnyPlanet` lets the animals live on any planet, for testing away from Kemik.
A number that can't be (say `"RideHeadLift": 20`, which may be 0 to 3) is left out and the built-in one counts in its
place; the rest of the file is used, and the plugin's log names the number and what it may be.

Trap: `TrapSeconds` (how long it holds, 120), `TrapReach` (3 m), `SkrillhopHushReach` (a trap that springs at a
Skrillhop softens the shriek of every Skrillhop within so many metres of it: 50).

Riding: `RideMouse` (how far the mount turns per count of the mouse), `WindmareThrowSpeed` (ridden into another Windmare
faster than this, 14 m/s, you are thrown; 0: never), `WindmareJump` (false: the mount only goes round or stops, it
doesn't jump), `RideLean` (the rider leans forward by 12 degrees, so that their own eyes look down onto the mount; 0 to 40),
`RideHeadLift` (how much higher the mount carries its head when you look through the rider's eyes: 0.7 m; 0 to 3),
`WindmareFallThrow` (coming down faster than this, 16 m/s - a fall of 13 m - throws you and hurts you
both), and the third-person camera: `RideCameraBack` (7 m behind),
`RideCameraHeight` (1.15 m above the seat's block: a little over the rider's head) and `RideCameraPitch` (-5 degrees: it
looks down slightly). Height and distance follow the file at once; the pitch is read when you get on.

## Known limits

- Prototype: single player only.
- The animals have no body in the game's physics: you can walk through them, and the game's NPCs don't see them.
- Riding moves your character with the Windmare; the game still thinks you are on foot.
- Where the ground is dug away (the Leviathan's tunnels, old ones as well as new): walking animals stop at the edge
  and go along it, herds turn aside, nothing new comes up over a hole, and an animal that has the ground dug from
  under it falls (a long fall hurts or kills it; a Vorathorn goes under and comes up elsewhere). The plugin asks the
  planet's rock for this, only within 330 m of you and a little each tick, so an animal may take a moment to notice
  a hole that has only just been dug. A hole less than 2 m deep doesn't count.
- Riding in first person: the rider leans 12 degrees forward (`RideLean`; the seat stays where it is, its invisible
  box is tipped about the point the rider sits on) and the mount carries its head 0.7 m higher than it otherwise does
  (`RideHeadLift`, 0: off), because the rider sits above its head and it would be under the view. The view from behind
  is not tipped. Once a ride the log says where the eyes are and how far under their level the head is.
- The Windmare's recorded steps are short (walk 0.54 m/s, trot 1.25 m/s, gallop 3.8 m/s). `Art\stride.py` doubles
  the gallop's stride (each leg turned further about its hip); with that its legs keep pace with the ground up to
  about 24 m/s. From there to its top speed of 40 m/s the hooves still slide somewhat.
- The Leviathan's tunnel is cut out of the planet for good (it is in the save), and each cut stalls the game for a
  moment (frames of 0.1 to 0.2 s were measured).
- Riding: a saddled Windmare near you carries a block of the plugin's own, a box that is never drawn and that is a
  seat of the game (a copy of the stock passenger seat). Look at the saddle and press the game's interaction key (F)
  to get on, and the game's own key to get off. `SeatUp` / `SeatForward` / `SeatRight` in
  tuning move the seat. If the game refuses the blocks, the log says why and the rider is carried standing.
- Bodies: the Windmares nearest to you are solid (`Bodies`, 10 at once, within `BodyRange`, 30 m; saddled ones within
  twice that): the same undrawn box, from belly to saddle top. Unsaddled ones that run faster than 9 m/s are not, so
  a herd in flight cannot run you down. The legs, neck and tail are not solid. The other animals have no body yet.
- These boxes are one-block grids named "Windmare saddle" and "Windmare body". Those in a save are removed on load.
- A save made while Windmares are near holds those grids, and with them blocks only this plugin knows: such a save
  may not load without the plugin. Getting into the saddle can set off the game's autosave, as getting into any
  cockpit does.
- While you ride, only your mount is solid. Two of those boxes running into each other are two grids crashing, to
  the game: that is what blew up and threw the rider. The boxes are now made so that nothing damages them, and what the
  mount runs into is handled by the plugin: at a walk Windmares shove past each other, at speed you are thrown.
- The mount stands on the ground as the game's physics has it (so it falls into the Leviathan's tunnels and steps
  onto rocks and decks), looks ahead for rocks, trees and walls, jumps what is lower than about 2 m when it is going
  at 6 m/s or more, goes round the rest and stops when it can do neither. There is no jump movement in the model: it
  keeps galloping in the air.
  A mount that has fallen into a tunnel walks out along its floor; if the fall was deep, you were thrown and both hurt.
- The saddle lights up like any block of the game when you aim at the place to get on. It is the plugin's own saddle
  model that lights up (the seat itself is never drawn), in the colour of the game's highlight.
- The items are not locked behind the contract yet.
- The saddle in the hands uses the hold of the game's hand drill, the only way to have a two-handed hold without
  animations of its own; where it sits against the hands is three numbers in `Art\itemdefs.py` (`offset`) and a
  first guess. It is a metre wide, as on the Windmare.
- With the saddle in your hands the game's own hint says that the left mouse button "throws" it: the saddle borrows
  the grenade's controls, and that wording belongs to all thrown tools. The button puts it on the nearest Windmare.
- A carried containment is 2.2 m ahead of you and a hand's width off the ground; it is as high as your eyes.
- A trap that is thrown is the plugin's own from the moment it leaves the hand: it flies the path the game predicted
  (the line you saw) and stays where that ends; it does not bounce or roll. Where that is a wall, it drops to what is
  under it. A trap lying about is not in the save (as wild animals are not); a containment that stands, a saddled
  Windmare and the items in your inventory are.
- What a saved game brings back is written into the world itself: into the name of one more invisible box, 40 m under
  the ground where you stood when there first was something to keep ("Kemik keep ..."). It is written every two
  seconds, so a save holds what was there up to two seconds before. A Windmare you were riding when the game was
  saved stands saddled where it was; you are on your feet beside it.
- The Synapsis Inhibitor Relay's lights are drawn by the plugin on top of the block: they are not there while the
  block is below 60 % built, and a relay in a world loaded without the plugin is a cabinet without lights. It takes
  damage as other blocks do, but has no broken look of its own.
- The contract is the plugin's own: it is not in the list of the game's Contracts tab, and the game's own
  contract log does not show it. (A contract of the game is tied to a mission world made beforehand in the game's
  editor, one per contract; the bases here are built by code, where the ground allows.) It has a terminal and a
  tab of its own instead: "Side Contracts". Its marker is a GPS marker of yours: if you delete it, it comes back
  when the objective changes or the world is loaded.
- The "Side Contracts" tab is the game's contracts view over contracts the plugin describes to it. What that view
  shows besides the text is borrowed from a contract of the game's own (the giver's badge and the stage named
  under it), and its colonization bar is the game's. The picture at the top is the contract's own
  (`Content\Kemik\Station1Banner.png`, made by `Art\banner.py`): the author's screenshot of the research
  station, `assets\pictures\Station1.png` - a strip of it 8 wide to 3 high, placed so that the sun over the hills
  is in it and the frame counter in the corner is not (`crop=0.21` in `Art\blocks.ps1`). Without such a file the
  picture is a model of the station drawn from its blocks as plain boxes. Seen in the
  game (2027-01-02): the tab opens with F on the display and "looks very good". Whether the objective is tracked is
  not kept in the saved game (it is tracked again after loading).
- The Side Contracts terminal's place is worked out blind: Dustspire Junction is part of the game's world file,
  which cannot be read outside the game, so the plugin looks for the wall with lines cast through the station when
  you are there. It may pick a wall you would not have (or none: then the log says so and Numpad 6 at the station's
  own terminal still accepts). Shift + Numpad 6 puts it where you look. Its place was seen in the game on 2027-01-02
  ("good"); its new model is not yet seen. Its lights may be dark: the block draws power and its one-block grid has
  none. The ledge with the keys reaches 2 cm out of the block's own box at the front.
- The landing pad is twice the size it was (20 m by 20 m), not laid out after Dustspire Junction's pads: those
  could not be read outside the game either. When you are at the station the plugin now writes what is built there
  to `dustspire-junction-blocks.txt` beside its log (every block, its cells and its facing), so the pads can be
  copied from the real thing in a later round.
- The contract pays nothing yet: the 10,000 credits, the thank-you datapad and the unlocking come with its last part.
- The research station was seen in the game on 2027-01-01 and 2027-01-02 (lockers, screen, datapads, the rise of
  rock, the landing pad). Not yet seen in the game: its screen worked by seven buttons and seven timers alone.
  A station that an earlier version built and that is found in a saved game is taken down (with every piece
  broken off it) and put up anew by the current plan, once you are away from it; its lockers are filled again.
- The screen's entries by block logic, and what the game's blocks can't do there: a screen has no action "show
  picture number N" and a timer cannot count, so there is no Next / Previous pair - each entry has a button and a
  timer of its own instead, and a timer swaps the picture by taking the shown one away and adding its own. For
  that the five animal pictures are added to the pictures every LCD of the game offers (they show in any LCD's
  list of images while the plugin is loaded). A timer stores its picture by its place in that list: if a game
  update adds pictures of its own, the stored places point at the wrong picture until the station is put up anew
  (starting the contract over does that). Each time the world is loaded the plugin puts the first entry on the
  screen; that and setting it all up once are its only part.
- Rock raised for a station stays when the station is taken down or moved by the test keys (Control / Shift +
  Numpad Decimal): each use of Shift + Numpad Decimal leaves a flat-topped rise behind. Trees and rocks that stood
  where rock is raised are not taken away: a tall one can stand up through the rise or the floor.
- A piece broken off the station is named "Research Station KR-1 (wreckage)" and falls as any loose piece does;
  only the station itself is kept from the game's test for ground under it.
- Animals keep out of what is built by the box it fills as a whole, with 2.6 m to spare: an L-shaped base keeps them
  out of its empty corner too, and a Windmare does not come into a hall even through an open door. A Windmare you
  ride is not held back by this - it stops at what is solid in front of it.
- A button of the station makes the game's own click when pressed; the plugin adds no sound.
- Where the game lets no rock be raised (the log says so) the station stands on the ground as it is: its floor just
  above the highest ground under it, up to two blocks under the floor where it would hang in the air, and a step of
  a metre or more on the low side. Its lamps and screen need the battery; nothing recharges it.
- If you take the research station apart, it is not built again (except by the test keys). The same goes for the
  containment centre.
- The containment centre, as built so far, leaves out what the first prompt asks of it beyond the building and its
  animals: no renegades at the door or inside, no warheads on your ship, no air counted in its rooms (no real
  airlocks; the run's purge is the plugin's own), no charges behind the Windmare hall's far wall and no way out
  for the herd, and nothing after you reach the hall. Those come next.
- Its animals are kept in their rooms by the plugin, not by the walls: a wall that is ground away does not let
  them out, and a Vorathorn's vine reaches through the room's inner walls to wherever in its room you stand.
- An animal of a room that was caught and let go again, or unsaddled, is a wild one from then on and walks through
  the station's walls as wild ones do through any building's.
- The stairs' top step is 25 cm under the upper floor (the floor panels lie one layer above the walls): one more
  step up. Whether the character takes it without a jump is not yet seen in the game.
- The station's lights, doors and screens run on two batteries; in this game build none of them draws power, so
  they do not run down.
- The station's words are English in every language so far. The lore of the datapads and of the screen is the
  author's, with its spelling corrected at his word (Prompt 19); Prompt 1 below is kept as it was written.
- A containment's solid box (a one-block grid named
  "Containment body", never drawn, standing still, removed from a save on load) is 1.25 x 1.5 x 2 m; the open hatch
  is not solid. Windmares see it as they see a rock.
- The items' names are English in every language so far.
- In a save made with the items, they are things only this plugin knows: such a save may not load without it.
- NPCs do not see the animals yet.
- Built against Space Engineers 2 4.1.1.97 (Steam). A game update can break it.

## Logs

- Plugin: `%APPDATA%\SpaceEngineers2\AnimalsOfKemik\`
- Game: `%APPDATA%\SpaceEngineers2\Temp\Logs\` (search for "Plugin NOT loaded" if nothing happens)

## Third-party

Uses [Harmony](https://github.com/pardeike/Harmony) (`0Harmony.dll`), MIT licence - see
`0Harmony-LICENSE.txt`.

## Build from source

`Art\build.ps1` converts `assets\` into `Content\Kemik` (needs Blender); `Art\items.ps1` alone rebuilds the three
items (models for the hand, pictures, definitions) and `Art\blocks.ps1` the plugin's own blocks. `run-game.ps1` builds, deploys a copy
to `bin\Deploy` and launches the game. `package.ps1` makes the shareable zip in `dist\`.

## Prompts and responses

### Prompt 1

> Create a new Space Engineers 2 prototype. Call it The Animals of Kemik. This prototype will need the air vents and space pressurization prototype. I have models of 6 alien animals that will only be available on the planet Kemik. I will describe their behaviors and you will need to incorporate then in the game. In addition, I have some models you willl need to add as items the player can carry and use, and these items will be manufactured in the Gear Forge. Finally, I need a contract for this that will be added for available at Kemik station, and until the player completes this contract, no animal will be available. Animals will be introduced as part of this contract.  I have already created folder F:\Development\SE2AnimalsOfKemik for you to put everything in, and the assets folder in there contain all the models I have already created for you to use.
>
> The first animal is the Tricheliped (use model "alien-tripod-v4.glb"). Audio Files are in folder alien-tripod-audio. Use the cue-sheet.json as a guide for the audio files for what animation they go with.  This animal is hostile to the player and any of the NPCs in the game. It moves slowly on the surface, but can burrow down. When underground, it locates the player or an npc by the sounds the player or an npc makes and will quickly come back to the surface at the location of the last sound it heard. It has a leaping attack. It cannot survive in an oxygen atmosphere or in a vacuum. This animal will be pretty common. Once it has a successful kill, it will burrow underground and despawn. The model has animations: scuttle, leaping attack, burrow, missed attack recovery. The tricheliped can be killed with one or two hits of any kind. This animal can be captured by the animal trap described below, and contained with the animal containment described below.
>
> For the second animal (use model "alien-tree-animated.glb"). Audio files are in folder alien-tree-audio-v2, and use cues.json as the guide for which sounds go with which animations. This animal does not attract the tricheliped. I don't have a name for it, so please come up with an alien name that is appropriate to the description. This animal only moves underground. It will spawn within 50 meters of the player (we might need to adjust that after testing). Only one will appear at a time, but if the player never approaches it, it will be joined, one at a time around 5 meters from any other of these animals, by more--up to 10. When it spawns in, play the sprout animation, then switch to the idle animation. If the player gets to within 15 meters of the animal, it will attack the player and hold him for about 5 seconds and cause a large amount of damage. if the animal is injured at all, play the "ungrow" animation where it will the disappear, only to relocate somewhere else within a 30 meter radius around the target--it will target either player or npc or any animal. Once relocated, the animal will again to the grow animation, then idle, and attack when a target is with 15 meters. It will continue doing this until it is killed. It has a large amount of hit points. Its occurrence will be pretty common.
>
> Animal 3 is a special animal and will required a hitbox to can block the player or any npc. This animal will be called the "Windmare". Use model "five-legged-mount-v2.glb" and audio files "" for the Windmare. If the player has a saddle item (described below) on him, he will be able to interact with the Windmare to place the saddle on the windmare's back. Once on the windmare, the player can mount the saddle and ride the Windmare like a horse, controlling it the same as a rover. The windmare is fast, having a top speed of 40 m/s. The windmare will generally ignore the player, unless the player puts a saddle on it. With the saddle on the windmare, the windmare will follow the player around and act to protect the player with its attacks. For the Tricheliped, it will do it's stomp to attract the Tricheliped, and once the Tricheliped comes to the surface, it will ues the ground_grab_lift_crunch animation, which will kill the tricheliped. For the second animal, it will get between the player and the second animal and try to keep the player away from that second animal--but that is the only action it will do concerning that second animal. When wild, this animal will be in herds--determine a size that is as large as possible but be small enough that the game does not struggle under the processing load--please report back as to the numbers you determine, and how much we could push that in a cinematic sequence. The herd will generally just wander, but could stampede for no reason. If it does stampede, all windmares will avoid trampling the player. its occurrence will be generally uncommon.
>
> The fourth alien animal is a bird-like animal that needs a name (model "alien-bird-v4.glb").  audio design is in the zip file "alien-bird-audio-kit.zip", which contains cues.json and a readme.txt to review. it has a single leg and is beaked. Its body is about twice as large as the player and has an exceptionally long neck. It will attack and eat the Tricheliped by shoving its entire head into the ground. It generally just wanders around in small herds of 3 to 9. It is harmless to the player. Its occurrence will be common. It moves around by hopping, and is not very fast. Its hopping can create a sound that will attract the tricheliped.
>
> The fifth alien animal is pretty much a six-winged, large (about 1 meter) dragon fly (model "alien-dragonfly-v10.glb").  Audio to match the animations is in the folder "dragonfly-flight-audio-v3".   Review the Readme.txt, and use cues.json for how to map the sounds to the animations. It is harmless to the player and ignores him. It can be captured by the animal trap and contained by the animal containment. It is always in a slow flight that will top-out at about 5m/s, though can go faster in dives.  There are many animations to use for the different flight patterns.
>
> The final animal is the Kemik Leviathan (model "alien-sky-leviathan-v2.glb"). There is only one. It will mostly fly at a distance from the player, when it is seen. It will ignore the player. On rare occasions, it will dive into the ground, burrowing through the ground and returning to flight, leaving a large tunnel in its wake. The Kemik Leviathan is 500m long.  Audio in folder leviathan-audio, use alien-sky-leviathan-cue-map.json.
>
> In addition to the animals, the player will have 3 new items that he can manufacture in the Gear Forge.
> The first is the saddle (model "futuristic-saddle-v3.glb") as described above for the windmare.
> The second is the animal trap (model "wildlife-capture-pod.glb", sounds "capture-pod-activate.wav", "capture-pod-dock.wav", "capture-pod-field-hold.wav", "capture-pod-transfer.wav"). This is a small hand-held device that when thrown, it activates whenever it is close to an animal and traps that animal within its glowing sphere for 1 minute, and then release it.
> The third item is the animal containment (model "wildlife-containment-vessel-v2.glb"), audio: containment-hatch-close.wav and containment-hatch-open.wav. I need a mechanism where by once an animal is caught by the animal trap, the animal can be transferred to the animal containment. As long as the door to the animal containment is kept shut, the animal remains unharmed, but cannot escape.
> The items go in the same inventory slots on the player's inventory as the rifle.
>
> None of these animals and items will be available to the player until the player fulfills a contract that needs added to Kemik Station, but I will need a way to test the animals and items until we are ready to test the contract activities.
>
> The contract will be titled, "Animal Research Station". The description will be:
> "An animal research station has gone silent. You are tasked to investigate what happened and ensure that all specimens remain contained."
>
> As a reward for this contract, upon completion give the player 10,000 credits and access to manufacture the saddle, the animal trap, animal containment, and the Synapsis Inhibitor Relay block (a decorative block described below).  Also, once the player completes this contract, all animals will randomly roam around Kemik.
>
> With each base that this contract requires you to spawn in, do your best to "wow" me with the layout, however if this is too difficult, let me know and I'll design blueprints for you to use instead.
>
> When the player accepts this contract, you will need to spawn in the first of 3 bases and put an objective marker on it. The objective will be "Investigate research station".
>
> Place the base at least 20 km away from Kemik station, somewhere on the planet Kemik. The base will be heavily damaged, and will need a landing zone for spacecraft. Include lockers with health, suit power, oxygen, animal traps, and animal containment. Include a battery on the base for power. Add an LCD display. put buttons next to the display. Pressing the buttons will change the screen. The LCD display will start with showing information about animal trap and how it works with the animal containment. Pressing a button to change the display will give brief information about each of the six animals. Include an image of the animal on the LCD, except for the Kemik Leviathan--do not include an image of that. On a table with science equipment, include a dead Tricheliped so that it looks like it was about to be dissected.
>
> For the information about each animal, use the following:
>
> Tricheliped
> Three-legged crab-like creature that will burrows into the ground
>
> <Name of 2nd animal here>
> Tree-like creature that will rapidly grow out of the ground and wait for its prey to draw near, then strikes. If injured, it quickly returns to the soil and relocate elsewhere, close to the one who injured it.
>
> Windmare
> Very quick animal. Apparently gentle.
>
> <Name of 4th animal>
> Possibly a useless, osterich-like monpod bird, with a very annoying screetch. May be considered as a source of meat (earmuffs may be desired).
>
> <name of 5th animal>
> Insect-like flying creature. Rather terrifying at site, but seems to be generally harmless.
>
> Kemik Leviathan
> Little is known at this time. Size estimates are for about 500m in length.
>
> Also include in a container somewhere datapads with the following lore:
>
> Datapad:
> Some of the specimens found are just incredible--like nothing I have ever seen before. Just today, Dr. Malcom brought in this strange, tree-like creature. Your first thought is that it is just a large plant of some kind, but it seems to have a mind of some type--and appears to even hunt after prey.
> Anyway, the main containment facility is nearing its capacity. I have asked headquarters about either expanding or perhaps just creating a large containment camp around the facility for the livestock. For some reason, they aren't very interested. It seems the Big One is their main focus.
>
> Dr. R. Kellisburg
>
> Datapad:
> Renegades have approached and demanded our surrender. The want to claim this facility for themselves. Dr. Kellisburg freaked out and in trying to get them to go away, told them about the other two sites. He almost blurted out about the Big One--I have no idea how bad that would be if the Renegades got ahold of that. Even so, they now know about the animals we've been capturing, and know about the windmares.
>
> Dr. D. Malcom
>
> Datapad:
> The archealogical site uncovered something incredible! It seems to be a massive creature of some type--they so far know very little about it. Due to its size, and that we're on Kemik, we've catalogued it as "Kemik Leviathan". The diggers nicknamed it, "The Big One", and it is alive! It seems to be dormant at the moment, but they started getting readings that it might be waking up, so Dr. Kellisburg quickly had a synaptic suppression field set up to keep it in place, and he expects to get a larger permanent machine in place by the end of the week.
>
> J.S.
>
> Once the player has read at least one of the datapads, change the object to a location at least 10km away (and farther away from Kemik Station). Change the text to "Investigate containment center". Here, place the second of the three bases. This base will be in much better condition than the first. Include a landing pad, and lockers and containers that contain health, suit power, oxygen, animal traps, animal containment, a few rocket launchers, several rockets, and a couple of saddles.
>
> This base needs to be significantly bigger than the first.
>
> Use the Air vent and ship pressurization prototype to add an airlock into the base. Inside the base, include sealed rooms large enough for each of the first five animals, each with an airlock into the room. Inside the base will be an oxygen atmosphere, but in the rooms with the animals the air will be the same as the air of Kemik. Each of these sealed rooms will need windows so that the animals inside can be seen without being interacted with. None of the animals will be able to leave the sealed rooms or to go into the ground. The tree-like animal will remain in its fully grown state and will only attack if the player enters the room with the animal--the same for the Tricheliped. The room with the tricheliped will contain as many of these animals as is reasonable. Create a puzzle that the player will need to pass through the room with the Trichelipeds to proceed through the rest of the base. The puzzle is solved by depressurizing the room to a vacuum, or by pressurizing it to oxygen, as either of these kills all the Trichelipeds. Or the player could just enter and kill them all himself, though the Trichelipeds will then attack (but they will not be able to burrow).
> Design the layout such that the last animal the player encounters is the windmare.
>
> At the entrance to the base include 3 NPCs that attack the player on sight. place 1 or 2 npcs throughout the base to attack the player, but the npcs can never spawn in a room with an animal, and the tricheliped room should be locked, away from the NPCs.   Once the player enters the base at the entrance through the air lock, spawn several large warheads on the player's ship and detonate them, then spawn 2 npc's beside the remains of the player's ship.  There should also be a survival kit just inside the entrance where the player will respawn at should he get killed.
>
> In various lockers and containers, include various datapads that includes the following lore:
>
> Datapad entry:
> I have no idea what is wrong with Dr. Kellisburg. Why does he insist we put every animal we find into containment. Some of these beasts are quite deadly. We should just kill them to keep Kemik clear. These beasts had been locked away, deep underground for millenia and now our curiosity got the better of us. We are all doomed.
>
> Dr. Z. Doomsayr
>
> Datapad entry:
> These windmares are absolutely amazing creatures--and incredibly fast. They seem very gentle toward me--I think it may even be possible to domesticate them. I designed a saddle, and was able to get it on one, and it didn't seem to mind. I might see about setting up a corral outside and see how it will take to being ridden. I want to ride the wind.
>
> Dr. Katherine Harbinger
>
> Datapad entry:
> Dammit! Dr Kellisburg just couldn't handle it--it blurted out about the Big One, and now they've taken him to the archealogy site. If someone finds this--maybe there's still time--you need to hurry and stop them from releasing the Big One. There's no telling how bad it would get if that monster got loose. At least Dr. Kellisburg can't disable the suppression relay on his own, and the renegades are in for a suprise if they try to figure it out for themselves. As it stands--I'm done for. I can only hide here for so long before the renegades find me.
>
> J.S.
>
> The room with the windmares needs to be a vast room with as many windmares that will fit in the room as possible and reasonable. spawn small warheads just outside the far wall, far enough away that only the wall will get destroyed and no animal--keep the animals away from that wall as well. This part needs to be underground, which the rock between the back wall and the surface small enough to provide a clear path for the animals to escape. However, create a puzzle for the player and use the objectives where the player will need to figure out how to arm the warheads and detonate them.
>
> Once the player detonates the warheads, a path should now be clear to the outside; change the objective to "Saddle the windmare." with the objective marker being in this room. All windmares should remain in the room. Once the player saddles a windmare, change the object to "Mount the windmare". Once the player mounts the windmare, take control away from the player. Set the new objective about 5 km away and farther away from Kemik station. The new objective will be "Investigate the Leviathan containment". Then, have the entire herd of windmares go into a stampede and travel to that objective with the player riding his windmare.  When the stampede starts, for the game music use the file in folder "ambiance" called "Stampede of the Mustangs", which is about 3 minutes long, so be sure the trip to the objective takes longer. Have the background music be silent after "Stampede of the Mustangs" is done playing, and not resume with more music until the next battle starts. Include some cinematic camera views during the trip, but do not give the player any control until the objective is reached. Make sure to check the pathing so as to not run into problems on obstacles.
>
> At the final base location, Include a small station with a survival kit--and make this a spawn point for the player should he be killed. Have a small drone ship that has one gatling gun attack the player.   The windmare will not take damage until after the contract is complete.
>
> Have the drone ship target whichever is closer to it, whether windmare or player, and have the windmare intentionally try to keep closer to the drone than the player to draw the drone ship's attention. Be sure to include health, suit power, and oxygen in lockers and containers for the player.  using the music "The final Countdown" as the background music for this attack, but only one playthrough of the song--allow for normal music play after the song is done. Once inside, design a large freight elevator that uses wheels to stabilize it and atmospheric thrusters for up and down travel and have the elevator shaft go down deep. At the entrance to the base and to the elevator have npcs attack.
>
> The windmare will assist the player and attack and do a lot of damage, and until the contract is complete, the windmare will take no damage. Include some windows on the way that will show parts of the Kemik Leviathan, which will be unconscious and completely underground. At the bottom of the elevator shaft, have additional npcs attack the player.
>
> Once the player has cleared the npcs, he will be able to see a device (model "relay-07.glb"--"relay-07-integration.md" provides instruction, active-hum.wav is the sound to use for when the device is active ) that is linked to the Leviathan. This device is keeping the Leviathan disabled. You can make it a block available to the player as one of the rewards for completing this contract, but it is decorative only.  Call the device a "Synapsis Inhibitor Relay". Once the player disables or destroys the device, the leviathan will be freed--with some rumbling, have the leviathan move quickly through the rock and maneuver to come up immediately in front of the player--through the player onto the ground and back a bit away from where the leviathan comes up in front of the player. Have the leviathan continue up and start flying into the sky, orbiting around above the player until the player can get a good view of it, then have it fly away. Once the leviathan is in the sky, update the contract as complete, then play as the game music the file in folder "ambiance" called "Horizon's Triumph".
>
> Make sure direct access to the device is difficult, if not impossible, and create a puzzle by which the player must complete to disable the device.  Do not make it clear to the player that disabling the device is what will free the leviathan, but give hints that this is what the player needs to do.
>
> In the README for this project, include this full prompt, and add any additional prompts and your responses that may occur.
>
> When I run play-through tests, I will start with testing out the six animals to ensure their behavior is what I am looking for, then I will test each phase of the contract.  There will likely be multiple iterations to fine-tune this prototype.
>
> Create language localization for the supported languages: English, Brazilian Portuguese, Czech, French, German, Italian, Polish, Russian, Simplified Chinese, Slovak, Spanish, Turkish. I have no way of validating the languages other than English, so be sure they are correct.
>
> Be sure to save progress on the contract when the game is saved and load it back when the game is reloaded.   When the player goes back to Kemik Station to collect his reward, include with the rewards a datapad that just has the following text:
>
> Thank you for playing my prototype!
>
> Prototype by Confederate in Blue
> Code by Claude Code
> Models, animations, and sound design by Meshy.AI
> Music score by Suno
> Story and lore written by Confederate in Blue
> Play tested by Confederate in Blue

### Response 1 (summary)

- Names chosen: **Vorathorn** (the tree), **Skrillhop** (the bird), **Glimmerwing** (the dragonfly).
- The Windmare's sounds were taken from `mount-audio-pack.zip` (the file name was left blank in the prompt).
- Delivered first, for testing the animals: everything under "State of the work" marked as written.
- Herd size: see `CHANGELOG.md` and the plugin log, which reports frames per second against the number of models drawn.

### Prompt 2

> Yes, add it to the SE2Plugins\launch.cmd

### Response 2 (summary)

- Added `SE2AnimalsOfKemik.dll` to `F:\Development\SE2Plugins\launch.cmd`, so it loads together with the other plugins (Air Vent among them).

### Prompt 3

> I added the missing audio files, go ahead and add those in.  On the Vorathorn, allow only one to attack a target at a time.  When multiple had grown, all would try to attack me.  Also, instead of hold the target (like the player) in place, when the vine successfully captures its target, have it pull it in, and then give it a few seconds of grace before the target can be attacked again.  The windmares hoofs would clip through the ground while walking, plus multiple windmares were clipping through each other.
>
> Too many Skrillhop  spawned in together--they need to be few.  Also, I need to redo the Skrillhop  sound design--it is atrocious--I will give you new files--don't let this go to publish without getting those all changed.
>
> When I captured a Tricheliped, it continued to make walking sound--the animal should cease making sounds when trapped or in containment.
>
> When the trap releases an animal--have it's bubble drop, and despawn--but set capture time to twice as long (it can only capture once).
>
> When the windmare were walking, they looked like they were sliding--they were moving at a different rate than the legs were.
>
> When the player mounted onto the saddle on the windmare, the player is inside the windmare--the player needs to be seated in the saddle.  In 3rd person, player looks like he is floating above.  When I switched back to 1st person the player was then in the too-high position like in 3rd person.  Treat the saddle as if it were a cockpit and seat the player like he would be seated in the chair of a cockpit or control station.  Also, mouse right/left is turning the player while not turning the horse.  have mouse right or left guide horse right or left.  Can you add turning animations to the windmare, too?  A dismount dropped the player straight down, clipping the windmare.  Have the player instead drop to the left side of the windmare so as to not clip it.
>
> Also, add a way to remove the saddle, which returns the windmare to its wild state.  I found that it tends to follow pretty close, and I might not always want that.   Make it possible to hitch the windmare to a stationary grid.
>
> Go ahead and give all animals a body.  Allow the NPCs to see them.
>
> What do you mean "and may hitch"?

### Response 3 (summary)

- "May hitch" = the game may stutter for a moment while the Leviathan's tunnel is cut out of the planet.
- Done: the real sprout / ungrow sounds; one Vorathorn per target, pull-in and grace; Windmares stand on the slope under
  them and keep apart; gaits matched to the recorded steps; small Skrillhop flocks; caught animals are silent; the trap
  holds two minutes, catches once and is gone; the Windmare goes where the rider looks, bends neck and tail in turns;
  dismount to its left; saddle off (Control + Numpad 6); tie up (Shift + Numpad 6).
- In work: bodies for the animals, NPCs seeing them, and the rider seated as in a cockpit.

### Prompt 4

> I've added this to github.  We are not yet publishing this for public release, however, each time you make changes, finish up by committing the changes and pushing--after you have finished giving your entire response.  Once we publish, this will revert to where I will be the one committing.
>
> Can you fix the animation of the windmare gallop for that longer stride?
>
> When the Vorathorn pulls in its prey, the vine needs to pull in with it.
>
> I went crazy adding animals and I did not notice an issue.  Check the logs

### Response 4 (summary)

- Gallop: stride doubled by `Art\stride.py` (0.9 m to about 1.75 m), step rate up to 3.2 times the recording.
- Vorathorn: the vine is made as long as its prey is far, and draws in together with its catch.
- Log of the big test: 318 Windmares among 391 models still averaged 60 frames a second; the animals took 4 to 5 ms of
  each tick; single frames of 0.1 to 0.2 s came with the Leviathan's tunnel. 40 Windmares cost 0.5 ms a tick.
  Suggested: herds up to about 40 in normal play, 100 to 150 for the cinematic ride, 300 if short stalls are accepted.
- Changes are committed and pushed after each round until the prototype is published.

### Prompt 5

> Okay.  We will probably never exceed 150.  keep to about 40 in normal play, and for the cinematic run, let's go all the way to 150.   I'm not concerned about possible sliding above 24 m/s.  That's probably fine.
>
> Can you set me up for a special test run to get the leviathan to do a dive into the ground, then comes back up close to and in front of the player as it head back into the sky?  I want to see how that works out and looks.
>
> Go ahead and work on the open items (bodies, NPC site, and cockpit seating) from last round as well.

### Response 5 (summary)

- Herds: 40 by default (`WindmareHerd`), 150 for the contract's ride (`WindmareStampedeHerd`).
- Control + Numpad 2: the Leviathan's dive-and-breach test run.
- Seating: first version with a real seat of the game on the Windmare's back (see Known limits). Bodies and NPC sight
  are to follow by the same means (a small grid per animal) once this one is proven in the game.

### Prompt 6

> I added "an_eerie_screetch_fr_#2-1798769311179.mp3" for the shriek of the Skrillhop, "and One_thump_of_a_one-l_#2-1798769392568.mp3" for one hop.  for the other animations, you can use the existing audio for now.
>
> Test ride on the Windmare--when I held Alt and moved the mouse, the windmare should not move in that case--that is only for direction to look.  Only if I move the mouse right or left should the windmare move to the right or left.  Position looks about right.
>
>  I tested the Leviathan breach only 10 m in front of the player. I want the orientation of the leviathan to be the back side of the leviathan be what is facing the player.
>
> When the Leviathan goes into its dive, it needs to hold the part where the wings are folded into its body use the dive animation, and through rough also.  it should not unfold its wings until it has completely left the ground.  Also, the rumbling for the burrowing of the leviathan should continue to be heard for the entire time the leviathan is underground.  It would cut out and then jump-scare me as it emerged from the ground.  The jump scare was fine, but I want a more consistent rumble.

### Response 6 (summary)

- Skrillhop: the new shriek, and the new thump at every landing (the old hop loop is no longer played). Its other
  sounds are still the old kit's, for now.
- Riding: Alt held = looking about only.
- Leviathan: the log showed that the 10 m setting had been refused (the least allowed was 20), so that run was at
  150 m; any distance is allowed now. It rises in a straight line out of the one spot with its back to the player;
  the wings fold about two seconds before it meets the ground, stay folded under it, and open once the tail is out;
  the rumble loops, louder, for as long as any of it is underground. Ground within 6 m of the player is not dug away.

### Prompt 7

> I like the rumble now--it does appear to move with the leviathan.  However, as the leviathan exits the ground, it needs to be completely vertical--heading straight up into the sky.  As it is, it comes out of the ground with the player inside it.  I also think we can increase the frequency under which it does those random dives into the ground and comes back up--still rare, but more frequent than currently.
>
> Let's make it so that once a windmare is saddled, the interaction key (normally "F") can be used to mount it.  You will need to set an interaction area for the entire area of the saddle for an indication of the interaction area.
>
> When the player is riding the windmare--player is slightly offset tot he right. he needs to slide about the width of his leg to the left.   I did have to move the seat forward about 0.2.
>
> The control seat is visible in 3rd person--will you continue to need to use that?  If so, can you make it invisible?
>
> Also--proceed with the bodies and NPCs, if able.

### Response 7 (summary)

- Leviathan: its folded-wings clip was recorded for level flight and pitches the whole animal 86 degrees nose down;
  on a path that already points up that laid it flat through the player. The pitch is now taken out of every clip,
  so it leaves the ground vertically. `LeviathanBreachDistance` now counts from its back (45 m from its middle line).
  Random dives: every 12 minutes on average instead of 30 (`LeviathanDiveMinutes`).
- Saddle: the seat is still needed (it is what makes the game seat the player), but it is now a block of the plugin's
  own that is never drawn, with the saddle as the place to get in (F). Seat 0.125 m further left, 0.2 m forward.
- Bodies: the nearest Windmares are solid (see Known limits). Other animals and NPC sight: not yet.

### Prompt 8

> Review the logs.
>
> Placement on the windmare mount looks good, now.  However, when I switched to 3rd person, the camera needs to show up a little further back--behind the player and lower--just above the head of the player, so that the user can see his player.  Also, there were problems with right-left movements with mouse.  Keyboard seemed to work fine, but mouse either didn't work at all, or got stuck in one direction, stopping for some unknown reason.
>
> The solid body of the windmare seems good.  However, I collided with another windmare and that caused an explosion.  There should not be an explosion.  When the collision occurred and caused the explosion, the player was thrown from his mount (which is correct), but the player could not remount the windmare.
>
> This is the first time I tried killing animals.  I killed a Skrillhop, and they just despawned immediately.  Add a death animation, or at least ragdoll the model, and despawn based on what you do for the Tricheliped.  The death of the Tricheliped was perfect.
>
> The death of Vorathorn was good.  It was pretty tough to kill, which seems about right.  Also, I said to limit the max in a group to 10--make it 15, with no variation--start with one, but steadily increase as presently.
>
> The glimmerwing also just despawned upon being killed.  It needs to just ragdoll to the ground.
>
> I was finally able to kill a windmare--they are a bit too tough, but it's not bad.  However, when killed, they just vanished.  Either build a death animation or ragdoll them.
>
> Even though there is only one Leviathan, generally keep it within the player's viewing range at all times, but only while on Kemik.  However, it should be able to fly anywhere within that range, including directly overhead, as well as at maximum viewing range.  So, after the contract has been fulfilled it wil lhang around, but if the player loads from a save, the leviathan needs to spawn in quicky if the player is on Kemik.
>
> Finally--a correction for later--I had named Kemik station as the source where the contract will need to be and where you get your reward.  It needs to instead be at Dustspire Junction.

### Response 8 (summary)

- Logs: no errors from this plugin. Every time the rider was put out of the saddle the game had seated them first; the
  game puts a rider out of a seat whose block is damaged, and the boxes had damaged each other in the collision. The
  crash report the game sent when it was closed came from the Animals of Verdure plugin (it unsubscribes from a
  character that is already being taken apart), not from this one.
- Collision: the boxes can no longer be damaged (own fragility definition, no deformation, no destruction, and the
  seat takes a rider whatever state its block is in); while riding only the mount is solid; riding into another
  Windmare faster than 14 m/s throws the rider (`WindmareThrowSpeed`), slower than that the mount slows down. A box
  the game damages all the same is replaced, and the log says so.
- Mouse: the mount used to follow the camera's direction, and the seated third-person camera follows the mount, so the
  two chased each other. Now the mouse's own sideways movement turns the mount (`RideMouse`).
- Third-person camera while riding: behind the rider, just over their head (`RideCameraBack`, `RideCameraHeight`,
  `RideCameraPitch`).
- Deaths: Windmare and Skrillhop keel over, the Glimmerwing tumbles to the ground; they lie for 40 s like the
  Tricheliped. Windmare health 400 -> 300 (`WindmareHealth`).
- Vorathorn groves grow to 15.
- Leviathan: flies from place to place anywhere within 3000 m of the player (`LeviathanDistance`), overhead
  included; it is put back in range if the player is suddenly elsewhere; with roaming on it appears within a second.
- Noted for the contract stage: the contract is offered and rewarded at Dustspire Junction, not Kemik Station.

### Prompt 9

> I went to post-contract and the frequency of occurrence of the Tricheliped is way too frequent. I was constantly attacked by them. having multiples together for an attack is fine, but once the group is killed they need to give the player a break--perhaps 15 minutes.
>
> concerning the saddle on the windmare--there is no visual indicator for the interaction box on the saddle when it is mounted on the windmare--that needs to be there.
>
> Turning with mouse is working, but it is too quick and sensitive--need to slow down the turning.
>
> I don't know what to make of this--while I was mounted on a windmare it ran over a tunnel made by the leviathan and did not fall into it. That isn't right.
>
> when riding the windmare, it collided with rocks and things way too easily--can you add some intelligence to the windmare that it will jump over or go around obstacles instead of blasting those obstacles to smithereens?

### Response 9 (summary)

- Trichelipeds: they were topped up to six every second. Now a pack of 2 to 4 comes up together, and once all of it
  is dead or gone none come for about 15 minutes (`TrichelipedPackMin`, `TrichelipedPackMax`,
  `TrichelipedBreakMinutes`; `Trichelipeds` is gone from tuning). Numpad 2 still summons one at once.
- Saddle: when you aim at the place to get on, the saddle on the Windmare lights up as the game's blocks do (new
  feature "The saddle lights up", `Game\Glow.cs`).
- Mouse: a third as sensitive (`RideMouse` 0.0008), eased in, and never faster than A and D turn the mount.
- Tunnels: the mount used the planet's surface as the generator gives it, which knows nothing of what was dug. It now
  stands on the ground as the game's physics has it: where the ground is gone it falls, lands on the tunnel's floor
  and walks on down there. Coming down faster than 16 m/s throws the rider and hurts both (`WindmareFallThrow`).
- Obstacles: the mount looks ahead (further the faster it goes), jumps what is lower than about 2 m, goes round
  what is taller on the side that is more open, and slows down and stops in front of what it can do neither with
  (`WindmareJump`). Rocks and trees are read from the planet's own list (`Game\Woods.cs`), since the game only
  makes them solid close to a moving body. If its box is caught on something all the same, the mount is held back
  to where the box is instead of ramming through.
- The log of the last round showed the boxes still being damaged by rocks ("60 % left", "0 % left") although their
  definitions allowed none: the game takes a share of a block's health per crash, whatever its health is. The
  plugin now skips the game's damage to its own two blocks (new feature "Windmare boxes take no damage"); replacing a
  damaged box stays as the fallback.

### Prompt 10

> I tested it, review the logs.
>
> I have decided to go with the remaining Skrillhop sounds as is.
>
> I am seeing animals walk over empty space.  They are walking over a hole made by the leviathan.  This is a problem since walking animals should fall in such a case.  If you cannot have the animal fall, then make sure they don't over the hole.
>
> I just noticed a small issue--when riding in first person, I would like to be able to see the head of the windmare in front of me.  I am not seeing it.
>
> Decrease the frequency of the occurence of the Skrillhop.
>
> Decrease the frequency that the windmares would stampede
>
> Increase the limit to the number of Vorathorn  in an area to 30, and allow them to spread out more.
>
> Saddle interaction box look right.

### Response 10 (summary)

- Logs: all eleven features on, no errors, and no box was damaged any more. Four times the log says the Windmare came
  down hard and threw the rider (17 to 33 m/s). The one pack of Trichelipeds came and none after it.
- Skrillhop sounds: kept as they are; nothing stands in the way of publishing on their account any more.
- Holes: animals walked on the planet's surface as its generator gives it. The plugin now asks the planet's rock
  where it is dug away (new feature "Animals know where the ground is dug away", `Game\Holes.cs`): walking animals stop
  at an edge and go along it, herds turn aside, nothing comes up over a hole, and an animal whose ground is dug from
  under it falls to the hole's floor (a long fall hurts or kills; a Vorathorn moves away).
- First person: the Windmare's head was there, but about 25 degrees below the horizon as seen from the saddle, under
  the view. Seen through the rider's eyes it now carries its head 0.45 m higher (`RideHeadLift`).
- Skrillhops: one flock at a time (was two), it leaves after about five minutes and the next comes about six minutes
  later (`SkrillhopHerds`, `SkrillhopStayMinutes`, `SkrillhopMinutes`).
- Stampedes for no reason: about every 20 minutes for a herd (was 6; `WindmareStampedeMinutes`) and shorter (12 to
  24 s, was 20 to 40), so a herd is not out of sight after each.
- Vorathorn: up to 30 in a grove (`VorathornMost`), each new one 5 to 14 m from another (was 4 to 6;
  `VorathornSpreadMin`, `VorathornSpreadMax`).

### Prompt 11

> I think the view of the windmare's head to the player in first person will show better if the player is leaned forward into a different angle--leave the seat position the same, but pitch the player forward a little so the windmare is more apparent in the player's vision.  However, it also seemed to work about right when I set the "RideHeadLift" to 20.
>
> I rode a windmare, then switched to flying a grid, and when flying the grid I encountered issues with the mouse--it kept pulling to the left on steering the ship, but was fine when I left the ship.  Event exiting the game and reloading did not fix the issue.

### Response 11 (summary)

- The rider now leans forward: 12 degrees (`RideLean`, 0 to 40, read again while the game runs). The seat stays where
  it is; its invisible box is tipped about the point the rider sits on, and the rider and their view with it. The
  camera behind the rider is tipped back by as much, so that view is as before.
- `RideHeadLift` 20 was never used: it was outside what the plugin took (0 to 1), and one such number made it drop
  the whole file ("tuning.json holds a number that makes no sense"). What was seen in that session was 1 (the number
  before it), and after 09:56 it was 0. So "about right" was a head carried 1 m higher. The built-in number is now 0.7,
  which with the lean comes to about the same picture; it may now be up to 3.
- `tuning.json`: one number that can't be no longer costs the whole file. It is left out, the rest is used, and the
  log says which number and what it may be.
- The log now says once a ride where the rider's eyes are and how far under their level the Windmare's head is, so
  the next adjustment is made from a measurement.
- The ship pulling to the left: not the Windmare. In the session after the restart no animal was ever called, and
  nothing of this plugin is in a ship's steering. The Joystick plugin is: it flew the ship at that time ("Flying with
  the joysticks (target-based gyro)"). Read just now, both Sol-R sticks give the middle value, 32767, for every axis:
  they send nothing until they are first moved. The right stick's twist is calibrated to rest at 55500, so 32767
  reads as the twist held about 78 % to the left, and the ship turns left as long as you sit in it. Fixed in
  `SE2Joystick` (`Joy\JoyDevices.cs`): a stick counts only once it has sent a position of its own. That change is
  deployed but not committed (that repository is committed by its owner).
- The riding camera can no longer take a ship's camera for its own: what it once knew as the saddle's is only trusted
  while it still looks at that same saddle, and a grid of more than one block is never a saddle.
- The line "A Windmare's body couldn't be taken away" on leaving a world is gone: the world was gone already.

### Prompt 12

> Everything seems to work well.  Have you done the part of being able to produce the trap, containment, and saddle from the Gear Forge, yet?  Also, I tested the trap and containment process--the containment starts open, but it appears to behave as if start position was closed, even though visually it was open.  The process of moving trapped animal into containment seems to work fine-can you now put an interaction indicator on the trap, and when holding the trap, then put an interaction indicator on the containment, so that "F" (for interaction) can be used all the way through?

### Response 12 (summary)

- Gear Forge: not yet. Trap, containment and saddle are still on the test keys and drawn by the plugin; making them
  real items with Gear Forge recipes (and locking them until the contract is done) is the next stage.
- The containment that looked open but counted as shut: the model rests in the last frame of its hatch movement,
  which is the open hatch, and a new containment was shown resting. It is now shown at the start of that movement:
  shut, as it counts. The trap had the same fault (it rested with its field up, 1 m across, before it had caught
  anything); a trap now shows no field until it catches.
- F all the way through: the trap or containment you aim at, within 5 m (the game's own reach), lights up with the
  game's highlight, as the saddle does, and F uses it: pick up a trap from the ground; with a full trap in hand, F on
  a shut, empty containment moves the animal in; F on a containment otherwise opens or closes its hatch. New feature
  "Trap and containment light up and take the use key".
- How F is read: the game only listens to its use key while something of its own is under the crosshair, and a thing
  the plugin draws is not that. So the plugin reads the key itself (`interact` in `keys.json`, F). No text prompt is
  shown next to the crosshair yet, only the highlight.
- Checked without the game: the whole sequence (place, throw, catch, pick up, move in, open, close) with aiming and
  F only; a containment is not lit from 12 m or when looking past it.

### Prompt 13

The trap no longer has the activated animation it used to have--but that's okay. it should show that activated sphere (where it is ready to capture) when it is thrown, like a grenade. Right now pressing left mouse button to throw it does nothing, and it should be held in the player's hand like a grenade, not in front of the player, unless it has trapped an animal and the player is carrying it for containment. So, when the player holds mouse down, show an indicator like the grenade as to where the trap will land, then when the player releases the mouse, throw the trap. This also means that no other item can be in the players hands.

Add a collider to the containment. Make both containment and trap as destructible as a rifle, if a rifle is destructable. Also, a similar "throw" mechanism (as the trap) would be a good way to drop the containment instead of needing a special key. The "throw" range should be so short that an indicator is not needed to show where it will land, which should be right in front of the player.

Let's go, make them real items.

### Response 13 (summary)

- Trap, containment and saddle are now items of the game: an item, a Gear Forge recipe (Tools tab) and a thing that
  lies on the ground when dropped, each; 55 definitions and files, written by `Art\itemdefs.py`. Trap and containment
  are hand tools as well, built from the frag grenade's own parts, so holding, aiming with the left mouse button, the
  line to where it lands and "nothing else in the hands" are the game's own.
- The throw: at the moment the game would make the flying thing, the plugin takes the path the game predicted (the
  same one its line is drawn from) and the plugin's own trap flies it, field up from the start, and stays where it
  ends. The containment is thrown at 4.5 m/s with no line and unfolds where that ends, at least 2.6 m ahead of you.
  The game takes the item from the inventory itself, as it does a grenade.
- In the hand: the trap without its field; the containment folded, a tenth of its size. New models for that, made
  from the animated ones held in one frame, each with a box to collide with (`Art\items.ps1`). Inventory pictures
  rendered from the models.
- The containment is solid: a third block of the plugin's own (never drawn, 1.25 x 1.5 x 2 m), kept where the
  containment stands.
- Destructible as a rifle: a rifle on the ground can't be destroyed (read in the game's code: bullets pass through a
  dropped item, an explosion pushes it). Trap and containment are the same.
- An empty trap on the ground goes back into the inventory with F. Saddling takes a saddle from the inventory, taking
  it off gives it back (with no room in the inventory it stays on). Numpad 4 and Numpad 9 now hand out items for
  testing.
- From the review of the new code: a trap or containment thrown away from Kemik would have left the inventory and
  gone nowhere - there they are now not thrown at all; the containment's box stands still instead of being held in
  place, and a mount goes round it; a throw that ends on a wall drops to the floor; the plugin's messages, which
  nothing showed until now, come up as notifications of the game.
- Checked without the game: the whole set of world definitions loads with the items in it (a mistake there would
  stop every world from loading); the Gear Forge's Tools tab, the tool table and the dropped-item table hold the new
  entries; throw, flight, landing, pick-up, placing and the saddle item run in the offline simulation. Not yet seen
  in the game.

### Prompt 14

The trap in the player's hand is just a purple blob--it appears to be missing the mesh or something--same with the containment.  Throwing looks good, though.

A good option for dropping the trap that is holding an animal is 0 instead of num-6, since 0 normally clears the hands anyhow.  And if the player is holding something else when he picks up the trap with an animal, clear the hands and don't let the player carry anything else.

On the containment, have the door open/close interaction be just at the door, while the rest of the containment object can be used to pick back up the containment, even if an animal is inside. If there is an animal inside it, then block the player being able to put the containment in inventory--he can only carry it in front of him--so if he uses 0 or changes tools and an animal is in the containment, drop the containment.

I would like the saddle also be something that can be held--can you have it held with two hands?

I got a crash when I hit ctrl-right mouse with the trap select in inventory.  I was trying to drop the objects to see them as floating objects.

### Response 14 (summary)

- The crash (read from the game's log): a dropped item takes its size from a "pickup" box on its model, and the
  plugin's item models had none - the game fell over making the dropped trap, and the saddle the second time. All
  three have that box now. The offline check of the definitions looks for it from now on.
- The purple blob: the item models used the materials of the animated models, which are drawn the way characters
  are; on a model without bones that comes out purple. They have materials of their own now (the same textures,
  drawn as the game's tools and blocks are).
- 0 puts down what you carry (Numpad 6 still does). Picking up a full trap empties your hands; a tool taken up while
  you carry puts the carried thing down.
- Containment: the hatch opens and closes only at the hatch; the rest of it takes it along - empty into the
  inventory, with an animal inside carried in front of you (never into the inventory), put down by 0, by a tool
  taken into the hands or by sitting down. A prompt by the crosshair (the game's own) says which of the two you are
  aiming at.
- Saddle: a hand tool now, held in both hands with the game's hold for the hand drill; the left mouse button puts it
  on the Windmare before you.
- Checked without the game: the game's definitions load with all of it; hatch against body, folding, carrying,
  putting down and the hands rule run in the offline simulation. Not yet seen in the game: everything above.

### Prompt 15

Everything is looking very good and seems to be working well.  The only thing I have at this point is When the player has a saddle in hand, he should be able to use the interaction key ("F") to mount the saddle on the windmare, so only when the player is carrying the saddle, have and interaction indication on the entire windmare.

### Response 15 (summary)

- With the saddle in the hands, a Windmare without a saddle that the player aims at (its whole body, head to the root
  of the tail, within the game's reach of 5 m) lights up as the trap and containment do, the prompt by the crosshair
  says "Put the saddle on", and F puts it on that Windmare. Without the saddle in the hands a Windmare does not light
  up. The left mouse button still saddles the nearest one.
- Checked in the offline simulation: nothing lights up without the saddle; flank and head do with it; not from 9 m or
  when looking over it; F saddles and takes the saddle from the inventory. Not yet seen in the game.

### Prompt 16

I cannot put the saddle on the windmare.  With it in hand, it displays a message that I need it in inventory, even though it is in inventory.  It shows an indication that left-mouse button will throw the saddle, and neither "F" nor left-mouse button do anything.

### Response 16 (summary)

- The plugin's log shows the prompt and both keys arriving, and each time the answer "You need a Windmare Saddle in
  your inventory": the saddle was not found. A character has several inventories, and the plugin only looked into
  the first one; an item that comes back from the ground or out of a save need not be in that one. Taking and giving
  items now goes through all of the character's inventories, and the item is found by its id. The log says once
  which inventory the first saddle came out of, or, if it still finds none, what the inventories hold.
- Ruled out without the game: that the game holds the item as a second copy of its definition (the offline load of
  the game's definitions shows one and the same).
- The hint "throw" for the left mouse button with the saddle in the hands stays for now (see the known limits).
- Not yet seen in the game.

### Prompt 17

I tested it, review the logs.

When I put the saddle on a windmare, I would like that to go onto a save, such that when I load from a save, the windmare is still available with the saddle.

I was able to put the saddle on the windmare, but the saddle also remained in the player's hands--the hands need cleared and the saddle removed from inventory when the saddle is put on the windmare.    I do see that it did correctly get removed from inventory.

Has the Synapsis Inhibitor Relay block  been added to the game yet?  If not, go ahead and add that so I can review it, then I think we'll be ready to start working on the contract--is that correct?

### Response 17 (summary)

- The log: the saddle was taken out of the first of the character's five inventories and the Windmare was saddled.
  (So the fault of the round before was the old way of asking for "the" inventory, not the saddle lying in another
  one.) Later clicks with the empty saddle tool still in the hands gave "You need a Windmare Saddle".
- The hands are emptied when the saddle goes onto a Windmare.
- Saved games: saddled Windmares (where they stand, which way they face, whether they are tied up), containment
  vessels that stand (open or shut, with the animal inside) and whether animals roam come back after loading. They
  are written into the world itself - the name of one more invisible box deep under the ground - so every save,
  autosave and copy of a save has its own. They also come back when you leave Kemik and return. Tested in the
  offline simulation (written down, everything cleared, read back: the same Windmare at the same place, the
  containment with its Glimmerwing).
- Synapsis Inhibitor Relay: had not been added; it is now a block of the building menu (Decor > Interior), built
  the way the Jukebox prototype's block is. The offline load of the game's definitions shows it with 4 x 8 x 4
  cells, 340 kg, its recipe, its place in the menu and a mount point on its underside. It shows the relay with its
  lights on and hums when it has power; it does not move (see the known limits).
- On starting the contract: yes. What is still open from before it - locking the items, the block and the animals
  until the contract is done; NPCs seeing the animals; the twelve languages - belongs to the contract work or comes
  after it.
- Not yet seen in the game: all of the above.

### Prompt 18

Yes, I want the new block animated.   I tested and all looks good, let's proceed with the contract as you suggested.

### Response 18 (summary)

- Relay block: its lights move now. A block's own model can't move, so the model was split by what the movements
  move: the cabinet (25,034 triangles) is the block, the lights (1,204) are a second model the plugin draws on every
  relay - "activate" and the hum with power, "disabled" and silence without. Not yet seen in the game.
- The contract, first part, as suggested: offered at Dustspire Junction, the first base, its datapads. How the
  game's own contracts work was read first: each is tied to a mission world made beforehand in the editor, so this
  contract is run by the plugin (accept with Numpad 6 at the terminal, own marker, own progress in the save), and it
  is not in the terminal's list. Said plainly as a limit; getting it onto the board is open.
- Research Station KR-1: 113 stock blocks, planned in plain code (`Station.cs`) from the measured cells of the
  game's blocks, so that an offline test can check it: no two blocks in one cell, all blocks touching, every locker
  there. Lockers with medkits, suit power, oxygen, traps and containments; a charged battery; a wide screen with
  two buttons and seven pages (five pictures rendered from the models); two tables with a dead Tricheliped; a
  container with the three datapads; a landing pad; damage by missing and half-built blocks.
- The datapads are seven items of their own (all the lore, letter for letter; the second base's and the thank-you
  one are made already). Opening one of the first three moves the objective on to "Investigate containment center",
  11 km or more further and farther from Dustspire Junction.
- Test keys: Control + Numpad Decimal (next step), Shift + Numpad Decimal (objective 300 m ahead).
- Checked offline: the station's plan; the contract's steps against a stand-in world (33 checks: offer, accept,
  distances of 23.8 and 14.0 km, building once, buttons, pages, a datapad read, save and load, test keys); the game's
  definitions load with the seven datapads; all 19 features find their hooks; the earlier tests still pass.
- A code review found no blockers; its findings were fixed (a datapad read in one world counting in the next; the
  picture stretched over the screen; contract progress not saved if the Windmare boxes fail; the station built again
  after being taken apart; lockers filled again if the blocks are not there at once).
- Found on the way: a screen's letter size is in the screen's own pixels (1024 by 512 here), so the first value
  would have been unreadable; the pictures are now as wide as the screen with the animal in the right half and the
  words kept to the left half.
- Not seen in the game: all of the above. Noted for the author: the screen says the trap holds "two minutes" (the
  current `TrapSeconds`, 120), where the first prompt said one; and the lore has spellings that may be unintended
  ("archealogical", "millenia", "suprise", "osterich", "monpod", "screetch", "at site", "The want") - kept as
  written until told otherwise.

### Prompt 19

Yes, correct my misspellings.

When I went into Dustspire Junction to test the contract--my windmare followed me.  It got stuck on built blocks in a few places--destroyed a block on my base, and at Dustspire Junction, it ended up clipping through a wall, after making noises of block destruction.  The windmare should avoid trying to go through blocks.  If it cannot go through, it should simply stop or find away around.

Numpad 6 is still mapped to mounting/dismounting windmare--that can be removed now.  

Though the buttons change the screens at the mission site, they are not mapped to anything, so hitting "F", which would normally activate the button, instead brings up the control panel to set an action for it.  Fix that by having the button trigger a timer, and have the timer set the screen.  put the prev/next buttons together instead of on opposite sides of the screen.  Pressing those buttons are also using the sound from the containment.  it should not use any sound effect.

The images of the animals are just blurry blobs.  If you can't fix that, don't use them at all. Scatter the datapads more--you had all of them in the same container.

This first facility is pretty small--but that's okay for the first facility.  The next two need to be dramatically larger, even mult-level.

Also--we need to work on the hitching of the windmare mechanic and having in a way that's easy to teach the player and is natural for the game.  I have forgotton how to hitch the winmare, so it followed me the full 21km after a bit, reached it, and is now destroying the base trying to stay close.  It can't be destroying bases, either--please work out that issue.

When I competed the first objective, the mission object just changed with no other notification.  Normally, when an objective is completed, the game does some kind of notification in the upper left corner and makes a noise to give positive feedback..  If you cannot determine what that is exactly from the game files, I can provide a video if that will make things easier--let me know.  the notice is similar to what you did when reaching the second objective--it is possible you did it for that first objective and I simply didn't see it.

Is it your intention to have that first research station built only when the player gets to 1.5km of it?  Is there a reason for not building when the player is farther away?

### Response 19 (summary)

- The logs of the test were read first. They showed a fault of mine that the player had not reported: the game had
  put up its crash reporter at exit. The box that carries the saved game's line (a one-block grid 40 m under the
  ground) touches no ground, so the game's rule "a standing grid with no ground under it becomes a loose one" turned
  it loose; it fell to the middle of Kemik, which the game reports as an error. The same rule turned pieces of the
  research station loose when the Windmare's box broke blocks off it. New feature "Own standing grids stay where
  they are put": the game's test is skipped for the plugin's keep box and its stations, and only for those. A
  fallen box found in a saved game is replaced (the new one first, then the old one is taken away).
- Windmares and buildings. Walking animals (Windmares, Skrillhops) keep out of everything built: each grid within
  500 m of the player is known as the box it fills, with 2.6 m to spare. One that follows you stops at the edge and
  waits there; if you are on the other side it goes round. One you got off inside a hangar waits there instead of
  walking out through the walls. The solid box of a Windmare nobody rides is hardly pushed any more (12 m/s at most,
  was 80), and a wild one that met a wall has no box for two seconds, so nothing of theirs can ram a block. The
  ridden one checks for walls with its shoulders too, not only its middle.
- Staying and following, on the game's own key. Look at a saddled Windmare's head and neck (or its hindquarters) and
  press F: "Stay here". It stays where it stands, with nothing to tie it to, and it is in the saved game. On one that
  stays the prompt says "Follow me". Control + F there takes the saddle off. The saddle itself stays the game's seat.
  A note the first time you get off says so. Besides: it follows only while you are on foot and within 120 m
  (`WindmareFollowRange`); when you fly or drive off it waits where it is - no more 21 km treks.
- Numpad 6 no longer saddles, mounts or dismounts (nor its Control and Shift forms). It accepts the contract and
  uses a trap or containment near you. Only where the game's seat can't be had at all does it still mount.
- The screen's buttons: side by side, right of the screen. Each has the action "trigger now" of a timer block of its
  own on its tile (set by the plugin once you are there, as the game's control panel would), and the timer's firing
  turns the page - so the game's own F works them and no panel opens. The plugin plays no sound for it; the game's
  own click of a button remains. A station of the first plan is taken down and put up anew, once.
- The pictures: the game keeps a picture that nothing asks for at its smallest size, which is the blur; its own
  screen pictures are asked for ("pinned") at full size by the game. The plugin now does the same for its five.
  If they are still blurred in the game, they go.
- Datapads: one in the container, one in a locker at each end of the south wall.
- Objective notice: found in the game's code (no video needed). Completing an objective now shows the game's own
  "objective completed" notice with its jingle, and the new objective comes as a notice of the same kind; accepting
  the contract shows the first objective that way too.
- The station and the 1.5 km: that was caution only - I did not know whether a grid put up far from the player
  would hold. The ground's height comes from the planet's own figures at any distance, so the station is now put up
  as soon as its place is chosen and can be seen on the way in.
- Spelling of the lore corrected (archaeological, archaeology, millennia, surprise, ostrich, monopod, screech, "at
  sight", "They want", "burrows", "relocates", "he blurted out", "Dr. Kellisburg", a question mark). Prompt 1 above
  stays as written.
- Noted for the next parts: the second and third base are to be dramatically larger, with several levels.
- Checked offline: 20 new checks for keeping out, waiting, going round, stay / follow and the aim at head and
  hindquarters; the contract's checks (42 now, with the timers, the scattered datapads and the renewal of an old
  station); the earlier tests; all 22 features find their hooks in the game's code. A code review found no blockers;
  its findings were fixed (the saved line could be lost when loading away from Kemik; a station with a button ground
  off would have been rebuilt; smaller ones). None of this round has been seen in the game yet.

### Prompt 20

> Just for your information--there may be further refinement of the story and lore that we build for this contract as we work through it.
>
> Be sure that for this contract, whenever you set up automations, use existing blocks such as event controllers, timers, and sensors as much as possible instead of other mechanisms.  You can alter the landscape to suit you to assist in the layout of grid you are setting up.  Keen (the makers of Space Engineers 2) commonly created a plateau that rose up out of the surrounding landscape to put their grid base in and gain complete freedom of melding grid layout with the landscape.  Doing something similar should make it easier to build more complex layouts.
>
> Two minutes for the trap is fine.
>
> Are you able to get contract acceptance to be within the contract terminal itself--or is it just separate from that for now during this testing phase?
>
> I flew to the first objective and that first base looks pretty much destroyed.  You may need to rethink how to build the base--consider the information above.

### Response 20 (summary)

- The "destroyed" base, from the logs: the new station was never put up. What stood there was the wreck of the
  station of the version before (the one the Windmare broke up). A piece that breaks off a grid is a copy of it and
  keeps its name; the test key that starts the contract over took one grid of that name away, and on the new accept
  the plugin found another piece of that name, took it for the station and built nothing (no "is put up" line in
  the log, no lockers filled, "a button or its timer is missing"). Fixed: taking the station down takes every grid
  of its name; a contract that has not built its station clears away what bears the name and builds; pieces that
  break off are renamed "... (wreckage)" (the game's own mark for them is not kept in saved games) and are left to
  the game to let fall; a saved game of the version before has its station taken down and put up anew.
- Building rethought as suggested: the station stands on rock raised for it. The game has an operation that adds
  rock (`OperationFill`, the twin of the one that digs the Leviathan's tunnels). The rise is worked out in the plain
  code (`Mesa` in `Station.cs`: flat top two metres above the highest ground, four metres of walk around the
  station, sides of half a metre down for every metre out) and filled in by the game side in 114 boxes of at most
  17 m, a few milliseconds' worth per tick; then the rock itself is asked whether it is there, and only then the
  station is put on it, its slab in the rock. The animals' ground is lifted onto the rise (`Contract.Lift`). If
  the game lets no rock be raised, the station is built as before. The same tools (raise, and cut) are what the two
  large bases will be set into.
- Automations: noted for the next bases - event controllers, timers and sensors first, plugin code only where no
  block can do it. The first base has one of that kind already: button -> timer -> the page turns (the turning
  itself is the plugin's, as no block writes a screen's page).
- Trap: two minutes stays; the trap's description in the Gear Forge said "a minute" and now says two.
- Contract terminal: separate for now, and not only for testing - it is real work. What the research found: the
  terminal's list is kept by the server (`ContractSessionComponent`), an offer is a contract definition with an
  encounter generated for it, and accepting spawns that encounter and raises a signal a plugin can listen to. So a
  listing looks possible (a contract definition of the plugin's own whose encounter spawns nothing, published to
  Dustspire Junction's terminal, the plugin taking over on the signal), but whether the game takes an encounter
  that spawns nothing is not verified. Proposed as a step of its own once the bases work.
- Objective jingle: the last run's log said "jingle not to be had" - the game's audio player was looked for in the
  wrong place. It is one of the client session's services; taken from there now.
- Checked offline: 61 checks of the contract (19 new: the leftover wreck, the rise's shape box by box, the ground
  on it, saving and loading, a save of the version before, no rock to be had), the earlier tests, and all 23
  features find their hooks in the game's code. A code review found one serious fault in the first draft (the
  check of the rock could miss it and the station would have been built inside the rise) and four lesser ones; all
  five are fixed. Nothing of this round has been seen in the game yet.

### Prompt 21

> If putting this into the contract terminal is real work, what about an alternative--create a "Side Contracts" terminal block?  It is smaller than the contract block, and behaves similarly, but is only for doing plugin contracts.  Would that be better?  If so, go ahead and do that--make the model a little different--use a different color--a dark gray-green would be good.  Place it against the outside wall near the ground entrance at Dustspire Junction.  This block would never need to be made available to the player.  The problem with in not being part of something is that the lore introduced in the contract quickly disappears and cannot be seen again, plus it is not intuitive, so an alternate block with similar behavior could be a good work-around.
>
> Test looks good--the only thing is that the buttons seem reversed for changing the screen--swap them around and it should be fine.
>
> The first station is very good--the only thing might be is to make the landing pad bigger--if you can, see how the landing pads at Dustspire junction are laid out and use that as an example.  If you can't do that--then just make what you have twice as big.  Other than that and the buttons, this first objective passes.

### Response 21 (summary)

- "Would that be better?" - yes. A terminal of its own needs nothing of the game's contract list (which is tied to
  mission worlds made in the editor), it is something to walk up to, and it can show the contract's text again
  whenever it is used. Built:
  - the block "Side Contracts Terminal": a kiosk of 1 m by 1.75 m by 0.5 m (the game's contract terminal is
    2.5 m), dark grey-green, with a leaning screen that reads SIDE CONTRACTS, a key ledge and an amber lamp. The
    model is made by a script (`Art\desk.py`), its definitions are copies of the game's (`Art\blockdefs.py`). It is
    in no build menu and takes no damage;
  - its place: Dustspire Junction is part of the game's world file, a binary archive that cannot be read outside
    the game, so the place is found in the game. When you come within 80 m of the station's own contract terminal
    the plugin walks the station's blocks, takes its doors, tests with lines cast through the game's physics which
    of them lead out of doors (open sky on one side, a roof on the other, a floor outside), takes the lowest of
    those, and looks along the wall beside it for a flat piece with floor before it. There the terminal goes up,
    its back to the wall, as a grid of its own that is kept in the saved game. The log says where and why. If that
    is the wrong wall: look at the right one and press Shift + Numpad 6;
  - its behaviour: F on it opens a dialog of the game's own (the kind that asks "overwrite this save?") with the
    contract's title, description, who offers it and the reward - Accept / Close. Once accepted it shows the same
    again with what is done, what is to do and how far that is - Close / Abandon; Abandon asks once more. Numpad 6
    at the station's own terminal stays as the way in only where no Side Contracts terminal stands.
- Buttons: swapped. They were the wrong way round for whoever stands before the screen (the station's own "right"
  is the reader's left); previous is now the left one, next the right one, and their timers moved with them.
- Landing pad: Dustspire Junction's pads could not be looked at for the same reason as above (no text form of the
  station exists outside the game), so the second choice was taken: twice as big, 20 m by 20 m, its middle in line
  with the walkway, nine beacon lights. The rise of rock under the station grew with it (top 46 m by 28 m). For
  later: the plugin now writes what is built at Dustspire Junction to `dustspire-junction-blocks.txt` beside its
  log when you are there, so the pads can be laid out after the real ones in another round.
- A saved game with the station of the small pad: the station is taken down and put up anew by the new plan once
  you are more than 300 m from it and no ship or rover of yours stands at it; until then it stays and works (with
  the swapped buttons), and a note says so.
- Checked offline: 87 checks of the contract (26 new: which button is on which side for the reader, the pad's
  size and lights, the rebuild of an older station and what holds it back, the terminal's aim, its three dialogs,
  accept and abandon), the earlier tests, and in a host with the game's own files all 24 features find their hooks,
  the new block's definitions load with the right shape, and the dialog's description and view model can be made.
  A code review found no crash or freeze risk but five faults, all fixed: a parked ship's door could have been
  taken for the station's (only grids that stand still count now), a ground-level door could have been missed
  where the planet's ground is not solid far from the player (the planet's own ground figure is asked as well, and
  the search waits until you are within 80 m), the key that moves the terminal took the old one away before the
  new place was found good, the abandon question had "Abandon" as the button with the focus, and the rebuild check
  asked every tick.
- Not seen in the game yet, all of it: the block's look (its lights may be dark - it draws power and its one-block
  grid has none), where the plugin puts it, the dialog, the swapped buttons, the big pad.

### Prompt 22

> I tested it, review the logs.
>
> The position for the side contract terminal is good.  However the model is crappy-looking.  Use Blender to produce something better--however, I will give you a replacement model if I am not satisfied with the result.
>
> Once you have the proper model--you can use the existing contracts terminal block with some modifications to differentiate it from the normal contracts terminal block--it will need a display screen to be the interaction area of the block.  Pressing "F" to interact with this side-contracts block should then open a "Side Contracts" tab next to the "Contracts" tab, listing "Active", "Available", "Failed', and "Completed" like how the Contracts Terminal works.  Yes, we have only one side contract at this time, but I would like to have available the option of adding more in the future--and possibly even used elsewhere within the Space Engineers 2 space.
>
> At the first station, when hovering over the buttons, they are showing "Timer", taking on the name of the timers.  Change the names on the timers to "Next" and "Previous' appropriately so that shows up to the player correctly.
>
> The size of the landing pad looks good now.
>
> Also--as I looked at the Control panel for the grid of this first station, I see that you have added no in-game logic to the timers--you have worked around that through other mechanisms.  Would it be possible to instead have the LCD show the screens as the do currently, but navigate through them based solely on what you put in timers and event controllers?  Something along the lines of Button press triggers timer.  timer tracks what screen it is on and updates the screen and loads the pre-built image into the LCD to match the new screen number.  I believe the LCD can store an image for all the needed screens, and you can just tell it which to display, setting the Image Change Interval to either zero to prevent automatic switch--or a high number.  Whenever some kind of logic process involving the user is needed, prefer to always work out how to do it with existing in-game assets as opposed to writing code to work around it.   Not for this first station, but for the next two, feel free to use sensors as well to trigger alarms or anything else.  You can use the sound block to produce any kind of sound you wish--including a speaker that talks to the player if you think this makes sense for the scenario you build.
>
> Good work concerning the orientation of the timers--the interaction area for the timers is facing the wall, preventing the player from accessing it directly.  As a note, though: it is okay for the user to be able to access the control panel for the grid--so don't go out of the way hiding interaction areas from the player.

### Response 22 (summary)

- Logs of the test: plugin loaded, every feature on, no errors of the plugin's; the terminal was put 2.7 m beside
  the lowest outside door and its dialog was shown; the station's buttons were wired to their timers; the list of
  Dustspire Junction's blocks was written (1,863 blocks) for laying out landing pads later.
- The terminal's model: redone in Blender (`Art\desk.py`). It is now built from real bevelled parts - a cabinet
  with a service door, louvres and a card slot between two amber-edged side plates, a ledge with keys, a hooded
  head that leans back with the screen in it, a beacon and an aerial - and its colour, worn edges, dirt, glow and
  surface detail are baked into one texture, of which the screen's picture has a large share so its writing is
  sharp. Same size as before, so the terminal that stands in a saved game simply looks new.
- F on the terminal: its screen is now an interaction spot of the game's own kind (the one the game's contract
  terminal has), so the game's key and hint open the terminal screen there. A new tab, "Side Contracts", sits next
  to "Contracts" and is the game's own contracts view: Available, Active, Failed, Completed, with the game's
  Accept, Abandon and Track buttons and its "are you sure" questions. Opened at the terminal the screen starts on
  that tab; offered contracts are listed only there, accepted ones anywhere. Built for more than one contract: a
  contract is a `Listing` on a list, and the tab's buttons come back as orders with the contract's number. If the
  tab can't be made in some game build, the earlier dialog takes over.
- The screen by block logic - the question "would it be possible": mostly yes, and it is done, with one change
  to what was asked. What the game's blocks can do: a timer's action can set an LCD's text, and it can take a
  picture out of the LCD's list and add another. What they cannot do: there is no action "show picture number N"
  (an LCD shows its list in turn; with the interval at zero it stays on whichever it is on, and nothing can pick
  another), and a timer cannot remember a number, so one Next and one Previous timer cannot know which page they
  are on. Making a counter out of timers that switch each other on and off was looked at and dropped: a
  switched-off timer that is triggered keeps the trigger and fires when it is switched on again. So instead of
  Next and Previous there is one button for each entry, in a row under the screen, and under each its timer;
  button and timer carry the entry's name ("Tricheliped", ...), which is what shows when a button is looked at.
  The button triggers its timer; the timer sets the text, removes the shown picture and adds its own. All of it
  is in the grid's control panel to read and change, and no code of the plugin takes part after the station is
  put up (the plugin writes the first entry on the screen when the world is loaded, and writes a log line when a
  timer fires). For the Add Image action to find them, the five animal pictures are added to the pictures every
  LCD offers.
- Noted for the next two bases: event controllers, timers and sensors first; sensors for alarms; sound blocks,
  a speaker that talks if it suits; no need to hide interaction areas from the player.
- Checked without the game: the contract's 90 checks (the new button row, the listings and the tab's orders among
  them), the full regression, and the game's own definitions loaded with the plugin (25 features on; the
  terminal's model with its interaction spot; a contract for the tab made from a listing and moved through the
  lists; the pictures added to the LCD's list; every timer action made). A review of the new code found that the
  tab's Accept button would have stayed grey, which is fixed. Not yet seen in the game: everything above.

### Prompt 23

> I tested it, review the logs.
>
> The new look of the side-contracts terminal was better, but there were still some issues.  I created a new model ("Side Contracts Kiosk.glb")--I want you to use that instead, and it includes animation.  The collision mesh to use with it is "Side Contracts Kiosk-box-collision.glb". Add an interaction window around the display screen--you didn't have one previously.  Right now there is no way for me to interact with the side contracts terminal.  Pressing "F" is not doing anything anywhere on that side contracts terminal.  The display area for this new model is kept blank--you can use it to display anything at your discretion.
>
> Using 7 buttons instead of prev/next is probably fine.  If I think otherwise once I see it, I will let you know--but for now you can assume that it's good.
>
> The shriek the Skrillhop makes is a very abrasive sound--I want to players to hear it, but I want a way for them to make it not so abrasive.  So, add to the animal trap a feature such that if a Skrillhop interacts with the field of an activated trap, trigger the trap as if it is trying to capture the Skrillhop (it can't though), and then immediately change the shriek the Skrillhop produces to use the "unshriek.wav" audio file instead--and do the same for all other skrillhops within a 50m range.  Also, add a datapad to the second station of the contract with this text:
>
> I can't take it any more.  The noise these skrillhops make is just absolutely unbearable.  I think I'd prefer listening to my nephew dragging his fingernails down a slate panel all day long.
>
> I think I can modify our animal traps to mess with the skrillhops neurology.  Then all we'd have to do is toss a trap at them--and I could sleep without earmuffs.
>
> Go ahead and build the second station.  Remember this needs to be pretty large for the large amount of animals you will need to put in it.  Don't use the animal containment except rarely--in most cases animals will need to be contained in large rooms with windows behind locked doors.

### Response 23 (summary)

- Logs of the test (2027-01-02, 11:18): plugin loaded, every feature on, no errors of the plugin's. The terminal
  was found standing; the game's terminal screen was never opened at it and no button of the research station was
  pressed in that run. One warning: `tuning.json` has `RideHeadLift` 20, which may be 0 to 3 and is left out.
- Why F did nothing: the game finds an interaction spot by a line from the eye that ends where it meets the
  block's own collision box; the spot I had made lay 21 cm behind that box's front, so the line never reached it.
  The new window reaches from 7 cm in front of the terminal back to behind the display's glass, as wide as the
  display and from just under it to 17 cm above it. And if the game's screen has not come 0.6 s after the key,
  the plugin's own dialog opens, so the terminal can't be mute again.
- The terminal is now the author's kiosk ("Side Contracts Kiosk.glb") with the author's collision box; its
  status lights blink (drawn over the block by the plugin, as on the relay, since a block's model can't move);
  the blank display shows a contract board painted for it: INDEPENDENT CONTRACT BOARD - DUSTSPIRE JUNCTION, the
  listing ANIMAL RESEARCH STATION, OPEN. My own model and its script are removed.
- Seven buttons: kept as they are.
- Skrillhop and trap: a Skrillhop in an active trap's field makes the trap spring and drop empty (it is spent);
  that Skrillhop shrieks at once in the soft voice (`unshriek.wav`), and it and every Skrillhop within 50 m of
  the trap keep the soft voice for life (`SkrillhopHushReach`).
- The containment centre is built (see "The contract", step 5): 2,052 blocks, 120 m by 32 m with its landing pad,
  two storeys, a Windmare hall 8 m high at its far end; six rooms of animals behind glass - aviary, Skrillhop
  hall, Tricheliped hatchery, Vorathorn grove, the Tricheliped run that must be passed, the Windmare hall - 69
  animals in all, none in a containment vessel; seven locked doors, each released by a button through two timers
  (the game's own block logic: the first switches the door on, the second opens it a second later); the run's purge from atmospheric control; signs; stocked lockers with rocket
  launchers, rockets and saddles; four datapads, the new one about the Skrillhops' noise among them (in the
  laboratory; "skrillhops neurology" is written "skrillhops' neurology").
- Left for the next part, and said so in the known limits: the renegades, the warheads on the player's ship, real
  air in the rooms through the Air Vent prototype, the charges behind the hall's far wall and the way out, the
  saddle and the ride. The game can spawn armed NPCs (found in its code, not yet tried); it has no room pressure
  of its own.
- Checked without the game: the station's plan (no two blocks in one cell, every block joined, every room of
  animals sealed with its doors shut, every room reachable with them open), 41 checks of the station in the
  contract and of the animals in their rooms (none leaves its room in a minute; the grove and the run attack only
  who is inside; the purge; the Skrillhops' voices; saved and loaded), the contract's 93 checks, the full
  regression, and the game's own definitions loaded with the plugin (25 features on, eight datapads, the new
  interaction window, the door, switch and timer actions). A review of the new code found that a door switched
  on and told to open in the same instant would have stayed shut until the button was pressed again - hence the
  second timer - and three smaller things, all put right. Not yet seen in the game: everything above.

### Prompt 24

> When you are finished, if you are able, announce through my computer's speakers "Claude is done and awaits you", repeating every 5 seconds for 20 seconds, and do this every time you complete your work between the hours of 7 am through midnight.
>
> The new side-contracts model is missing things that should be on it--specifically, I am expecting the text "Side Contracts" above the display screen, and a lower display screen (the one that is angled up) that should have what looks like a touch-screen keyboard, but both are missing.  It is correctly showing blinking light animations as I expected, though.  Also, the interaction window is covering the entire model--it should just be around the display screen area.
>
> When I went to interact with it, the side contracts tab came up correctly, but then was overridden by the old pop-up.  That old pop-up should not have come up.
>
> On the side-contracts tab--it looks very good.  However, it is displaying an image between the contract title and "Location: Kemik" that doesn't belong--I think it is for a different, actual contract.  Could you put an image of the first research station instead?  If you can't, let me know--I will give you a screen shot of that station to use instead.
>
> I pressed the button for the Tricheliped and the game crashed.  Please verify all buttons at that first station to ensure they work correctly and don't crash the game.

### Response 24 (summary)

- The crash was mine, from the round before: the new eighth datapad was given the GUID the Tricheliped's picture
  already had. The screen was told to show that picture, the game looked the GUID up, found the datapad's
  definition and stopped ("Metadata blob ... requested on unsupported asset type '.def'", 31 ms after the timer
  "Tricheliped" fired). The datapad now has a GUID of its own; the picture keeps its, so the station that stands
  in the saved game needs nothing done to it. Guards: `Art\paddefs.py` refuses to write two entries with one
  GUID, and the plugin leaves out (and names in its log) the later of two such entries.
- All seven buttons: each triggers its own timer; a timer sets the screen's text, takes the shown picture away and,
  for the five animals with a picture, adds its own. Read in the game's code: adding and taking away check their
  row and do nothing when it is not there. Checked against the game's definitions with the plugin loaded: none of
  the 72 files the plugin brings has a GUID that a definition of the world has, the five pictures are .dds files
  and are what rows 17 to 21 of the game's list of screen pictures hold, and every action of the timers can be
  made. Only the Tricheliped's button could crash. Not yet seen in the game: a picture on the screen.
- Kiosk lettering: "Side Contracts", the touch keyboard and the strip "SERVICE TERMINAL" are flat pieces lying 0.2
  to 0.3 mm over the cabinet; in the game the cabinet showed through. They are moved 3 mm out of it.
- Interaction window: the window itself was around the display already; what covered the whole terminal was the
  game's highlight, which lights up a whole model unless the window names a section of its mesh. The block's
  model now has a section "Display" (the display's 60 triangles) and the window names it.
- The old pop-up: taken out. (It was to stand in when the game's screen did not come; the game's screen had come
  before the plugin noted the key, so the plugin thought it had not.) It is shown only where the tab can't be.
- The tab's picture: I cannot take a picture in the game. The contract has its own picture now (no longer the
  borrowed contract's): a model of the research station drawn from its 178 blocks as plain boxes on Kemik's
  ground - the landing pad with its lights, the mast, the building. A screenshot saved as
  `assets\pictures\Station1.png` replaces it (the game's banners are 8 wide to 3 high; the middle is taken).
- The announcement: a Stop hook in `%USERPROFILE%\.claude\settings.json` runs
  `%USERPROFILE%\.claude\announce-done.ps1` whenever Claude finishes a turn - in every project, 7:00 to
  midnight, five times 5 s apart, never two at once. Not part of this repository.
- Checked without the game: the contract's 92 checks, the containment centre's 63 + 41, the full regression, and
  the game's definitions with the plugin (25 features on; the window's section; the contract's picture resolves
  to the file; the checks above).

### Prompt 25

The kiosk is still not fixed.  Lettering and keyboard do not show up.  Interaction area is correct, however.

Buttons all work correctly now.

I tried the development option for the second station.  It put the objective marker 300m away, then when I tried to approach it--it crashed the game.

### Response 25 (summary)

- Kiosk: I was wrong last round. The lettering was not too close to the cabinet; my converter spoiled the
  pieces' picture coordinates. A picture that fills its piece from edge to edge has corners at exactly 1.0, and
  `Art\kemik.py` folded 1.0 back to 0.0 - so the header, the display, the keyboard and the strip each showed one
  column of their picture (the display came out black, which looked intended). Found by drawing the converted
  file itself (`Art\meshlook.py`, now in the repository) instead of Blender's view of the model: the drawing
  before the fix shows what the game showed, the drawing after it shows "Side Contracts", the contract board on
  the display, the keyboard and "SERVICE TERMINAL". Not yet seen in the game.
- The crash (from the logs): 2 s after Shift + Numpad Decimal the rock for the containment centre began to rise
  380 m ahead (the log and the note say 380; the marker is the middle of a building 120 m long). 2 s into that
  the game complained "RenderModelEntity not initialized - signal received when entity is out of scene"
  (`PlanetFloraEntityRenderComponent.OnFractureIntegrityChanged`) and 30 ms later its drawing thread stopped with
  "KeyNotFoundException: EntityMaterialsComponent" in `SetPartVisibility`. Read in the game's code: a tree that
  is a thing of its own (one that was knocked about before) is broken at once when the ground it stands in
  changes, and every client is told - also one where that tree is not in the scene and has no model; the game
  then hides the parts of a model that is not there. The plugin's raised rock was the change of ground. Which tree
  it was, and what had made it a thing of its own, the logs do not say.
- The fix: a 26th feature, "A plant broken out of sight does not stop the game" (`Game\Plants.cs`): the game's
  step is left out exactly when the plant has no model in the scene (logged once when it happens). It cannot be
  tried without the game; what is checked is that the hook is found in the game's code.
- Also in that log: one block broke off the containment centre a second after it was put up - the circuit breaker
  in the power room, put with its back to the room instead of the wall. Turned round. New check (`Plan.Loose`,
  from the sides on which each block's definition has mount points, now in `Blocks.cs`): every block of a station
  holds on to the rest - both stations pass, and the check fails on the old mistake.
- The tab's picture: your screenshot `assets\pictures\Station1.png` was there, so it is the picture now. Two
  faults of mine on the way: it came out washed out (the converter brightened a picture that needed no
  brightening) and the strip cut the sun off. Both mended; the strip now keeps the sun and leaves the frame
  counter out.
- Checked without the game: the contract's 92 checks, the containment centre's 65 + 41, the yard's 21, the full
  regression (no line differs), and the game's definitions with the plugin (26 features on, no failure).
  Not seen in the game: the containment centre, the kiosk's pictures, the tab's picture.
