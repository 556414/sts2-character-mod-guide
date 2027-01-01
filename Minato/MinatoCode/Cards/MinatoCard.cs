using BaseLib.Abstracts;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Commands;
using Minato.MinatoCode.Character;

namespace Minato.MinatoCode.Cards;

[Pool(typeof(MinatoCardPool))]
public abstract partial class MinatoCard(string key, int cost, CardType type, CardRarity rarity, TargetType target)
    : CustomCardModel(cost, type, rarity, target, showInCardLibrary: rarity != CardRarity.Token, autoAdd: rarity != CardRarity.Token)
{
    public string Key { get; } = key;
    private bool _orbFinish;
    public bool Orb => Key is "S06" or "C13" or "U13" or "U14" or "U16" or "U36" or "R04" or "R08" or "M04" or "A01" or "D04" or "D07" or "D08"
                       || (Key == "R07" && _orbFinish);
    private bool Derived => Key[0] == 'D';
    public override CardPoolModel Pool => Derived ? ModelDb.CardPool<ColorlessCardPool>() : base.Pool;
    public override bool CanBeGeneratedInCombat => !Derived && Rarity != CardRarity.Ancient;
    public override bool CanBeGeneratedByModifiers => !Derived && Rarity != CardRarity.Ancient;
    public override CardMultiplayerConstraint MultiplayerConstraint => Key[0] == 'M'
        ? CardMultiplayerConstraint.MultiplayerOnly : CardMultiplayerConstraint.None;
    protected override bool HasEnergyCostX => Key is "U17" or "R10";
    public override bool GainsBlock => Key is "S02" or "S04"
        or "C02" or "C04" or "C05" or "C07" or "C09" or "C12" or "C16" or "C17" or "C18" or "C19" or "C20"
        or "U01" or "U02" or "U07" or "U10" or "U14" or "U17" or "U21" or "U22" or "U24" or "U25" or "U27" or "U29" or "U37"
        or "R09" or "R10" or "R11" or "R12" or "R15" or "R17" or "M01" or "D02" or "D05" or "D06" or "D09";
    protected override HashSet<CardTag> CanonicalTags => Key switch
    {
        "S01" => [CardTag.Strike], "S02" => [CardTag.Defend], _ => []
    };
    public override IEnumerable<CardKeyword> CanonicalKeywords => Key switch
    {
        "C10" or "U02" or "U03" or "U04" or "U07" or "U09" or "U23" or "U24" or "U26" or "U28" or "U29" or "U36" or "R01" or "R02" or "R09" or "R12" or "R13" or "R14" or "R15" or "R16" or "R17" or "R18" or "R26" or "M03" => [CardKeyword.Exhaust],
        _ => []
    };

    private string ArtName => Key.ToLowerInvariant();
    protected override string PortraitPngPath => $"res://Minato/images/card_portraits/big/{ArtName}.png";
    public override string PortraitPath => $"res://Minato/images/card_portraits/{ArtName}.png";
    public override string BetaPortraitPath => PortraitPath;

    protected override void OnUpgrade()
    {
        if (Key is "U05" or "U29" or "U34" or "R01" or "R02" or "R03" or "R05" or "R14" or "R15" or "R19" or "R20" or "R21" or "R23" or "R26" or "M03" or "A02") EnergyCost.UpgradeBy(-1);
        if (Key is "U03" or "U04" or "C10" or "U23") RemoveKeyword(CardKeyword.Exhaust);
        if (Key == "U26") AddKeyword(CardKeyword.Retain);
    }

    protected override void AddExtraArgsToDescription(LocString description)
    {
        base.AddExtraArgsToDescription(description);
        var detail = new LocString("cards", Id.Entry + (IsUpgraded ? ".enhanced" : ".normal"));
        description.Add("Technique", detail.GetFormattedText());
    }

    private List<CardModel>? _promised;
    public override Task AfterPlayerTurnStart(PlayerChoiceContext context, Player player)
    {
        if (Key == "R18" && player == Owner && _promised is { } saved)
        {
            _promised = null;
            foreach (var card in saved.Where(c => c.Pile?.Type == PileType.Hand))
            {
                if (card.IsUpgradable) CardCmd.Upgrade(card);
                Weave.Add(card);
            }
        }
        return Task.CompletedTask;
    }
}
