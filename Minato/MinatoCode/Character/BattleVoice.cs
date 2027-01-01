using System.Runtime.CompilerServices;
using System.Text.Json;
using Godot;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Saves;
using Minato.MinatoCode.Cards;
using GFile = Godot.FileAccess;

namespace Minato.MinatoCode.Character;

// Audio and subtitles are local, cosmetic and owned by the combat scene.
// No combat RNG, model changes or waits on the game action queue.
internal static class BattleVoice
{
    private const string AudioRoot = "res://Minato/audio/";
    private const string Overrides = "user://Minato/voice/";
    private sealed record Catalog(Dictionary<string, string> Lines, Dictionary<string, string[]> Cues);
    private static readonly Lazy<Catalog> Data = new(() =>
        JsonSerializer.Deserialize<Catalog>(GFile.GetFileAsString(AudioRoot + "voice.json"))
        ?? throw new InvalidOperationException("Missing voice catalog"));
    private static readonly ConditionalWeakTable<Node, Channel> Rooms = new();
    private static bool _warned;
    // Opening and victory normally happen only once per room. Rotate across combats.
    private static int _opening;
    private static int _victory;
    private static string? _lastFinisher;

    private sealed class Channel
    {
        public AudioStreamPlayer? Player;
        public Label? Subtitle;
        public ulong Next;
        public ulong End;
        public ulong SkipVictoryUntil;
        public bool QueuedKill;
        public int LastPriority;
        public string? LastLine;
        public readonly Dictionary<string, int> Counts = new();
    }

    public static void Card(MinatoCard card)
    {
        if (!MainFile.InGame) return;
        bool follow = Weave.IsFollow(card);
        // A named technique can take precedence over an ordinary grunt.
        bool named = card.Key[0] == 'R' || card.Key is "S06" or "C04" or "C08" or "C12" or "U03"
            or "U04" or "U06" or "U08" or "U09" or "U10" or "U11" or "U14" or "U26" or "U36"
            or "A01" or "M04" or "D03" or "D04" or "D06" or "D07" or "D08";
        int priority = named ? 2 : follow || card.Key[0] == 'D' ? 1 : 0;
        Say(card.Owner, card.Key, priority, follow && priority == 1);
    }

    internal static void Say(Player owner, string cue, int priority = 1, bool follow = false)
    {
        if (!MainFile.InGame) return;
        try
        {
            if (!LocalContext.IsMe(owner) || !NGame.IsGameFocusedWindow()) return;
            if (cue == "kill" && !MinatoOptions.KillVoice) return;
            var room = NCombatRoom.Instance;
            if (room == null || !GodotObject.IsInstanceValid(room) || !room.IsInsideTree()) return;
            var visuals = room.GetCreatureNodeIncludingDying(owner.Creature)?.Visuals;
            var anchor = visuals?.TalkPosition;
            var pos = anchor != null ? room.GetGlobalTransform().AffineInverse() * anchor.GlobalPosition :
                new Vector2(room.Size.X * .25f, room.Size.Y * .39f);
            var settings = SaveManager.Instance.SettingsSave;
            var volume = Math.Clamp(settings.VolumeMaster, 0f, 1f) * Math.Clamp(settings.VolumeSfx, 0f, 1f)
                * Math.Clamp(MinatoOptions.VoiceVolume * .01f, 0f, 1f);
            Play(room, pos, cue, priority, follow, volume, MinatoOptions.Subtitles);
        }
        catch (Exception e)
        {
            if (_warned) return;
            _warned = true;
            MainFile.Logger.Warn($"Cannot play {cue}: {e.Message}");
        }
    }

    internal static bool Play(Control room, Vector2 pos, string cue, int priority,
        bool follow, float volume, bool subtitles)
    {
        if (volume <= 0f && !subtitles) return false;
        var channel = Rooms.GetValue(room, _ => new Channel());
        ulong now = Time.GetTicksMsec();
        if (cue == "lose") channel.QueuedKill = false;
        if (channel.QueuedKill || (cue is "win" or "narrow" && now < channel.SkipVictoryUntil))
            return false;
        var player = channel.Player;
        bool playing = player != null && GodotObject.IsInstanceValid(player) && player.Playing;
        if (cue == "kill")
        {
            // One finishing line for a burst of simultaneous deaths. Wait for the
            // skill's actual sound to finish, never for the ordinary attack cooldown.
            if (channel.LastPriority >= priority && (playing || now < channel.Next)) return false;
            double remaining = playing
                ? player!.Stream.GetLength() - player.GetPlaybackPosition()
                : channel.End > now ? (channel.End - now) / 1000d : 0;
            if (remaining > .04)
            {
                channel.QueuedKill = true;
                var wait = room.CreateTween().SetIgnoreTimeScale(true);
                wait.TweenInterval(Math.Min(remaining, 10) + .05);
                wait.TweenCallback(Callable.From(() =>
                {
                    if (!channel.QueuedKill) return;
                    channel.QueuedKill = false;
                    try
                    {
                        if (!room.IsInsideTree() || room.IsQueuedForDeletion()) return;
                        if (MainFile.InGame && (!MinatoOptions.KillVoice || !NGame.IsGameFocusedWindow() ||
                            NCombatRoom.Instance != room)) return;
                        Play(room, pos, cue, priority, false, volume, subtitles);
                    }
                    catch (Exception e)
                    {
                        if (!_warned) MainFile.Logger.Warn($"Cannot play finishing line: {e.Message}");
                        _warned = true;
                    }
                }));
                return true;
            }
        }
        if ((now < channel.Next || playing) && priority <= channel.LastPriority) return false;
        if (playing && priority < 2) return false;

        var data = Data.Value;
        // A thread follow-up keeps its own skill line. Use the general call only
        // for basic punches/blocks or a future card with no recorded cue.
        string group = follow && (cue is "S01" or "S02" || !data.Cues.ContainsKey(cue)) ? "follow" : cue;
        if (!data.Cues.TryGetValue(group, out var names) || names.Length == 0) return false;
        if (group == "kill")
        {
            var pool = names.Where(n => n != _lastFinisher && n != channel.LastLine).ToArray();
            if (pool.Length > 0) names = pool;
        }
        int index = group switch
        {
            "kill" => Random.Shared.Next(names.Length),
            "start" or "boss" => _opening,
            "win" => _victory,
            _ => channel.Counts.GetValueOrDefault(group)
        };
        index %= names.Length;
        if (names[index] == channel.LastLine && names.Length > 1) index = (index + 1) % names.Length;
        string line = names[index];
        string caption = data.Lines[line];
        AudioStream? audio = null;
        // Both lookup keys come from the installed mod. Never accept a path from game text.
        foreach (string key in new[] { cue, line })
        {
            string file = Overrides + key + ".wav";
            if (!GFile.FileExists(file)) continue;
            using var raw = GFile.Open(file, GFile.ModeFlags.Read);
            if (raw == null || raw.GetLength() is < 44 or > 6000000) continue;
            var sample = AudioStreamWav.LoadFromFile(file);
            if (sample == null || sample.GetLength() <= 0 || sample.GetLength() > 10) continue;
            sample.LoopMode = AudioStreamWav.LoopModeEnum.Disabled;
            audio = sample;
            string text = Overrides + key + ".txt";
            caption = GFile.FileExists(text) ? GFile.GetFileAsString(text).Trim() : "";
            if (caption.Length > 38) caption = string.Concat(caption.EnumerateRunes().Take(36)) + "…";
            break;
        }
        audio ??= ResourceLoader.Load<AudioStream>(AudioRoot + "voice/" + line + ".wav");
        if (audio == null) return false;
        if (player == null || !GodotObject.IsInstanceValid(player))
        {
            channel.Player = player = new AudioStreamPlayer { Name = "MinatoVoice", MaxPolyphony = 1 };
            room.AddChild(player);
        }
        player.Stop();
        if (volume > 0)
        {
            player.Stream = audio;
            player.VolumeDb = Mathf.LinearToDb(Math.Clamp(volume, 0f, 1f));
            player.Play();
        }
        int next = (index + 1) % names.Length;
        if (group == "kill")
        {
            _lastFinisher = line;
            channel.SkipVictoryUntil = now + (ulong)(1000 * Math.Max(4, audio.GetLength() + .5));
        }
        else if (group is "start" or "boss") _opening = next;
        else if (group == "win") _victory = next;
        else channel.Counts[group] = next;
        channel.LastLine = line;
        channel.LastPriority = priority;
        // Leave a little breathing room between attacks, even with fast mode enabled.
        double rest = priority switch { 0 => 1.55, 1 => .84, _ => .45 };
        channel.End = now + (ulong)(1000 * audio.GetLength());
        channel.Next = now + (ulong)(1000 * Math.Max(audio.GetLength() + .13, rest));
        if (channel.Subtitle is { } previous && GodotObject.IsInstanceValid(previous))
        {
            previous.Hide();
            previous.QueueFree();
        }
        if (subtitles && !string.IsNullOrWhiteSpace(caption))
            channel.Subtitle = Caption(room, pos, caption, audio.GetLength());
        return true;
    }

    private static Label Caption(Control room, Vector2 pos, string text, double length)
    {
        var label = new Label
        {
            Name = "MinatoLine", Text = text, MouseFilter = Control.MouseFilterEnum.Ignore,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            ZIndex = 12
        };
        label.AddThemeFontOverride("font", new SystemFont
        {
            FontNames = ["Microsoft YaHei", "PingFang SC", "Noto Sans CJK SC", "Source Han Sans SC"],
            FontWeight = 600
        });
        label.AddThemeFontSizeOverride("font_size", text.Length > 20 ? 18 : 22);
        label.AddThemeColorOverride("font_color", new Color("fff3cd"));
        var panel = new StyleBoxFlat { BgColor = new Color("13182ce6"), BorderColor = new Color("efb554") };
        panel.SetCornerRadiusAll(12);
        panel.BorderWidthBottom = 2;
        panel.ContentMarginTop = panel.ContentMarginBottom = 5;
        panel.ContentMarginLeft = panel.ContentMarginRight = 14;
        label.AddThemeStyleboxOverride("normal", panel);
        room.AddChild(label);
        var size = label.GetCombinedMinimumSize();
        label.Size = size;
        label.Position = new Vector2(
            Math.Clamp(pos.X - size.X / 2, 12f, Math.Max(12f, room.Size.X - size.X - 12f)),
            Math.Clamp(pos.Y - size.Y - 16, 18f, Math.Max(18f, room.Size.Y - size.Y - 18)));
        var tween = label.CreateTween();
        tween.TweenInterval(Math.Max(.72, length + .12));
        tween.TweenProperty(label, "modulate:a", 0f, .18);
        tween.TweenCallback(Callable.From(label.QueueFree));
        return label;
    }
}
