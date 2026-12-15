using Godot;

namespace SanjeetBalamurugan.OrbitRevolution.Core;

[GlobalClass]
public partial class LevelRules : Resource
{
	[ExportGroup("Timer")]
	[Export(PropertyHint.Range, "0.1,60,0.1,or_greater")] public float LevelDurationMinutes { get; set; } = 10.0f;

	[ExportGroup("Energy")]
	[Export] public float MaxEnergy { get; set; } = 100.0f;
	[Export(PropertyHint.Range, "0,100,0.1")] public float StartEnergyPercent { get; set; } = 100.0f;
	[Export(PropertyHint.Range, "0,100,0.1")] public float KillRestorePercent { get; set; } = 4.0f;
	[Export] public bool RestoreSunOnKill { get; set; } = true;
	[Export] public bool RestoreEarthOnKill { get; set; } = true;

	[ExportGroup("Sun To Earth Transfer")]
	[Export] public bool SunFeedsEarth { get; set; } = true;
	[Export] public float SunDrainPercentPerSecond { get; set; } = 0.5f;
	[Export] public float EarthGainPerSunPercent { get; set; } = 2.0f;
	[Export(PropertyHint.Range, "0,100,0.1")] public float SunReservePercent { get; set; } = 0.0f;

	[ExportGroup("Combo")]
	[Export] public float StartCombo { get; set; } = 1.0f;
	[Export] public float MinCombo { get; set; } = 0.95f;
	[Export] public float ComboPenaltyOnHit { get; set; } = 0.05f;

	[ExportGroup("Score")]
	[Export] public int ScorePerKill { get; set; } = 100;
}
