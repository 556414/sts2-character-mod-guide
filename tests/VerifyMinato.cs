using MegaCrit.Sts2.Core.Localization;
using System.Collections.Generic;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Hooks;
using System;
using System.Linq;
using System.Reflection;
using System.IO;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Combat;
using Minato.MinatoCode;
using Minato.MinatoCode.Cards;
using Minato.MinatoCode.Character;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using Hero=Minato.MinatoCode.Character.Minato;

public partial class Verify {
 public static int Main(string[] args) {
    AssemblyLoadContext.Default.Resolving += (ctx,n)=>{
       string file=n.Name=="Minato"?args[2]:n.Name=="BaseLib"?args[1]:Path.Combine(args[0],n.Name+".dll");
       return File.Exists(file)?ctx.LoadFromAssemblyPath(file):null;
    };
    try { Test(); return 0; } catch(Exception e){ Console.WriteLine(e);return 1; }
 }
 static void Require(bool ok,string msg) { if(!ok)throw new Exception("FAIL "+msg); }
 [MethodImpl(MethodImplOptions.NoInlining)]
 static void Test() {
    var h=new Harmony("test.minato.release");
    var ass=typeof(Hero).Assembly;
    var baseAss=typeof(BaseLib.Abstracts.CustomCardModel).Assembly;
    h.CreateClassProcessor(baseAss.GetType("BaseLib.Patches.Content.PrefixIdPatch")).Patch();
    h.PatchAll(ass);
    var types=ass.GetTypes().Where(t=>typeof(AbstractModel).IsAssignableFrom(t)&&!t.IsAbstract).ToList();
    Console.WriteLine($"Loaded {ass.GetName()} · {types.Count} concrete models · {h.GetPatchedMethods().Count()} patch targets incl. BaseLib");
    ModelDb.Inject(typeof(ColorlessCardPool));
    foreach(var t in types) {try{ModelDb.Inject(t);}catch(Exception){Console.WriteLine(t);throw;}}
    var hero=ModelDb.Character<Hero>();
    Console.WriteLine("Character: "+hero.Id+" starter: "+string.Join(",",hero.StartingDeck.Select(c=>c.Id.Entry))+" relic "+hero.StartingRelics.Single().Id);
    var relicPool = hero.RelicPool.AllRelics.ToArray();
    Console.WriteLine("Relic registration " + string.Join(", ",relicPool.Select(r => r.Id.Entry+" "+r.Rarity)));
    Require(relicPool.Length == 5 && relicPool.Contains(hero.StartingRelics.Single()), "five exclusive relics");
    Require(relicPool.Select(r => r.PackedIconPath).Distinct().Count() == 5, "five distinct relic sprites");
    var pool=hero.CardPool.AllCards.OfType<MinatoCard>().ToArray();
    Console.WriteLine("Pool: "+pool.Length);
    Require(hero.Id.Entry=="MINATO-MINATO","character ID");
    Require(pool.Length==97,"pool registration");Require(hero.StartingDeck.Count()==10,"deck");
    var cardTypes=types.Where(t=>t.IsAssignableTo(typeof(MinatoCard))).ToList();
    Require(cardTypes.Count==106,"card count");
    foreach(var t in cardTypes) {
        var key=t.Name.Substring("Technique".Length);var card=Deck.Get(key);
        Require(card.GetType()==t && card.Id.Entry=="MINATO-TECHNIQUE_"+key,"id "+key);
        if(key.StartsWith("D"))Require(!card.CanBeGeneratedInCombat&&!card.CanBeGeneratedByModifiers&&card.Pool.IsColorless&&!pool.Contains(card),"exclusive "+key);
        else Require(pool.Contains(card),"in pool "+key);
        var mutable=card.ToMutable();
        var before=mutable.EnergyCost.Canonical;
        mutable.UpgradeInternal(true);mutable.FinalizeUpgradeInternal();
        Require(mutable.IsUpgraded&&!card.IsUpgraded,"upgrade "+key);
        if(key=="R19")Require(before==3 && mutable.EnergyCost.GetResolved()==2,"sage cost");
        if(key=="R13"){
            Require(before==1 && mutable.EnergyCost.GetResolved()==1,"R13 must cost 1 before and after upgrade");
            Require(card.Keywords.Contains(CardKeyword.Exhaust) && mutable.Keywords.Contains(CardKeyword.Exhaust),"R13 exhaust");
            Console.WriteLine("PASS R13 cost 1 before and after upgrade, Exhaust retained");
        }
    }
    Console.WriteLine("PASS all 106 identities and upgrades, 97 exclusive hero models, 9 colorless tokens");
    Console.WriteLine(NinjaProbe.Probe());
    TestCards();Console.WriteLine("PASS cross-pile continuation costs and cut-off on final assembly");
    TestTexts(cardTypes);
    FeedbackChecks();
    ConductionChecks();
    SilkChecks();
    GoldenChecks();
 }
 static void Check(bool ok,string message)=>Require(ok,message);
 static void TestCards(){

    var player=(Player)typeof(Player).GetConstructors(BindingFlags.Instance|BindingFlags.NonPublic).Single().Invoke(new object[]{ModelDb.Character<Hero>(),0UL,70,70,3,99,3,0,null,null,null,null,null,null,null});
    player.ResetCombatState();
    var pc=player.PlayerCombatState;
    pc.Energy=3;
    var combat=new CombatState(null,null,null,null,null,null);
    combat.AddPlayer(player);
    var hand=combat.CreateCard<TechniqueS01>(player);
    var draw=combat.CreateCard<TechniqueS02>(player);
    var discard=combat.CreateCard<TechniqueC12>(player);
    var exhaust=combat.CreateCard<TechniqueS01>(player);
    var x=combat.CreateCard<TechniqueR10>(player);
    pc.Hand.AddInternal(hand,-1,true);
    pc.DrawPile.AddInternal(draw,-1,true);
    pc.DiscardPile.AddInternal(discard,-1,true);
    pc.ExhaustPile.AddInternal(exhaust,-1,true);
    pc.Hand.AddInternal(x,-1,true);
    var tile=ModelDb.Card<TechniqueS01>().ToMutable();tile.Owner=player;
    Check(tile.Pile==null && tile.CanPlay(),"Unregistered selection tile is playable");
    Check(!Weave.Eligible(x),"X-cost excluded");
    foreach (var c in new CardModel[]{hand,draw,discard,exhaust}){
      Check(c.CanPlay(),c.Pile.Type+" CanPlay");
      Check(Weave.Add(c) && Weave.Has(c) && !Weave.Add(c),c.Pile.Type+" attaches once");
    }
    Check(Weave.Remaining(player)==4,"all four zones counted");
    var weave=typeof(Weave);
    var discount=(ConditionalWeakTable<CardEnergyCost,object>)weave.GetField("Discounts", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
    discount.Add(draw.EnergyCost,new object());
    discount.Add(discard.EnergyCost,new object());
    pc.Energy=0;
    Check(Weave.Has(draw) && draw.CanPlay() && draw.EnergyCost.GetAmountToSpend()==0,"1 becomes 0 when no energy");
    Check(!discard.CanPlay() && discard.EnergyCost.GetAmountToSpend()==1,"2 becomes 1 and needs energy");
    pc.Energy=1;
    Check(discard.CanPlay(),"discounted strike permitted");
    var spent=discard.SpendResources().GetAwaiter().GetResult();
    Check(spent.Item1==1 && pc.Energy==0, "spend exact discounted cost");
    discount.Remove(draw.EnergyCost); discount.Remove(discard.EnergyCost);
    Check(!draw.CanPlay() && draw.EnergyCost.GetAmountToSpend()==1 && discard.EnergyCost.GetAmountToSpend()==2,"discount removed cleanly");
    var state=weave.GetMethod("State",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{player,false});
    var enter=weave.GetMethod("Enter",BindingFlags.NonPublic|BindingFlags.Static);
    enter.Invoke(null,new object[]{hand,false});
    Check(Weave.Origin(hand)==PileType.Hand && Weave.Position(hand)==1 && Weave.Remaining(player)==3,"starting card consumes exactly one link");
    state.GetType().GetField("Scheduled").SetValue(state,exhaust);
    enter.Invoke(null,new object[]{exhaust,true});
    Check(Weave.Origin(exhaust)==PileType.Exhaust && Weave.Position(exhaust)==2 && Weave.Remaining(player)==2,"choose exhaust first, consume one more link");
    var result=Hook.ModifyCardPlayResultLocation(combat,exhaust,true,default,new CardLocation(player,PileType.Discard,CardPilePosition.Bottom),out _);
    Check(result.pileType==PileType.Exhaust, "exhausted follow-up returns to exhaust");
    state.GetType().GetMethod("Stop").Invoke(state,null);
    Check(!Weave.Has(draw)&&!Weave.Has(discard)&&Weave.Remaining(player)==0,"break releases other cards");
    Check(Weave.Add(draw),"restart link");
    pc.IncrementTurnNumber();
    Check(Weave.Remaining(player)==1,"dormant links persist");
    pc.Energy=3;
    state.GetType().GetField("FinishTurn").SetValue(state,pc.TurnNumber);
    Check(!hand.CanPlay(),"Finisher locks normal hand cards");
    pc.IncrementTurnNumber();
    Check(hand.CanPlay(),"next turn restores normal card play");
 }
 static void TestTexts(System.Collections.Generic.List<Type> types){
    var l = (LocManager)RuntimeHelpers.GetUninitializedObject(typeof(LocManager));
    const BindingFlags priv=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Static;
    typeof(LocManager).GetProperty("Instance",priv).SetValue(null,l);
    typeof(LocManager).GetProperty("CultureInfo",priv).SetValue(l,System.Globalization.CultureInfo.InvariantCulture);
    typeof(LocManager).GetProperty("Language",priv).SetValue(l,"zhs");
    var tables=new Dictionary<string,LocTable>();
    foreach(var path in Directory.GetFiles("Minato/Minato/localization/zhs","*.json")){
       var key=Path.GetFileNameWithoutExtension(path);
       tables.Add(key,new LocTable(key,System.Text.Json.JsonSerializer.Deserialize<Dictionary<string,string>>(File.ReadAllText(path))));
    }
    typeof(LocManager).GetField("_tables",priv).SetValue(l,tables);
    typeof(LocManager).GetField("_engTables",priv).SetValue(l,tables);
    typeof(LocManager).GetMethod("LoadLocFormatters",priv).Invoke(l,null);
    foreach(var t in types){
       var key=t.Name.Substring("Technique".Length); var card=Deck.Get(key);
       var mutable=card.ToMutable();
       foreach(bool upgraded in new[]{false,true}){
           if(upgraded){mutable.UpgradeInternal(true);mutable.FinalizeUpgradeInternal();}
           var loc=mutable.Description;
           typeof(MinatoCard).GetMethod("AddExtraArgsToDescription",priv).Invoke(mutable,new object[]{loc});
           string s=loc.GetFormattedText();
           Require(!string.IsNullOrWhiteSpace(s)&& !s.Contains("{Technique}") && !s.Contains("MISSING"),"description "+key);
           if(key=="S06"||key=="U36") Console.WriteLine(key+" "+mutable.Title+" "+s);
       }
    }
    Console.WriteLine("PASS 212 unupgraded/upgraded Chinese texts via actual game LocManager.");
 }
}
