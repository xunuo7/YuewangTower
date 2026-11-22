using System;
using UnityEngine;

public sealed class PlayerHealth : MonoBehaviour
{
    [SerializeField, Min(1)] private int maximum = 100;
    [SerializeField, Min(0)] private float invulnerability = 1f;
    private float protectedUntil;
    public int Maximum => maximum;
    public int Current { get; private set; }
    public bool IsInCombat { get; private set; }
    public event Action Damaged;
    public event Action Died;

    public void BeginCombat()
    {
        Current = maximum;
        protectedUntil = 0;
        IsInCombat = true;
    }

    public void EndCombat() => IsInCombat = false;

    public bool ReceiveDamage(int amount)
    {
        if (!IsInCombat || Current == 0 || amount <= 0 || Time.timeScale == 0 ||
            Time.time < protectedUntil || PlayerControlGate.IsBlocked(PlayerControlChannel.Move)) return false;
        Current = Mathf.Max(0, Current - amount);
        protectedUntil = Time.time + invulnerability;
        if (Current == 0) Died?.Invoke();
        else Damaged?.Invoke();
        return true;
    }

    public void Heal(int amount)
    {
        if (!IsInCombat || Current == 0) return;
        Current = Mathf.Min(maximum, Current + Mathf.Max(0, amount));
    }
}
