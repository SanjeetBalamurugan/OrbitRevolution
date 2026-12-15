using Godot;
using System;

namespace SanjeetBalamurugan.OrbitRevolution.Weapons;

[GlobalClass]
public partial class WeaponData : Resource
{
	[Export] public WeaponTypes Type { get; set; }
	[Export] public string WeaponName { get; set; } = "";

	[ExportGroup("Combat Stats")]
	[Export] public float DamagePerSecond { get; set; } = 25f;
	[Export] public float Cooldown { get; set; } = 0.25f;
	[Export] public PackedScene ProjectileOrBeamScene { get; set; }

	[ExportGroup("Energy")]
	[Export(PropertyHint.Range, "0,100,0.1")] public float EnergyCostPercent { get; set; } = 1.0f;

	[ExportGroup("Combo Stuff")]
	// fuh this name
	[Export] public float ComboIncrementOnSuccessfulKill = 0.05f; // +0.05 on top of the final combo multiplier
}
