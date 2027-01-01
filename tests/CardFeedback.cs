using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using HarmonyLib;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using Minato.MinatoCode;
using Minato.MinatoCode.Cards;
using Minato.MinatoCode.Powers;
using Hero = Minato.MinatoCode.Character.Minato;

public partial class Verify
{
    // Run the real card and power callbacks without starting a combat scene.
    private static decimal feedbackDamage, lostBlock, drawCount, feedbackBlock;
    private static int blockCalls, selectedDiscards;
    private static CardModel? playingFeedbackCard, desiredLink;
    private static bool skipRetreat;
    private static int hitCount;
    private static bool isSweep;
    private static Action? duringHit;
    private static bool CaptureAttack(AttackCommand __instance, ref Task<AttackCommand> __result)
    {
        int count = (int)AccessTools.Field(typeof(AttackCommand), "_hitCount").GetValue(__instance);
        hitCount += count;
        feedbackDamage += (decimal)AccessTools.Field(typeof(AttackCommand), "_damagePerHit").GetValue(__instance) * count;
        isSweep = __instance.IsMultiTargeted;
        if (__instance.IsSingleTargeted) chosenTargets.Add(__instance.SingleTarget);
        duringHit?.Invoke();
        __result = Task.FromResult(__instance);
        return false;
    }

    private static bool CaptureDraw(decimal __1, ref Task<IEnumerable<CardModel>> __result)
    {
        drawCount += __1;
        __result = Task.FromResult(Enumerable.Empty<CardModel>());
        return false;
    }

    private static bool CaptureLoss(decimal __2, ref Task __result)
    {
        lostBlock += __2;
        __result = Task.CompletedTask;
        return false;
    }

    private static bool PickLast(IReadOnlyList<CardModel> __1, CardSelectorPrefs __3,
        ref Task<IEnumerable<CardModel>> __result)
    {
        if (playingFeedbackCard is TechniqueR15)
        {
            Check(__3.MinSelect == 0 && __3.MaxSelect == 2 && __3.Cancelable, "R15 optional discard up to two");
            __result = Task.FromResult(__1.TakeLast(selectedDiscards));
        }
        else if (playingFeedbackCard is TechniqueU04 && desiredLink != null)
        {
            Check(__3.MinSelect == 1 && __3.MaxSelect == 1 && __1.Contains(desiredLink)
                && __1.Any(c => c.Pile.Type == PileType.Discard)
                && __1.Any(c => c.Pile.Type == PileType.Exhaust), "U04 choose one from both piles together");
            Check(__1.All(c => c.Title.StartsWith(c.Pile.Type == PileType.Exhaust ? "消耗堆 · " : "弃牌堆 · ")),
                "U04 labels identical cards with their source pile");
            __result = Task.FromResult(Enumerable.Repeat(desiredLink, 1));
        }
        else if (__3.MinSelect == 0)
        {
            Check(__3.MaxSelect == 1 && __3.Cancelable, "C18 optional single choice");
            __result = Task.FromResult(skipRetreat ? Enumerable.Empty<CardModel>() : __1.TakeLast(1));
        }
        else
        {
            Check(__3.MinSelect == __3.MaxSelect, "selection must match available link count");
            __result = Task.FromResult(__1.TakeLast(__3.MaxSelect));
        }
        return false;
    }

    private static bool CaptureGuard(decimal __1, ref Task<decimal> __result)
    {
        feedbackBlock += __1;
        blockCalls++;
        __result = Task.FromResult(__1);
        return false;
    }

    private static bool DiscardLinked(IEnumerable<CardModel> __1, ref Task __result)
    {
        var cards = __1.ToArray();
        if (playingFeedbackCard is TechniqueC18)
            Check(Weave.Has(cards.Single()), "C18 attaches silk before discarding");
        foreach (var card in cards)
        {
            card.Pile.RemoveInternal(card, true);
            card.Owner.PlayerCombatState.DiscardPile.AddInternal(card, -1, true);
        }
        __result = Task.CompletedTask;
        return false;
    }

    private static bool InCombat(ref bool __result) { __result = false; return false; }

    static void FeedbackChecks()
    {
        var probe = new Harmony("test.minato.feedback");
        void Stub(MethodInfo method, string prefix) =>
            probe.Patch(method, prefix: new HarmonyMethod(typeof(Verify), prefix));
        try
        {
            Stub(AccessTools.Method(typeof(AttackCommand), "Execute"), nameof(CaptureAttack));
            Stub(AccessTools.Method(typeof(CardPileCmd), "Draw",
                new[] { typeof(PlayerChoiceContext), typeof(decimal), typeof(Player), typeof(bool) }), nameof(CaptureDraw));
            Stub(AccessTools.Method(typeof(CreatureCmd), "LoseBlock"), nameof(CaptureLoss));
            Stub(AccessTools.Method(typeof(CreatureCmd), "GainBlock",
                new[] { typeof(Creature), typeof(decimal), typeof(ValueProp), typeof(CardPlay), typeof(bool) }), nameof(CaptureGuard));
            Stub(AccessTools.Method(typeof(CardCmd), "Discard",
                new[] { typeof(PlayerChoiceContext), typeof(IEnumerable<CardModel>) }), nameof(DiscardLinked));
            Stub(AccessTools.Method(typeof(CardSelectCmd), "FromSimpleGrid"), nameof(PickLast));
            Stub(AccessTools.PropertyGetter(typeof(CombatManager), "IsOverOrEnding"), nameof(InCombat));
            var player = (Player)typeof(Player).GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic)
                .Single().Invoke(new object[] { ModelDb.Character<Hero>(), 0UL, 70, 70, 3, 99, 3, 0, null, null, null, null, null, null, null });
            player.ResetCombatState();
            var combat = new CombatState(null, null, null, null, null, null);
            combat.AddPlayer(player);
            var owner = player.Creature;
            var pc = player.PlayerCombatState;
            Creature Enemy()
            {
                var target = new Creature(player, 70, 70);
                AccessTools.Field(typeof(Creature), "<Side>k__BackingField").SetValue(target, CombatSide.Enemy);
                AccessTools.Field(typeof(Creature), "<CombatState>k__BackingField").SetValue(target, combat);
                ((List<Creature>)combat.Enemies).Add(target);
                return target;
            }
            void Mark(Creature target)
            {
                var mark = ModelDb.Power<FlightMark>().ToMutable(0);
                AccessTools.Field(typeof(PowerModel), "_amount").SetValue(mark, 1);
                AccessTools.Field(typeof(PowerModel), "_owner").SetValue(mark, target);
                mark.Applier = owner;
                ((List<PowerModel>)target.Powers).Add(mark);
            }
            void PlayCard(CardModel card, Creature? target)
            {
                playingFeedbackCard = card;
                feedbackDamage = drawCount = feedbackBlock = hitCount = blockCalls = 0;
                var play = new CardPlay { Player = player, Card = card, Target = target, ResultPile = PileType.Discard,
                    Resources = default, IsAutoPlay = false, PlayIndex = 0, PlayCount = 1 };
                var task = (Task)AccessTools.Method(typeof(MinatoCard), "OnPlay").Invoke(card,
                    new object[] { new ThrowingPlayerChoiceContext(), play });
                task.GetAwaiter().GetResult();
            }
            var enemy = Enemy();
            var other = Enemy();
            var hand = Enumerable.Range(0, 4).Select(_ => combat.CreateCard<TechniqueS01>(player)).ToArray();
            foreach (var c in hand) pc.Hand.AddInternal(c, -1, true);
            var attack = combat.CreateCard<TechniqueC15>(player);
            pc.PlayPile.AddInternal(attack, -1, true);
            void Play(int linked)
            {
                PlayCard(attack, enemy);
                Check(feedbackDamage == 7, "C15 deals exactly 7, even when upgraded");
                Check(hand.Where(Weave.Has).SequenceEqual(hand.TakeLast(linked)), "C15 selected distinct cards: " + linked);
            }
            Play(0);
            Mark(enemy);
            Play(1);
            attack.UpgradeInternal(true);
            attack.FinalizeUpgradeInternal();
            Play(3);
            Play(4); // Only one eligible card remains.
            Play(4); // None remain.

            var run = (RunState)RuntimeHelpers.GetUninitializedObject(typeof(RunState));
            AccessTools.Field(typeof(RunState), "<Rng>k__BackingField").SetValue(run, new RunRngSet("MinatoFeedback"));
            AccessTools.Field(typeof(Player), "_runState").SetValue(player, run);
            var spread = combat.CreateCard<TechniqueC10>(player);
            pc.PlayPile.AddInternal(spread, -1, true);
            var piles = new[] { pc.Hand, pc.DrawPile, pc.DiscardPile, pc.ExhaustPile };
            foreach (var pile in piles)
                for (int i = 0; i < 3; i++) pile.AddInternal(combat.CreateCard<TechniqueS02>(player), -1, true);
            PlayCard(spread, owner);
            foreach (var pile in piles)
                Check(pile.Cards.OfType<TechniqueS02>().Count(Weave.Has) == 1, "C10 one distinct link in " + pile.Type);

            var sweep = combat.CreateCard<TechniqueC03>(player);
            pc.PlayPile.AddInternal(sweep, -1, true);
            ((List<PowerModel>)enemy.Powers).Clear();
            duringHit = () => Mark(other);
            PlayCard(sweep, null);
            duringHit = null;
            Check(isSweep && hitCount == 1 && feedbackDamage == 5 && drawCount == 0, "C03 ignores marks applied by itself");
            PlayCard(sweep, null);
            Check(drawCount == 1, "C03 draws for a marked enemy even if first enemy is unmarked");
            Mark(enemy);
            sweep.UpgradeInternal(true);
            sweep.FinalizeUpgradeInternal();
            PlayCard(sweep, null);
            Check(isSweep && hitCount == 1 && feedbackDamage == 7 && drawCount == 1, "C03+ one draw for two marks");
            var retreat = combat.CreateCard<TechniqueC18>(player);
            pc.PlayPile.AddInternal(retreat, -1, true);
            var powerCard = combat.CreateCard<TechniqueR25>(player);
            pc.Hand.AddInternal(powerCard, -1, true);
            skipRetreat = true;
            PlayCard(retreat, owner);
            Check(feedbackBlock == 3 && !Weave.Has(powerCard) && powerCard.Pile == pc.Hand, "C18 skip, keep block");
            skipRetreat = false;
            retreat.UpgradeInternal(true);
            retreat.FinalizeUpgradeInternal();
            PlayCard(retreat, owner);
            Check(feedbackBlock == 5 && Weave.Has(powerCard) && powerCard.Pile == pc.DiscardPile, "C18+ linked power in discard");
            Console.WriteLine("PASS C18 skip and C18+ power discard");
            foreach (int cap in new[] { 12, 18 })
            {
                var power = ModelDb.Power<NinjaR25>().ToMutable(0);
                AccessTools.Field(typeof(PowerModel), "_amount").SetValue(power, cap);
                AccessTools.Field(typeof(PowerModel), "_owner").SetValue(power, owner);
                Check(!power.ShouldClearBlock(owner) && power.ShouldClearBlock(enemy), "R25 protects owner only");
                foreach (int remaining in new[] { 0, 5, cap, 30 })
                {
                    lostBlock = 0;
                    AccessTools.Field(typeof(Creature), "_block").SetValue(owner, remaining);
                    power.AfterPreventingBlockClear(power, owner).GetAwaiter().GetResult();
                    Check(remaining - lostBlock == Math.Min(remaining, cap), "R25 keeps only remaining block up to cap");
                }
            }
            Console.WriteLine("PASS C03 sweep and draw, C10 four piles, C15 hand choice, R25 owner and caps.");

            void ClearZones()
            {
                foreach (var pile in piles)
                    foreach (var card in pile.Cards.ToArray()) pile.RemoveInternal(card, true);
            }
            void Upgrade(CardModel card)
            {
                card.UpgradeInternal(true);
                card.FinalizeUpgradeInternal();
            }
            // No valid target to recycle for C04/U01 and no marks for U10:
            // block must still be granted without the other part of the effect.
            ClearZones();
            ((List<PowerModel>)enemy.Powers).Clear();
            ((List<PowerModel>)other.Powers).Clear();
            void CheckGuard(MinatoCard card, int normal, int enhanced)
            {
                pc.PlayPile.AddInternal(card, -1, true);
                foreach (int expected in new[] { normal, enhanced })
                {
                    ClearZones();
                    if (expected == enhanced) Upgrade(card);
                    if (card is TechniqueC05)
                        for (int i = 0; i < 2; ++i) pc.Hand.AddInternal(combat.CreateCard<TechniqueS01>(player), -1, true);
                    PlayCard(card, card.Type == CardType.Attack ? enemy : owner);
                    Check(card.GainsBlock && blockCalls == 1 && feedbackBlock == expected,
                        card.Key + " block " + expected);
                    if (card is TechniqueC05)
                        Check(drawCount == (card.IsUpgraded ? 2 : 1) && pc.DiscardPile.Cards.Count == drawCount,
                            "C05 keeps draw/discard");
                }
            }
            CheckGuard(combat.CreateCard<TechniqueC04>(player), 4, 6);
            CheckGuard(combat.CreateCard<TechniqueC05>(player), 2, 3);
            CheckGuard(combat.CreateCard<TechniqueC20>(player), 4, 5);
            CheckGuard(combat.CreateCard<TechniqueU01>(player), 5, 7);
            CheckGuard(combat.CreateCard<TechniqueU10>(player), 5, 7);
            var unseal = combat.CreateCard<TechniqueU24>(player);
            CheckGuard(unseal, 5, 7);
            var bridge = combat.CreateCard<TechniqueR15>(player);
            pc.PlayPile.AddInternal(bridge, -1, true);
            foreach (bool upgraded in new[] { false, true })
            {
                if (upgraded) Upgrade(bridge);
                foreach (int cards in new[] { 0, 1, 2 })
                {
                    ClearZones();
                    for (int i = 0; i < 3; ++i) pc.Hand.AddInternal(combat.CreateCard<TechniqueS02>(player), -1, true);
                    selectedDiscards = cards;
                    PlayCard(bridge, owner);
                    Check(bridge.GainsBlock && feedbackBlock == cards * 5 && blockCalls == (cards == 0 ? 0 : 1),
                        "R15 single block payout for " + cards + " discards");
                    Check(drawCount == 4 && pc.DiscardPile.Cards.Count == cards && pc.DiscardPile.Cards.All(Weave.Has),
                        "R15 retains draw and discard links");
                }
            }
            Console.WriteLine("PASS new block on C04, C05, C20, U01, U10, U24, R15 including upgrades.");

            var step = combat.CreateCard<TechniqueC09>(player);
            pc.PlayPile.AddInternal(step, -1, true);
            foreach (var source in new[] { pc.DiscardPile, pc.ExhaustPile })
            {
                ClearZones();
                var start = combat.CreateCard<TechniqueS01>(player);
                pc.Hand.AddInternal(start, -1, true);
                var skill = combat.CreateCard<TechniqueS02>(player);
                source.AddInternal(skill, -1, true);
                pc.DiscardPile.AddInternal(combat.CreateCard<TechniqueS01>(player), -1, true);
                pc.ExhaustPile.AddInternal(combat.CreateCard<TechniqueR25>(player), -1, true);
                PlayCard(step, owner);
                Check(Weave.Has(start) && Weave.Has(skill) && Weave.Remaining(player) == 2,
                    "C09 only eligible skill in " + source.Type);
            }
            var quick = combat.CreateCard<TechniqueU04>(player);
            pc.PlayPile.AddInternal(quick, -1, true);
            foreach (bool chooseExhaust in new[] { false, true })
            {
                ClearZones();
                var start = combat.CreateCard<TechniqueS01>(player);
                var discard = combat.CreateCard<TechniqueR25>(player);
                var exhaust = combat.CreateCard<TechniqueR25>(player);
                pc.Hand.AddInternal(start, -1, true);
                pc.DiscardPile.AddInternal(discard, -1, true);
                pc.ExhaustPile.AddInternal(exhaust, -1, true);
                desiredLink = chooseExhaust ? exhaust : discard;
                PlayCard(quick, owner);
                Check(Weave.Has(start) && Weave.Has(desiredLink) && Weave.Remaining(player) == 2,
                    "U04 manual link in " + desiredLink.Pile.Type);
                Check(!discard.Title.Contains("弃牌堆") && !exhaust.Title.Contains("消耗堆"),
                    "U04 restores titles when selection ends");
                desiredLink = null;
            }
            var weaveAll = combat.CreateCard<TechniqueR02>(player);
            pc.PlayPile.AddInternal(weaveAll, -1, true);
            ClearZones();
            foreach (var pile in piles)
                for (int i = 0; i < 2; ++i) pile.AddInternal(combat.CreateCard<TechniqueS01>(player), -1, true);
            PlayCard(weaveAll, owner);
            Check(drawCount == 1 && piles.All(pile => Weave.Has(pile.Cards.Last()) && !Weave.Has(pile.Cards.First())),
                "R02 chooses one per zone and draws one");
            foreach (var candidate in new CardModel[] { combat.CreateCard<TechniqueS01>(player),
                         combat.CreateCard<TechniqueS02>(player), combat.CreateCard<TechniqueR25>(player) })
            {
                ClearZones();
                var start = combat.CreateCard<TechniqueS01>(player);
                pc.Hand.AddInternal(start, -1, true);
                pc.ExhaustPile.AddInternal(candidate, -1, true);
                pc.ExhaustPile.AddInternal(combat.CreateCard<TechniqueR10>(player), -1, true);
                PlayCard(unseal, owner);
                Check(Weave.Has(start) && Weave.Has(candidate) && Weave.Remaining(player) == 2,
                    "U24 eligible exhausted " + candidate.Type);
            }
            Console.WriteLine("PASS C09 and U04 mixed zones, R02 four choices and U24 attacks, skills, powers.");
        }
        finally { probe.UnpatchAll(probe.Id); }
    }
}
