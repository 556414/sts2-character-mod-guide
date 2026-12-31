using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using Minato.MinatoCode.Powers;
using Hero = Minato.MinatoCode.Character.Minato;

public partial class Verify
{
    private static readonly List<(Creature target, decimal damage)> Reflections = new();
    private static int expired;

    private static bool RecordReflection(IEnumerable<Creature> __1, decimal __2, ValueProp __3,
        ref Task<IEnumerable<DamageResult>> __result)
    {
        Check(__3 == ValueProp.Unpowered, "C12 reflection must not be an attack");
        Reflections.AddRange(__1.Select(target => (target, __2)));
        __result = Task.FromResult(Enumerable.Empty<DamageResult>());
        return false;
    }

    private static bool RecordExpiry(PowerModel __0, ref Task __result)
    {
        if (__0 is not Conduction) return true;
        expired++;
        __result = Task.CompletedTask;
        return false;
    }

    static void ConductionChecks()
    {
        var h = new Harmony("test.minato.conduction");
        try
        {
            h.Patch(AccessTools.Method(typeof(PowerCmd), "Remove", new[] { typeof(PowerModel) }),
                prefix: new HarmonyMethod(typeof(Verify), nameof(RecordExpiry)));
            h.Patch(AccessTools.Method(typeof(CreatureCmd), "Damage", new[] { typeof(PlayerChoiceContext),
                typeof(IEnumerable<Creature>), typeof(decimal), typeof(ValueProp), typeof(Creature) }),
                prefix: new HarmonyMethod(typeof(Verify), nameof(RecordReflection)));

            var player = (Player)typeof(Player).GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic)
                .Single().Invoke(new object[] { ModelDb.Character<Hero>(), 0UL, 70, 70, 3, 99, 3, 0, null, null, null, null, null, null, null });
            player.ResetCombatState();
            var combat = new CombatState(null, null, null, null, null, null);
            combat.AddPlayer(player);
            var owner = player.Creature;
            Creature Enemy(Creature? markedBy)
            {
                var enemy = new Creature(player, 70, 70) { CombatState = combat };
                AccessTools.Field(typeof(Creature), "<Side>k__BackingField").SetValue(enemy, CombatSide.Enemy);
                combat.AddCreature(enemy);
                if (markedBy != null)
                {
                    var mark = ModelDb.Power<FlightMark>().ToMutable(0);
                    mark.Applier = markedBy;
                    ((List<PowerModel>)enemy.Powers).Add(mark);
                }
                return enemy;
            }

            var first = Enemy(owner);
            var second = Enemy(owner);
            var attacker = Enemy(null);
            Enemy(attacker); // Another applier's mark.
            AccessTools.Field(typeof(Creature), "_currentHp").SetValue(Enemy(owner), 0);
            var ctx = new ThrowingPlayerChoiceContext();
            foreach (string scenario in new[] { "all blocked", "no attacks", "partial", "clone", "no marks" })
            {
                var power = (Conduction)ModelDb.Power<Conduction>().ToMutable(0);
                AccessTools.Field(typeof(PowerModel), "_owner").SetValue(power, owner);
                Check(power.StackType == PowerStackType.Single, "No duplicate C12 reflection");
                void Hit(int blocked, int excess = 0, int lost = 0, ValueProp props = ValueProp.Move,
                    Creature? dealer = null, Creature? victim = null)
                {
                    var target = victim ?? owner;
                    var result = new DamageResult(target, props) { BlockedDamage = blocked,
                        IntendedHpLoss = excess, UnblockedDamage = lost, WasFullyBlocked = lost == 0 && blocked > 0 };
                    power.AfterDamageReceived(ctx, target, result, props, dealer ?? attacker, null).GetAwaiter().GetResult();
                }
                void EndTurn() => power.AfterSideTurnEndLate(ctx, combat.CurrentSide, combat.Enemies).GetAwaiter().GetResult();
                Reflections.Clear();
                expired = 0;
                combat.CurrentSide = CombatSide.Player;
                Hit(0, 1, 1);
                EndTurn();
                Check(expired == 0, "C12 survives player turn end");
                combat.CurrentSide = CombatSide.Enemy;
                Hit(0, 3, 3, ValueProp.Unpowered);
                Hit(0, 2, 2, dealer: owner);
                Hit(0, 1, 1, victim: first);
                if (scenario != "no attacks")
                {
                    Hit(4);
                    if (scenario == "partial") Hit(1, 3, 3);
                    if (scenario == "clone") Hit(2, 1, 0);
                    Hit(6, dealer: second);
                }
                if (scenario == "no marks")
                {
                    ((List<PowerModel>)first.Powers).Clear();
                    ((List<PowerModel>)second.Powers).Clear();
                }
                Check(Reflections.Count == 0, "C12 must wait for all enemies");
                EndTurn();
                Check(expired == 1, "C12 expires once: " + scenario);
                Check(scenario == "all blocked"
                    ? Reflections.SequenceEqual(new[] { (first, 10m), (second, 10m) })
                    : Reflections.Count == 0, "C12 reflection: " + scenario);
            }
            Reflections.Clear();
            Console.WriteLine("PASS C12 full block, mixed hits, shadow, no attacks, expiry and personal marks.");
        }
        finally { h.UnpatchAll(h.Id); }
    }
}
