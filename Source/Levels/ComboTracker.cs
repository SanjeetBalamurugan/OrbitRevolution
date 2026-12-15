using System;
using Godot;

namespace SanjeetBalamurugan.OrbitRevolution.Levels;

public sealed class ComboTracker
{
	public float Value { get; private set; }
	public float MinValue { get; }

	public event Action<float> Changed;

	public ComboTracker(float start, float min)
	{
		MinValue = min;
		Value = Mathf.Max(start, min);
	}

	public void Increase(float amount)
	{
		Set(Value + Mathf.Abs(amount));
	}

	public void Decrease(float amount)
	{
		Set(Value - Mathf.Abs(amount));
	}

	private void Set(float next)
	{
		next = Mathf.Max(Mathf.Snapped(next, 0.001f), MinValue);

		if (Mathf.IsEqualApprox(next, Value))
		{
			return;
		}

		Value = next;
		Changed?.Invoke(Value);
	}
}
