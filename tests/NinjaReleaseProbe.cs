using System;
using System.Linq;
using Minato.MinatoCode.Cards;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using Minato.MinatoCode.Powers;
using MegaCrit.Sts2.Core.Random;
public static class NinjaProbe {
    static T Blank<T>() => (T)RuntimeHelpers.GetUninitializedObject(typeof(T));
    static void Put(object obj, string name, object value) {
        for(Type? t=obj.GetType();t!=null;t=t.BaseType) {
            var f=t.GetField(name, BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public);
            if(f==null)continue; f.SetValue(obj,value);return;
        }
        throw new Exception(name);
    }
    static T Tag<T>(Creature owner, Creature applier, int amt=1) where T : PowerModel {
        var x=Blank<T>();Put(x,"<IsMutable>k__BackingField",true); Put(x,"_owner",owner);Put(x,"_applier",applier);Put(x,"_amount",amt);
        ((List<PowerModel>)owner.Powers).Add(x);return x;
    }
    static void Check(bool ok,string what){if(!ok)throw new Exception(what);}
    static int Counter(Player p, Creature c)=>(int)typeof(Ninja).GetMethod("Counter", BindingFlags.Static|BindingFlags.NonPublic)!.Invoke(null,new object[]{p,c})!;
    public static string Probe(){
      var p=Blank<Player>();
      var p2=Blank<Player>();
      var self=Blank<Creature>();var ally=Blank<Creature>();var foe=Blank<Creature>();
      foreach(var c in new[]{self,foe,ally}) {Put(c,"_powers",new List<PowerModel>());Put(c,"_currentHp",10);}
      Put(foe,"<Side>k__BackingField",CombatSide.Enemy);
      Put(p,"<Creature>k__BackingField",self);Put(self,"<Player>k__BackingField",p);
      Put(p2,"<Creature>k__BackingField",ally);Put(ally,"<Player>k__BackingField",p2);
      var state=Blank<RunState>();var rngs=new RunRngSet("MinatoNinjaTest");
      Put(state,"<Rng>k__BackingField",rngs);Put(p,"_runState",state);
      var counter=Tag<FlightCounter>(foe,self,2);var marked=Tag<FlightMark>(foe,ally);
      Check(Counter(p,foe)==2&&Counter(p2,foe)==0,"counter isolation");
      Check(!Ninja.Marked(p,foe)&&Ninja.Marked(p2,foe),"mark isolation");
      var pincer=Tag<Pincer>(foe,self);
      Check(pincer.ModifyDamageMultiplicativeLate(foe,10,ValueProp.Move,self,null,null)==1.5m,"pincer");
      Check(pincer.ModifyDamageMultiplicativeLate(self,10,ValueProp.Move,foe,null,null)==1m,"self pincer");
      var flank=Tag<FlankMark>(foe,self,6);
      Check(flank.ModifyDamageAdditive(foe,10,ValueProp.Move,ally,null,null)==6m,"ally damage");
      Check(flank.ModifyDamageAdditive(foe,10,ValueProp.Move,self,null,null)==0m,"not self damage");
      var save=Tag<NinjaR22>(self,self,12);
      Check(save.ModifyHpLostAfterOstyLate(self,10,ValueProp.Move,foe,null,DamagePreviewTiming.None)==0m,"lethal");
      Check(save.ModifyHpLostAfterOstyLate(self,9,ValueProp.Move,foe,null,DamagePreviewTiming.None)==9m,"nonlethal");
      Check(save.ModifyHpLostAfterOstyLate(self,10,ValueProp.Unpowered,foe,null,DamagePreviewTiming.None)==10m,"poison");
      var clone=Tag<ShadowDouble>(self,self);
      var tags = new HashSet<string>("S06 C13 U13 U14 U16 U36 R04 R07 R08 M04 A01 D04 D07 D08".Split(' '));
      int nCards=0;
      foreach(var type in typeof(MinatoCard).Assembly.GetTypes().Where(t=>t.IsSubclassOf(typeof(MinatoCard)) && !t.IsAbstract)){
        ++nCards;
        var card=(MinatoCard)RuntimeHelpers.GetUninitializedObject(type);
        var key=type.Name["Technique".Length..];
        Put(card,"<Key>k__BackingField",key);
        decimal Mult()=>clone.ModifyDamageMultiplicative(foe,12,ValueProp.Move,self,card,null);
        if(key=="R07"){Check(Mult()==1m, "first three hits of R07");Put(card,"_orbFinish",true);}
        var expected=tags.Contains(key)?2m:1m;
        Check(Mult()==expected,key+" orb boost");
        Check(clone.ModifyDamageMultiplicative(foe,12,ValueProp.Move,ally,card,null)==1,"not ally boost");
        Check(12*Mult()*pincer.ModifyDamageMultiplicativeLate(foe,12,ValueProp.Move,self,card,null)==(expected==2m?36m:18m),key+" pincer boost");
      }
      Check(nCards==106,"number of cards");
      var atk=Blank<AttackCommand>();Put(atk,"<Attacker>k__BackingField",foe);
      var rngField=typeof(Rng).GetField("_counter",BindingFlags.NonPublic|BindingFlags.Instance)!;
      int Count() => (int)rngField.GetValue(rngs.CombatTargets)!;
      int n=Count();int blocked=0;
      for(int i=0;i<100;i++){
        clone.BeforeAttack(atk).GetAwaiter().GetResult();
        decimal Hp(decimal dmg,DamagePreviewTiming mode=DamagePreviewTiming.None)=>clone.ModifyHpLostBeforeOstyLate(self,dmg,ValueProp.Move,foe,null,mode);
        void Arm() => clone.BeforeDamageReceived(null!,self,9,ValueProp.Move,foe,null).GetAwaiter().GetResult();
        Check(Hp(3)==3m,"vfx");
        Arm();
        Check(Hp(0)==0m&&Count()==n+i,"full block");
        clone.AfterDamageReceived(null!,self,null!,ValueProp.Move,foe,null).GetAwaiter().GetResult();
        Check(Hp(3,DamagePreviewTiming.Immediate)==3m && Count()==n+i,"preview");
        Arm();var h=Hp(3); if(h==0)++blocked;
        Arm();var h2=Hp(5);
        Check((h==0&&h2==0)||(h==3&&h2==5),"no spill");
        Check(Count()==n+i+1,"one roll per attack");
        clone.AfterAttack(null!,atk).GetAwaiter().GetResult();
      }
      return $"OK, split {blocked} vs {100-blocked}";
    }
}
