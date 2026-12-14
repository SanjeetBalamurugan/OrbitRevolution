using Godot;
using System;

namespace SanjeetBalamurugan.OrbitRevolution.Weapons;

public enum WeaponTypes
{
	Bullets,
	SinglePlanetaryLaser,
	BiPlanetaryLaser
}

[GlobalClass]
public partial class WeaponEnums : RefCounted
{
	public enum Type
	{
		Bullets = WeaponTypes.Bullets,
		SinglePlanetaryLaser = WeaponTypes.SinglePlanetaryLaser,
		BiPlanetaryLaser = WeaponTypes.BiPlanetaryLaser
	}
}
