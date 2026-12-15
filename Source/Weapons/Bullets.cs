using Godot;
using SanjeetBalamurugan.OrbitRevolution.Astroids;

namespace SanjeetBalamurugan.OrbitRevolution.Weapons;

public partial class Bullets : Node2D, IWeaponProjectile
{
	[Export] public float Speed { get; set; } = 600.0f;
	[Export] public float Lifetime { get; set; } = 3.0f;
	[Export(PropertyHint.Layers2DPhysics)] public uint CollisionMask { get; set; } = 1;
	public WeaponData Weapon { get; set; }

	private Vector2 _facing = Vector2.Right;
	private float _age;

	public override void _Ready()
	{
		VisibleOnScreenNotifier2D onScreenNotifier2D = GetNode<VisibleOnScreenNotifier2D>("VisibleOnScreenNotifier2D");
		onScreenNotifier2D.ScreenExited += QueueFree;
	}

	public void Launch(Vector2 spawnGlobalPosition, Vector2 direction)
	{
		GlobalPosition = spawnGlobalPosition;

		if (!direction.IsZeroApprox())
		{
			_facing = direction.Normalized();
		}

		GlobalRotation = _facing.Angle();
	}

	public override void _PhysicsProcess(double delta)
	{
		float step = (float)delta;
		Vector2 from = GlobalPosition;
		Vector2 to = from + _facing * Speed * step;

		foreach (Node node in GetTree().GetNodesInGroup("astroids"))
		{
			if (node is not Astroid astroid || astroid.IsResolved)
			{
				continue;
			}

			Vector2 closest = Geometry2D.GetClosestPointToSegment(astroid.GlobalPosition, from, to);

			if (closest.DistanceTo(astroid.GlobalPosition) <= astroid.Radius)
			{
				astroid.Destroy(Weapon);
				QueueFree();
				return;
			}
		}

		PhysicsRayQueryParameters2D query = PhysicsRayQueryParameters2D.Create(from, to, CollisionMask);
		Godot.Collections.Dictionary hit = GetWorld2D().DirectSpaceState.IntersectRay(query);

		if (hit.Count > 0)
		{
			GodotObject collider = hit["collider"].AsGodotObject();
			QueueFree();
			return;
		}

		GlobalPosition = to;

		_age += step;
		if (_age >= Lifetime)
		{
			QueueFree();
		}
	}
}
