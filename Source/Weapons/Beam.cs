using Godot;
using SanjeetBalamurugan.OrbitRevolution.Astroids;

namespace SanjeetBalamurugan.OrbitRevolution.Weapons;

public partial class Beam : Node2D, IWeaponProjectile
{
	[Export] public float Length { get; set; } = 4000.0f;
	[Export] public float Width { get; set; } = 90.0f;
	[Export] public float Duration { get; set; } = 0.4f;
	[Export] public Color CoreColor { get; set; } = new Color(1.0f, 1.0f, 1.0f, 1.0f);
	[Export] public Color GlowColor { get; set; } = new Color(0.3f, 0.8f, 1.0f, 0.6f);

	public WeaponData Weapon { get; set; }

	private Vector2 _facing = Vector2.Right;
	private float _age;

	public void Launch(Vector2 spawnGlobalPosition, Vector2 direction)
	{
		GlobalPosition = spawnGlobalPosition;

		if (!direction.IsZeroApprox())
		{
			_facing = direction.Normalized();
		}

		GlobalRotation = _facing.Angle();
		QueueRedraw();
	}

	public override void _PhysicsProcess(double delta)
	{
		Vector2 from = GlobalPosition;
		Vector2 to = from + _facing * Length;
		float reach = Width / 2.0f;

		foreach (Node node in GetTree().GetNodesInGroup("astroids"))
		{
			if (node is not Astroid astroid || astroid.IsResolved)
			{
				continue;
			}

			Vector2 closest = Geometry2D.GetClosestPointToSegment(astroid.GlobalPosition, from, to);

			if (closest.DistanceTo(astroid.GlobalPosition) <= reach + astroid.Radius)
			{
				astroid.Destroy(Weapon);
			}
		}

		_age += (float)delta;

		if (_age >= Duration)
		{
			QueueFree();
			return;
		}

		QueueRedraw();
	}

	public override void _Draw()
	{
		float t = Duration <= 0.0f ? 1.0f : Mathf.Clamp(_age / Duration, 0.0f, 1.0f);
		float fade = 1.0f - t;
		float half = Width / 2.0f;
		float coreHalf = half * 0.35f;

		Color glow = GlowColor;
		glow.A *= fade;

		Color core = CoreColor;
		core.A *= fade;

		DrawRect(new Rect2(0.0f, -half, Length, Width), glow);
		DrawRect(new Rect2(0.0f, -coreHalf, Length, coreHalf * 2.0f), core);
	}
}
