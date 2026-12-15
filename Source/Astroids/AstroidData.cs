using Godot;

namespace SanjeetBalamurugan.OrbitRevolution.Astroids;

[GlobalClass]
public partial class AstroidData : Resource
{
	[Export] public PackedScene AstroidScene { get; set; }
	[Export] public float MinSpeed { get; set; } = 80.0f;
	[Export] public float MaxSpeed { get; set; } = 160.0f;
	[Export] public float Weight { get; set; } = 1.0f;

	[ExportGroup("Damage")]
	[Export(PropertyHint.Range, "0,100,0.1")] public float EnergyDamagePercent { get; set; } = 10.0f;
}
