using Godot;
using System;

namespace SanjeetBalamurugan.OrbitRevolution.Astroids;

public partial class Astroid : Node2D
{
	[Export] public float Radius { get; set; } = 20.0f;

	public event Action<Astroid, Control> Impacted;

	private Vector2 _velocity = Vector2.Zero;
	private Control[] _victims = [];

	public override void _Ready()
	{
		AddToGroup("astroids");

		VisibleOnScreenNotifier2D onScreenNotifier2D = GetNode<VisibleOnScreenNotifier2D>("VisibleOnScreenNotifier2D");
		onScreenNotifier2D.ScreenExited += QueueFree;
	}

	public void Launch(Vector2 spawnGlobalPosition, Vector2 direction, float speed, Control[] victims)
	{
		GlobalPosition = spawnGlobalPosition;
		_victims = victims;

		if (!direction.IsZeroApprox())
		{
			_velocity = direction.Normalized() * speed;
		}
	}

	public override void _PhysicsProcess(double delta)
	{
		GlobalPosition += _velocity * (float)delta;

		foreach (Control victim in _victims)
		{
			Vector2 center = victim.GlobalPosition + (victim.Size / 2.0f);

			if (GlobalPosition.DistanceTo(center) <= victim.Size.X / 2.0f)
			{
				Impacted?.Invoke(this, victim);
				QueueFree();
				return;
			}
		}
	}
}
