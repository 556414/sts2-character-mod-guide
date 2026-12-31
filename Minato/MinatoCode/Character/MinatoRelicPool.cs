using BaseLib.Abstracts;
using Minato.MinatoCode.Extensions;
using Godot;

namespace Minato.MinatoCode.Character;

public class MinatoRelicPool : CustomRelicPoolModel
{
    public override Color LabOutlineColor => Minato.Color;

    public override string BigEnergyIconPath => "charui/big_energy.png".ImagePath();
    public override string TextEnergyIconPath => "charui/text_energy.png".ImagePath();
}