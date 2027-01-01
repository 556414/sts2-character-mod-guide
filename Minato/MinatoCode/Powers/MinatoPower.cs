using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Minato.MinatoCode.Powers;

public abstract class MinatoPower : CustomPowerModel
{
    private string IconName
    {
        get
        {
            var name = GetType().Name;
            return (name.StartsWith("Ninja", StringComparison.Ordinal) ? name[5..] : name).ToLowerInvariant();
        }
    }
    public override string CustomPackedIconPath => $"res://Minato/images/powers/{IconName}.png";
    public override string CustomBigIconPath => $"res://Minato/images/powers/big/{IconName}.png";
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override bool ShouldScaleInMultiplayer => false;
}

// Refresh on an actual turn, including extra turns where RoundNumber may not change.
public abstract class OncePerTurn : MinatoPower
{
    protected bool Spent { get; private set; }

    internal bool TryUse()
    {
        if (Spent) return false;
        Spent = true;
        Flash();
        return true;
    }

    public override Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side == CombatSide.Player && participants.Contains(Owner)) Spent = false;
        return Task.CompletedTask;
    }
}
