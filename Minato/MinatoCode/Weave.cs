using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using Minato.MinatoCode.Cards;
using Minato.MinatoCode.Powers;

namespace Minato.MinatoCode;

/// <summary>Physical cards carry threads. Combat, choice and play state never live on the canonical models.</summary>
public static class Weave
{
    private sealed class Session
    {
        public readonly List<CardModel> Links = new();
        public readonly HashSet<PileType> TurnOrigins = new();
        public readonly HashSet<PileType> ChainOrigins = new();
        public readonly HashSet<CardModel> Played = new(ReferenceEqualityComparer.Instance);
        public int Turn = -1;
        public int FinishTurn = -1;
        public CardModel? Scheduled;

        public void Stop()
        {
            if (Played.Count == 0) return; // Dormant links survive an ordinary turn change.
            Played.Clear();
            ChainOrigins.Clear();
            Scheduled = null;
            var old = Links.ToArray();
            Links.Clear();
            foreach (var card in old) Unmark(card);
        }
    }

    private sealed record Play(Session State, Player Player, CardModel Card,
        PileType Origin, int Position, int PreviousZones)
    {
        public bool Finish { get; set; }
    }
    private sealed record Caption(string Heading, string Body);
    private static readonly ConditionalWeakTable<PlayerCombatState, Session> Sessions = new();
    private static readonly ConditionalWeakTable<CardModel, Session> Threads = new();
    private static readonly ConditionalWeakTable<CardModel, Play> Playing = new();
    private static readonly ConditionalWeakTable<CardModel, Caption> Captions = new();
    private static readonly ConditionalWeakTable<CardEnergyCost, object> Discounts = new();
    private static readonly object Discount = new();

    private static Session? State(Player player, bool create = false)
    {
        var combat = player.PlayerCombatState;
        if (combat == null) return null;
        if (!Sessions.TryGetValue(combat, out var state))
        {
            if (!create) return null;
            state = Sessions.GetValue(combat, _ => new Session());
        }
        if (state.Turn != combat.TurnNumber)
        {
            state.Stop();
            state.TurnOrigins.Clear();
            state.Turn = combat.TurnNumber;
        }
        return state;
    }

    private static bool InZone(CardModel card) =>
        card.Pile?.Type is PileType.Hand or PileType.Draw or PileType.Discard or PileType.Exhaust;
    private static bool Derived(CardModel card) => card is MinatoCard c && c.Key.StartsWith('D');
    private static bool Active(Player player) =>
        !CombatManager.Instance.IsOverOrEnding && player.Creature.IsAlive && player.Creature.CombatState != null;
    private static bool Sealed(Player player) =>
        State(player) is { } state && state.FinishTurn == state.Turn;

    public static bool Has(CardModel card) => Threads.TryGetValue(card, out _);
    public static bool Eligible(CardModel card) =>
        card.IsMutable && InZone(card) && card.Type is CardType.Attack or CardType.Skill or CardType.Power &&
        !card.EnergyCost.CostsX && !card.HasStarCostX && card.EnergyCost.Canonical >= 0 &&
        !card.Keywords.Contains(CardKeyword.Unplayable) && !Derived(card) &&
        !Has(card) && !Playing.TryGetValue(card, out _) && State(card.Owner)?.Played.Contains(card) != true;

    public static bool Add(CardModel card)
    {
        if (!Eligible(card) || State(card.Owner, true) is not { } state) return false;
        state.Links.Add(card);
        Threads.Add(card, state);
        card.InvokeKeywordsChanged();
        return true;
    }
    private static void Unmark(CardModel card)
    {
        if (Threads.Remove(card)) card.InvokeKeywordsChanged();
    }
    public static int Remaining(Player owner) => State(owner)?.Links.Count(InZone) ?? 0;
    public static int Position(CardModel card) => Playing.TryGetValue(card, out var p) ? p.Position : 0;
    public static bool IsFollow(CardModel card) => Position(card) > 1;
    public static bool Replaying(CardModel card) => card.CurrentPlayIndex > 0;
    public static int PreviousZones(CardModel card) => Playing.TryGetValue(card, out var p) ? p.PreviousZones : 0;
    public static int TurnZones(Player owner) => State(owner)?.TurnOrigins.Count ?? 0;
    public static PileType Origin(CardModel card) =>
        Playing.TryGetValue(card, out var p) ? p.Origin : card.Pile?.Type ?? PileType.None;

    private static string Zone(PileType type) => type switch
    {
        PileType.Hand => "手牌",
        PileType.Draw => "抽牌堆",
        PileType.Discard => "弃牌堆",
        PileType.Exhaust => "消耗堆",
        _ => "丝线"
    };

    // Disambiguate duplicate titles in mixed-pile selectors without cloning the cards.
    internal static async Task<List<CardModel>> WithPileNames(CardModel[] choices, Func<Task<List<CardModel>>> pick)
    {
        var tagged = new List<CardModel>();
        try
        {
            foreach (var card in choices)
                if (Captions.TryAdd(card, new Caption($"{Zone(Origin(card))} · {card.Title}", "")))
                    tagged.Add(card);
            return await pick();
        }
        finally
        {
            foreach (var card in tagged) Captions.Remove(card);
        }
    }

    // The grid synchronizes chosen indexes. Keep the insertion order of links, never the draw order.
    private static async Task<CardModel?> Choose(PlayerChoiceContext context, Player owner,
        IReadOnlyList<CardModel> cards, string key)
    {
        if (cards.Count == 0 || !Active(owner)) return null;
        var prefs = new CardSelectorPrefs(new LocString("cards", "MINATO_WEAVE." + key), 0, 1)
        {
            Cancelable = true, RequireManualConfirmation = true, PretendCardsCanBePlayed = true
        };
        return (await CardSelectCmd.FromSimpleGrid(context, cards, owner, prefs)).FirstOrDefault();
    }

    // Temporary target tiles do not register a card in combat or alter the deck. This uses the game's
    // synchronized card selector, including its controller support, remote peer and replay paths.
    public static async Task<Creature?> Target(PlayerChoiceContext context, Player player, IEnumerable<Creature> candidates)
    {
        var targets = candidates.Where(c => c.IsAlive).ToList();
        if (targets.Count <= 1) return targets.FirstOrDefault();
        var tiles = new List<CardModel>();
        for (int i = 0; i < targets.Count; i++)
        {
            var target = targets[i];
            var tile = Deck.Get("S01").ToMutable();
            tile.Owner = player;
            Captions.Add(tile, new Caption($"{i + 1} · {target.Name}",
                $"[gold]{target.Name}[/gold]\n生命 {target.CurrentHp}/{target.MaxHp}\n格挡 {target.Block}"));
            tiles.Add(tile);
        }
        var chosen = await Choose(context, player, tiles, "target");
        int index = chosen == null ? -1 : tiles.IndexOf(chosen);
        return index >= 0 && targets[index].IsAlive ? targets[index] : null;
    }

    private static bool Targeted(CardModel card) =>
        card.TargetType is TargetType.AnyEnemy or TargetType.AnyAlly or TargetType.AnyPlayer;

    private static IEnumerable<Creature> Targets(Player owner, CardModel card)
    {
        var combat = owner.Creature.CombatState!;
        return card.TargetType switch
        {
            TargetType.AnyEnemy => combat.HittableEnemies,
            TargetType.AnyAlly => combat.PlayerCreatures.Where(c => c.IsAlive && c != owner.Creature),
            TargetType.AnyPlayer => combat.PlayerCreatures.Where(c => c.IsAlive),
            _ => Array.Empty<Creature>()
        };
    }

    private static bool CanFollow(Player owner, CardModel card) =>
        Has(card) && InZone(card) && !card.EnergyCost.CostsX && card.CanPlay() &&
        (!Targeted(card) || Targets(owner, card).Any());

    public static Task Finisher(PlayerChoiceContext context, MinatoCard card)
    {
        // Delay the first prompt until the starting card and any replays are fully resolved.
        if (Playing.TryGetValue(card, out var p)) p.Finish = true;
        return Task.CompletedTask;
    }

    private static Play? Enter(CardModel card, bool auto)
    {
        var owner = card.Owner;
        if (owner == null) return null;
        var state = State(owner, card is MinatoCard || owner.Character is Character.Minato);
        if (state == null) return null;
        var origin = card.Pile?.Type ?? PileType.None;
        var follow = ReferenceEquals(state.Scheduled, card);
        var linked = Has(card) && (follow || (!auto && origin == PileType.Hand));
        if (!auto && !follow && state.Played.Count > 0) state.Stop();
        if (state.Links.Remove(card)) Unmark(card);
        if (linked) state.Played.Add(card);
        if (card is MinatoCard { Key: "R27" }) state.FinishTurn = state.Turn;
        var p = new Play(state, owner, card, origin, linked ? state.Played.Count : 0, state.ChainOrigins.Count);
        Playing.Add(card, p);
        return p;
    }

    private static async Task Complete(Task original, PlayerChoiceContext context, Play p)
    {
        var state = p.State;
        try
        {
            try
            {
                await original;
                if (p.Origin is PileType.Hand or PileType.Draw or PileType.Discard or PileType.Exhaust)
                {
                    state.TurnOrigins.Add(p.Origin);
                    if (p.Position != 0) state.ChainOrigins.Add(p.Origin);
                }
                if (p.Position > 1 && Active(p.Player)) await Ninja.AfterSilk(context, p.Card);
            }
            finally { Playing.Remove(p.Card); }

            if (!Active(p.Player)) return;
            if (p.Finish)
            {
                state.Stop();
                try { await ResolveFinisher(context, p.Player, p.Card.IsUpgraded); }
                finally { Character.NinjaEffects.Form(p.Player.Creature); }
            }
            else if (p.Position == 1 && state.Played.Count != 0)
                await Continue(context, p.Player, state);
        }
        finally
        {
            if (p.Position == 1) state.Stop();
        }
    }

    // One loop owns the entire chain. A follow-up runs through the normal play wrapper, but never
    // starts another loop. Each individual play can add new links and change the energy available.
    private static async Task Continue(PlayerChoiceContext context, Player owner, Session state)
    {
        while (Active(owner) && state.Played.Count != 0 && !Sealed(owner))
        {
            var options = state.Links.Where(InZone).ToArray();
            var costs = options.Select(c => c.EnergyCost).ToArray();
            CardModel? next;
            Creature? target = null;
            ResourceInfo resources;
            try
            {
                foreach (var cost in costs) Discounts.Add(cost, Discount);
                if (!options.Any(c => CanFollow(owner, c))) return;
                next = await Choose(context, owner, options, "next");
                if (next == null || !Active(owner) || state.Played.Count == 0) return;
                if (!CanFollow(owner, next)) continue;
                if (Targeted(next))
                {
                    target = await Target(context, owner, Targets(owner, next));
                    if (!Active(owner) || state.Played.Count == 0) return;
                    if (target == null || !Targets(owner, next).Contains(target)) continue;
                }
                if (!CanFollow(owner, next)) continue;
                var (energy, stars) = await next.SpendResources();
                resources = new ResourceInfo
                {
                    EnergySpent = energy, EnergyValue = energy, StarsSpent = stars, StarValue = stars
                };
            }
            finally
            {
                foreach (var cost in costs) Discounts.Remove(cost);
            }
            if (!Active(owner) || state.Played.Count == 0) return;
            state.Scheduled = next;
            try { await next.OnPlayWrapper(context, target, true, resources); }
            finally { state.Scheduled = null; }
        }
    }

    internal static (string First, string Second) Branch(string path) => path switch
    {
        "" => ("D01", "D02"),
        "1" => ("D03", "D04"),
        "2" => ("D04", "D05"),
        "11" => ("D06", "D07"),
        "12" or "21" => ("D07", "D08"),
        "22" => ("D08", "D09"),
        _ => throw new ArgumentOutOfRangeException(nameof(path))
    };

    private static CardModel Option(string key, Player player, bool upgraded, int button)
    {
        var option = Deck.Get(key).ToMutable();
        option.Owner = player;
        if (upgraded) { option.UpgradeInternal(true); option.FinalizeUpgradeInternal(); }
        Captions.Add(option, new Caption($"{button} · {option.Title}", ""));
        return option;
    }

    private static async Task ResolveFinisher(PlayerChoiceContext context, Player owner, bool upgraded)
    {
        string path = "";
        while (path.Length < 3 && Active(owner))
        {
            var (first, second) = Branch(path);
            var one = Option(first, owner, upgraded, 1);
            var two = Option(second, owner, upgraded, 2);
            var choices = new[] {one, two}.Where(c => c.CanPlay() &&
                (!Targeted(c) || Targets(owner, c).Any())).ToArray();
            var chosen = await Choose(context, owner, choices, "finish");
            if (chosen == null || !Active(owner)) break;
            Creature? target = null;
            if (Targeted(chosen))
            {
                target = await Target(context, owner, Targets(owner, chosen));
                if (!Active(owner)) return;
                if (target == null || !Targets(owner, chosen).Contains(target)) continue;
            }
            if (!chosen.CanPlay()) continue;
            path += chosen == one ? "1" : "2";
            var combat = owner.Creature.CombatState!;
            var attack = combat.CreateCard(Deck.Get(chosen == one ? first : second), owner);
            if (upgraded) { attack.UpgradeInternal(true); attack.FinalizeUpgradeInternal(); }
            await attack.OnPlayWrapper(context, target, true, new ResourceInfo
            {
                EnergySpent = 0, EnergyValue = 0, StarsSpent = 0, StarValue = 0
            });
        }
        if (Active(owner)) PlayerCmd.EndTurn(owner, false);
    }

    [HarmonyPatch(typeof(CardModel), nameof(CardModel.OnPlayWrapper))]
    private static class PlayPatch
    {
        private static void Prefix(CardModel __instance, bool isAutoPlay, out Play? __state) =>
            __state = Enter(__instance, isAutoPlay);
        private static void Postfix(PlayerChoiceContext choiceContext, Play? __state, ref Task __result)
        {
            if (__state != null) __result = Complete(__result, choiceContext, __state);
        }
    }

    // Return cards used from Exhaust to that pile. Derived attacks vanish without an exhaust trigger.
    [HarmonyPatch(typeof(Hook), nameof(Hook.ModifyCardPlayResultLocation))]
    private static class ResultPatch
    {
        private static void Postfix(CardModel card, ref CardLocation __result)
        {
            if (!Playing.TryGetValue(card, out var p)) return;
            if (Derived(card)) __result = new CardLocation(p.Player, PileType.None, CardPilePosition.Bottom);
            else if (p.Position > 1 && p.Origin == PileType.Exhaust)
                __result = new CardLocation(p.Player, PileType.Exhaust, CardPilePosition.Bottom);
        }
    }

    [HarmonyPatch(typeof(CardEnergyCost), nameof(CardEnergyCost.GetWithModifiers))]
    private static class CostPatch
    {
        private static void Postfix(CardEnergyCost __instance, CostModifiers modifiers, ref int __result)
        {
            if (__result > 0 && modifiers.HasFlag(CostModifiers.Global) && Discounts.TryGetValue(__instance, out _))
                __result--;
        }
    }

    [HarmonyPatch(typeof(CardModel), nameof(CardModel.ShouldGlowGold), MethodType.Getter)]
    private static class GlowPatch
    {
        private static void Postfix(CardModel __instance, ref bool __result)
        {
            if (Has(__instance)) __result = true;
        }
    }

    [HarmonyPatch(typeof(CardModel), nameof(CardModel.Title), MethodType.Getter)]
    private static class TitlePatch
    {
        private static void Postfix(CardModel __instance, ref string __result)
        {
            if (Captions.TryGetValue(__instance, out var caption)) __result = caption.Heading;
            else if (Has(__instance)) __result = "丝·" + __result;
        }
    }

    [HarmonyPatch(typeof(CardModel), nameof(CardModel.GetDescriptionForPile), new[] {typeof(PileType), typeof(Creature)})]
    private static class DescriptionPatch
    {
        private static void Postfix(CardModel __instance, ref string __result)
        {
            if (Captions.TryGetValue(__instance, out var title) && title.Body.Length > 0)
                __result = title.Body;
            else if (Has(__instance))
            {
                var card = __instance;
                var detail = "丝线";
                if (Discounts.TryGetValue(card.EnergyCost, out _))
                {
                    var affordable = CanFollow(card.Owner, card);
                    var cost = card.EnergyCost.GetWithModifiers(CostModifiers.All);
                    detail = $"{Zone(Origin(card))} · {(affordable ? $"续打 {cost} 费" : "暂不可用")}";
                }
                __result = $"[gold]{detail}[/gold]\n{__result}";
            }
        }
    }

    [HarmonyPatch(typeof(PotionModel), nameof(PotionModel.OnUseWrapper))]
    private static class PotionPatch
    {
        private static void Prefix(PotionModel __instance)
        {
            if (__instance.Owner is { } player) State(player)?.Stop();
        }
    }

    [HarmonyPatch(typeof(CombatManager), nameof(CombatManager.SetReadyToEndTurn))]
    private static class TurnPatch
    {
        private static void Prefix(Player player) => State(player)?.Stop();
    }

    [HarmonyPatch(typeof(CardCmd), nameof(CardCmd.AutoPlay))]
    private static class AutoPatch
    {
        private static bool Prefix(CardModel card, ref Task __result)
        {
            if (!card.IsMutable || card.Owner is not { } player || !Sealed(player)) return true;
            __result = Task.CompletedTask;
            return false;
        }
    }

    [HarmonyPatch]
    private static class HandPatch
    {
        private static System.Reflection.MethodBase TargetMethod() =>
            AccessTools.Method(typeof(CardModel), nameof(CardModel.CanPlay),
                new[] {typeof(UnplayableReason).MakeByRefType(), typeof(AbstractModel).MakeByRefType()});
        private static void Postfix(CardModel __instance, ref UnplayableReason reason, ref bool __result)
        {
            if (!__result || !__instance.IsMutable || Derived(__instance) ||
                __instance.Owner is not { } owner || !Sealed(owner)) return;
            reason |= UnplayableReason.BlockedByCardLogic;
            __result = false;
        }
    }
}
