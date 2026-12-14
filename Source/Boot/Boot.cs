using Godot;
using SanjeetBalamurugan.OrbitRevolution.Core;

namespace SanjeetBalamurugan.OrbitRevolution.Boot;

public partial class Boot : Node
{
	[Export(PropertyHint.File, "*.tscn")] public string MainMenuScene { get; set; } = "";
	[Export] public GameConfig Config { get; set; } = null!;

	public override void _Ready()
	{
		GD.Print($"[Boot] {Config.GameTitle} v{Config.Version}");
		if (!string.IsNullOrEmpty(MainMenuScene))
		{
			GD.Print($"[Boot] Loading Main Menu Scene: {MainMenuScene}");
			GetTree().CallDeferred(SceneTree.MethodName.ChangeSceneToFile, MainMenuScene);
		}
	}
}
