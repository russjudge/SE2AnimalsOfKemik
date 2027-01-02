using System.Collections.Concurrent;
using Keen.VRage.Library.Mathematics;

namespace SE2AnimalsOfKemik;

public enum Species { Tricheliped, Vorathorn, Windmare, Skrillhop, Glimmerwing, Leviathan }

/// <summary>What fills the place a creature is in.</summary>
public enum Air { Kemik, Oxygen, Vacuum }

/// <summary>The player or one of the game's own NPCs, as the animals see them this tick.</summary>
public sealed class Person
{
    /// <summary>The game's object, for whoever has to hurt them.</summary>
    public required object Body { get; init; }
    public Vector3D Feet, Middle, Eyes;
    public Vector3 Look = Vector3.Forward;
    public Vector3D Velocity;
    public bool IsPlayer, Alive = true;
    /// <summary>An enemy of the player.</summary>
    public bool Hostile;
    /// <summary>On the ground on their own feet: not in a vehicle, not flying.</summary>
    public bool OnFoot = true;
    /// <summary>Metres from which what they do can be heard through the ground.</summary>
    public double Noise;
}

/// <summary>What the animals need from the game. Server thread only.</summary>
public interface ISurroundings
{
    Vector3D PlanetCentre { get; }
    /// <summary>The planet's surface below (or above) a point.</summary>
    bool Ground(Vector3D at, out Vector3D point);
    void Hurt(Person who, double damage, Vector3D at, Vector3 way);
    Air AirAt(Vector3D at);
    /// <summary>Takes a ball of rock away.</summary>
    void Dig(Vector3D at, double radius);
    /// <summary>The nearest point of a grid that stands still, within so many metres.</summary>
    Vector3D? Post(Vector3D at, double within);
    /// <summary>How deep the ground is dug away under a point of the planet's own surface, in metres (0: it is there;
    /// not a number: that isn't known).</summary>
    double Pit(Vector3D surface);
    /// <summary>What is built near the player - bases, stations, ships that stand about: each as the box it fills.
    /// Animals that walk keep out of these boxes.</summary>
    IReadOnlyList<Yard> Yards { get; }
    /// <summary>The first solid thing on a line - the ground as it is now (dug out or not), a rock, a tree, a grid:
    /// how far, and which way its surface faces. Null: nothing there, or nothing known there.</summary>
    (double Far, Vector3 Normal)? Solid(Vector3D from, Vector3D way, double length);
    /// <summary>One item ("Trap", "Containment", "Saddle") into the player's inventory. False: not given - no room,
    /// or these are not items here (then the things are free, as they were).</summary>
    /// <summary>Trap, containment and saddle are items of the game here (else the test keys make them).</summary>
    bool Items { get; }
    /// <summary>The player has a tool in the hands, or is taking one out.</summary>
    bool Holding { get; }
    /// <summary>The tool in the player's hands is this item of the plugin ("Trap", "Containment", "Saddle").</summary>
    bool Holds(string item);
    bool Give(string item);
    /// <summary>One item out of the player's inventory. False: they have none. (Where these are not items: true.)</summary>
    bool Take(string item);
}

/// <summary>The box a grid fills: its middle, which way its three sides point, and half its size along each.</summary>
public readonly record struct Yard(Vector3D Centre, Vector3D X, Vector3D Y, Vector3D Z, Vector3D Half);

/// <summary>A bullet's path, or a tool's.</summary>
public readonly record struct Shot(Vector3D From, Vector3 Way, double Length, double Damage, object? Shooter);
public readonly record struct Blast(Vector3D At, double Radius, double Damage);
public enum Ask { Summon, Clear, ThrowTrap, PlaceContainment, Saddle, Use, Roam, Dive, Unsaddle, Hitch, Breach, Dismount, Mount, UseAimed, Drop, ContractAccept, ContractNext, ContractNear, ContractAbandon, ContractAbandonAsk, DeskHere }
/// <summary>From the keys and, later, from the items in the player's hands.</summary>
public readonly record struct Order(Ask What, int Id = 0);
/// <summary>An animal that is solid now: where its seat is and how it stands. Only Windmares so far.</summary>
/// <summary>Vessel: not an animal but a containment vessel (its box is another, and it stands still).</summary>
public sealed record Solid(int Id, Vector3D Seat, Vector3 Up, Vector3 Facing, bool Saddled, bool Ridden, bool Vessel = false);
/// <summary>A trap or containment has left the player's hand: the path the game predicted for it, a point for every
/// sixtieth of a second, and whether it ends on something.</summary>
public sealed record Throw(string What, Vector3D[] Path, bool Lands);
/// <summary>Swing: how far the mouse has gone sideways since the world began, in radians of turning (right is more).
/// Steer: the rider steers with it (false: they only look about).</summary>
public sealed record PlayerView(Vector3D At, Vector3D Eyes, Vector3 Look, bool OnFoot, float Forward, float Turn, bool Steer = true, float Swing = 0);

/// <summary>One model as the client draws it: an animal, or a thing (trap, containment, saddle).</summary>
public readonly record struct Shown(int Id, string Model, Vector3D At, Vector3 Up, Vector3 Facing, string Clip, int Serial, float Age, float Rate, bool Snap, float Stretch, string Sound, float Loud, bool Saddled, float Bend = 0, float Fall = 0);

/// <summary>A thing the player aims at (its number as it is drawn), and what using it does: "pickup", "dock", "open", "close".</summary>
public sealed record Aim(int Id, string What);

/// <summary>What the Side Contracts terminal shows when it is used: a dialog of the game's own with a heading, a text
/// and two buttons; what each button asks of the contract (null: it only closes).</summary>
public sealed record Sheet(string Title, string Text, string Confirm, string Cancel, Ask? OnConfirm, Ask? OnCancel);

/// <summary>How a side contract stands, as the "Side Contracts" tab of the game's terminal lists it.</summary>
public enum Standing { Available, Active, Failed, Completed }

/// <summary>One side contract as that tab lists it - all it needs to be listed is this. Id: its own number, for good
/// (the tab's buttons name it by that). Place: where it takes the player. Tracked: its objective is marked.
/// Failure: why it failed, where it did.</summary>
public sealed record Listing(int Id, string Title, string Text, string Place, string Giver, int Credits, Standing State, bool Tracked, string Failure = "");

/// <summary>What the tab's buttons ask for a side contract.</summary>
public enum SideAsk { Accept, Abandon, Track }

public readonly record struct SideOrder(int Contract, SideAsk What);

/// <summary>Something to hear once.</summary>
public readonly record struct Event(string Sound, Vector3D At, double Loud);

/// <summary>The only thing the server's thread and the client's thread share.</summary>
public static class Board
{
    public static volatile IReadOnlyList<Shown> Things = Array.Empty<Shown>();
    /// <summary>What the contract has the client draw besides (the specimen on the dissection table).</summary>
    public static volatile IReadOnlyList<Shown> Props = Array.Empty<Shown>();
    public static volatile PlayerView? Player;
    /// <summary>The player is held where they are (a Vorathorn's grip) or rides (the mount carries them).</summary>
    public static volatile bool Riding;
    /// <summary>The animals near the player that get a body (and, saddled, a seat) from the game side.</summary>
    public static volatile Solid[] Solids = [];
    /// <summary>Where the player is pulled to this tick (a Vorathorn's vine, or off the saddle).</summary>
    public static volatile Tuple<Vector3D>? Drag;
    /// <summary>Where the rider sits this tick, and which way the mount faces.</summary>
    public static volatile Tuple<Vector3D, Vector3, Vector3>? Seat;
    /// <summary>The mount's box is held back by something: from where it should be to where it is.</summary>
    public static volatile Tuple<Vector3D>? Stuck;
    /// <summary>What to show on screen for a moment (null: nothing).</summary>
    public static volatile string? Hint;
    /// <summary>The trap or containment the player aims at and may use with the game's own key (null: none).</summary>
    public static volatile Aim? Aimed;
    public static readonly ConcurrentQueue<Event> Events = new();
    public static readonly ConcurrentQueue<Shot> Shots = new();
    public static readonly ConcurrentQueue<Vector3D> Gunfire = new();
    public static readonly ConcurrentQueue<Blast> Blasts = new();
    public static readonly ConcurrentQueue<Order> Orders = new();
    /// <summary>The keys of the contract (they count away from Kemik too, where the animals' orders are dropped).</summary>
    public static readonly ConcurrentQueue<Ask> Deeds = new();
    /// <summary>The player stands at the contract terminal of Dustspire Junction and the contract is to be had.</summary>
    public static volatile bool Offer;
    /// <summary>The contract's objective, for the client to mark (null: none).</summary>
    public static volatile Goal? Goal;
    public static readonly ConcurrentQueue<Throw> Throws = new();
    /// <summary>The terminal's dialog can't be shown in this game build: the contract is accepted at it with the
    /// plugin's key instead.</summary>
    public static volatile bool DeskPlain;
    /// <summary>Every side contract there is, as the "Side Contracts" tab lists them (each contract puts its own in).</summary>
    public static volatile Listing[] Listings = [];
    /// <summary>What was asked for in that tab.</summary>
    public static readonly ConcurrentQueue<SideOrder> SideOrders = new();
    /// <summary>The game's terminal has the "Side Contracts" tab, and the Side Contracts terminal opens it with the
    /// game's own key: the contract then shows no dialog of its own there.</summary>
    public static volatile bool DeskTab;
    /// <summary>How often the game's terminal screen was opened at a Side Contracts terminal (by the game's own key
    /// on its display): the contract's own dialog stands in where that never comes.</summary>
    public static volatile int DeskOpens;
    /// <summary>What the Side Contracts terminal is to show, for the client to put on the screen.</summary>
    public static readonly ConcurrentQueue<Sheet> Sheets = new();
    /// <summary>Short messages for the player, shown on the screen by the client.</summary>
    public static readonly ConcurrentQueue<string> Notes = new();
    /// <summary>The animals' side is running here (on Kemik, with a player): what is thrown has somewhere to go.</summary>
    public static volatile bool Live;
    /// <summary>The player carries a full trap or a containment before them: their hands are to be empty. Carrying
    /// is true for as long as they do; Unhand asks the client, once, to put away what is in the hands.</summary>
    public static volatile bool Carrying, Unhand;

    /// <summary>The world is gone.</summary>
    public static void Clear()
    {
        Things = Array.Empty<Shown>();
        Props = Array.Empty<Shown>();
        Player = null;
        Riding = false;
        Solids = [];
        Seat = null;
        Stuck = null;
        Drag = null;
        Hint = null;
        Live = false;
        Offer = false;
        Goal = null;
        Deeds.Clear();
        SideOrders.Clear();
        Listings = [];
        Carrying = Unhand = false;
        Throws.Clear();
        Notes.Clear();
        Sheets.Clear();
        Aimed = null;
        Events.Clear();
        Shots.Clear();
        Gunfire.Clear();
        Blasts.Clear();
        Orders.Clear();
        Throws.Clear();
    }
}
