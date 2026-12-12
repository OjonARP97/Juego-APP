using System;

namespace JuegoApp
{
    /// <summary>
    /// Tipos de moneda del juego.
    /// Coins = monedas que se ganan jugando (edificios, misiones, carreras).
    /// Gems  = moneda premium (más adelante: cofres de skins, pase de temporada).
    /// </summary>
    public enum CurrencyType
    {
        Coins = 0,
        Gems = 1,
    }

    /// <summary>
    /// Billetera del jugador. Todo lo que gana o gasta monedas pasa por acá,
    /// así las etapas futuras (carreras, misiones, cofres) usan el mismo sistema.
    /// </summary>
    public class Wallet
    {
        long coins;
        long gems;

        /// <summary>Se dispara cuando cambia cualquier moneda: (tipo, nuevo total, diferencia).</summary>
        public event Action<CurrencyType, long, long> Changed;

        public long Coins => coins;
        public long Gems => gems;

        public Wallet(long startCoins, long startGems)
        {
            coins = startCoins;
            gems = startGems;
        }

        public long Get(CurrencyType type) => type == CurrencyType.Coins ? coins : gems;

        public bool CanAfford(CurrencyType type, long amount) => Get(type) >= amount;

        public void Add(CurrencyType type, long amount)
        {
            if (amount <= 0) return;
            Set(type, Get(type) + amount, amount);
        }

        /// <summary>Intenta gastar. Devuelve false (y no cambia nada) si no alcanza.</summary>
        public bool TrySpend(CurrencyType type, long amount)
        {
            if (amount < 0) return false;
            if (!CanAfford(type, amount)) return false;
            Set(type, Get(type) - amount, -amount);
            return true;
        }

        void Set(CurrencyType type, long value, long delta)
        {
            if (type == CurrencyType.Coins) coins = value; else gems = value;
            Changed?.Invoke(type, value, delta);
        }
    }
}
