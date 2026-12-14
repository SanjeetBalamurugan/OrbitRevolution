using Godot;
using Studio.Game.Core;

namespace Studio.Game.Boot;

public partial class Boot : Node
{
    [Export(PropertyHint.File, "*.tscn")] public string MainMenuScene { get; set; } = "";
    [Export] public GameConfig Config { get; set; } = null!;

    public override void _Ready()
    {
        GD.Print($"[Boot] {Config.GameTitle} v{Config.Version}");
        if (!string.IsNullOrEmpty(MainMenuScene))
            GetTree().ChangeSceneToFile(MainMenuScene);
    }
}