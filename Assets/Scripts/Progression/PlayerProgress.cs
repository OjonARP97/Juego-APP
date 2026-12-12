using System;
using UnityEngine;

namespace JuegoApp
{
    /// <summary>
    /// Nivel y experiencia (XP) del jugador. Los niveles desbloquean edificios
    /// y, en etapas futuras, el garage, el banco central, el micro, el avión, etc.
    /// </summary>
    public class PlayerProgress
    {
        public const int MaxLevel = 50;

        public int Level { get; private set; }
        public long Xp { get; private set; }

        /// <summary>Se dispara al subir de nivel (nuevo nivel).</summary>
        public event Action<int> LeveledUp;
        /// <summary>Se dispara cuando cambia la XP.</summary>
        public event Action Changed;

        public PlayerProgress(int level, long xp)
        {
            Level = Mathf.Clamp(level, 1, MaxLevel);
            Xp = Math.Max(0, xp);
        }

        /// <summary>XP necesaria para pasar del nivel indicado al siguiente.</summary>
        public static long XpToNextLevel(int level)
        {
            return (long)Mathf.Round(40f * Mathf.Pow(level, 1.5f));
        }

        public long XpNeededNow => XpToNextLevel(Level);

        public float Progress01 => Level >= MaxLevel ? 1f : Mathf.Clamp01((float)Xp / XpNeededNow);

        public void AddXp(long amount)
        {
            if (amount <= 0 || Level >= MaxLevel) return;
            Xp += amount;
            while (Level < MaxLevel && Xp >= XpNeededNow)
            {
                Xp -= XpNeededNow;
                Level++;
                LeveledUp?.Invoke(Level);
            }
            if (Level >= MaxLevel) Xp = 0;
            Changed?.Invoke();
        }
    }
}
