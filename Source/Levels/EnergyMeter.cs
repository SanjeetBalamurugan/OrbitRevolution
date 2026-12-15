using System;
using Godot;

namespace SanjeetBalamurugan.OrbitRevolution.Levels;

public sealed class EnergyMeter
{
	public float Max { get; }
	public float Current { get; private set; }
	public bool IsDepleted => Current <= 0.0f;
	public float Percent => Max <= 0.0f ? 0.0f : Current / Max * 100.0f;

	public event Action<float, float> Changed;
	public event Action Depleted;

	public EnergyMeter(float max, float startPercent)
	{
		Max = Mathf.Max(max, 0.001f);
		Current = Max * Mathf.Clamp(startPercent, 0.0f, 100.0f) / 100.0f;
	}

	public void DrainPercent(float percent)
	{
		Apply(-Max * Mathf.Abs(percent) / 100.0f);
	}

	public void RestorePercent(float percent)
	{
		Apply(Max * Mathf.Abs(percent) / 100.0f);
	}

	private void Apply(float delta)
	{
		if (Mathf.IsZeroApprox(delta))
		{
			return;
		}

		bool wasDepleted = IsDepleted;
		float previous = Current;

		Current = Mathf.Clamp(Current + delta, 0.0f, Max);

		if (Mathf.IsEqualApprox(previous, Current))
		{
			return;
		}

		Changed?.Invoke(Current, Max);

		if (!wasDepleted && IsDepleted)
		{
			Depleted?.Invoke();
		}
	}
}
