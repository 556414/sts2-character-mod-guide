using System.Reflection;
using BaseLib.Config;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Modding;

namespace Minato.MinatoCode;

//You're recommended but not required to keep all your code in this package and all your assets in the Minato folder.
[ModInitializer(nameof(Initialize))]
public partial class MainFile : Node
{
    public const string ModId = "Minato"; //Used for resource filepath
    public const string ResPath = $"res://{ModId}";

    private static readonly Lazy<MegaCrit.Sts2.Core.Logging.Logger> Log = new(() =>
        new(ModId, MegaCrit.Sts2.Core.Logging.LogType.Generic));
    public static MegaCrit.Sts2.Core.Logging.Logger Logger => Log.Value;

    internal static bool InGame { get; private set; }

    public static void Initialize()
    {
        var assembly = Assembly.GetExecutingAssembly();

        //If you want to use scripts defined in your mod for Godot scenes, uncomment the following line.
        //Godot.Bridge.ScriptManagerBridge.LookupScriptsInAssembly(assembly);

        Harmony harmony = new(ModId);

        harmony.PatchAll(assembly);
        InGame = true;
        try { ModConfigRegistry.Register(ModId, new MinatoOptions()); }
        catch (Exception e) { Logger.Warn($"Settings unavailable, using built-in defaults. {e.Message}"); }
    }
}
