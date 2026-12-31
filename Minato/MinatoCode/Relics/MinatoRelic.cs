using BaseLib.Abstracts;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using Minato.MinatoCode.Character;
using Minato.MinatoCode.Powers;

namespace Minato.MinatoCode.Relics;

[Pool(typeof(MinatoRelicPool))]
public abstract class MinatoRelic : CustomRelicModel
{
    public override string PackedIconPath => "res://Minato/images/relics/kunai.png";
    protected override string PackedIconOutlinePath => "res://Minato/images/relics/kunai_outline.png";
    protected override string BigIconPath => "res://Minato/images/relics/big/kunai.png";
}

public sealed class FlyingKunai : MinatoRelic
{
    public override RelicRarity Rarity => RelicRarity.Starter;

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
