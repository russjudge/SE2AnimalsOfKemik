using Keen.Game2.Simulation.WorldObjects.CubeBlocks;
using Keen.VRage.Core.Game.Data;
using Keen.VRage.Core.Game.Systems;
using Keen.VRage.DCS.Components;
using Keen.VRage.Library.Definitions;
using Keen.VRage.Library.Mathematics;
using SE2Core;

namespace SE2AnimalsOfKemik.Game;

/// <summary>
/// The game as the contract sees it (<see cref="IMission"/>): where the contract terminal of Dustspire Junction is,
/// the ground of Kemik, the stations' grids, and whether one of the contract's datapads was opened. Server thread.
/// </summary>
internal sealed class Mission(Session server, ServerSide side) : IMission
{
    /// <summary>The contract terminal of Dustspire Junction: the definition its contract block names
    /// (Content\Colonization\VS2-3\Contracts\Blocks\Kemik\DustspireJunctionStation_ContractBlockDefinition.def).</summary>
    private static readonly Guid Dustspire = new("bdad5995-9cae-4cf5-a310-5ed4e6c6bd79");
    private static volatile bool _read;
    private static readonly HashSet<Guid> FirstPads = [.. Lore.Pads.Where(p => Lore.First.Contains(p.Id)).Select(p => Guid.Parse(p.Guid))];
    private readonly Works _works = Fresh(server);

    /// <summary>(A new world: what was opened in the one before does not count.)</summary>
    private static Works Fresh(Session server)
    {
        _read = false;
        return new Works(server);
    }
    private Vector3D? _terminal;
    private int _tick, _looked = -100000;
    private bool _said, _saidNone, _saidRead;

    public static void Declare(Feature f) =>
        f.Prefix("Keen.Game2.Simulation.WorldObjects.Datapads.DatapadServerSessionComponent", "MarkAsRead", typeof(Mission), nameof(Opened));

    /// <summary>The game notes that a player opened a datapad (every time one is opened).</summary>
    private static void Opened(object datapad)
    {
        if (datapad is Definition d && FirstPads.Contains(d.Guid))
            _read = true;
    }

    public void Tick()
    {
        _tick++;
        _works.Tick();
    }

    public Vector3D? Terminal
    {
        get
        {
            if (_tick - _looked < 180)
                return _terminal;
            _looked = _tick;
            _terminal = null;
            int all = 0;
            foreach (var e in server.GetEntitiesOfType<ContractBlockComponent>())
            {
                all++;
                if (e.TryGet<ContractBlockComponent>() is { } block && block.Id == Dustspire)
                    _terminal = e.Data.GetWorldTransform().Position;
            }
            if (_terminal is { } at && !_said)
            {
                _said = true;
                Log.Write($"The contract terminal of Dustspire Junction is at {at.X:0}, {at.Y:0}, {at.Z:0}: the contract \"{Lore.Title}\" is offered there.");
            }
            else if (_terminal == null && !_saidNone && _tick > 600)
            {
                _saidNone = true;
                Log.Write($"No contract terminal of Dustspire Junction in this world so far ({all} contract terminals in all): the contract can be accepted with the test key.");
            }
            return _terminal;
        }
    }

    public bool Kemik => side.OnKemik;
    public Vector3D Centre => side.PlanetCentre;
    public bool Ground(Vector3D at, out Vector3D point) => side.Ground(at, out point);
    public (Vector3D At, Vector3 Forward, Vector3 Up)? Standing(int site) => _works.Standing(site);
    public bool Raise(int site, Plan plan, Vector3D at, Vector3 forward, Vector3 up) => _works.Raise(site, plan, at, forward, up);
    public void Raze(int site) => _works.Raze(site);
    public bool Screen(int site, string text, string? picture) => _works.Screen(site, text, picture);
    public int Wire(int site) => _works.Wire(site);
    public int Pressed() => _works.Pressed();
    public int Shape(Mesa mesa) => side.Shape(mesa);

    public bool Read()
    {
        if (!_read)
            return false;
        _read = false;
        if (!_saidRead)
        {
            _saidRead = true;
            Log.Write("A datapad of the research station was opened.");
        }
        return true;
    }
}
