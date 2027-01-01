using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.ValueProps;
using Minato.MinatoCode.Powers;
using Minato.MinatoCode.Character;
using static MegaCrit.Sts2.Core.Entities.Cards.PileType;

namespace Minato.MinatoCode.Cards;

public abstract partial class MinatoCard
{
    private static IEnumerable<CardModel> OfType(IEnumerable<CardModel> cards, CardType type)
        => cards.Where(c => c.Type == type);

    private IEnumerable<CardModel> Zone(PileType zone)
    {
        var inPile = CardPile.Get(zone, Owner)!.Cards.Where(c => c != this);
        // A draw pile search must not reveal its internal order.
        return zone == PileType.Draw ? inPile.OrderBy(c => c.Id.Entry, StringComparer.Ordinal)
            .ThenBy(c => c.CurrentUpgradeLevel).ThenBy(c => c.EnergyCost.Canonical) : inPile;
    }

    private static bool Threat(Creature c)
        => c.Monster?.NextMove?.Intents.Any(intent => intent is AttackIntent) == true;

    private async Task<List<CardModel>> Select(PlayerChoiceContext ctx, IEnumerable<CardModel> source,
        string prompt, int count = 1, bool optional = false)
    {
        var choices = source.Distinct().ToArray();
        if (choices.Length == 0 || count <= 0 || CombatManager.Instance.IsOverOrEnding) return [];
        if (!optional && choices.Length <= count) return choices.ToList();
        var max = Math.Min(choices.Length, count);
        var prefs = new CardSelectorPrefs(new LocString("cards", "MINATO_CHOICE." + prompt),
            optional ? 0 : max, max)
        {
            RequireManualConfirmation = optional || max > 1, Cancelable = optional
        };
        async Task<List<CardModel>> PickCards() =>
            (await CardSelectCmd.FromSimpleGrid(ctx, choices, Owner, prefs)).ToList();
        if (prompt == "link" && choices.Any(c => c.Pile?.Type != choices[0].Pile?.Type))
            return await Weave.WithPileNames(choices, PickCards);
        return await PickCards();
    }

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        if (play.IsFirstInSeries && (TargetType != TargetType.AnyEnemy || play.Target is { IsAlive: true }))
            BattleVoice.Card(this);
        if (Type == CardType.Power)
        {
            await Ninja.Grant(ctx, this);
            return;
        }

        var combat = CombatState!;
        Creature self = Owner.Creature;
        Creature? enemy = play.Target;
        if (TargetType == TargetType.AnyEnemy && enemy is not { IsAlive: true }) return;
        bool marked = enemy != null && Ninja.Marked(Owner, enemy);
        var foes = combat.HittableEnemies.ToArray();
        var marks = foes.Where(e => Ninja.Marked(Owner, e)).ToHashSet();
        bool up = IsUpgraded;
        int V(int basic, int upgraded) => up ? upgraded : basic;
        bool NewMark() => !marked && enemy is { IsAlive: true } && Ninja.Marked(Owner, enemy);
        async Task Hit(int n, int hits = 1, Creature? to = null)
        {
            to ??= enemy;
            if (hits < 1 || to is not { IsAlive: true } || self.IsDead) return;
            NinjaEffects.Strike(this, to);
            await DamageCmd.Attack(n).FromCard(this, play)
                .WithAttackerAnim(Orb ? "Cast" : "Attack", Orb ? Owner.Character.CastAnimDelay : Owner.Character.AttackAnimDelay)
                .Targeting(to)
                .WithHitCount(hits).WithHitFx("vfx/vfx_attack_slash").Execute(ctx);
        }
        async Task Sweep(int n, int times = 1)
        {
            if (self.IsDead || !combat.HittableEnemies.Any()) return;
            foreach (var target in combat.HittableEnemies.Take(6)) NinjaEffects.Strike(this, target);
            await DamageCmd.Attack(n).FromCard(this, play)
                .WithAttackerAnim(Orb ? "Cast" : "Attack", Orb ? Owner.Character.CastAnimDelay : Owner.Character.AttackAnimDelay)
                .TargetingAllOpponents(combat)
                .WithHitCount(times).OnlyPlayAnimOnce().Execute(ctx);
        }
        async Task Guard(int n, Creature? to = null)
        {
            if (n <= 0 || self.IsDead) return;
            if (Key is "C12" or "U22" or "R12" or "R17" or "D09") NinjaEffects.Impact(self, to ?? self, "guard");
            await CreatureCmd.GainBlock(to ?? self, n, ValueProp.Move, play);
        }
        async Task<List<CardModel>> DrawCards(int n, bool retain = false)
        {
            if (CombatManager.Instance.IsOverOrEnding || self.IsDead) return [];
            var drawn = (await CardPileCmd.Draw(ctx, n, Owner)).Where(c => c.Pile?.Type == Hand).ToList();
            if (retain) foreach (var card in drawn) CardCmd.ApplySingleTurnRetain(card);
            return drawn;
        }
        async Task Buff<T>(Creature? who, int amount) where T : PowerModel
        {
            if (who is { IsAlive: true }) await PowerCmd.Apply<T>(ctx, who, amount, self, this);
        }
        async Task RemoveMark(Creature? t)
        {
            if (t is { IsAlive: true }) await Ninja.Unmark(ctx, this, t);
        }
        async Task<bool> PayMark(string text)
        {
            if (!marked || enemy is not { IsAlive: true }) return false;
            if ((await Select(ctx, [this], text, 1, true)).Count == 0) return false;
            await RemoveMark(enemy);
            return true;
        }
        async Task<CardModel?> Pick(IEnumerable<CardModel> cards, string prompt, bool optional = false)
            => (await Select(ctx, cards, prompt, 1, optional)).FirstOrDefault();
        async Task<CardModel?> Thread(PileType zone, int n = 1)
        {
            var chosen = await Select(ctx, Zone(zone).Where(Weave.Eligible), "link", n);
            foreach (var c in chosen) Weave.Add(c);
            return chosen.FirstOrDefault();
        }
        void RandomThread(IEnumerable<CardModel> cards)
        {
            var eligible = cards.Where(Weave.Eligible).ToList();
            if (eligible.Count > 0 && Owner.RunState.Rng.CombatCardSelection.NextItem(eligible) is { } link) Weave.Add(link);
        }
        async Task MoveOne(IEnumerable<CardModel> source, PileType zone, bool optional = false)
        {
            var card = await Pick(source, zone == Hand ? "return" : "top", optional);
            if (card != null) await CardPileCmd.Add(card, zone, zone == PileType.Draw ? CardPilePosition.Top : CardPilePosition.Bottom);
        }
        bool FromDiscard() => Weave.IsFollow(this) && Weave.Origin(this) == Discard;
        switch (Key)
        {
            case "S01": await Hit(V(6, 9)); break;
            case "S02": await Guard(V(5, 8)); break;
            case "S03": await Hit(V(3, 4), 2); break;
            case "S04": await Guard(V(6, 9)); await DrawCards(1); break;
            case "S05":
                if (up)
                {
                    // First pick can be in either pile. At most one discard, even with a single card in hand.
                    var chosen = await Pick(Zone(Hand).Concat(Zone(Discard)).Where(Weave.Eligible), "link");
                    if (chosen != null)
                    {
                        Weave.Add(chosen);
                        if (chosen.Pile?.Type == Discard) await Thread(Hand);
                        else if (await Pick(Zone(Hand).Concat(Zone(Discard)).Where(Weave.Eligible), "link") is { } second)
                            Weave.Add(second);
                    }
                }
                else await Thread(Hand, 2);
                break;
            case "S06": await Hit(marked ? V(12, 15) : V(6, 9)); break;
            case "C01": await Hit(V(7, 10)); await DrawCards(1); break;
            case "C02": await Guard(V(5, 7)); await Hit(V(5, 7)); break;
            case "C03":
                await Sweep(V(5, 7));
                if (marks.Count > 0) await DrawCards(1);
                break;
            case "C04":
                await Guard(V(4, 6));
                await Hit(V(7, 10));
                await MoveOne(Zone(Discard), PileType.Draw);
                break;
            case "C05":
                await Guard(V(2, 3));
                await DrawCards(V(1, 2));
                await CardCmd.Discard(ctx, await Select(ctx, Zone(Hand), "discard", V(1, 2)));
                break;
            case "C06": await Hit(V(4, 6)); if (marked) await Buff<WeakPower>(enemy, 1); break;
            case "C07": await Guard(V(6, 9)); await Buff<EnergyNextTurnPower>(self, 1); break;
            case "C08":
                await Hit(V(6, 9)); await Thread(Hand);
                RandomThread(OfType(Zone(PileType.Draw), CardType.Attack)); break;
            case "C09":
                await Guard(V(6, 9)); await Thread(Hand);
                RandomThread(OfType(Zone(Discard).Concat(Zone(Exhaust)), CardType.Skill)); break;
            case "C10":
                await Thread(Hand);
                RandomThread(Zone(PileType.Draw));
                RandomThread(Zone(Discard));
                RandomThread(Zone(Exhaust));
                break;
            case "C11": await Hit(7); if (marked) await Buff<VulnerablePower>(enemy, V(1, 2)); break;
            case "C12":
                await Guard(V(14, 17) + (marks.Count > 0 ? 5 : 0));
                if (!self.HasPower<Conduction>()) await Buff<Conduction>(self, 1);
                break;
            case "C13": await Hit(V(13, 16)); if (!marked) await Hit(V(4, 5)); break;
            case "C14":
                await Hit(V(13, 17));
                if (enemy!.IsDead) await Sweep(V(9, 12));
                break;
            case "C15": await Hit(7); if (marked) await Thread(Hand, V(1, 2)); break;
            case "C16":
                var attacking = Threat(enemy!);
                await Hit(V(8, 11)); if (attacking) await Guard(V(5, 7)); break;
            case "C17": await Guard(V(8, 11)); await MoveOne(Zone(Hand), PileType.Draw, true); break;
            case "C18":
                await Guard(V(3, 5));
                if (await Pick(Zone(Hand).Where(Weave.Eligible), "retreat", true) is { } retreat && Weave.Add(retreat))
                    await CardCmd.Discard(ctx, new[] { retreat });
                break;
            case "C19":
                await Guard(V(6, 9));
                if (await Pick(Zone(Hand), "retain") is { } kept) CardCmd.ApplySingleTurnRetain(kept);
                break;
            case "C20":
                await Guard(V(4, 5));
                var search = await DrawCards(2);
                if (!up) RandomThread(search);
                else if (await Pick(search.Where(Weave.Eligible), "link") is { } found) Weave.Add(found);
                break;
            case "U01":
                await Guard(V(5, 7));
                await DrawCards(V(3, 4));
                await MoveOne(Zone(Hand), PileType.Draw);
                break;
            case "U02":
                await Guard(V(4, 6));
                await MoveOne(Zone(Discard).Where(c => c.Type == CardType.Attack || up && c.Type == CardType.Skill), Hand);
                break;
            case "U03": await MoveOne(Zone(PileType.Draw).Where(Weave.Has), Hand); break;
            case "U04":
                await Thread(Hand);
                if (await Pick(Zone(Discard).Concat(Zone(Exhaust)).Where(Weave.Eligible), "link") is { } swift)
                    Weave.Add(swift);
                break;
            case "U05": await Thread(Hand, 3); await DrawCards(1); break;
            case "U06": await Hit(6 + Math.Max(0, Weave.Position(this) - 1) * V(4, 6)); break;
            case "U07":
                await Guard(V(5, 9)); await Thread(Discard);
                RandomThread(OfType(Zone(Exhaust), CardType.Attack)); break;
            case "U08": await Hit(V(5, 6), 3); if (NewMark()) await DrawCards(1); break;
            case "U09": await Hit(marked ? V(24, 30) : V(14, 18)); break;
            case "U10":
                await Guard(V(5, 7));
                await Hit(V(8, 11));
                if (marked) { await Thread(Hand); await Thread(Discard); }
                break;
            case "U13":
                await Hit(V(14, 19));
                if (marked)
                {
                    await RemoveMark(enemy);
                    await Buff<VulnerablePower>(enemy, 2);
                    await Buff<WeakPower>(enemy, 2);
                }
                break;
            case "U14":
                for (int i = 0; i < 2 && enemy!.IsAlive; i++)
                {
                    await Hit(V(7, 9));
                    if (marked) await Guard(3);
                }
                break;
            case "U15":
                await Hit(V(9, 13));
                if (marked && enemy!.IsDead && await Weave.Target(ctx, Owner, combat.HittableEnemies.Where(c =>
                        c != enemy && !Ninja.Marked(Owner, c))) is { } target)
                    await Ninja.Mark(ctx, this, target);
                break;
            case "U16":
                await Hit(V(8, 12));
                if (await PayMark("draw")) await DrawCards(2);
                break;
            case "U17":
                await Hit(6, ResolveEnergyXValue() + V(0, 1));
                if (NewMark()) await Guard(7);
                break;
            case "U18": await Hit(V(8, 10), FromDiscard() ? 2 : 1); break;
            case "U19":
                await Hit(V(4, 7));
                if (Weave.IsFollow(this)) await MoveOne(OfType(Zone(Discard), CardType.Attack), PileType.Draw);
                break;
            case "U20":
                await Sweep(V(5, 7));
                foreach (var e in foes.Where(marks.Contains)) await Hit(V(5, 7), 1, e);
                break;
            case "U21":
                await Guard(V(7, 10));
                if (await Pick(Zone(Hand), "exhaust", true) is { } seal)
                {
                    await CardCmd.Exhaust(ctx, seal);
                    if (seal.Type is CardType.Status or CardType.Curse) await DrawCards(2);
                }
                break;
            case "U22":
                await Guard(V(8, 11));
                if (await PayMark("guard")) await Guard(10);
                break;
            case "U23":
                if (await Thread(Hand) is { } foothold) CardCmd.ApplySingleTurnRetain(foothold);
                break;
            case "U24":
                await Guard(V(5, 7));
                await DrawCards(V(1, 2)); await Thread(Hand);
                RandomThread(Zone(Exhaust)); break;
            case "U25":
                await Guard(V(6, 9));
                if (Weave.IsFollow(this) && Weave.Remaining(Owner) == 0)
                    await Buff<BlockNextTurnPower>(self, V(9, 12));
                break;
            case "U26": if (!marked) await Ninja.Mark(ctx, this, enemy!); break;
            case "U27":
                if (await Pick(await DrawCards(3), "discard") is { } tossed)
                {
                    await CardCmd.Discard(ctx, tossed);
                    if (tossed.Type == CardType.Attack) await Guard(V(5, 9));
                }
                break;
            case "U28":
                foreach (var card in await Select(ctx, Zone(Hand).Where(c => c.IsUpgradable && Weave.Eligible(c)),
                             "train", V(1, 2), up))
                {
                    CardCmd.Upgrade(card);
                    Weave.Add(card);
                }
                break;
            case "U29":
                var training = OfType(Zone(Hand), CardType.Attack).Where(c => c.IsUpgradable).ToArray();
                foreach (var card in training) CardCmd.Upgrade(card);
                await Guard(4 * training.Length); break;
            case "U36":
                if (marked) await Ninja.Summon(ctx, this);
                await Hit(V(8, 11));
                if (marked) await RemoveMark(enemy);
                break;
            case "U37":
                await Guard(V(6, 9));
                if (Weave.Position(this) >= 3) await Ninja.Summon(ctx, this);
                break;
            case "R01": await Thread(Hand); await Thread(Exhaust); break;
            case "R02":
                await Thread(Hand); await Thread(PileType.Draw); await Thread(Discard);
                await Thread(Exhaust);
                await DrawCards(1); break;
            case "R04":
                await Hit(V(8, 11));
                if (marked)
                {
                    await RemoveMark(enemy);
                    await MoveOne(OfType(Zone(Discard), CardType.Attack), Hand);
                }
                else if (enemy!.IsAlive) await Ninja.Mark(ctx, this, enemy);
                break;
            case "R06":
                await Sweep(V(9, 13));
                foreach (var e in foes.Where(e => e.IsAlive))
                {
                    if (marks.Contains(e)) await Buff<WeakPower>(e, 2);
                    else await Ninja.Mark(ctx, this, e);
                }
                break;
            case "R07":
                await Hit(3, 3);
                _orbFinish = true;
                try { await Hit(V(8, 12)); } finally { _orbFinish = false; }
                // A new double benefits the next attack. Don't make the player spend a
                // mark for nothing if another effect already summoned one.
                if (NewMark() && !Ninja.HasClone(Owner)
                    && await Pick([this], "double", true) != null)
                {
                    await RemoveMark(enemy);
                    await Ninja.Summon(ctx, this);
                }
                break;
            case "R08":
                await Hit(V(12, 16));
                foreach (var drawn in await DrawCards(1)) Weave.Add(drawn);
                if (Weave.IsFollow(this))
                {
                    var options = Zone(Discard).Concat(Zone(Exhaust)).Where(Weave.Eligible);
                    foreach (var c in await Select(ctx, options, "link", Math.Min(2, Weave.PreviousZones(this))))
                        Weave.Add(c);
                }
                break;
            case "R09":
                // Spend in combat order before damage, so killing one enemy still
                // shields the player and marks created by the blast survive.
                foreach (var e in foes.Where(marks.Contains)) await RemoveMark(e);
                await Sweep(V(12, 16));
                if (marks.Count == 0) break;
                await Guard(5 * marks.Count);
                foreach (var e in foes) await Buff<VulnerablePower>(e, marks.Count);
                break;
            case "R10":
                int strikes = ResolveEnergyXValue() + V(0, 1);
                var struck = new HashSet<Creature>();
                for (int i = 0; i < strikes && self.IsAlive && combat.HittableEnemies.Any(); i++)
                {
                    var fresh = combat.HittableEnemies.Where(c => !struck.Contains(c)).ToArray();
                    var pool = fresh.Length > 0 ? fresh : combat.HittableEnemies.ToArray();
                    var unmarked = pool.Where(c => !Ninja.Marked(Owner, c)).ToArray();
                    var victim = Owner.RunState.Rng.CombatTargets.NextItem<Creature>(
                        unmarked.Length > 0 ? unmarked : pool);
                    if (victim == null) break;
                    await Hit(7, 1, victim);
                    struck.Add(victim);
                }
                await Guard(4 * struck.Count);
                break;
            case "R11":
                if (play.PlayIndex == 0 && Threat(enemy!) && !CombatManager.Instance.History.CardPlaysStarted.Any(e =>
                    e.HappenedThisTurn(combat) && e.CardPlay.Player == Owner && e.CardPlay != play))
                {
                    await Guard(10);
                    await PlayerCmd.GainEnergy(1, Owner);
                }
                await Hit(V(8, 12)); break;
            case "R12": await Guard(V(12, 18) + 4 * Weave.TurnZones(Owner)); break;
            case "R13":
                await CreatureCmd.Damage(ctx, self, V(5, 2), ValueProp.Unblockable | ValueProp.Unpowered, self, this, play);
                if (self.IsAlive)
                {
                    await Buff<DarkShacklesPower>(enemy, marked ? 30 : 18);
                    if (marked) await RemoveMark(enemy);
                }
                break;
            case "R14":
                if (await Pick(Zone(Hand).Where(c => c is not TechniqueR14 && !c.IsClone &&
                    c.Type is CardType.Attack or CardType.Skill && !c.EnergyCost.CostsX &&
                    !c.HasStarCostX && c.EnergyCost.Canonical >= 0), "copy") is { } original)
                {
                    var copy = combat.CloneCard(original);
                    copy.EnergyCost.SetThisTurn(0);
                    CardCmd.ApplyKeyword(copy, CardKeyword.Exhaust, CardKeyword.Ethereal);
                    await CardPileCmd.AddGeneratedCardToCombat(copy, Hand, Owner);
                }
                break;
            case "R15":
                await DrawCards(4);
                var discarded = await Select(ctx, Zone(Hand), "discard", 2, true);
                if (discarded.Count > 0)
                {
                    await CardCmd.Discard(ctx, discarded);
                    foreach (var c in discarded) Weave.Add(c);
                    await Guard(5 * discarded.Count);
                }
                break;
            case "R16":
                if (await Pick(Zone(Hand), "top") is { } top)
                {
                    var limit = top.EnergyCost.GetResolved();
                    await CardPileCmd.Add(top, PileType.Draw, CardPilePosition.Top);
                    await MoveOne(Zone(Discard).Where(c => up || c.EnergyCost.GetResolved() <= limit), Hand);
                }
                break;
            case "R17":
                await Guard(V(24, 31));
                foreach (var e in foes) await Buff<WeakPower>(e, 2);
                break;
            case "R18":
                var promises = await Select(ctx, Zone(Hand), "retain", V(2, 3), true);
                foreach (var c in promises) CardCmd.ApplySingleTurnRetain(c);
                (_promised ??= []).AddRange(promises); break;
            case "R26": await Ninja.Summon(ctx, this); break;
            case "R27":
                NinjaEffects.Form(self, true);
                await Hit(V(6, 8));
                if (marked) await DrawCards(1, true);
                await Weave.Finisher(ctx, this);
                break;
            case "M01":
                if (enemy?.Player != null && enemy.Player != Owner) await Guard(V(7, 10), enemy);
                if (marks.Count > 0) await Guard(V(7, 10));
                break;
            case "M02":
                await Hit(8);
                if (marked && enemy!.IsAlive) await Ninja.Flank(ctx, this, enemy, V(6, 10));
                break;
            case "M03":
                if (enemy?.Player is { } other && other != Owner)
                    await CardPileCmd.DrawWithoutBlockingOnOtherPlayers(ctx, 1, other, this);
                foreach (var c in await Select(ctx, Zone(Hand).Where(Weave.Eligible), "link", 2, true))
                    Weave.Add(c);
                break;
            case "M04":
                var partner = CombatManager.Instance.History.Entries.OfType<DamageReceivedEntry>().LastOrDefault(e =>
                    e.HappenedThisTurn(combat) && e.Receiver == enemy && e.CardSource?.Type == CardType.Attack
                    && e.Dealer is { IsAlive: true, Player: { } ally } && ally != Owner)?.Dealer?.Player;
                await Hit(V(12, 16), partner != null ? 2 : 1);
                if (partner != null && self.IsAlive && !CombatManager.Instance.IsOverOrEnding)
                {
                    await DrawCards(1);
                    await CardPileCmd.DrawWithoutBlockingOnOtherPlayers(ctx, 1, partner, this);
                }
                break;
            case "A01":
                await Hit(marked ? V(22, 28) : V(12, 16));
                if (!marked && enemy!.IsAlive && !NewMark()) await Ninja.Mark(ctx, this, enemy);
                break;
            case "D01": await Hit(V(5, 6)); await DrawCards(1, true); break;
            case "D02": await Hit(V(4, 5)); await Guard(V(6, 8)); break;
            case "D03": await Hit(V(3, 4), 3); break;
            case "D04": await Hit(V(7, 8)); await DrawCards(marked ? 2 : 1, true); break;
            case "D05": await Hit(V(6, 7)); await Guard(V(6, 8)); break;
            case "D06": await Sweep(V(3, 4), 3); await Guard(5); break;
            case "D07": await Hit(marked ? V(20, 24) : V(12, 15)); break;
            case "D08": await Sweep(V(14, 17)); break;
            case "D09": await Sweep(V(10, 12)); await Guard(V(8, 10)); break;
            default: throw new InvalidOperationException($"Missing effect {Key}");
        }
    }
}
