using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Rooms;
using Minato.MinatoCode.Cards;
using Minato.MinatoCode.Powers;

namespace Minato.MinatoCode.Relics;

// Reset on an actual owner turn, including extra turns with an unchanged round number.
public abstract class TurnKeepsake : MinatoRelic
{
    private bool _used;

    public override Task BeforeCombatStart()
    {
        _used = false;
        return Task.CompletedTask;
    }

    public override Task BeforeSideTurnStart(PlayerChoiceContext context, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side == CombatSide.Player && participants.Contains(Owner.Creature)) _used = false;
        return Task.CompletedTask;
    }

    protected bool TryUse()
    {
        if (_used || IsMelted || !Owner.Creature.IsAlive) return false;
        _used = true;
        Flash();
        return true;
    }
}

public sealed class FormulaStamp : TurnKeepsake
{
    protected override string ImageKey => "seal";
    public override RelicRarity Rarity => RelicRarity.Common;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [MinatoCard.Help("mark")];

    // Explicit mark spending only. An enemy dying or a combat cleanup never counts.
    internal Task OnMarkSpent() => TryUse() ? Ninja.Block(Owner.Creature, 4) : Task.CompletedTask;
}

public sealed class CrimsonKnot : TurnKeepsake
{
    protected override string ImageKey => "knot";
    public override RelicRarity Rarity => RelicRarity.Uncommon;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [MinatoCard.Help("thread")];

    public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
    {
        if (cardPlay.Player != Owner || !cardPlay.IsFirstInSeries ||
            !Weave.IsFollow(cardPlay.Card) || CombatManager.Instance.IsOverOrEnding || !TryUse()) return;
        await CardPileCmd.Draw(context, 1, Owner);
    }
}

public sealed class WaterBalloon : MinatoRelic
{
    protected override string ImageKey => "balloon";
    public override RelicRarity Rarity => RelicRarity.Uncommon;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [MinatoCard.Help("orb")];
    private int _progress;
    public override bool ShowCounter => _progress != 0;
    public override int DisplayAmount => _progress;

    private void SetProgress(int progress)
    {
        _progress = progress;
        InvokeDisplayAmountChanged();
    }

    public override Task BeforeCombatStart()
    {
        SetProgress(0);
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        SetProgress(0);
        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
    {
        // R07 is an orb on the final hit only. Count the whole technique exactly once.
        if (cardPlay.Player != Owner || IsMelted || !Owner.Creature.IsAlive || !cardPlay.IsFirstInSeries
            || cardPlay.Card is not MinatoCard { Orb: true } and not MinatoCard { Key: "R07" }) return;
        SetProgress(1 - _progress);
        if (_progress != 0) return;
        Flash();
        await PlayerCmd.GainEnergy(1, Owner);
    }
}

public sealed class EchoHeadband : MinatoRelic
{
    protected override string ImageKey => "headband";
    public override RelicRarity Rarity => RelicRarity.Rare;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [MinatoCard.Help("clone")];
    private int _turn;

    public override Task BeforeCombatStart()
    {
        _turn = 0;
        return Task.CompletedTask;
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext context, Player player)
    {
        if (player != Owner || IsMelted || !player.Creature.IsAlive || ++_turn != 2) return;
        Flash();
        if (Ninja.HasClone(player)) await Ninja.Block(player.Creature, 8);
        else await Ninja.SummonFor(context, player, null);
    }
}
