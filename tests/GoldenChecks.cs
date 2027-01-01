using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using Minato.MinatoCode;
using Minato.MinatoCode.Cards;
using Minato.MinatoCode.Powers;
using Minato.MinatoCode.Relics;
using Hero = Minato.MinatoCode.Character.Minato;

public partial class Verify
{
    private static decimal refund, partnerDraw;
    private static Player partnerPlayer;
    private static bool telegraph;
    private static readonly List<Creature> chosenTargets = new();

    private static bool SimulateApply(PowerModel __1, Creature __2, decimal __3, Creature __4, ref Task __result)
    {
        AccessTools.Field(typeof(PowerModel), "_amount").SetValue(__1, (int)__3);
        AccessTools.Field(typeof(PowerModel), "_owner").SetValue(__1, __2);
        __1.Applier = __4;
        ((List<PowerModel>)__2.Powers).Add(__1);
        __result = Task.CompletedTask;
        return false;
    }

    private static bool SimulateRemove(PowerModel __0, ref Task __result)
    {
        ((List<PowerModel>)__0.Owner.Powers).Remove(__0);
        __result = Task.CompletedTask;
        return false;
    }

    private static bool Gain(decimal __0, ref Task __result)
    {
        refund += __0;
        __result = Task.CompletedTask;
        return false;
    }

    private static bool PartnerDraw(decimal __1, Player __2, ref Task __result)
    {
        partnerDraw += __1;
        partnerPlayer = __2;
        __result = Task.CompletedTask;
        return false;
    }

    private static bool RecordMove(CardModel __0, PileType __1, ref Task<CardPileAddResult> __result)
    {
        __0.Pile.RemoveInternal(__0, true);
        CardPile.Get(__1, __0.Owner).AddInternal(__0, -1, true);
        __result = Task.FromResult(default(CardPileAddResult));
        return false;
    }

    private static bool ThreatForTest(ref bool __result)
    {
        __result = telegraph;
        return false;
    }

    private static void GoldenChecks()
    {
        var hooks = new Harmony("test.minato.gold");
        void Stub(MethodInfo method, string name) =>
            hooks.Patch(method, prefix: new HarmonyMethod(typeof(Verify), name));
        try
        {
            ModelDb.Inject(typeof(WeakPower));
            ModelDb.Inject(typeof(VulnerablePower));
            Stub(AccessTools.Method(typeof(AttackCommand), "Execute"), nameof(CaptureAttack));
            Stub(AccessTools.Method(typeof(CardPileCmd), "Draw",
                new[] {typeof(PlayerChoiceContext), typeof(decimal), typeof(Player), typeof(bool)}), nameof(CaptureDraw));
            Stub(AccessTools.Method(typeof(CreatureCmd), "GainBlock",
                new[] {typeof(Creature), typeof(decimal), typeof(ValueProp), typeof(CardPlay), typeof(bool)}), nameof(CaptureGuard));
            Stub(AccessTools.Method(typeof(CardSelectCmd), "FromSimpleGrid"), nameof(PickLast));
            Stub(AccessTools.PropertyGetter(typeof(CombatManager), "IsOverOrEnding"), nameof(InCombat));
            Stub(typeof(PowerCmd).GetMethods().Single(m => m.Name == "Apply" && !m.IsGenericMethod), nameof(SimulateApply));
            Stub(AccessTools.Method(typeof(PowerCmd), "Remove", new[] {typeof(PowerModel)}), nameof(SimulateRemove));
            Stub(AccessTools.Method(typeof(PlayerCmd), "GainEnergy"),nameof(Gain));
            Stub(AccessTools.Method(typeof(MinatoCard), "Threat"),nameof(ThreatForTest));
            Stub(AccessTools.Method(typeof(CardPileCmd), "DrawWithoutBlockingOnOtherPlayers"),nameof(PartnerDraw));
            Stub(AccessTools.Method(typeof(CardPileCmd), "Add", new[] { typeof(CardModel), typeof(PileType),
                typeof(CardPilePosition), typeof(AbstractModel), typeof(bool) }),nameof(RecordMove));

            var ctx = new ThrowingPlayerChoiceContext();
            var combat = new CombatState(null,null,null,null,null,null);
            var history = CombatManager.Instance.History;
            var entries = (List<CombatHistoryEntry>)AccessTools.Field(typeof(CombatHistory),"_entries").GetValue(history);
            Player Participant(ulong id)
            {
                var player = (Player)typeof(Player).GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic).Single()
                    .Invoke(new object[] {ModelDb.Character<Hero>(),id,70,70,3,99,3,0,null,null,null,null,null,null,null});
                player.ResetCombatState();
                combat.AddPlayer(player);
                var run = (RunState)RuntimeHelpers.GetUninitializedObject(typeof(RunState));
                AccessTools.Field(typeof(RunState), "<Rng>k__BackingField").SetValue(run,new RunRngSet("minato-gold"));
                AccessTools.Field(typeof(Player), "_runState").SetValue(player, run);
                return player;
            }
            Player me = Participant(0), ally = Participant(1);
            var self = me.Creature;
            var pc = me.PlayerCombatState;
            Creature Foe()
            {
                var c = new Creature(me,70,70){CombatState=combat};
                AccessTools.Field(typeof(Creature),"<Side>k__BackingField").SetValue(c,CombatSide.Enemy);
                ((List<Creature>)combat.Enemies).Add(c);
                return c;
            }
            Creature a = Foe(), b = Foe(), c = Foe();
            void Reset()
            {
                foreach (var target in new[] { self,a,b,c }) ((List<PowerModel>)target.Powers).Clear();
                entries.Clear();
                duringHit = null;
                telegraph = skipRetreat = false;
            }
            void Run(Task task) => task.GetAwaiter().GetResult();
            MinatoCard Create(string id, bool plus = false, PileType zone = PileType.Play)
            {
                var card = (MinatoCard)combat.CreateCard(Deck.Get(id),me);
                if (plus) { card.UpgradeInternal(true); card.FinalizeUpgradeInternal(); }
                CardPile.Get(zone,me).AddInternal(card,-1,true);
                return card;
            }
            CardPlay Play(MinatoCard card, Creature target, int index=0) =>
                new() {Card=card, Player=card.Owner, Target=target, ResultPile=PileType.Discard, Resources=default,
                    IsAutoPlay=false, PlayIndex=index, PlayCount=2};
            void Use(MinatoCard card, Creature target, int index=0)
            {
                playingFeedbackCard=card;
                feedbackDamage = drawCount = feedbackBlock = hitCount = blockCalls = 0;
                partnerDraw=refund=0;
                partnerPlayer=null;
                chosenTargets.Clear();
                var method=AccessTools.Method(typeof(MinatoCard),"OnPlay");
                Run((Task)method.Invoke(card, new object[]{ctx,Play(card,target,index)}));
            }
            var setup=Create("S01");
            void Mark(Creature target) => Run(Ninja.Mark(ctx,setup,target));
            void StartLink(MinatoCard card, bool first, params PileType[] origins)
            {
                Check(Weave.Add(card),"link "+card.Key);
                var state=AccessTools.Method(typeof(Weave),"State").Invoke(null,new object[]{me,false});
                if (!first) AccessTools.Field(state.GetType(),"Scheduled").SetValue(state,card);
                var set=(HashSet<PileType>)AccessTools.Field(state.GetType(),"ChainOrigins").GetValue(state);
                set.UnionWith(origins);
                AccessTools.Method(typeof(Weave),"Enter").Invoke(null,new object[]{card,!first});
            }
            T Give<T>() where T:MinatoRelic
            {
                var relic=(T)ModelDb.Relic<T>().ToMutable();
                relic.Owner=me;
                ((List<RelicModel>)me.Relics).Add(relic);
                Run(relic.BeforeCombatStart());
                return relic;
            }

            TestSpecials();
            TestKeepsakes();

            void TestSpecials()
            {
                Reset();
                var attack=Create("C06",zone:PileType.Discard);
                var defense=Create("S02",zone:PileType.Discard);
                Use(Create("R04"),a);
                Check(Ninja.Marked(me,a) && attack.Pile.Type==PileType.Discard && feedbackDamage==8,"R04 fresh mark");
                Use(Create("R04",true),a);
                Check(!Ninja.Marked(me,a) && attack.Pile.Type==PileType.Hand && defense.Pile.Type==PileType.Discard
                    && feedbackDamage==11,"R04 consumes and retrieves only an attack");
                Reset();
                Mark(a);
                Use(Create("R06",true),null);
                Check(feedbackDamage==13 && isSweep && a.GetPower<WeakPower>()?.Amount==2
                    && Ninja.Marked(me,b) && Ninja.Marked(me,c) && !b.HasPower<WeakPower>(),"R06 initial mark snapshot");
                foreach(bool accept in new[]{false,true})
                {
                    Reset();
                    var orb=Create("R07",accept);
                    var counted=new List<bool>();
                    duringHit=()=>{counted.Add(orb.Orb);Mark(a);};
                    skipRetreat=!accept;
                    Use(orb,a);
                    Check(hitCount==4 && feedbackDamage==(accept?21:17) && counted.SequenceEqual(new[]{false,true})
                        && !orb.Orb && Ninja.Marked(me,a)!=accept && Ninja.HasClone(me)==accept,"R07 summon or keep");
                }
                duringHit=null;
                Mark(b);
                Use(Create("R07"),b);
                Check(Ninja.Marked(me,b) && Ninja.HasClone(me),"R07 older mark is safe");
                Reset();
                Mark(a);Mark(b);
                duringHit=()=>{Check(!Ninja.Marked(me,a) && !Ninja.Marked(me,b),"R09 spends before blast");Mark(c);};
                Use(Create("R09"),null);
                Check(feedbackBlock==10 && feedbackDamage==12 && Ninja.Marked(me,c)
                    && a.GetPower<VulnerablePower>()?.Amount==2 && c.GetPower<VulnerablePower>()?.Amount==2,"R09 new mark and defence");
                Reset();
                Mark(a);
                var chain=Create("R10");
                chain.EnergyCost.CapturedXValue=4;
                Use(chain,null);
                Check(chosenTargets.Count==4 && chosenTargets.Take(3).Distinct().Count()==3 && chosenTargets[2]==a &&
                    feedbackDamage==28 && feedbackBlock==12,"R10 fresh before repeat and unmarked first");
                var zero=Create("R10",true);
                zero.EnergyCost.CapturedXValue=0;
                Use(zero,null);
                Check(hitCount==1 && feedbackBlock==4 && feedbackDamage==7,"R10+ X=0");
                Reset();
                var counter=Create("R11");
                Use(counter,a);
                Check(feedbackBlock==0 && refund==0 && feedbackDamage==8,"R11 nonthreat");
                telegraph=true;
                Use(counter,a);
                Check(feedbackBlock==10 && refund==1,"R11 opener");
                Use(counter,a,1);
                Check(feedbackBlock==0 && refund==0,"R11 replay");
                entries.Add(new CardPlayStartedEntry(Play(setup,b),combat.RoundNumber,combat.CurrentSide,history,combat.Players));
                Use(counter,a);
                Check(feedbackBlock==0 && refund==0,"R11 not first");
                Reset();
                Use(Create("R27"),a);
                Check(drawCount==0 && feedbackDamage==6,"R27 without mark");
                Mark(a);
                Use(Create("R27",true),a);
                Check(drawCount==1 && feedbackDamage==8,"R27 marked");
                Reset();
                var joint=Create("M04",true);
                var allyAttack=combat.CreateCard<TechniqueS01>(ally);
                entries.Add(new DamageReceivedEntry(new DamageResult(a,ValueProp.Move){UnblockedDamage=2},a,ally.Creature,
                    allyAttack,combat.RoundNumber,combat.CurrentSide,history,combat.Players));
                Use(joint,b);
                Check(hitCount==1 && feedbackDamage==16 && partnerDraw==0 && drawCount==0,"M04 wrong target");
                Use(joint,a);
                Check(hitCount==2 && feedbackDamage==32 && drawCount==1 && partnerDraw==1 && partnerPlayer==ally,"M04 partner on same victim");
                Reset();
                var attribution = AccessTools.Method(typeof(FlyingKunai), "IsOwnerKill");
                bool Mine(Creature victim, CardModel source = null, bool prevented = false) =>
                    (bool)attribution.Invoke(null, new object[]{me,victim,source,prevented});
                void Damage(Creature victim, Creature by, bool lethal) =>
                    entries.Add(new DamageReceivedEntry(
                        new DamageResult(victim,ValueProp.Move){UnblockedDamage=9,WasTargetKilled=lethal},
                        victim,by,null,combat.RoundNumber,combat.CurrentSide,history,combat.Players));
                Check(!Mine(a,joint) && !Mine(self,joint),"living or friendly kill");
                var hp = AccessTools.Field(typeof(Creature), "_currentHp");
                hp.SetValue(a,0);
                Check(Mine(a,joint) && !Mine(a,joint,true) && !Mine(a,allyAttack),"last hit owner or revive");
                Check(!Mine(a),"unattributed removal");
                Damage(a,self,false);
                Damage(b,self,true);
                Check(!Mine(a),"wrong last target");
                Damage(a,ally.Creature,true);
                Check(!Mine(a),"ally finished");
                Damage(a,self,true);
                Check(Mine(a) && !Mine(a,null,true),"lethal power / removal prevention");
                hp.SetValue(a,70);
                Check(!Mine(a),"revive");
                Reset();
                Console.WriteLine("PASS finishing voice attribution, power kills, teammates and revivals");
                var discard=Create("S02",zone:PileType.Discard);
                var exhaust=Create("S01",zone:PileType.Exhaust);
                var relay=Create("R08",zone:PileType.Hand);
                Use(relay,a);
                Check(drawCount==1 && feedbackDamage==12 && !Weave.Has(exhaust),"R08 ordinary");
                var start=Create("S02",zone:PileType.Hand);
                StartLink(start,true);
                StartLink(relay,false,PileType.Hand,PileType.Draw);
                Use(relay,a);
                Check(Weave.Has(discard) && Weave.Has(exhaust),"R08 two distinct prior piles");
                Console.WriteLine("PASS R04 R06 R07 R08 R09 R10 R11 R27 M04 decisions, replays, X, partner and target checks.");
            }

            void TestKeepsakes()
            {
                Reset();
                var seal=Give<FormulaStamp>();
                feedbackBlock=0;
                Mark(a);Mark(b);
                Run(Ninja.Unmark(ctx,setup,a));
                Run(Ninja.Unmark(ctx,setup,b));
                Check(feedbackBlock==4,"stamp once per turn");
                Run(seal.BeforeSideTurnStart(ctx,CombatSide.Player,new[]{ally.Creature},combat));
                Mark(b);Run(Ninja.Unmark(ctx,setup,b));
                Check(feedbackBlock==4,"ally turn cannot refresh stamp");
                Run(seal.BeforeSideTurnStart(ctx,CombatSide.Player,new[]{self},combat));
                Mark(b);Run(Ninja.Unmark(ctx,setup,b));
                Check(feedbackBlock==8,"stamp refreshed on personal turn");
                var knot=Give<CrimsonKnot>();
                var relay=(MinatoCard)playingFeedbackCard;
                drawCount=0;
                Run(knot.AfterCardPlayed(ctx,Play(setup,a)));
                Run(knot.AfterCardPlayed(ctx,Play(relay,a,1)));
                Check(drawCount==0,"knot excludes non-links and replays");
                Run(knot.AfterCardPlayed(ctx,Play(relay,a)));
                Run(knot.AfterCardPlayed(ctx,Play(relay,a)));
                Check(drawCount==1,"knot once per turn");
                Run(knot.BeforeSideTurnStart(ctx,CombatSide.Player,new[]{self},combat));
                Run(knot.AfterCardPlayed(ctx,Play(relay,a)));
                Check(drawCount==2,"knot refresh");
                var ball=Give<WaterBalloon>();
                refund=0;
                Run(ball.AfterCardPlayed(ctx,Play(Create("R07"),a)));
                Run(ball.AfterCardPlayed(ctx,Play(Create("S06"),a,1)));
                Run(ball.AfterCardPlayed(ctx,Play(setup,a)));
                Check(ball.DisplayAmount==1 && refund==0,"water balloon counts a multi-hit card once");
                Run(ball.AfterCardPlayed(ctx,Play(Create("U14"),a)));
                Check(ball.DisplayAmount==0 && refund==1,"second orb refunds energy");
                Run(ball.AfterCardPlayed(ctx,Play(Create("S06"),a)));
                Run(ball.AfterCombatEnd(null));
                Check(ball.DisplayAmount==0,"water balloon combat reset");
                var band=Give<EchoHeadband>();
                Run(band.AfterPlayerTurnStart(ctx,ally));
                Run(band.AfterPlayerTurnStart(ctx,me));
                Check(!Ninja.HasClone(me),"no early clone");
                Run(band.AfterPlayerTurnStart(ctx,me));
                Check(Ninja.HasClone(me) && combat.Enemies.All(e=>e.HasPower<Pincer>()),"headband summons and applies pincer");
                feedbackBlock=0;
                Run(band.AfterPlayerTurnStart(ctx,me));
                Check(feedbackBlock==0,"third turn no action");
                Run(band.BeforeCombatStart());
                Run(band.AfterPlayerTurnStart(ctx,me));Run(band.AfterPlayerTurnStart(ctx,me));
                Check(feedbackBlock==8 && self.GetPowerInstances<ShadowDouble>().Count()==1,"existing clone converts to block");
                Console.WriteLine("PASS four exclusive relics, owner isolation, replays, per-turn and combat reset, clone alternative.");
            }
        }
        finally
        {
            duringHit=null;
            hooks.UnpatchAll(hooks.Id);
        }
    }
}
