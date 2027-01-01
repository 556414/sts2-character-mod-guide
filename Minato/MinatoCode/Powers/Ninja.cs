using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using Minato.MinatoCode.Cards;
using Minato.MinatoCode.Relics;
using Minato.MinatoCode.Character;

namespace Minato.MinatoCode.Powers;

/// <summary>Commands shared by the starter relic, the cards and the four-pile silk selector.</summary>
public static class Ninja
{
    public static bool Marked(Player owner, Creature? target) =>
        target != null && Find<FlightMark>(owner, target) != null;

    public static bool HasClone(Player owner) =>
        owner.Creature.GetPower<ShadowDouble>() is { Spent: false };

    internal static int Counter(Player owner, Creature target) =>
        Find<FlightCounter>(owner, target)?.Amount ?? 0;

    // Using the applier avoids sharing progress when two players bring the same character.
    private static T? Find<T>(Player p, Creature target) where T : PowerModel =>
        target.GetPowerInstances<T>().FirstOrDefault(power => power.Applier == p.Creature);

    public static async Task Mark(PlayerChoiceContext ctx, CardModel card, Creature target)
    {
        Player p = card.Owner;
        if (Marked(p, target) || !target.IsAlive || !target.CanReceivePowers) return;
        if (Find<FlightCounter>(p, target) is { } counter) await PowerCmd.Remove(counter);
        await PowerCmd.Apply<FlightMark>(ctx, target, 1, p.Creature, card);
        if (!Marked(p, target)) return;
        NinjaEffects.Impact(p.Creature, target, "mark");
        if (p.Creature.GetPower<NinjaU12>() is { } flash && flash.TryUse())
            await CardPileCmd.Draw(ctx, flash.Amount, p);
        if (p.Creature.GetPower<NinjaM05>() is { } alliance && alliance.TryUse())
            foreach (var ally in p.Creature.CombatState!.PlayerCreatures.Where(c => c.IsAlive).ToArray())
                await Block(ally, alliance.Amount);
    }

    public static async Task Unmark(PlayerChoiceContext ctx, CardModel card, Creature target)
    {
        Player p = card.Owner;
        var self = p.Creature;
        if (!target.IsAlive || Find<FlightMark>(p, target) is not { } mark) return;
        await PowerCmd.Remove(mark);
        NinjaEffects.Impact(self, target, "spend");
        if (p.GetRelic<FormulaStamp>() is { } stamp) await stamp.OnMarkSpent();
        self.GetPower<NinjaA02>()?.Reserve(card, target);
        if (self.GetPower<NinjaR20>() is { } fourth && fourth.TryUse())
            await Growth(ctx, self, fourth.Amount, card);
        foreach (var echo in self.GetPowerInstances<NinjaU31>().ToArray())
        {
            if (!echo.TryUse()) continue;
            await Block(self, echo.Amount);
            await CardPileCmd.Draw(ctx, 1, p);
        }
    }

    internal static async Task HitMarked(PlayerChoiceContext ctx, CardModel card, Creature target, bool hurt)
    {
        Player p = card.Owner;
        if (p.Creature.GetPower<NinjaU30>() is { } read && read.TryUse())
            await Block(p.Creature, read.Amount);
        if (hurt && p.Creature.GetPower<NinjaR23>() is { } trace && trace.TryUse())
        {
            if (target.IsAlive)
                await PowerCmd.Apply<VulnerablePower>(ctx, target, trace.Amount, p.Creature, card);
            await CardPileCmd.Draw(ctx, trace.Amount, p);
        }
    }

    public static Task Summon(PlayerChoiceContext ctx, CardModel card) => SummonFor(ctx, card.Owner, card);

    internal static async Task SummonFor(PlayerChoiceContext ctx, Player player, CardModel? card)
    {
        var self = player.Creature;
        if (!self.HasPower<ShadowDouble>())
            await PowerCmd.Apply<ShadowDouble>(ctx, self, 1, self, card);
        if (!HasClone(player)) return;
        foreach (var enemy in self.CombatState!.Enemies.Where(c => c.IsAlive && !c.HasPower<Pincer>()).ToArray())
            await PowerCmd.Apply<Pincer>(ctx, enemy, 1, self, card);
    }

    public static Task Flank(PlayerChoiceContext ctx, CardModel card, Creature target, int bonus) =>
        PowerCmd.Apply<FlankMark>(ctx, target, bonus, card.Owner.Creature, card);

    internal static Task Block(Creature target, int amount) =>
        CreatureCmd.GainBlock(target, amount, ValueProp.Unpowered, null);

    internal static async Task Growth(PlayerChoiceContext ctx, Creature target, int amount, CardModel? card)
    {
        await PowerCmd.Apply<StrengthPower>(ctx, target, amount, target, card);
        await PowerCmd.Apply<DexterityPower>(ctx, target, amount, target, card);
    }

    public static Task Grant(PlayerChoiceContext ctx, MinatoCard card)
    {
        var self = card.Owner.Creature;
        Task Apply<T>(int amount = 1) where T : MinatoPower =>
            PowerCmd.Apply<T>(ctx, self, amount, self, card);
        int V(int normal, int plus) => card.IsUpgraded ? plus : normal;
        return card.Key switch
        {
            "U11" => Apply<NinjaU11>(V(5, 8)),
            "U12" => Apply<NinjaU12>(V(1, 2)),
            "U30" => Apply<NinjaU30>(V(4, 6)),
            "U31" => Apply<NinjaU31>(V(5, 8)),
            "U32" => Apply<NinjaU32>(V(4, 6)),
            "U33" => Apply<NinjaU33>(V(1, 2)),
            "U34" => Apply<NinjaU34>(),
            "U35" => Apply<NinjaU35>(V(5, 7)),
            "R03" => Apply<NinjaR03>(),
            "R05" => Apply<NinjaR05>(2),
            "R19" => Apply<NinjaR19>(),
            "R20" => Apply<NinjaR20>(),
            "R21" => Apply<NinjaR21>(),
            "R22" => NinjaR22.CanGrant(card.Owner) ? Apply<NinjaR22>(V(12, 20)) : Task.CompletedTask,
            "R23" => Apply<NinjaR23>(),
            "R24" => Apply<NinjaR24>(V(1, 2)),
            "R25" => Apply<NinjaR25>(V(12, 18)),
            "M05" => Apply<NinjaM05>(V(5, 7)),
            "A02" => Apply<NinjaA02>(),
            _ => throw new ArgumentOutOfRangeException(nameof(card), card.Key, "Unknown Minato power")
        };
    }

    // Called once per physical card, after all automatic replays and before the next choice.
    public static async Task AfterSilk(PlayerChoiceContext ctx, CardModel card)
    {
        if (!Weave.IsFollow(card)) return;
        Player p = card.Owner;
        var self = p.Creature;
        if (!self.IsAlive || self.CombatState is not { } combat || CombatManager.Instance.IsOverOrEnding) return;
        if (self.GetPower<NinjaU11>() is { } step && step.TryUse())
            await Block(self, step.Amount);
        if (Weave.Origin(card) != PileType.Hand && self.GetPower<NinjaU32>() is { } blades && blades.TryUse())
            await CreatureCmd.Damage(ctx, combat.HittableEnemies.ToArray(), blades.Amount, ValueProp.Unpowered, self);
        if (Weave.Position(card) != 3 || CombatManager.Instance.IsOverOrEnding) return;
        foreach (var path in self.GetPowerInstances<NinjaR24>().ToArray())
        {
            if (!path.TryUse()) continue;
            var cards = (await CardPileCmd.Draw(ctx, 2, p)).Where(Weave.Eligible).ToList();
            if (cards.Count == 0) continue;
            var next = path.Amount == 1
                ? p.RunState.Rng.CombatCardSelection.NextItem(cards)
                : (await CardSelectCmd.FromSimpleGrid(ctx, cards, p, new CardSelectorPrefs(path.Title, 1))).FirstOrDefault();
            if (next != null) Weave.Add(next);
        }
    }
}

// These record state on the enemy. Artifact must not eat individual kunai hits.
// Match the game's InstancedPerApplier display convention for player-specific marks.
public abstract class PersonalMark : MinatoPower
{
    public override PowerType Type => PowerType.None;
    public override PowerInstanceType InstanceType => PowerInstanceType.InstancedPerApplier;
    protected override bool IsVisibleInternal => Applier == null || LocalContext.IsMe(Applier);
}

public sealed class FlightCounter : PersonalMark { }
public sealed class FlightMark : PersonalMark
{
    public override PowerStackType StackType => PowerStackType.Single;
}

public sealed class FlankMark : PersonalMark
{
    public override PowerType Type => PowerType.Debuff;
    protected override bool IsVisibleInternal => true;

    private bool IsAlly(Creature? dealer, ValueProp props) =>
        dealer is { IsPlayer: true } && dealer != Applier && props.IsPoweredAttack();

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) =>
        target == Owner && IsAlly(dealer, props) ? Amount : 0;

    public override Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer,
        DamageResult result, ValueProp props, Creature target, CardModel? cardSource) =>
        target == Owner && IsAlly(dealer, props) ? PowerCmd.Remove(this) : Task.CompletedTask;

    public override Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side,
        IEnumerable<Creature> participants) =>
        side == CombatSide.Player ? PowerCmd.Remove(this) : Task.CompletedTask;
}
