using System.Runtime.InteropServices;
using Keen.VRage.Core;
using Keen.VRage.Core.Input;
using Keen.VRage.DCS.Scenes;
using Keen.VRage.Input;
using Keen.VRage.Library.Utils;
using SE2Core;

namespace SE2AnimalsOfKemik.Game;

/// <summary>
/// The plugin's features and every game hook/member each one needs. SE2Core checks everything exists before
/// patching, then patches only complete features (one ON/OFF log line each).
///
///   Models  - the models and materials, added to the game's world definitions as they load.
///   Life    - the server tick that runs the animals, the trap and the containment.
///   Shots   - bullets that hit animals. Blasts - the same for explosions.
///   View    - the client tick that draws them.
///   Sounds  - their voices.
///   Keys    - keys for testing, and for riding.
///   Camera  - where the third-person camera is while riding.
///   Rocks   - the planet's rocks and trees, for the mount to jump or go round.
///   Boxes   - the Windmares' boxes are not damaged by what they run into.
///   Saddle  - the saddle lights up when the player may get on.
///   Pits    - where the Leviathan dug, animals stop at the edge and fall if the ground goes from under them.
///   Hands   - a trap or containment the player aims at lights up and takes the key for using things.
///   Items   - trap, containment and saddle are items of the game: made in the Gear Forge, trap and containment thrown from the hand.
///   Anchors - the box that carries the saved game's line, and the contract's stations, are not turned loose by the game.
///   Buttons - each button of the station's screen triggers a timer, whose own actions put an entry on the screen (set up once; the game's blocks do the rest).
///   Quest   - the contract "Animal Research Station": offered at Dustspire Junction, its stations put up on Kemik.
///   Pads    - opening one of the contract's datapads is noticed (without it only the test key moves the contract on).
///   Marker  - the contract's objective is a marker on the HUD.
///   Desk    - the Side Contracts terminal at Dustspire Junction: found or put up there, and using it shows the contract
///             in a dialog of the game's own (accept, read again, abandon).
/// </summary>
[FeatureDeclarations]
internal static class Hooks
{
    public static Feature Flora = null!, Models = null!, Life = null!, Shots = null!, Blasts = null!, View = null!, Sounds = null!, Keys = null!, Camera = null!, Rocks = null!, Boxes = null!, Saddle = null!, Pits = null!, Hands = null!, Items = null!, Relay = null!, RelayLive = null!, Quest = null!, Pads = null!, Marker = null!, Anchors = null!, Buttons = null!, Terrain = null!, Desk = null!, SideContracts = null!;

    public static void Declare()
    {
        Models = Feature.Define("Kemik models", Content.Declare);
        Life = Feature.Define("Animals of Kemik", f => f.Prefix(typeof(Scene), "Tick", typeof(Hooks), nameof(SceneTickPrefix)), Models);
        Shots = Feature.Define("Animals can be shot", Gunfire.Declare, Life);
        Blasts = Feature.Define("Animals feel explosions", Gunfire.DeclareBlasts, Life);
        Sounds = Feature.Define("Animal sounds", Voices.Declare, Life);
        View = Feature.Define("Animals are drawn", f => f.Postfix(typeof(Scene), "Tick", typeof(Hooks), nameof(SceneTickPostfix)), Life);
        Keys = Feature.Define("Test and riding keys", _ => { }, Life);
        Camera = Feature.Define("The view behind the rider", RideCamera.Declare, View);
        Rocks = Feature.Define("Rocks and trees are known", Woods.Declare, Life);
        Boxes = Feature.Define("Windmare boxes take no damage", Bodies.Declare, Models);
        Saddle = Feature.Define("The saddle lights up", Glow.Declare, View);
        Pits = Feature.Define("Animals know where the ground is dug away", _ => { }, Life);
        Hands = Feature.Define("Trap and containment light up and take the use key", _ => { }, View);
        Items = Feature.Define("Trap, containment and saddle are items", Gear.Declare, Life);
        Relay = Feature.Define("Synapsis Inhibitor Relay is free to build", Relays.DeclareUnlock, Models);
        RelayLive = Feature.Define("Synapsis Inhibitor Relay: its lights move, and it hums", Relays.Declare, Models);
        Anchors = Feature.Define("Own standing grids stay where they are put", Bodies.DeclareAnchor, Models);
        Quest = Feature.Define("Contract: Animal Research Station", _ => { }, Life);
        Buttons = Feature.Define("The station's screen is worked by its own buttons and timers", f =>
        {
            f.Need("the toolbar actions of a timer and of a screen (trigger now, set text, add and remove a picture)", () => Works.TimerTrigger != null && Works.ScreenText != null
                && Works.ScreenShownRow != null && Works.ScreenOfferedRow != null && Works.ScreenTakeAway != null && Works.ScreenAdd != null);
            Works.OfferedPictures = f.NeedProperty(typeof(Keen.Game2.Simulation.WorldObjects.CubeBlocks.Lcd.LcdCoreConfiguration), "Images")?.SetMethod;
            f.Need("LcdCoreConfiguration.Images can be set", () => Works.OfferedPictures != null);
        }, Quest);
        Pads = Feature.Define("Reading a datapad moves the contract on", Mission.Declare, Quest);
        Marker = Feature.Define("The contract's objective is marked", _ => { }, View, Quest);
        Terrain = Feature.Define("Stations stand on rock raised for them", _ => { }, Quest);
        Desk = Feature.Define("Side Contracts terminal at Dustspire Junction", Sheets.Declare, Quest, View);
        SideContracts = Feature.Define("Side Contracts tab in the terminal screen", SideTab.Declare, Quest, View);
        Flora = Feature.Define("A plant broken out of sight does not stop the game", Plants.Declare);
    }

    private static readonly (string Id, string Default, Ask What, string Does)[] Asks =
    [
        ("summon", "Keyboard::Numpad2", Ask.Summon, "the next kind of animal, ahead of you (with Control: the Leviathan dives and comes up right in front of you)"),
        ("clear", "Keyboard::Numpad3", Ask.Clear, "all animals and things gone"),
        ("trap", "Keyboard::Numpad4", Ask.ThrowTrap, "three animal traps into your inventory (where they are not items: throws one)"),
        ("use", "Keyboard::Numpad6", Ask.Use, "accept the contract at the station's own contract terminal where no Side Contracts terminal stands (with Shift: the Side Contracts terminal goes against the wall you look at); else use what is near: pick up / put down a trap, dock it to a containment, open / close the containment (riding, staying and the saddle are on the game's key for using things, at the Windmare)"),
        ("containment", "Keyboard::Numpad9", Ask.PlaceContainment, "an animal containment and a saddle into your inventory (where they are not items: puts a containment in front of you)"),
        ("roam", "Keyboard::NumpadDecimal", Ask.Roam, "animals live on Kemik by themselves: on / off (with Control: the contract's next step, for testing; with Shift: the contract's objective 300 m ahead of you, for testing)"),
        ("drop", "Keyboard::D0", Ask.Drop, "put down the full trap or the containment you carry (the game's key for empty hands)"),
    ];
    private static readonly DigitalInput[] AskKeys = Asks.Select(a => PluginKeys.Get(a.Id, a.Default)).ToArray();
    private static readonly bool[] Down = new bool[Asks.Length];
    private static readonly DigitalInput Ahead = PluginKeys.Get("ride_forward", "Keyboard::W"), Back = PluginKeys.Get("ride_back", "Keyboard::S"),
        Left = PluginKeys.Get("ride_left", "Keyboard::A"), Right = PluginKeys.Get("ride_right", "Keyboard::D");
    private static readonly DigitalInput Off = PluginKeys.Get("unsaddle_with", "Keyboard::Control"), Tie = PluginKeys.Get("hitch_with", "Keyboard::Shift");
    private static readonly DigitalInput Look = PluginKeys.Get("free_look", "Keyboard::Alt");
    /// <summary>The game's own key for using things (F, unless it was changed there: then change it here, keys.json).
    /// The game itself does nothing with it while the player aims at nothing of its own.</summary>
    private static readonly DigitalInput Interact = PluginKeys.Get("interact", "Keyboard::F");
    private static bool _interactDown;
    private static long _lookedAt = -100000;
    private static bool _watchingExit, _watchingKeys;

    /// <summary>Engine thread, 1 Hz (called by the plugin's pump).</summary>
    public static void Tick()
    {
        if (!_watchingExit)
        {
            _watchingExit = true;
            Singleton<VRageCore>.Instance.OnApplicationExiting += OnExit;
        }
        if (Tuning.Refresh(Path.Combine(Path.GetDirectoryName(typeof(Hooks).Assembly.Location) ?? AppContext.BaseDirectory, "tuning.json")) is { } news)
            Log.Write(news);
        // The main window exists: the game's input is up.
        if (!_watchingKeys && Keys.On && Sessions.Client != null)
        {
            _watchingKeys = true;
            Singleton<InputDeviceManager>.Instance.OnBeforeProcessInput += OnInput;
            Log.Write("Keys: " + string.Join("; ", Asks.Select(a => $"{PluginKeys.Label(a.Id, a.Default)} = {a.Does}")) + $"; {PluginKeys.Label("interact", "Keyboard::F")} = use the trap or containment you aim at (it lights up). Riding: W S A D.");
        }
        if (Sessions.Server == null || !Life.On)
            ServerSide.Leave();
        if (Sessions.Client == null || !View.On)
            ClientView.Leave();
    }

    private static void OnInput(InputDeviceManager devices) => Keys.Run(() =>
    {
        if (devices.Keyboard is not { } kb || Board.Player == null)
        {
            ClientView.Forward = ClientView.Turn = 0;
            return;
        }
        for (int i = 0; i < Asks.Length; i++)
        {
            bool down = kb.GetDigitalState(AskKeys[i]);
            // (The key for empty hands is the plugin's only while something is carried, and not while a screen is open.)
            if (down && !Down[i] && (Asks[i].What != Ask.Drop || Board.Carrying && !CursorShown()))
            {
                bool off = kb.GetDigitalState(Off), tie = kb.GetDigitalState(Tie);
                // The contract's keys: they count wherever the player is.
                if (Asks[i].What == Ask.Use && !off && !tie && Board.Offer && Quest.On)
                    Board.Deeds.Enqueue(Ask.ContractAccept);
                else if (Asks[i].What == Ask.Use && tie && !off)
                {
                    if (Quest.On && Desk.On && !Board.Riding && !CursorShown())
                        Board.Deeds.Enqueue(Ask.DeskHere);
                }
                else if (Asks[i].What == Ask.Roam && (off || tie))
                {
                    if (Quest.On)
                        Board.Deeds.Enqueue(off ? Ask.ContractNext : Ask.ContractNear);
                }
                else
                    Board.Orders.Enqueue(new Order(Asks[i].What switch
                    {
                        Ask.Summon when off => Ask.Breach,
                        var what => what,
                    }));
            }
            Down[i] = down;
        }
        // The key for using things, on the trap or containment that is lit up (not while a screen has the keys).
        bool use = kb.GetDigitalState(Interact);
        // (On a saddled Windmare's head or hindquarters: stay / follow, and with Control the saddle comes off. Not
        // while the game's own prompt is on its saddle - that key sits the player down.)
        if (use && !_interactDown && Hands.On && Board.Aimed is { } aimed && !Board.Riding && !CursorShown())
        {
            bool mare = aimed.What is "stay" or "follow";
            if (!mare || Glow.Hovered == 0)
                Board.Orders.Enqueue(new Order(mare && kb.GetDigitalState(Off) ? Ask.Unsaddle : Ask.UseAimed, aimed.Id));
        }
        _interactDown = use;
        // A moment longer than the key is held: the game may swing the view back when it is let go.
        if (kb.GetDigitalState(Look)) _lookedAt = Environment.TickCount64;
        ClientView.FreeLook = Environment.TickCount64 - _lookedAt < 400;
        ClientView.Forward = (kb.GetDigitalState(Ahead) ? 1 : 0) - (kb.GetDigitalState(Back) ? 1 : 0);
        ClientView.Turn = (kb.GetDigitalState(Right) ? 1 : 0) - (kb.GetDigitalState(Left) ? 1 : 0);
        // How far the mouse went sideways: that steers the mount (not while the rider only looks about).
        // (Not while a screen of the game has the mouse: the cursor is shown then.)
        if (Board.Riding && !ClientView.FreeLook && devices.Mouse is { } mouse && !CursorShown())
            ClientView.Swing += mouse.GetPointerState(MouseInputs.Position, PointerStateKind.Relative).X * (float)Tuning.Current.RideMouse;
    });

    [StructLayout(LayoutKind.Sequential)]
    private struct CursorInfo { public int Size, Flags; public IntPtr Cursor; public int X, Y; }

    [DllImport("user32.dll")]
    private static extern bool GetCursorInfo(ref CursorInfo info);

    private static bool CursorShown()
    {
        var info = new CursorInfo { Size = Marshal.SizeOf<CursorInfo>() };
        return GetCursorInfo(ref info) && (info.Flags & 1) != 0;
    }

    /// <summary>The game's own announcement that it quits, before it takes anything apart. Must never stop it from quitting.</summary>
    private static void OnExit()
    {
        try { ClientView.Exit(); }
        catch (Exception e) { Log.Write($"Cleaning up at exit failed: {e.Message}"); }
    }

    /// <summary>Every scene tick (client, server and others). Must stay cheap for scenes that aren't ours.</summary>
    private static void SceneTickPrefix(Scene __instance)
    {
        var server = Sessions.Server;
        if (server != null && ReferenceEquals(__instance, server.Scene))
            ServerSide.Tick(server);
    }

    private static void SceneTickPostfix(Scene __instance)
    {
        var client = Sessions.Client;
        if (client != null && ReferenceEquals(__instance, client.Scene))
            ClientView.Tick(client);
    }
}
