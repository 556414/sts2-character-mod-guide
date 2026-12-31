using MegaCrit.Sts2.Core.Commands.Builders;
using Minato.MinatoCode.Character;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using Minato.MinatoCode.Cards;

namespace Minato.MinatoCode.Powers;

/// <summary>
/// One choice per enemy AttackCommand, deferred until a positive amount gets past block.
/// The engine calculates damage twice, once for FX and once to commit. Only the latter
/// follows BeforeDamageReceived. Never advance combat RNG for a preview.
/// </summary>
public sealed class ShadowDouble : MinatoPower
{
    internal bool Spent { get; private set; }
    private AttackCommand? _attack;
    private bool? _intercept;
    private bool _committingDamage;

    public override PowerStackType StackType => PowerStackType.Single;
    protected override string IconName => "shadow";

    public override Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        Art.ShowShadow(Owner, true);
        return Task.CompletedTask;
    }

    public override async Task AfterCreatureAddedToCombat(Creature creature)
    {
        if (!Spent && creature.IsEnemy && creature.CanReceivePowers && !creature.HasPower<Pincer>())
            await PowerCmd.Apply<Pincer>(new ThrowingPlayerChoiceContext(), creature, 1, Owner, null);
    }

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) =>
        !Spent && dealer == Owner && props.IsPoweredAttack() && cardSource is MinatoCard { Orb: true } ? 2m : 1m;

    public override Task BeforeAttack(AttackCommand command)
    {
        if (command.Attacker is { IsEnemy: true })
        {
            _attack = command;
            _intercept = null;
        }
        return Task.CompletedTask;
    }

    public override Task BeforeDamageReceived(PlayerChoiceContext choiceContext, Creature target,
        decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target == Owner && dealer is { IsEnemy: true } && props.IsPoweredAttack())
        {
            _committingDamage = true;
            if (_attack == null) _intercept = null;
        }
        return Task.CompletedTask;
    }

    public override decimal ModifyHpLostBeforeOstyLate(Creature target, decimal amount,
        ValueProp props, Creature? dealer, CardModel? cardSource, DamagePreviewTiming timing)
    {
        if (timing != DamagePreviewTiming.None || target != Owner || dealer is not { IsEnemy: true }
            || !props.IsPoweredAttack() || amount < 1) return amount;
        if (_committingDamage)
        {
            _committingDamage = false;
            _intercept ??= Owner.Player!.RunState.Rng.CombatTargets.NextBool();
        }
        return _intercept == true ? 0 : amount;
    }

    public override async Task AfterModifyingHpLostBeforeOsty()
    {
        if (Spent || _intercept != true) return;
        Flash();
        Spent = true;
        // Remove the bonus and the sprite immediately. Retain the interceptor only
        // through the remaining hits of this attack, preventing any spillover.
        if (_attack != null) await Dismiss(Owner);
        else await PowerCmd.Remove(this);
    }

    public override Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target,
        DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target == Owner) _committingDamage = false;
        return Task.CompletedTask;
    }

    public override async Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
    {
        if (command != _attack) return;
        _attack = null;
        _intercept = null;
        _committingDamage = false;
        if (Spent) await PowerCmd.Remove(this);
    }

    public override Task AfterRemoved(Creature oldOwner) => Dismiss(oldOwner);

    private static async Task Dismiss(Creature oldOwner)
    {
        Art.ShowShadow(oldOwner, false);
        if (oldOwner.CombatState is not { } combat || combat.Players.Any(Ninja.HasClone)) return;
        foreach (var enemy in combat.Enemies.ToArray())
            if (enemy.GetPower<Pincer>() is { } bonus) await PowerCmd.Remove(bonus);
    }
}

public sealed class Pincer : MinatoPower
{
    protected override string IconName => "shadow";
    public override PowerStackType StackType => PowerStackType.Single;
    // Represents a live shadow, not a timed debuff that can be cleansed separately.
    public override PowerType Type => PowerType.None;

    public override decimal ModifyDamageMultiplicativeLate(Creature? target, decimal amount,
        ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (target != Owner || props.HasFlag(ValueProp.Unblockable) && !props.IsPoweredAttack())
            return 1m;

        // Vulnerable already multiplied this hit. Share its additive bonus bucket:
        // ordinary Vulnerable + Pincer yields x2, not x2.25. Round the ratio up
        // so a repeating decimal cannot make the game's integer truncation lose 1 HP.
        if (Owner.GetPower<VulnerablePower>() is not { } vulnerable) return 1.5m;
        var mult = vulnerable.ModifyDamageMultiplicative(target, amount, props, dealer, cardSource, cardPlay);
        return mult <= 1m ? 1.5m : 1m + decimal.Ceiling(500000000000m / mult) / 1000000000000m;
    }
}
