using System.Runtime.CompilerServices;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace Minato.MinatoCode.Powers;

// These trigger from Ninja.Mark, Unmark, HitMarked and AfterSilk, where the
// attacker, previous mark state, and physical-card identity are all still known.
public sealed class NinjaU11 : OncePerTurn { protected override string IconName => "thread"; }
public sealed class NinjaU12 : OncePerTurn { protected override string IconName => "mark"; }
public sealed class NinjaU30 : OncePerTurn { protected override string IconName => "mark"; }
public sealed class NinjaU31 : OncePerTurn
{
    protected override string IconName => "mark";
    public override PowerInstanceType InstanceType => PowerInstanceType.Instanced;
}
public sealed class NinjaU32 : OncePerTurn { protected override string IconName => "thread"; }
public sealed class NinjaR20 : OncePerTurn { protected override string IconName => "mark"; }
public sealed class NinjaR23 : OncePerTurn { protected override string IconName => "mark"; }
public sealed class NinjaR24 : OncePerTurn
{
    protected override string IconName => "thread";
    public override PowerInstanceType InstanceType => PowerInstanceType.Instanced;
}
public sealed class NinjaM05 : OncePerTurn { protected override string IconName => "mark"; }

public sealed class NinjaU33 : MinatoPower
{
    protected override string IconName => "thread";
    public override async Task BeforeSideTurnEndEarly(PlayerChoiceContext choiceContext, CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner)
            || Owner.Player?.PlayerCombatState is not { } pcs) return;
        var choices = pcs.Hand.Cards.Where(c => Weave.Has(c) && !c.ShouldRetainThisTurn).ToList();
        if (choices.Count == 0) return;
        var prefs = new CardSelectorPrefs(Title, 0, Math.Min(choices.Count, Amount))
            { Cancelable = true, RequireManualConfirmation = true };
        foreach (var card in await CardSelectCmd.FromSimpleGrid(choiceContext, choices, Owner.Player, prefs))
            card.GiveSingleTurnRetain();
    }
}

public sealed class NinjaU34 : OncePerTurn
{
    public override async Task AfterCardExhausted(PlayerChoiceContext choiceContext,
        CardModel card, bool causedByEthereal)
    {
        if (card.Owner.Creature == Owner && TryUse())
            await PowerCmd.Apply<EnergyNextTurnPower>(choiceContext, Owner, Amount, Owner, null);
    }
}

public sealed class NinjaU35 : OncePerTurn
{
    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (Spent || cardPlay.Player.Creature != Owner || !cardPlay.IsFirstInSeries) return;
        // Include cards played before this power entered play, including this power itself.
        var played = CombatManager.Instance.History.CardPlaysStarted
            .Where(e => e.Actor == Owner && e.HappenedThisTurn(CombatState) && e.CardPlay.IsFirstInSeries)
            .Select(e => e.CardPlay.Card.Id).ToList();
        if (played.Distinct().Count() == 3 && played.Count(id => id == cardPlay.Card.Id) == 1 && TryUse())
            await Ninja.Block(Owner, Amount);
    }
}

public sealed class NinjaR03 : OncePerTurn
{
    protected override string IconName => "thread";
    public override int ModifyCardPlayCount(CardModel card, Creature? target, int playCount)
    {
        if (Spent || card.Type != CardType.Attack || card.TargetType != TargetType.AnyEnemy
            || card.Owner.Creature != Owner || !Weave.IsFollow(card) || !Ninja.Marked(card.Owner, target))
            return playCount;
        return playCount + Amount;
    }

    // Only commit after the engine accepts a change to the play count.
    public override Task AfterModifyingCardPlayCount(CardModel card)
    {
        TryUse();
        return Task.CompletedTask;
    }
}

public sealed class NinjaR05 : MinatoPower
{
    protected override string IconName => "thread";
    public override Task AfterPlayerTurnStartLate(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature != Owner || player.PlayerCombatState is not { } pcs) return Task.CompletedTask;
        var choices = pcs.Hand.Cards.Where(Weave.Eligible).ToList();
        for (var i = 0; i < Amount && choices.Count > 0; ++i)
        {
            int index = player.RunState.Rng.CombatCardSelection.NextInt(choices.Count);
            Weave.Add(choices[index]);
            choices.RemoveAt(index);
        }
        return Task.CompletedTask;
    }
}

public sealed class NinjaR19 : MinatoPower
{
    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature != Owner) return;
        Flash();
        await Ninja.Growth(choiceContext, Owner, Amount, null);
        await PlayerCmd.GainEnergy(Amount, player);
    }
}

public sealed class NinjaR21 : MinatoPower
{
    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature != Owner) return;
        Flash();
        await PowerCmd.Apply<StrengthPower>(choiceContext, Owner, Amount, Owner, null);
        await Ninja.Block(Owner, Amount * 5);
    }
}

public sealed class NinjaR22 : MinatoPower
{
    // The power disappears after use, but a second copy cannot restore it this fight.
    private static readonly ConditionalWeakTable<PlayerCombatState, object> Used = new();
    internal static bool CanGrant(Player player) =>
        player.PlayerCombatState is { } state && !Used.TryGetValue(state, out _) &&
        !player.Creature.HasPower<NinjaR22>();

    public override decimal ModifyHpLostAfterOstyLate(Creature target, decimal amount,
        ValueProp props, Creature? dealer, CardModel? cardSource, DamagePreviewTiming timing)
    {
        if (target == Owner && dealer is { IsEnemy: true } && props.IsPoweredAttack()
            && amount >= target.CurrentHp && amount >= 1)
            return 0;
        return amount;
    }

    public override async Task AfterModifyingHpLostAfterOsty()
    {
        var self = Owner;
        if (self.Player?.PlayerCombatState is not { } state || Used.TryGetValue(state, out _)) return;
        Used.Add(state, new object());
        int block = Amount;
        Flash();
        await PowerCmd.Remove(this);
        await Ninja.Block(self, block);
    }
}

public sealed class NinjaR25 : MinatoPower
{
    private bool _keepBlock;

    public override Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Player && participants.Contains(Owner))
            _keepBlock = !CombatManager.Instance.History.CardPlaysStarted.Any(e =>
                e.Actor == Owner && e.HappenedThisTurn(CombatState) && e.CardPlay.Card.Type == CardType.Attack);
        return Task.CompletedTask;
    }

    public override bool ShouldClearBlock(Creature creature) => creature != Owner || !_keepBlock;

    public override async Task AfterPreventingBlockClear(AbstractModel preventer, Creature creature)
    {
        if (creature != Owner || preventer != this) return;
        _keepBlock = false;
        int excess = Owner.Block - Amount;
        if (excess > 0)
            await CreatureCmd.LoseBlock(new ThrowingPlayerChoiceContext(), Owner, excess, Owner);
    }
}

public sealed class NinjaA02 : OncePerTurn
{
    private CardModel? _source;
    private List<Creature>? _targets;
    protected override string IconName => "mark";
    public override PowerStackType StackType => PowerStackType.Single;

    internal void Reserve(CardModel card, Creature target)
    {
        if (_source != card && !TryUse()) return;
        _source = card;
        (_targets ??= []).Add(target);
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (_source != cardPlay.Card || _targets == null) return;
        var pending = _targets;
        _targets = null;
        _source = null;
        foreach (var target in pending.Distinct())
            if (target.IsAlive) await Ninja.Mark(choiceContext, cardPlay.Card, target);
    }
}
