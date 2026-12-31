using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils;
using Minato.MinatoCode.Character;
using Minato.MinatoCode.Extensions;

namespace Minato.MinatoCode.Potions;

[Pool(typeof(MinatoPotionPool))]
public abstract class MinatoPotion : CustomPotionModel
{
	public override string? CustomPackedImagePath =>
		$"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".PotionImagePath();
	public override string? CustomPackedOutlinePath =>
		$"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".PotionOutlineImagePath();
}