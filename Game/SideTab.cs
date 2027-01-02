using System.Reflection;
using Avalonia.Threading;
using Keen.Game2.Client.GameSystems.PlayerControl;
using Keen.Game2.Client.UI.TerminalScreen;
using Keen.Game2.Client.UI.TerminalScreen.Contracts;
using Keen.Game2.Simulation.GameSystems.Encounters;
using Keen.Game2.Simulation.StreamedUI.Contracts;
using Keen.Game2.Simulation.StreamedUI.Terminal;
using Keen.Game2.Simulation.WorldObjects.CubeBlocks;
using Keen.VRage.Core.Game.Components;
using Keen.VRage.Core.Game.Data;
using Keen.VRage.Core.Game.Extensions;
using Keen.VRage.Core.Game.Systems;
using Keen.VRage.DCS.Components;
using Keen.VRage.Library.Definitions;
using Keen.VRage.Library.Localization;
using Keen.VRage.Library.Mathematics;
using Keen.VRage.Library.Utils;
using Keen.VRage.UI.Shared.ViewModels;
using SE2Core;
using KeenTask = Keen.VRage.Library.Threading.Task;

namespace SE2AnimalsOfKemik.Game;

/// <summary>
/// The "Side Contracts" tab of the game's terminal screen, next to its "Contracts" tab and looking as that one does:
/// the game's own contracts view (ContractsBlockScreenViewModel) over a list of contracts made here from
/// <see cref="Board.Listings"/> - Active, Available, Failed, Completed, with the game's own Accept, Abandon and Track
/// buttons and its own "are you sure" dialogs. What a button asks goes to <see cref="Board.SideOrders"/>; nothing of
/// it reaches the game's own contracts. Any side contract is listed by putting a <see cref="Listing"/> on the board.
/// The tab is in every terminal screen; what is only offered (Available) is listed where the terminal was opened at
/// a Side Contracts terminal, and there the screen opens on this tab. Client side, the game's UI thread.
/// </summary>
internal static class SideTab
{
    public const string ScreenId = "Contracts/SideContracts";
    /// <summary>The numbers the tab's contracts go by in the game's view ("SIDE" in their upper half: far from the
    /// game's own, which count up from 1).</summary>
    private const ulong FirstId = 0x5349_4445_0000_0000;
    /// <summary>A contract of the game's own whose picture, giver's face, stamp and stage the tab's contracts borrow
    /// (a definition made in code has none, and the view shows them).</summary>
    private static readonly Guid Borrowed = new("1c89cde9-fb9c-45eb-904e-c1dd370b9a24");
    private static readonly string[] Written = ["Title", "Description", "CreditsReward", "GiverName"], Copied = ["ContractImage", "MinimumStage", "GiverAvatar", "CompletionImage", "StampIcon"];
    private static readonly string[] Given = ["Definition", "Id", "Locations", "Rewards"];
    private const BindingFlags All = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    private static MethodInfo? _setSubScreens;
    private static FieldInfo? _number, _buttons;
    private static ContractDefinition? _stock;
    private static bool _saidOpen, _saidNone, _saidButton, _saidSwept;
    private static int _ticks;
    /// <summary>The tab could not be put in or shown: the Side Contracts terminal falls back to the plugin's dialog.</summary>
    public static volatile bool Broken;
    /// <summary>The tab that is open (the newest: there is one terminal screen at a time).</summary>
    private static volatile Open? _open;
    private static Listing[]? _applied;

    public static void Declare(Feature f)
    {
        f.Postfix(typeof(TerminalScreenViewModel), "BuildScreenTree", typeof(SideTab), nameof(Built));
        f.Prefix(typeof(TerminalScreenViewModel), ".ctor", typeof(SideTab), nameof(Opening));
        f.Postfix(typeof(ContractViewModel), ".ctor", typeof(SideTab), nameof(Shown));
        _setSubScreens = f.NeedProperty(typeof(TerminalScreenViewModel), "SubScreens")?.GetSetMethod(true);
        f.Need("TerminalScreenViewModel.SubScreens can be set", () => _setSubScreens != null);
        _number = f.NeedField(typeof(ContractId), "_id");
        _buttons = f.NeedField(typeof(ContractViewModel), "_contracts");
        f.Need("ContractDefinition: " + string.Join(", ", Written.Concat(Copied)), () => Written.Concat(Copied).All(n => Setter(typeof(ContractDefinition), n) != null));
        f.Need("ContractModel: " + string.Join(", ", Given), () => Given.All(n => Setter(typeof(ContractModel), n) != null));
    }

    private static MethodInfo? Setter(Type type, string name) => type.GetProperty(name, All)?.GetSetMethod(true);

    private static bool IsDesk(Entity? entity) => entity?.TryGet<PowerableBlockComponent>()?.Definition?.Guid == Game.Content.DeskBlock;

    /// <summary>A terminal screen is about to be made. At a Side Contracts terminal it opens on the tab.</summary>
    private static bool _saidOpened;

    private static void Opening(InteractionInfo interactionInfo, ref TerminalScreenId? initialScreen)
    {
        if (IsDesk(Bind.ReadAs<Entity>(interactionInfo, "InteractedEntity")))
        {
            initialScreen = new TerminalScreenId(ScreenId);
            if (!_saidOpened)
                Log.Write("The game's own key on the Side Contracts terminal's display opened the terminal screen.");
            _saidOpened = true;
        }
    }

    /// <summary>The terminal screen has its tabs: the "Side Contracts" tab is put after the game's "Contracts" tab.</summary>
    private static void Built(TerminalScreenViewModel __instance, Session owningSession, Entity? interactedEntity)
    {
        var screens = __instance.SubScreens.ToList();
        int at = screens.FindIndex(s => s.ContentType == typeof(ContractsBlockScreenViewModel));
        if (at < 0 || !screens[at].Category.IsVisible)
        {
            if (!_saidNone)
                Log.Write("The terminal screen has no Contracts tab here: the Side Contracts tab is left out.");
            (_saidNone, Broken) = (true, true);
            return;
        }
        bool atDesk = IsDesk(interactedEntity);
        var terminal = __instance;
        // (No type is named for its content: the game finds its own tabs' contents by their type.)
        screens.Insert(at + 1, new TerminalSubScreen(screens[at].Category, new TerminalScreenId(ScreenId), Key("Tab", Lore.Desk), true, null, _ => Shows(terminal, owningSession, atDesk)));
        _setSubScreens!.Invoke(__instance, [screens.ToArray()]);
    }

    /// <summary>What the tab shows, made when it is first looked at: the game's contracts view over the side contracts.</summary>
    private static object? Shows(TerminalScreenViewModel terminal, Session session, bool atDesk)
    {
        try
        {
            if (!Hooks.SideContracts.On)
                return null;
            var open = new Open(atDesk);
            open.Apply(_applied = Board.Listings);
            open.View = terminal.Attach(new ContractsBlockScreenViewModel(open.Model, session.Get<IViewModelFactory>(), session.Get<ClientPlayersSessionComponent>().LocalPlayerIdentity, Quiet.Instance));
            open.Buttons();
            (_open, Broken) = (open, false);
            if (!_saidOpen)
                Log.Write($"The Side Contracts tab is shown ({(atDesk ? "at a Side Contracts terminal" : "away from a Side Contracts terminal: nothing is offered here")}): "
                    + $"{open.Model.AvailableContracts.Count} available, {open.Model.ActiveContracts.Count} active, {open.Model.FailedContracts.Count} failed, {open.Model.CompletedContracts.Count} completed.");
            _saidOpen = true;
            return open.View;
        }
        catch (Exception e)
        {
            Log.Write($"The Side Contracts tab can't be shown ({e.GetType().Name}: {e.Message}): the terminal shows the plugin's dialog instead.");
            Broken = true;
            return null;
        }
    }

    /// <summary>The game's view of one contract is made. One of the tab's gets the tab's own buttons behind it
    /// (the game's send what is pressed to its contracts on the server, which know nothing of these).
    /// (The game's code is compiled ahead: this hook may never be called. <see cref="Open.Buttons"/> does the same
    /// for the views that are there, again and again while the tab is open.)</summary>
    private static void Shown(ContractViewModel __instance, ContractModel model) => Behind(__instance, model);

    private static bool Behind(ContractViewModel view, ContractModel model)
    {
        if (Number(model.Id) is not { } n || n < FirstId || n >= FirstId + int.MaxValue || ReferenceEquals(_buttons!.GetValue(view), Quiet.Instance))
            return false;
        _buttons.SetValue(view, Quiet.Instance);
        return true;
    }

    private static ulong? Number(ContractId id) => _number?.GetValue(id) as ulong?;

    /// <summary>Every tick of the client: the listings that have changed go to the open tab.</summary>
    public static void Tick()
    {
        if (_open is not { } open)
            return;
        if (open.View is { HasLifetimeExpired: true })
        {
            _open = null;
            return;
        }
        var now = Board.Listings;
        bool changed = !ReferenceEquals(now, _applied);
        // (The views of the contracts are made a moment after the lists change: looked over every few ticks.)
        if (!changed && ++_ticks % 6 != 0)
            return;
        _applied = now;
        Dispatcher.UIThread.Post(() => Hooks.SideContracts.Run(() =>
        {
            if (open.View is not { HasLifetimeExpired: false })
                return;
            if (changed)
                open.Apply(now);
            open.Buttons();
        }));
    }

    /// <summary>The world is left.</summary>
    public static void Clear() => (_open, _applied, Board.DeskTab, Broken) = (null, null, false, false);

    private static LocKey Key(string kind, string text)
    {
        // (A key for every text: the game keeps the first text it was given under a key.)
        uint hash = 2166136261;
        foreach (char c in text)
            hash = (hash ^ c) * 16777619;
        return LocKey.FromString(Gear.Text($"AnimalsOfKemik_Side{kind}{hash:x8}", text));
    }

    /// <summary>One tab that is open: the game's model of a contracts screen, filled from the listings.</summary>
    private sealed class Open(bool atDesk)
    {
        public readonly ContractsScreenModel Model = new();
        public ContractsBlockScreenViewModel? View;
        /// <summary>The game's model of a contract for every listing shown (a listing whose words change gets a new one:
        /// the view reads a contract's words once).</summary>
        private readonly Dictionary<Listing, ContractModel> _made = new();

        public void Apply(Listing[] listings)
        {
            var lists = new[] { Model.AvailableContracts, Model.ActiveContracts, Model.FailedContracts, Model.CompletedContracts };
            var wanted = new List<ContractModel>[4];
            for (int i = 0; i < 4; i++)
                wanted[i] = [];
            var kept = new HashSet<Listing>();
            foreach (var l in listings)
            {
                if (l.State == Standing.Available && !atDesk)
                    continue;
                var words = l with { State = Standing.Available, Tracked = false, Failure = "" };
                if (!_made.TryGetValue(words, out var made))
                {
                    if (Make(l) is not { } fresh)
                        continue;
                    _made[words] = made = fresh;
                }
                kept.Add(words);
                var state = l.State switch { Standing.Available => ContractState.Available, Standing.Active => ContractState.Accepted, Standing.Failed => ContractState.Failed, _ => ContractState.Completed };
                if (made.State != state)
                    made.State = state;
                if (made.Focused != l.Tracked)
                    made.Focused = l.Tracked;
                // (The game's Accept button is only live for a contract that "can be claimed".)
                if (made.CanClaim != (l.State == Standing.Available))
                    made.CanClaim = l.State == Standing.Available;
                if (l.State == Standing.Failed && l.Failure.Length > 0)
                    made.FailureReason = Key("Why", l.Failure);
                wanted[(int)l.State].Add(made);
            }
            foreach (var gone in _made.Keys.Where(k => !kept.Contains(k)).ToList())
                _made.Remove(gone);
            for (int i = 0; i < 4; i++)
            {
                for (int k = lists[i].Count - 1; k >= 0; k--)
                    if (!wanted[i].Contains(lists[i][k]))
                        lists[i].RemoveAt(k);
                foreach (var m in wanted[i])
                    if (!lists[i].Contains(m))
                        lists[i].Add(m);
            }
        }

        /// <summary>The tab's own buttons are put behind every contract's view that is there (see <see cref="Shown"/>).</summary>
        public void Buttons()
        {
            if (View is not { } view)
                return;
            int put = 0;
            foreach (var list in new[] { view.AvailableContracts, view.ActiveContracts, view.FailedContracts, view.CompletedContracts })
                foreach (var contract in list)
                    if (Behind(contract, contract.Model))
                        put++;
            if (put > 0 && !_saidSwept)
                Log.Write("The Side Contracts tab: its buttons were put behind its contracts after their views were made (the game did not call the plugin when it made them).");
            _saidSwept |= put > 0;
        }

        /// <summary>The game's model of a contract, with a definition made here: the listing's words and credits, the
        /// rest borrowed from a contract of the game's own.</summary>
        private static bool _saidBorrowed;

        private static ContractModel? Make(Listing l)
        {
            if (_stock == null)
                _stock = Singleton<DefinitionManager>.Instance.TryGetDefinition<ContractDefinition>(Borrowed, out var borrowed) ? borrowed : Any();
            if (_stock == null)
            {
                if (!_saidNone)
                    Log.Write("The game has no contract to borrow a picture and a stage from: the Side Contracts tab stays empty.");
                _saidNone = true;
                return null;
            }
            var definition = new ContractDefinition();
            void Define(string name, object? value) => Setter(typeof(ContractDefinition), name)!.Invoke(definition, [value]);
            foreach (string name in Copied)
                Define(name, typeof(ContractDefinition).GetProperty(name, All)!.GetValue(_stock));
            // (Its own picture in place of the borrowed contract's, also for when it is completed.)
            if (Content.Named(l.Picture) is { } picture)
            {
                var handle = (ResourceHandle<Keen.VRage.Core.Render.GUIAsset>)new ResourceHandle(in picture);
                Define("ContractImage", handle);
                Define("CompletionImage", handle);
            }
            else if (!_saidBorrowed)
            {
                Log.Write($"Side contract {l.Id} has no picture of its own (\"{l.Picture}\"): the tab shows one borrowed from a contract of the game's.");
                _saidBorrowed = true;
            }
            Define("Title", Key("Title", l.Title));
            Define("Description", Key("Text", l.Text));
            Define("CreditsReward", (FixedPoint)l.Credits);
            Define("GiverName", Key("Giver", l.Giver));
            var model = new ContractModel();
            void Give(string name, object? value) => Setter(typeof(ContractModel), name)!.Invoke(model, [value]);
            object id = default(ContractId);
            _number!.SetValue(id, FirstId + (ulong)l.Id);
            Give("Definition", definition);
            Give("Id", id);
            Give("Locations", System.Collections.Immutable.ImmutableArray.Create(Key("Place", l.Place)));
            // (No blocks are among what the game's list of rewards shows: an empty list of whatever it lists.)
            Give("Rewards", typeof(ContractModel).GetProperty("Rewards", All)!.PropertyType.GetField("Empty", BindingFlags.Static | BindingFlags.Public)!.GetValue(null));
            return model;
        }
    }

    private static ContractDefinition? Any()
    {
        foreach (var any in Singleton<DefinitionManager>.Instance.GetDefinitionsOfType<ContractDefinition>())
            return any;
        return null;
    }

    /// <summary>What stands behind the buttons of the tab's contracts, in place of the game's own contracts screen:
    /// what is pressed becomes an order for the side contract of that number.</summary>
    private sealed class Quiet : IContractsScreen
    {
        public static readonly Quiet Instance = new();
        private static KeenTask Done => System.Threading.Tasks.Task.CompletedTask;

        private static KeenTask Ask(ContractId id, SideAsk what)
        {
            if (Number(id) is { } n && n >= FirstId)
            {
                Board.SideOrders.Enqueue(new SideOrder((int)(n - FirstId), what));
                if (!_saidButton)
                    Log.Write($"The Side Contracts tab: \"{what}\" was pressed for side contract {n - FirstId} (the first press is logged).");
                _saidButton = true;
            }
            return Done;
        }

        public Keen.VRage.Library.Threading.Task<ContractsScreenModel> Attach(Entity? contractsBlock) => KeenTask.FromResult(new ContractsScreenModel());
        public KeenTask AcceptContract(ContractId id) => Ask(id, SideAsk.Accept);
        /// <summary>(Nothing is claimed in the tab yet: no side contract stands as "finished, reward to be had".)</summary>
        public Keen.VRage.Library.Threading.Task<bool> TryCompleteContract(ContractId id) => KeenTask.FromResult(false);
        public KeenTask AbandonContract(ContractId id) => Ask(id, SideAsk.Abandon);
        public KeenTask ToggleFocusContract(ContractId id) => Ask(id, SideAsk.Track);
        public KeenTask Detach() => Done;
    }
}
