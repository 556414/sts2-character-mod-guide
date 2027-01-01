using BaseLib.Config;

namespace Minato.MinatoCode;

public sealed class MinatoOptions : SimpleModConfig
{
    [ConfigSlider(0, 100, 5)]
    public static int VoiceVolume { get; set; } = 80;
    public static bool KillVoice { get; set; } = true;
    public static bool Subtitles { get; set; } = true;
    public static bool CombatEffects { get; set; } = true;
}
