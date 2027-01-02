using System;
using Keen.Game2.Client.GameSystems.Missions;
using Keen.Game2.Client.UI.HUD.Notification;
using Keen.Game2.Client.UI.InGame;
using Keen.VRage.Audio;
using Keen.VRage.Core.Game.GameSystems.Audio;
using Keen.VRage.Library.Definitions;
using Keen.VRage.Library.Utils;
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
/// Two kinds are the contract's and are shown as the game shows a mission's: "[done]" - the game's own "objective
/// completed" notice with its jingle; "[goal]" and a text - the new objective, with the jingle of an objective that
/// changed (MissionObjectiveNotificationSessionComponent does the same for the game's missions).
/// </summary>
internal static class Notes
{
    private static bool _failed, _plain, _saidObjective;
    public const string Done = "[done]", Goal = "[goal]";

    /// <summary>The game's notice for objectives. False: it can't be shown (then the plain message is).</summary>
    private static bool Objective(Session client, bool done, string text, bool quiet)
    {
        if (_plain)
            return false;
        try
        {
            var cfg = Singleton<DefinitionManager>.Instance.GetConfiguration<MissionObjectiveNotificationConfiguration>();
            var key = done ? cfg.ObjectiveCompletedKey : LocKey.FromString(Gear.Text("AnimalsOfKemik_Goal" + Stable(text), text));
            client.Get<InGameUI>().ShowNotification(HudNotification.CreateTextNotification(cfg.ObjectiveNotificationIcon, key, NotificationPriority.High, done ? NotificationType.Success : NotificationType.Info));
            string sound = quiet ? "no jingle on top of the one before" : Jingle(client, done ? cfg.OnObjectiveCompleteAudioEvent : cfg.OnObjectiveChangeAudioEvent, cfg.JingleAudioVolume);
            if (!_saidObjective)
                Log.Write($"The game's objective notice is shown ({(done ? "completed" : "new objective")}, {sound}).");
            _saidObjective = true;
            return true;
        }
        catch (Exception e)
        {
            _plain = true;
            Log.Write($"The game's objective notice can't be shown ({e.GetType().Name}: {e.Message}): plain messages instead.");
            return false;
        }
    }

    /// <summary>The game's jingle, played by the session's own audio (as MissionObjectiveNotificationSessionComponent
    /// has it: a service of the client session).</summary>
    private static string Jingle(Session client, AudioEvent? jingle, float volume)
    {
        if (jingle is not { } sound)
            return "the game names no jingle for it";
        try
        {
            // (The game's own notice has it as a [Service]: one of the session's outside services.)
            var audio = client.ExternalServices?.TryGet<IAudioManager>() ?? client.Get<IAudioManager>();
            sound.Play(audio, volume);
            return "jingle played";
        }
        catch (Exception e)
        {
            return $"jingle not to be had: {e.GetType().Name}";
        }
    }

    public static void Show(Session client)
    {
        bool jingled = false;
        while (Board.Notes.TryDequeue(out var text))
        {
            Log.Write("To the player: " + text);
            if (text.StartsWith(Done, StringComparison.Ordinal) || text.StartsWith(Goal, StringComparison.Ordinal))
            {
                bool done = text.StartsWith(Done, StringComparison.Ordinal);
                text = done ? "Objective completed." : "New objective: " + text[Goal.Length..];
                // (One jingle for a step: the completed one, not the new objective's on top of it.)
                if (Objective(client, done, text, jingled))
                {
                    jingled = true;
                    continue;
                }
            }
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
