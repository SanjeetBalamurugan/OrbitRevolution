using Godot;
using System;
using SanjeetBalamurugan.OrbitRevolution.Weapons;

namespace SanjeetBalamurugan.OrbitRevolution.Astroids;

public partial class Astroid : Node2D
{
	[Export] public float Radius { get; set; } = 20.0f;

	public float EnergyDamagePercent { get; private set; } = 10.0f;
	public bool IsResolved { get; private set; }
	public WeaponData KilledBy { get; private set; }

	public event Action<Astroid, Control> Impacted;
	public event Action<Astroid> Destroyed;

	private Vector2 _velocity = Vector2.Zero;
	private Control[] _victims = [];

	public override void _Ready()
	{
		AddToGroup("astroids");

		VisibleOnScreenNotifier2D onScreenNotifier2D = GetNode<VisibleOnScreenNotifier2D>("VisibleOnScreenNotifier2D");
		onScreenNotifier2D.ScreenExited += OnScreenExited;
	}

	public void Launch(Vector2 spawnGlobalPosition, Vector2 direction, float speed, Control[] victims, float energyDamagePercent)
	{
		GlobalPosition = spawnGlobalPosition;
		_victims = victims;
		EnergyDamagePercent = energyDamagePercent;

		if (!direction.IsZeroApprox())
		{
			_velocity = direction.Normalized() * speed;
		}
	}

	public void Destroy(WeaponData killedBy = null)
	{
		if (IsResolved)
		{
			return;
		}

		IsResolved = true;
		KilledBy = killedBy;
		Destroyed?.Invoke(this);
		QueueFree();
	}

	public override void _PhysicsProcess(double delta)
	{
		if (IsResolved)
		{
			return;
		}

		GlobalPosition += _velocity * (float)delta;

		foreach (Control victim in _victims)
		{
			Vector2 center = victim.GlobalPosition + (victim.Size / 2.0f);

			if (GlobalPosition.DistanceTo(center) <= victim.Size.X / 2.0f)
			{
				IsResolved = true;
				Impacted?.Invoke(this, victim);
				QueueFree();
				return;
			}
		}
	}

	private void OnScreenExited()
	{
		IsResolved = true;
		QueueFree();
	}
}
