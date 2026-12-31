using System;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using Minato.MinatoCode;
using Minato.MinatoCode.Cards;
using Hero = Minato.MinatoCode.Character.Minato;

public partial class Verify
{
    static void SilkChecks()
    {
        var player = (Player)typeof(Player).GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic)
            .Single().Invoke(new object[] { ModelDb.Character<Hero>(), 0UL, 70, 70, 3, 99, 3, 0, null, null, null, null, null, null, null });
        player.ResetCombatState();
        var combat = new CombatState(null, null, null, null, null, null);
        combat.AddPlayer(player);
        var pc = player.PlayerCombatState;
        var power = combat.CreateCard<TechniqueR19>(player);
        var copy = combat.CreateCard<TechniqueR19>(player);
        pc.DrawPile.AddInternal(power, -1, true);
        pc.DrawPile.AddInternal(copy, -1, true);

        foreach (string method in new[] { "_Ready", "OnCardReassigned", "_ExitTree" })
            Check(Harmony.GetPatchInfo(AccessTools.DeclaredMethod(typeof(NGridCardHolder), method))
                ?.Owners.Contains("test.minato.release") == true, "Missing grid patch " + method);
        var watcherType = typeof(Weave).Assembly.GetType("Minato.MinatoCode.ThreadBadge+Watch", true);
        bool visible = false;
        int updates = 0;
        int textRefreshes = 0;
        var watcher = Activator.CreateInstance(watcherType, new Action<bool, bool>((v, refresh) =>
        {
            visible = v;
            updates++;
            if (refresh) textRefreshes++;
        }));
        void Bind(CardModel? c) => watcherType.GetMethod("Bind").Invoke(watcher, new object[] { c });
        Bind(power);
        Check(!visible && Weave.Add(power) && visible, "open grid updates when power gets a link");
        Check(power.Title.StartsWith("丝·") && !copy.Title.StartsWith("丝·"), "only physical copy is marked");
        Bind(copy);
        Check(!visible, "scroll to unlinked duplicate");
        int before = updates;
        power.InvokeKeywordsChanged();
        Check(updates == before, "cell detached from old card");
        Bind(power);
        Check(visible, "reopening draw pile reflects existing link");
        pc.DrawPile.RemoveInternal(power, true);
        pc.DiscardPile.AddInternal(power, -1, true);
        Bind(power);
        Check(visible && Weave.Origin(power) == PileType.Discard, "badge follows card into discard");
        var discounts = (ConditionalWeakTable<CardEnergyCost, object>)AccessTools.Field(typeof(Weave), "Discounts").GetValue(null);
        pc.Energy = 2;
        Check(!power.CanPlay(), "three energy power before discount");
        discounts.Add(power.EnergyCost, new object());
        Check(power.CanPlay() && power.EnergyCost.GetAmountToSpend() == 2, "power continuation costs one less");
        discounts.Remove(power.EnergyCost);
        var hand = combat.CreateCard<TechniqueU11>(player);
        var exhaust = combat.CreateCard<TechniqueR25>(player);
        pc.Hand.AddInternal(hand, -1, true);
        pc.ExhaustPile.AddInternal(exhaust, -1, true);
        Check(Weave.Add(hand) && Weave.Add(exhaust), "hand and exhaust powers link");
        AccessTools.Method(typeof(Weave), "Enter").Invoke(null, new object[] { hand, false });
        Check(Weave.Position(hand) == 1, "power can start chain");
        var state = AccessTools.Method(typeof(Weave), "State").Invoke(null, new object[] { player, false });
        state.GetType().GetMethod("Stop").Invoke(state, null);
        Check(!visible && !Weave.Has(exhaust) && !Weave.Has(power), "break hides badge in an open pile");
        Check(textRefreshes == 2, "only attach and break refresh grid text");
        Bind(null);
        Check(Weave.Add(power) && !visible, "closed grid stays detached");
        Console.WriteLine("PASS power links, discount, badge refresh, scrolling, duplicate identity and release.");
    }
}
