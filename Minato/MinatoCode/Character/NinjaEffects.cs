using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using Minato.MinatoCode.Cards;
using Minato.MinatoCode.Powers;

namespace Minato.MinatoCode.Character;

// Effects are parented to this battle and use its coordinates. They never participate
// in targeting, consume a random roll, or hold up the action queue.
internal static class NinjaEffects
{
    private const string Root = "res://Minato/images/";
    private static bool _warned;
    private static void InRoom(Action<NCombatRoom> draw)
    {
        if (!MainFile.InGame) return;
        try
        {
            var room = NCombatRoom.Instance;
            if (room != null && GodotObject.IsInstanceValid(room) && room.IsInsideTree()) draw(room);
        }
        catch (Exception e)
        {
            if (_warned) return;
            _warned = true;
            MainFile.Logger.Warn($"Skipping combat effect: {e.Message}");
        }
    }

    private static Vector2? At(NCombatRoom room, Creature who)
    {
        var marker = room.GetCreatureNode(who)?.Visuals?.VfxSpawnPosition;
        if (marker == null || !GodotObject.IsInstanceValid(marker) || !marker.IsInsideTree()) return null;
        return room.GetGlobalTransform().AffineInverse() * marker.GlobalPosition;
    }

    public static void Form(Creature who, bool combo = false)
    {
        if (!MainFile.InGame || who.Player?.Character is not Minato) return;
        InRoom(room =>
        {
            var node = room.GetCreatureNode(who)?.Visuals;
            if (node == null) return;
            bool golden = MinatoOptions.CombatEffects &&
                (combo || who.HasPower<NinjaR05>() || who.HasPower<NinjaR21>());
            ChangeSprites(node, golden);
        });
    }

    internal static void ChangeSprites(Node node, bool golden)
    {
        if (node.GetNodeOrNull<Sprite2D>("Visuals/Idle") is not { } idle ||
            node.GetNodeOrNull<Sprite2D>("Visuals/Thrust") is not { } thrust ||
            node.GetNodeOrNull<Sprite2D>("Visuals/Channel") is not { } cast) return;
        void Set(Sprite2D sprite, string image, Vector2 position, float scale)
        {
            if (ResourceLoader.Load<Texture2D>(Root + image + ".png") is not { } art) return;
            sprite.Texture = art;
            sprite.Position = position;
            sprite.Scale = Vector2.One * scale;
        }
        if (golden)
        {
            Set(idle, "chakra", new Vector2(0, -138), .30f);
            Set(thrust, "chakra_strike", new Vector2(0, -104), .327f);
            Set(cast, "chakra_cast", new Vector2(14, -110), .33f);
        }
        else
        {
            Set(idle, "battle", new Vector2(34, -142), .192f);
            Set(thrust, "attack", new Vector2(0, -123), .205f);
            Set(cast, "cast", new Vector2(20, -109), .298f);
        }
    }

    public static void Impact(Creature source, Creature target, string kind, double delay = 0)
    {
        if (!MainFile.InGame || !MinatoOptions.CombatEffects) return;
        InRoom(room =>
        {
            if (At(room, source) is not { } origin || At(room, target) is not { } end) return;
            Emit(room, origin, end, kind, delay);
        });
    }

    public static void Strike(MinatoCard card, Creature target)
    {
        if (!MainFile.InGame || !MinatoOptions.CombatEffects) return;
        var owner = card.Owner.Creature;
        if (card.Key is "R09" or "D08") Impact(owner, target, "beast", .11);
        else if (card.Orb) Impact(owner, target, "orb", .14);
        else if (card.Key[0] == 'D' || card.Key == "R27") Impact(owner, target, "fox", .07);
        else if (Weave.IsFollow(card)) Impact(owner, target, "thread", .05);
        else if (card.Key is "C01" or "C03" or "C05" or "U04" or "U08" or "U12" or "U20"
            or "R06" or "R07" or "R10" or "R11" or "M01" or "M02")
            Impact(owner, target, "flash", .07);
    }

    private static void Stroke(Node2D layer, Color color, float width, Vector2[] points)
    {
        var stroke = new Line2D
        {
            Width = width, DefaultColor = color, Points = points, Antialiased = true,
            BeginCapMode = Line2D.LineCapMode.Round, EndCapMode = Line2D.LineCapMode.Round
        };
        layer.AddChild(stroke);
    }

    private static Vector2[] Arc(float radius, float angle, float sweep, float aspect = 1f)
    {
        var points = new Vector2[32];
        for (int i = 0; i < points.Length; i++)
        {
            float t = i / (points.Length - 1f);
            var p = Vector2.FromAngle(angle + t * sweep);
            points[i] = new Vector2(p.X, p.Y * aspect) * radius;
        }
        return points;
    }

    internal static void Emit(Node room, Vector2 origin, Vector2 end, string kind, double delay)
    {
        var color = new Color(kind switch
        {
            "orb" => "4dddff", "beast" => "e099ff", "thread" => "ff5774",
            "fox" => "ff932c", "return" => "ac9fff", "guard" => "8be8df", _ => "ffca49"
        });
        var root = new Node2D { Name = "MinatoFx", ZIndex = 3, Modulate = Colors.Transparent };
        room.AddChild(root);
        var impact = new Node2D { Position = end };
        root.AddChild(impact);
        var white = new Color("fff9e4");
        bool seal = kind is "mark" or "spend" or "guard";
        bool orb = kind is "orb" or "beast";
        if (!seal && origin.DistanceTo(end) > 30)
        {
            var offset = (end-origin).Orthogonal().Normalized();
            int rays = kind is "fox" or "return" ? 3 : 1;
            for (int j = 0; j < rays; j++)
            {
                float curl = (j - (rays - 1) * .5f) * 60;
                var path = new Vector2[17];
                for (int i = 0; i < path.Length; i++)
                {
                    float t = i / 16f;
                    float bend = kind == "thread" ? Mathf.Sin(Mathf.Tau * t) * 26 :
                        kind == "return" ? ((i % 2 == 0) ? 0 : 9) : 0;
                    path[i] = origin.Lerp(end, t) + offset * (bend + curl * 4 * t * (1 - t));
                }
                Stroke(root, new Color(color, .24f), orb ? 14 : 9, path);
                Stroke(root, color, 3.8f, path);
                Stroke(root, white, 1.4f, path);
            }
        }

        if (orb)
        {
            for (int i = 0; i < 4; i++)
            {
                float angle = i * Mathf.Pi / 2;
                Stroke(impact, new Color(color, .3f), 12, Arc(29 + 5 * i, angle, 4.1f, .78f));
                Stroke(impact, i % 2 == 0 ? color : white, 3, Arc(29 + 5 * i, angle, 3.5f, .78f));
            }
            Stroke(impact, color, 8, Arc(14, 0, Mathf.Tau));
        }
        else if (seal)
        {
            Stroke(impact, color, 3.5f, Arc(47, 0, Mathf.Tau));
            Stroke(impact, white, 1.6f, Arc(41, 0, Mathf.Tau));
            for (int i = 0; i < 8; i++)
            {
                Vector2 unit = Vector2.FromAngle(i * Mathf.Pi / 4);
                Stroke(impact, color, 3, [unit * 42, unit * 55]);
            }
            if (kind != "guard")
            {
                var glyph = new Sprite2D
                {
                    Texture = ResourceLoader.Load<Texture2D>(Root + "powers/flightmark.png"),
                    Rotation = kind == "spend" ? .52f : 0
                };
                impact.AddChild(glyph);
            }
        }
        else
        {
            for (int i = 0; i < 4; i++)
            {
                Vector2 unit = Vector2.FromAngle(i * Mathf.Pi / 2 + .47f);
                Stroke(impact, new Color(color, .45f), 8, [unit * 3, unit * 40]);
                Stroke(impact, white, 2.5f, [unit * 2, unit * (i % 2 == 0 ? 70 : 37)]);
            }
        }

        var fade = root.CreateTween();
        fade.TweenInterval(delay);
        fade.TweenProperty(root, "modulate", Colors.White, .045);
        fade.TweenProperty(root, "modulate:a", 0f, seal ? .43 : .26);
        fade.TweenCallback(Callable.From(root.QueueFree));
        bool shrink = kind == "spend";
        impact.Scale = Vector2.One * (shrink ? 1.4f : .44f);
        var burst = impact.CreateTween().SetParallel();
        burst.TweenProperty(impact, "scale", Vector2.One * (shrink ? .15f : seal ? 1.14f : 1.65f),
            seal ? .43 : .26).SetDelay(delay).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        burst.TweenProperty(impact, "rotation", orb ? 3.3f : shrink ? -.52f : seal ? 0f : .48f, .26).SetDelay(delay);
    }
}
