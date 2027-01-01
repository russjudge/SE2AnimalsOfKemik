using System.Diagnostics;
using Keen.VRage.Library.Mathematics;
using Keen.VRage.Voxels.Components;
using Keen.VRage.Voxels.Storage;
using SE2Core;

namespace SE2AnimalsOfKemik.Game;

/// <summary>
/// Where the ground is dug away (the Leviathan's tunnels, in this game or an earlier one). The planet's surface as its
/// generator gives it knows nothing of that, and the game's physics only has the ground near moving bodies; the rock
/// itself can be asked, though: is there any at this point? Answers are kept, a few new ones are looked up each tick.
/// Server's tick only.
/// </summary>
internal sealed class Holes(Func<Vector3D, Vector3D> ground)
{
    /// <summary>Answers are kept for cells this wide; nothing is asked further than Reach from the player; a hole
    /// counts from Below metres down, and is followed down to Most.</summary>
    private const double Cell = 1.5, Reach = 330, Below = 2, Most = 150;
    private const int PerTick = 60, Settles = 300, Stale = 1200;

    /// <summary>How deep, and in which tick that was asked (after Stale ticks it is asked again: the player digs too).</summary>
    private readonly Dictionary<(int, int, int), (float Deep, int Tick)> _known = new();
    private readonly List<(Vector3D At, double Radius, int Tick)> _fresh = new();
    private VoxelPlanetComponent? _planet;
    private Vector3D _centre, _player;
    private StorageData _one;
    private bool _made, _failed, _found, _unpinned;
    private int _tick, _left, _reads, _slow, _told;
    /// <summary>Milliseconds spent asking: in all, and this tick (no more than TickMs of a tick go into it).</summary>
    private double _spent, _spentNow;
    private const double TickMs = 1.5;

    public void Tick(VoxelPlanetComponent? planet, Vector3D centre, Vector3D player)
    {
        if (!ReferenceEquals(planet, _planet))
        {
            _planet = planet;
            _known.Clear();
            _fresh.Clear();
        }
        (_centre, _player, _left, _spentNow) = (centre, player, PerTick, 0);
        _tick++;
        // What was dug a while ago is in the rock by now: from here on the rock is asked about it.
        for (int i = _fresh.Count - 1; i >= 0; i--)
            if (_tick - _fresh[i].Tick > Settles)
            {
                var (at, radius, _) = _fresh[i];
                _fresh.RemoveAt(i);
                Forget(at, radius + 4);
                Tell(at, radius);
            }
        if (_known.Count > 80000)
            _known.Clear();
    }

    /// <summary>The Leviathan has just taken a ball of rock out.</summary>
    public void Dug(Vector3D at, double radius)
    {
        _fresh.Add((at, radius, _tick));
        Forget(at, radius + 4);
    }

    /// <summary>How deep the ground is gone under a point of the planet's own surface (0: it is there; not a number:
    /// not known - too far from the player, or no time left this tick).</summary>
    public double Depth(Vector3D surface)
    {
        if (_failed || !Hooks.Pits.On || _planet?.Entity.CompositionData == null || Vector3D.DistanceSquared(surface, _player) > Reach * Reach)
            return double.NaN;
        var up = Vector3D.Normalize(surface - _centre);
        // Just dug: the game may not have taken the rock out yet. The ball itself says how deep it goes.
        double fresh = 0;
        foreach (var (at, radius, _) in _fresh)
        {
            var off = surface - at;
            double high = Vector3D.Dot(off, up), flat = off.LengthSquared() - high * high;
            if (flat >= radius * radius)
                continue;
            double half = Math.Sqrt(radius * radius - flat);
            if (high < half - Below && high > -half)
                fresh = Math.Max(fresh, high + half);
        }
        if (fresh > 0)
            return fresh;
        var key = Key(surface);
        bool had = _known.TryGetValue(key, out var was);
        if (had && _tick - was.Tick < Stale)
            return was.Deep;
        if (_left <= 0 || _spentNow > TickMs)
            return had ? was.Deep : double.NaN; // next tick
        float deep = Measure(surface, up);
        if (_failed)
            return double.NaN;
        _known[key] = (deep, _tick);
        if (deep > 0 && !_found)
        {
            _found = true;
            Log.Write($"First hole in the ground found: {deep:0} m deep.");
        }
        return deep;
    }

    private (int, int, int) Key(Vector3D at)
    {
        var local = at - _centre;
        return ((int)Math.Floor(local.X / Cell), (int)Math.Floor(local.Y / Cell), (int)Math.Floor(local.Z / Cell));
    }

    private void Forget(Vector3D at, double radius)
    {
        if (_known.Count == 0)
            return;
        var local = at - _centre;
        double r2 = radius * radius;
        List<(int, int, int)>? drop = null;
        foreach (var k in _known.Keys)
        {
            var c = new Vector3D((k.Item1 + .5) * Cell, (k.Item2 + .5) * Cell, (k.Item3 + .5) * Cell);
            if (Vector3D.DistanceSquared(c, local) < r2)
                (drop ??= new()).Add(k);
        }
        if (drop != null)
            foreach (var k in drop)
                _known.Remove(k);
    }

    /// <summary>Down from the surface: nothing 2 m under it means a hole; then in steps to the first rock.</summary>
    private float Measure(Vector3D surface, Vector3D up)
    {
        long start = Stopwatch.GetTimestamp();
        try
        {
            if (Rock(surface - up * Below))
                return 0;
            double deep = Below;
            while (deep < Most && !Rock(surface - up * (deep + 3)))
                deep += 3;
            for (int i = 0; i < 2 && deep < Most && !Rock(surface - up * (deep + 1)); i++)
                deep += 1;
            return (float)(deep + .5);
        }
        catch (Exception e)
        {
            _failed = true;
            Log.Write($"The ground can't be asked where it is dug away ({e.GetType().Name}: {e.Message}): animals walk as if it were whole.");
            return 0;
        }
        finally
        {
            double ms = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            _spent += ms;
            _spentNow += ms;
            // The game's careful way of reading (it first makes sure that part of the planet is in memory) can be slow.
            // What is asked about is near the player, where it is in memory anyway: then the plain way will do.
            if (!_unpinned && _reads >= 300 && _spent / _reads > .04)
            {
                _unpinned = true;
                Log.Write($"Asking the ground costs {_spent / _reads * 1000:0} microseconds a look: from here on without the game's request to keep that part of the planet in memory.");
            }
            if (_reads >= 2000 && _told == 0)
            {
                _told = 1;
                Log.Write($"Asking the ground: {_reads} looks took {_spent:0.0} ms in all.");
            }
            // The first look may have to fetch that part of the planet; after that it must be quick.
            if (ms > 25 && _reads > 50 && ++_slow >= 5 && !_failed)
            {
                _failed = true;
                Log.Write($"Asking the ground where it is dug away takes too long ({ms:0} ms for one place): no longer done.");
            }
        }
    }

    private bool Rock(Vector3D at)
    {
        if (!_made)
        {
            _one = new StorageData(Vector3I.One, StorageDataTypeFlags.Content, true, "Kemik");
            _made = true;
        }
        var voxel = _planet!.WorldToStoragePosition(at);
        _planet.ReadRange(ref _one, StorageDataTypeFlags.Content, 0, voxel, voxel, pinned: !_unpinned);
        _left--;
        _reads++;
        return _one.Content(0) > VoxelDataConstants.ISO_LEVEL;
    }

    /// <summary>For the log: what the rock says where a ball was dug that reaches the surface.</summary>
    private void Tell(Vector3D at, double radius)
    {
        if (_told >= 4 || _failed || _planet?.Entity.CompositionData == null)
            return;
        var top = ground(at);
        var up = Vector3D.Normalize(top - _centre);
        double high = Vector3D.Dot(top - at, up);
        if (Math.Abs(high) > radius - 4 || Vector3D.DistanceSquared(top, _player) > Reach * Reach)
            return;
        if (_told == 0)
            _told = 1;
        _told++;
        Log.Write($"A tunnel's mouth, read back from the rock: {Measure(top, up):0} m deep (the ball dug there goes {high + radius:0} m down).");
    }

    public void Leave()
    {
        if (_made)
            _one.Dispose();
        _made = false;
        _known.Clear();
        _fresh.Clear();
    }
}
