using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.UI;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;

namespace Minato.MinatoCode;

// Grid cells are recycled when scrolling. The holder retains the physical card even
// when its NCard displays an upgraded clone, and the grid owns its normal glow.
internal static class ThreadBadge
{
    private static readonly ConditionalWeakTable<NGridCardHolder, Watch> Cells = new();

    internal sealed class Watch(Action<bool, bool> render)
    {
        private CardModel? _card;
        private bool _visible;

        public void Bind(CardModel? card)
        {
            if (_card != null) _card.KeywordsChanged -= Refresh;
            _card = card;
            if (_card != null) _card.KeywordsChanged += Refresh;
            _visible = _card != null && Weave.Has(_card);
            render(_visible, false);
        }

        private void Refresh()
        {
            bool show = _card != null && Weave.Has(_card);
            if (_visible == show) return;
            _visible = show;
            render(show, true);
        }
    }

    [HarmonyPatch]
    private static class Attach
    {
        [HarmonyTargetMethods]
        private static IEnumerable<System.Reflection.MethodBase> Targets()
        {
            yield return AccessTools.DeclaredMethod(typeof(NGridCardHolder), nameof(NGridCardHolder._Ready));
            yield return AccessTools.DeclaredMethod(typeof(NGridCardHolder), "OnCardReassigned");
        }

        private static void Postfix(NGridCardHolder __instance)
        {
            var card = __instance.CardModel;
            if (card is not { IsMutable: true } || card.Owner?.PlayerCombatState == null ||
                card.Pile?.Type is not (PileType.Draw or PileType.Discard or PileType.Exhaust or PileType.Hand))
            {
                Detach(__instance);
                return;
            }
            Cells.GetValue(__instance, cell => new Watch((show, refresh) => Render(cell, show, refresh))).Bind(card);
        }
    }

    [HarmonyPatch(typeof(NGridCardHolder), nameof(NGridCardHolder._ExitTree))]
    private static class Release
    {
        private static void Prefix(NGridCardHolder __instance) => Detach(__instance);
    }

    private static void Detach(NGridCardHolder cell)
    {
        if (Cells.TryGetValue(cell, out var watch))
        {
            watch.Bind(null);
            Cells.Remove(cell);
        }
    }

    private static void Render(NGridCardHolder cell, bool show, bool refresh)
    {
        var node = cell.CardNode;
        if (node == null || !GodotObject.IsInstanceValid(node)) return;
        // The hand listens for keyword changes, the pile grid does not. Refresh its
        // existing text as well as the badge when a link changes with the pile open.
        if (refresh && node.IsInsideTree() && ReferenceEquals(node.Model, cell.CardModel))
            node.UpdateVisuals(node.DisplayingPile, CardPreviewMode.Normal);
        if (node.GetNodeOrNull<Control>("%TypePlaque") is not { } plaque) return;
        var badge = plaque.GetNodeOrNull<Label>("MinatoThread");
        if (!show || node.Visibility != ModelVisibility.Visible)
        {
            badge?.Hide();
            return;
        }
        if (badge == null)
        {
            badge = new Label
            {
                Name = "MinatoThread", Text = "丝线", MouseFilter = Control.MouseFilterEnum.Ignore,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                ZIndex = 1
            };
            if (node.GetNodeOrNull<Label>("%TitleLabel") is { } title)
                badge.AddThemeFontOverride("font", title.GetThemeFont("font"));
            badge.AddThemeFontSizeOverride("font_size", 27);
            badge.AddThemeColorOverride("font_color", new Color("ffedac"));
            var frame = new StyleBoxFlat { BgColor = new Color("39213bf2"), BorderColor = new Color("ffc758") };
            frame.SetBorderWidthAll(2);
            frame.SetCornerRadiusAll(18);
            badge.AddThemeStyleboxOverride("normal", frame);
            plaque.AddChild(badge);
            badge.SetAnchorsPreset(Control.LayoutPreset.CenterTop);
            badge.OffsetLeft = -50;
            badge.OffsetRight = 50;
            badge.OffsetTop = -58;
            badge.OffsetBottom = -10;
        }
        badge.Show();
    }
}
