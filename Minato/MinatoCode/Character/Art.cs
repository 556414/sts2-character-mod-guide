using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace Minato.MinatoCode.Character;

/// <summary>
/// The decoy belongs to the summoner's own visuals. It never creates a new
/// combat target, hit box or health bar. Combat logic works without a scene.
/// </summary>
public static class Art
{
    public static void ShowShadow(Creature owner, bool visible)
    {
        if (!MainFile.InGame) return;
        var room = NCombatRoom.Instance;
        if (room is null || !GodotObject.IsInstanceValid(room)) return;
        var visuals = room.GetCreatureNode(owner)?.Visuals;
        if (visuals is null || !GodotObject.IsInstanceValid(visuals)) return;
        var shadow = visuals.GetNodeOrNull<Sprite2D>("ShadowDouble");
        if (shadow is null || !shadow.IsInsideTree() || shadow.Visible == visible) return;

        shadow.Visible = visible;
        if (visible)
        {
            shadow.Position = new Vector2(-26f, -146f);
            shadow.CreateTween().SetTrans(Tween.TransitionType.Cubic)
                .SetEase(Tween.EaseType.Out)
                .TweenProperty(shadow, "position", new Vector2(-122f, -138f), 0.22);
        }

        var flash = visuals.GetNodeOrNull<Sprite2D>("ShadowFlash");
        if (flash is null) return;
        flash.Modulate = new Color(1f, 1f, 1f, 0.94f);
        flash.CreateTween().TweenProperty(flash, "modulate:a", 0f, 0.28);
    }
}
