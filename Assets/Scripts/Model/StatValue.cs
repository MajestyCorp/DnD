using System;
using UnityEngine;

namespace DnD.Model
{
    [Serializable]
    public class StatValue
    {
        public int current;
        public int max;
        public int temporary;

        public StatValue(int maxValue = 10)
        {
            max = maxValue;
            current = maxValue;
        }

        public void SetTemporary(int amount)
        {
            temporary = Mathf.Max(0, amount);
        }

        public void ApplyDamage(int amount)
        {
            if (amount <= 0) return;
            var absorbed = Mathf.Min(temporary, amount);
            temporary -= absorbed;
            current = (int)Math.Max(int.MinValue, (long)current - (amount - absorbed));
        }

        public void Heal(int amount)
        {
            if (amount <= 0 || current >= max) return;
            current = (int)Math.Min(max, (long)current + amount);
        }

        public void SetMaxValue(int value)
        {
            max = current = value;
        }

        public override string ToString()
        {
            return current.ToString() + "/" + max.ToString();
        }
    }
}