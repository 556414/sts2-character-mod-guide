using BaseLib.Abstracts;
using BaseLib.Utils.NodeFactories;
using Godot;
using MegaCrit.Sts2.Core.Entities.Characters;
using MegaCrit.Sts2.Core.Models;
using Deck = global::Minato.MinatoCode.Cards.Deck;
using FlyingKunai = global::Minato.MinatoCode.Relics.FlyingKunai;

namespace Minato.MinatoCode.Character;

public class Minato : PlaceholderCharacterModel
{
    public const string CharacterId = "Minato";

    public static readonly Color Color = new("ffda75");

    public override Color NameColor => Color;
    public override CharacterGender Gender => CharacterGender.Masculine;
    public override int StartingHp => 70;

    public override IEnumerable<CardModel> StartingDeck => [
        Deck.Get("S01"), Deck.Get("S01"), Deck.Get("S01"),
        Deck.Get("S02"), Deck.Get("S02"), Deck.Get("S02"),
        Deck.Get("S03"), Deck.Get("S04"), Deck.Get("S05"), Deck.Get("S06")
    ];

    public override IReadOnlyList<RelicModel> StartingRelics =>
    [
        ModelDb.Relic<FlyingKunai>()
    ];

    public override CardPoolModel CardPool => ModelDb.CardPool<MinatoCardPool>();
    public override RelicPoolModel RelicPool => ModelDb.RelicPool<MinatoRelicPool>();
    public override PotionPoolModel PotionPool => ModelDb.PotionPool<MinatoPotionPool>();

    // Pure Godot scenes, converted to the appropriate game nodes by BaseLib.
    public override string CustomVisualPath => "res://Minato/scenes/battle.tscn";
    public override string CustomCharacterSelectBg => "res://Minato/scenes/character_select.tscn";
    public override string CustomRestSiteAnimPath => "res://Minato/scenes/rest.tscn";
    public override string CustomMerchantAnimPath => "res://Minato/scenes/merchant.tscn";
    public override float AttackAnimDelay => 0.14f;
    public override float CastAnimDelay => 0.20f;
    public override float DeathAnimTime => 0.78f;

    public override Control CustomIcon
    {
        get
        {
            var icon = NodeFactory<Control>.CreateFromResource(CustomIconTexturePath);
            icon.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            return icon;
        }
    }
    private const string Ui = "res://Minato/images/charui/";
    public override string CustomIconTexturePath => Ui + "portrait.png";
    public override string CustomIconOutlineTexturePath => Ui + "portrait_outline.png";
    public override string CustomCharacterSelectIconPath => Ui + "select.png";
    public override string CustomCharacterSelectLockedIconPath => Ui + "select_locked.png";
    public override string CustomMapMarkerPath => Ui + "marker.png";
}
