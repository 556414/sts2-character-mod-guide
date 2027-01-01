using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Minato.MinatoCode.Powers;

public sealed class Conduction : MinatoPower
{
    private int _blocked;
    private bool _breached;
    public override PowerStackType StackType => PowerStackType.Single;

    public override Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target,
        DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner || dealer is not { IsEnemy: true } || !props.IsPoweredAttack() ||
            target.CombatState?.CurrentSide != CombatSide.Enemy) return Task.CompletedTask;

        // IntendedHpLoss is the excess after block, before ShadowDouble or other HP prevention.
        // WasFullyBlocked alone also includes damage intercepted by a clone after breaking block.
        if (result.IntendedHpLoss > 0 || result.UnblockedDamage > 0) _breached = true;
        _blocked += result.BlockedDamage;
        return Task.CompletedTask;
    }

    public override async Task AfterSideTurnEndLate(PlayerChoiceContext choiceContext, CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Enemy) return;
        var self = Owner;
        var damage = _breached ? 0 : _blocked;
        _blocked = 0;
        if (damage > 0) Flash();
        await PowerCmd.Remove(this);
        if (damage == 0 || !self.IsAlive || self.Player is not { } player ||
            self.CombatState is not { } combat) return;

        var targets = combat.HittableEnemies.Where(enemy => Ninja.Marked(player, enemy)).ToArray();
        foreach (var target in targets.Take(6)) Character.NinjaEffects.Impact(self, target, "return");
        if (targets.Length > 0)
            await CreatureCmd.Damage(choiceContext, targets, damage, ValueProp.Unpowered, self);
    }
}
