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
	[Export] public float Cooldown { get; set; } = 1.0f;
	[Export] public PackedScene ProjectileOrBeamScene { get; set; }

	[ExportGroup("Combo Stuff")]
	// fuh this name
	[Export] public float ComboIncrementOnSuccessfulKill = 0.05f; // +0.05 on top of the final combo multiplier
}
