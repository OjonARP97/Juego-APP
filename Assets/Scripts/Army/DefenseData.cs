using System;
using System.Collections.Generic;
using UnityEngine;

namespace JuegoApp
{
    /// <summary>Una defensa que se pone en el escenario de defensa del banco (dibujos de Gemini de Toto).</summary>
    public class DefenseType
    {
        public string Id;        // Se guarda en la partida, no cambiarlo
        public string Name;
        public string Art;       // Resources/Gemini/Defensas/{Art}
        public long Cost;
        public float Hp;
        public float Damage;     // 0 = no dispara (murallas, barricadas: frenan a los bandidos)
        public float Range;
        public float Interval;
        public int UnlockLevel = 1;
        public string Info;

        public string SpritePath => "Gemini/Defensas/" + Art;

        /// <summary>Poder de defensa (para comparar con los bandidos, en la misma escala que las tropas).</summary>
        public int Power => Mathf.RoundToInt(Mathf.Sqrt(Hp * Mathf.Max(1f, Damage / Mathf.Max(0.2f, Interval))) * 1.2f);
    }

    /// <summary>Un escenario donde se defiende el banco. Los bandidos no entran a tu pueblo: atacan acá.</summary>
    public class DefenseScenario
    {
        public string Id;
        public string Name;
        public string Description;
        public Color Ground;
        public Color Path;
        public int UnlockLevel = 1;
        public bool[] Slots;     // Qué lugares de la grilla se pueden usar (Cols x Rows)
        public bool River;       // Río con puente que cruza el camino
        public bool Forest;      // Pinos a los costados

        public bool HasSlot(int i) => i >= 0 && i < Slots.Length && Slots[i];
    }

    /// <summary>Una defensa puesta en un lugar del escenario.</summary>
    [Serializable]
    public class DefensePlacement
    {
        public int slot;
        public string id;
    }

    public static class DefenseCatalog
    {
        // Grilla de lugares entre los bandidos (llegan por la izquierda) y el banco (a la derecha)
        public const int Cols = 5, Rows = 5;
        const float X0 = -12f, Z0 = -16f, Step = 6f, StepZ = 8f;

        /// <summary>Posición (x, z) en metros de la batalla para un lugar de la grilla.</summary>
        public static Vector2 SlotPos(int slot)
        {
            int c = slot % Cols, r = slot / Cols;
            return new Vector2(X0 + c * Step, Z0 + r * StepZ);
        }

        public static readonly DefenseType[] Types =
        {
            new DefenseType { Id = "barricada", Name = "Barricada con púas", Art = "barricada", Cost = 150, Hp = 900, Damage = 0, Range = 0, Interval = 1, Info = "Frena a los bandidos" },
            new DefenseType { Id = "muralla", Name = "Muralla de piedra", Art = "muralla", Cost = 250, Hp = 1800, Damage = 0, Range = 0, Interval = 1, Info = "Mucha vida, frena" },
            new DefenseType { Id = "guardia", Name = "Puesto de guardia", Art = "guardia", Cost = 300, Hp = 700, Damage = 14, Range = 7, Interval = 1f, Info = "Guardias de cerca" },
            new DefenseType { Id = "vigia", Name = "Torre de vigilancia", Art = "torre-vigia", Cost = 400, Hp = 800, Damage = 12, Range = 13, Interval = 1.1f, Info = "Dispara lejos" },
            new DefenseType { Id = "porton", Name = "Portón de hierro", Art = "porton", Cost = 500, Hp = 2600, Damage = 0, Range = 0, Interval = 1, Info = "Muy duro, frena" },
            new DefenseType { Id = "arqueros", Name = "Torre de arqueros", Art = "torre-arqueros", Cost = 700, Hp = 1000, Damage = 20, Range = 14, Interval = 1f, Info = "Flechas a distancia" },
            new DefenseType { Id = "ballesta", Name = "Ballesta gigante", Art = "ballesta", Cost = 900, Hp = 900, Damage = 45, Range = 16, Interval = 2f, Info = "Golpe fuerte y lejos" },
            new DefenseType { Id = "canon", Name = "Torre con cañón", Art = "torre-canon", Cost = 1200, Hp = 1500, Damage = 60, Range = 12, Interval = 2.2f, Info = "El más fuerte" },
        };

        public static DefenseType Get(string id)
        {
            foreach (var t in Types) if (t.Id == id) return t;
            return null;
        }

        static bool[] AllSlots() { var s = new bool[Cols * Rows]; for (int i = 0; i < s.Length; i++) s[i] = true; return s; }

        static bool[] SlotsWhere(Func<int, int, bool> ok)
        {
            var s = new bool[Cols * Rows];
            for (int i = 0; i < s.Length; i++) s[i] = ok(i % Cols, i / Cols);
            return s;
        }

        public static readonly DefenseScenario[] Scenarios =
        {
            new DefenseScenario
            {
                Id = "fortaleza", Name = "Fortaleza nevada",
                Description = "Campo abierto delante del banco: 25 lugares para defensas.",
                Ground = new Color(0.86f, 0.9f, 0.95f), Path = new Color(0.72f, 0.68f, 0.62f),
                Slots = AllSlots(),
            },
            new DefenseScenario
            {
                Id = "puente", Name = "Puente del río",
                Description = "Los bandidos tienen que cruzar el río por el puente: 15 lugares en el medio.",
                Ground = new Color(0.82f, 0.88f, 0.93f), Path = new Color(0.66f, 0.64f, 0.6f), River = true,
                Slots = SlotsWhere((c, r) => r >= 1 && r <= 3),
            },
            new DefenseScenario
            {
                Id = "bosque", Name = "Paso del bosque",
                Description = "Un camino angosto entre pinos: 15 lugares cerca del banco.",
                Ground = new Color(0.78f, 0.86f, 0.82f), Path = new Color(0.62f, 0.56f, 0.48f), Forest = true,
                Slots = SlotsWhere((c, r) => c >= 2),
            },
        };

        public static DefenseScenario GetScenario(string id)
        {
            foreach (var s in Scenarios) if (s.Id == id) return s;
            return Scenarios[0];
        }
    }
}
