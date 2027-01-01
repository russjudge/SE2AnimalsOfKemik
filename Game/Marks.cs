using Avalonia.Threading;
using Keen.Game2.Client.GameSystems.PlayerControl;
using Keen.Game2.Simulation.GameSystems.GPS;
using Keen.Game2.Simulation.GameSystems.Player;
using Keen.VRage.Core.Game.Components;
using Keen.VRage.Core.Game.Data;
using Keen.VRage.Core.Game.Systems;
using Keen.VRage.DCS.Components;
using Keen.VRage.Library.Definitions;
using Keen.VRage.Library.Mathematics;
using Keen.VRage.Library.Utils;
using Keen.VRage.Multiplayer.NetworkStories;
using SE2Core;

namespace SE2AnimalsOfKemik.Game;

/// <summary>
/// The contract's objective on the HUD: one GPS marker of the game, named after the objective, where the contract
/// says (<see cref="Board.Goal"/>). The game saves markers with the world, so the plugin's are known by their
/// description and taken away before a new one is put. Client thread; the marker list is the UI thread's.
/// </summary>
internal static class Marks
{
    private const string Tag = "Contract: " + Lore.Title;
    private static Goal? _shown;
    private static bool _synced, _busy, _said;
    private static double _next;

    public static void Tick(Session client, double now)
    {
        var goal = Board.Goal;
        if (_busy || _synced && goal == _shown || now < _next)
            return;
        _next = now + 1;
        _busy = true;
        Dispatcher.UIThread.Post(() => Hooks.Marker.Run(() =>
        {
            try
            {
                var data = client.Get<IPerPlayerDataClient>();
                if (!data.IsReplicated || data.GetPerPlayerData<GPSMarkersData>(client.Get<ClientPlayersSessionComponent>().LocalPlayerIdentity) is not { } markers)
                    return;     // not yet: tried again in a second
                foreach (var old in markers.GPSMarkers.Concat(markers.MarkersGroups.SelectMany(g => g.Markers)).Where(m => m.Description == Tag).ToList())
                    GPSMarkersData.RemoveMarker(client, old).SkipWait();
                if (goal != null)
                {
                    var cfg = Singleton<DefinitionManager>.Instance.GetConfiguration<GPSMarkersConfiguration>();
                    // (The game's default icon is the one of a mission's marker.)
                    GPSMarkersData.AddMarker(client, new GPSMarkerParams(cfg.PlayerMadeMarkerType, goal.Text, goal.At, cfg.DefaultIcon, new ColorSRGB((byte)255, (byte)170, (byte)40, (byte)255), Tag)).SkipWait();
                    if (!_said)
                        Log.Write($"The objective is marked: \"{goal.Text}\".");
                    _said = true;
                }
                (_shown, _synced) = (goal, true);
            }
            finally
            {
                _busy = false;
            }
        }));
    }

    /// <summary>The world is left: the next one is looked at afresh.</summary>
    public static void Clear() => (_shown, _synced, _next) = (null, false, 0);
}
