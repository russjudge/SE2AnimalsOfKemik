using System;
using Keen.Game2.Simulation.GameSystems.UserMessages;
using Keen.VRage.Core.Game.Components;
using Keen.VRage.Core.Game.Extensions;
using Keen.VRage.Core.Game.Systems;
using Keen.VRage.DCS.Components;
using Keen.VRage.Library.Localization;
using SE2Core;

namespace SE2AnimalsOfKemik.Game;

/// <summary>
/// Short messages to the player ("You need a Windmare Saddle in your inventory"), shown with the game's own
/// notification at the side of the screen. The animals' side puts them on <see cref="Board.Notes"/>; the client
/// shows them. Each one goes into the log as well, so nothing is lost where the game can't show it.
/// </summary>
internal static class Notes
{
    private static bool _failed;

    public static void Show(Session client)
    {
        while (Board.Notes.TryDequeue(out var text))
        {
            Log.Write("To the player: " + text);
            if (_failed)
                continue;
            try
            {
                // (The game looks its texts up by key: the message is given to it under a key of its own first.)
                var message = new UserMessage
                {
                    TitleId = LocKey.FromString(Gear.Text("AnimalsOfKemik_Title", "The Animals of Kemik")),
                    ContentId = LocKey.FromString(Gear.Text("AnimalsOfKemik_Note" + Stable(text), text)),
                    TextTimeout = TimeSpan.FromSeconds(6),
                };
                client.Get<IUserMessages>().DisplayMessage(message);
            }
            catch (Exception e)
            {
                _failed = true;
                Log.Write($"Messages can't be shown on the screen ({e.GetType().Name}: {e.Message}): they are in this log only.");
            }
        }
    }

    /// <summary>The same number for the same text, in every run.</summary>
    private static uint Stable(string text)
    {
        uint h = 2166136261;
        foreach (char c in text)
            h = (h ^ c) * 16777619;
        return h;
    }
}
