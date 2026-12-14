using Godot;

namespace SanjeetBalamurugan.OrbitRevolution.Core;

/// <summary>Config data. Edit the .tres in the Inspector; no logic here.</summary>
[GlobalClass]
public partial class GameConfig : Resource
{
    [Export] public string GameTitle { get; set; } = "OrbitRevolution";
    [Export] public string Version { get; set; } = "0.1.0";
    [Export] public int SteamAppId { get; set; } = 0;
    [Export] public int TargetFps { get; set; } = 60;
}