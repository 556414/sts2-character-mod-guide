using BaseLib.Abstracts;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.Rooms;
using Minato.MinatoCode.Character;
using Minato.MinatoCode.Powers;

namespace Minato.MinatoCode.Relics;

[Pool(typeof(MinatoRelicPool))]
public abstract class MinatoRelic : CustomRelicModel
{
    protected abstract string ImageKey { get; }
    public override string PackedIconPath => $"res://Minato/images/relics/{ImageKey}.png";
    protected override string PackedIconOutlinePath => $"res://Minato/images/relics/{ImageKey}_outline.png";
    protected override string BigIconPath => $"res://Minato/images/relics/big/{ImageKey}.png";
}

public sealed class FlyingKunai : MinatoRelic
{
    protected override string ImageKey => "kunai";
    public override RelicRarity Rarity => RelicRarity.Starter;

    public override Task BeforeCombatStartLate()
    {
        var type = Owner.Creature.CombatState?.Encounter?.RoomType;
        BattleVoice.Say(Owner, type is RoomType.Elite or RoomType.Boss ? "boss" : "start", 2);
        return Task.CompletedTask;
    }

    public override Task AfterDamageReceived(PlayerChoiceContext context, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner.Creature || dealer is not { IsEnemy: true } || !target.IsAlive ||
            !props.IsPoweredAttack()) return Task.CompletedTask;
        if (result.UnblockedDamage > 0)
        {
            bool low = target.CurrentHp * 4 <= target.MaxHp;
            BattleVoice.Say(Owner, low ? "danger" : result.UnblockedDamage >= 12 ? "heavy" : "hurt", low ? 2 : 1);
        }
        else if (result.BlockedDamage > 0 || result.IntendedHpLoss > 0)
            BattleVoice.Say(Owner, result.IntendedHpLoss > 0 ? "riposte" : "guard", 1);
        return Task.CompletedTask;
    }

    public override Task AfterDeath(PlayerChoiceContext context, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength)
    {
        if (creature == Owner.Creature && !wasRemovalPrevented)
            BattleVoice.Say(Owner, "lose", 5);
        else if (MainFile.InGame && MinatoOptions.KillVoice && IsOwnerKill(Owner, creature, source, wasRemovalPrevented))
            BattleVoice.Say(Owner, "kill", 4);
        return Task.CompletedTask;
    }

    internal static bool IsOwnerKill(Player owner, Creature victim, CardModel? source, bool prevented)
    {
        if (prevented || !victim.IsEnemy || !victim.IsDead || !owner.Creature.IsAlive) return false;
        if (source != null) return source.Owner == owner;
        // Some powers and relics deal damage without passing a source card to AfterDeath.
        // Never credit a teammate, an earlier non-lethal hit, or a death on another target.
        var last = CombatManager.Instance.History.Entries.OfType<DamageReceivedEntry>()
            .LastOrDefault(e => e.Receiver == victim);
        return last?.Dealer == owner.Creature && last.Result.WasTargetKilled &&
            owner.Creature.CombatState is { } combat && last.HappenedThisTurn(combat);
    }

    public override Task AfterCombatVictoryEarly(CombatRoom room)
    {
        if (Owner.Creature.IsAlive)
            BattleVoice.Say(Owner, Owner.Creature.CurrentHp * 4 <= Owner.Creature.MaxHp ? "narrow" : "win", 3);
        return Task.CompletedTask;
    }

    // Run once per hit and target, including blocked hits. Do not count thorns or HP loss.
    public override async Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer,
        DamageResult result, ValueProp props, Creature target, CardModel? cardSource)
    {
        if (dealer != Owner.Creature || !target.IsEnemy || !props.IsPoweredAttack()
            || cardSource?.Owner != Owner) return;
        if (Ninja.Marked(Owner, target))
        {
            await Ninja.HitMarked(choiceContext, cardSource, target, result.UnblockedDamage > 0);
            return;
        }
        if (!target.IsAlive || !target.CanReceivePowers) return;
        if (Ninja.Counter(Owner, target) >= 2)
        {
            Flash();
            await Ninja.Mark(choiceContext, cardSource, target);
        }
        else await PowerCmd.Apply<FlightCounter>(choiceContext,
            target, 1, Owner.Creature, cardSource, silent: true);
    }
}
