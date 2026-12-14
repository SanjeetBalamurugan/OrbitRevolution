using Godot;

namespace SanjeetBalamurugan.OrbitRevolution.Core;

/// <summary>Autoload. Runtime build info.</summary>
public partial class BuildInfo : Node
{
    public static bool IsDebug { get; private set; }
    public static string Platform { get; private set; } = "";

    public override void _EnterTree()
    {
        IsDebug = OS.IsDebugBuild();
        Platform = OS.GetName();
        GD.Print($"[BuildInfo] {Platform}, {(IsDebug ? "debug" : "release")}");
    }
}