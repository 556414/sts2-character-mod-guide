using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;

namespace Minato.MinatoCode.Cards;

public abstract partial class MinatoCard
{
    internal static HoverTip Help(string key) => new(
        new LocString("cards", $"MINATO_HELP.{key}.title"),
        new LocString("cards", $"MINATO_HELP.{key}.description"));

    protected override IEnumerable<IHoverTip> ExtraHoverTips
    {
        get
        {
            if (Key is "S05" or "C08" or "C09" or "C10" or "C15" or "C18" or "C20" or "U03" or "U04" or "U05" or "U06" or "U07" or "U10" or "U11" or "U18" or "U19" or "U23" or "U24" or "U25" or "U28" or "U32" or "U33" or "U37" or "R01" or "R02" or "R03" or "R05" or "R08" or "R15" or "R18" or "R24" or "M03")
                yield return Help("thread");
            if (Key is "S06" or "C03" or "C06" or "C11" or "C12" or "C13" or "C15" or "U08" or "U09" or "U10" or "U12" or "U13" or "U14" or "U15" or "U16" or "U17" or "U20" or "U22" or "U26" or "U30" or "U31" or "U36" or "R03" or "R04" or "R06" or "R07" or "R09" or "R10" or "R13" or "R27" or "R20" or "R23" or "M01" or "M02" or "M05" or "A01" or "A02" or "D04" or "D07")
                yield return Help("mark");
            if (Key is "R26" or "U36" or "U37" or "R07") yield return Help("clone");
            if (Orb || Key == "R07") yield return Help(Key == "R07" ? "last" : "orb");
            if (Key == "C12") yield return Help("conduction");
            if (Key == "R08") yield return Help("relay");
            if (Key == "R10") yield return Help("spread");
            if (Key == "M04") yield return Help("ally");
            if (Derived || Key == "R27") yield return Help("combo");
        }
    }
}
