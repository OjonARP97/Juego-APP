using System;
using System.Collections.Generic;
using UnityEngine;

namespace JuegoApp
{
    /// <summary>Números con los que corre un auto (ya con sus mejoras aplicadas).</summary>
    public struct CarStats
    {
        public float TopSpeed;     // Velocidad máxima en metros por segundo
        public float Accel;        // Aceleración (m/s por segundo)
        public float Handling;     // Cuánto dobla (grados por segundo)
        public float OffroadGrip;  // Fuera de la pista anda a este % de su velocidad máxima (0 a 1)

        /// <summary>Un número único para comparar autos rápido en pantalla.</summary>
        public int Rating => Mathf.RoundToInt(TopSpeed * 2f + Accel * 3f + Handling * 0.3f + OffroadGrip * 40f);

        public static CarStats operator *(CarStats s, float k) => new CarStats
        {
            TopSpeed = s.TopSpeed * k, Accel = s.Accel * k, Handling = s.Handling * k, OffroadGrip = s.OffroadGrip,
        };
    }

    /// <summary>Un modelo de auto que se puede comprar en el garage.</summary>
    public class CarDefinition
    {
        public string Id;
        public string DisplayName;
        public string Description;
        public long Price;          // 0 = viene de regalo con el garage
        public int UnlockLevel = 1; // Nivel del jugador necesario
        public CarStats BaseStats;
        public Color Color;
    }

    /// <summary>Las piezas que se mejoran en cada auto.</summary>
    public enum CarPart
    {
        Engine,     // Motor: más velocidad máxima
        Turbo,      // Turbo: más aceleración
        Tires,      // Neumáticos: dobla mejor
        Suspension, // Suspensión: anda mejor fuera de la pista
    }

    public class CarPartDefinition
    {
        public CarPart Type;
        public string DisplayName;
        public string Description;
        public int MaxLevel = 5;
        public float CostGrowth = 1.9f;
    }

    /// <summary>Un circuito para correr. La forma es una lista de puntos (x, z) en metros, en orden.</summary>
    public class CircuitDefinition
    {
        public string Id;
        public string DisplayName;
        public string Description;
        public int UnlockGarageLevel = 1; // Nivel del garage (en la ciudad) necesario
        public int Laps = 2;
        public float Width = 12f;
        public float BotSkill = 1f;       // Qué tan rápidos son los bots (1 = como tu primer auto sin mejoras)
        public long Reward;               // Monedas por salir primero
        public Color GroundColor = new Color(0.35f, 0.6f, 0.3f);
        public Vector2[] Points;
    }

    /// <summary>
    /// Todos los números del garage y las carreras. Es el lugar para balancear.
    /// </summary>
    public static class GarageCatalog
    {
        public const string StarterCarId = "compacto";

        public static readonly List<CarDefinition> Cars = new List<CarDefinition>
        {
            // PRUEBA: todos los autos se pueden comprar desde el nivel 1.
            // Valores pensados para el juego final (UnlockLevel): compacto 8, camioneta 9, sedán 10, coupé 12.
            new CarDefinition { Id = "compacto", DisplayName = "Compacto", Description = "Tu primer auto. Viene con el garage.",
                Price = 0, UnlockLevel = 1, Color = new Color(0.95f, 0.85f, 0.2f),
                BaseStats = new CarStats { TopSpeed = 26, Accel = 9, Handling = 95, OffroadGrip = 0.45f } },
            new CarDefinition { Id = "camioneta", DisplayName = "Camioneta", Description = "No tan rápida, pero anda bien en la tierra.",
                Price = 2500, UnlockLevel = 1, Color = new Color(0.3f, 0.55f, 0.3f),
                BaseStats = new CarStats { TopSpeed = 28, Accel = 10, Handling = 85, OffroadGrip = 0.75f } },
            new CarDefinition { Id = "sedan", DisplayName = "Sedán", Description = "Equilibrado: buena velocidad y buen agarre.",
                Price = 4000, UnlockLevel = 1, Color = new Color(0.25f, 0.45f, 0.9f),
                BaseStats = new CarStats { TopSpeed = 31, Accel = 11, Handling = 100, OffroadGrip = 0.45f } },
            new CarDefinition { Id = "coupe", DisplayName = "Coupé deportiva", Description = "Muy rápida. Cuesta doblar a fondo.",
                Price = 9000, UnlockLevel = 1, Color = new Color(0.9f, 0.2f, 0.2f),
                BaseStats = new CarStats { TopSpeed = 37, Accel = 13, Handling = 92, OffroadGrip = 0.35f } },
        };

        public static readonly List<CarPartDefinition> Parts = new List<CarPartDefinition>
        {
            new CarPartDefinition { Type = CarPart.Engine, DisplayName = "Motor", Description = "+6% de velocidad máxima por nivel" },
            new CarPartDefinition { Type = CarPart.Turbo, DisplayName = "Turbo", Description = "+10% de aceleración por nivel" },
            new CarPartDefinition { Type = CarPart.Tires, DisplayName = "Neumáticos", Description = "+6% de giro por nivel" },
            new CarPartDefinition { Type = CarPart.Suspension, DisplayName = "Suspensión", Description = "Anda mejor fuera de la pista (+5% por nivel)" },
        };

        public static readonly List<CircuitDefinition> Circuits = new List<CircuitDefinition>
        {
            // PRUEBA: todos los circuitos abiertos desde el garage nivel 1.
            // Valores pensados para el juego final (UnlockGarageLevel): óvalo 1, costanera 3, sierras 5.
            new CircuitDefinition { Id = "ovalo", DisplayName = "Óvalo del barrio", Description = "Fácil. Dos rectas largas.",
                UnlockGarageLevel = 1, Laps = 2, Width = 14, BotSkill = 0.85f, Reward = 400,
                Points = new[] { new Vector2(-60, -28), new Vector2(0, -32), new Vector2(60, -28), new Vector2(85, 0),
                                 new Vector2(60, 28), new Vector2(0, 32), new Vector2(-60, 28), new Vector2(-85, 0) } },
            new CircuitDefinition { Id = "costanera", DisplayName = "Costanera", Description = "Recta larga y una chicana.",
                UnlockGarageLevel = 1, Laps = 2, Width = 12, BotSkill = 0.97f, Reward = 900,
                GroundColor = new Color(0.75f, 0.7f, 0.5f),
                Points = new[] { new Vector2(-90, -35), new Vector2(0, -35), new Vector2(70, -35), new Vector2(100, -8),
                                 new Vector2(85, 25), new Vector2(45, 32), new Vector2(22, 12), new Vector2(0, 30),
                                 new Vector2(-40, 38), new Vector2(-85, 22), new Vector2(-105, -5) } },
            new CircuitDefinition { Id = "sierras", DisplayName = "Sierras", Description = "Difícil. Muchas curvas.",
                UnlockGarageLevel = 1, Laps = 2, Width = 11, BotSkill = 1.08f, Reward = 2000,
                GroundColor = new Color(0.45f, 0.5f, 0.3f),
                Points = new[] { new Vector2(-80, -45), new Vector2(-20, -50), new Vector2(20, -35), new Vector2(30, -8),
                                 new Vector2(60, -2), new Vector2(85, -22), new Vector2(110, 0), new Vector2(100, 38),
                                 new Vector2(58, 50), new Vector2(30, 32), new Vector2(0, 50), new Vector2(-38, 34),
                                 new Vector2(-52, 6), new Vector2(-88, 12), new Vector2(-105, -18) } },
        };

        /// <summary>Monedas según el puesto (1º, 2º, 3º, 4º) como parte del premio del circuito.</summary>
        public static readonly float[] PlaceRewardShare = { 1f, 0.6f, 0.35f, 0.15f };

        public static CarDefinition GetCar(string id)
        {
            foreach (var c in Cars) if (c.Id == id) return c;
            return null;
        }

        public static CircuitDefinition GetCircuit(string id)
        {
            foreach (var c in Circuits) if (c.Id == id) return c;
            return null;
        }

        public static CarPartDefinition GetPart(CarPart type)
        {
            foreach (var p in Parts) if (p.Type == type) return p;
            return null;
        }

        /// <summary>Costo para subir una pieza de un auto desde su nivel actual.</summary>
        public static long PartCost(CarDefinition car, CarPartDefinition part, int currentLevel)
        {
            double baseCost = Math.Max(300, car.Price * 0.25);
            return (long)Math.Round(baseCost * Math.Pow(part.CostGrowth, currentLevel - 1) / 10) * 10;
        }

        /// <summary>Los números del auto con sus piezas mejoradas.</summary>
        public static CarStats StatsFor(CarDefinition car, IList<int> partLevels)
        {
            var s = car.BaseStats;
            s.TopSpeed *= 1f + 0.06f * (Lvl(partLevels, CarPart.Engine) - 1);
            s.Accel *= 1f + 0.10f * (Lvl(partLevels, CarPart.Turbo) - 1);
            s.Handling *= 1f + 0.06f * (Lvl(partLevels, CarPart.Tires) - 1);
            s.OffroadGrip = Mathf.Min(0.95f, s.OffroadGrip + 0.05f * (Lvl(partLevels, CarPart.Suspension) - 1));
            return s;
        }

        static int Lvl(IList<int> levels, CarPart p) => levels != null && (int)p < levels.Count ? levels[(int)p] : 1;

        // ================= Taller: pintura, herramientas y mesa de trabajo =================

        /// <summary>Pinturas para el auto (gratis, se elige en la estación del auto).</summary>
        public static readonly List<PaintDefinition> Paints = new List<PaintDefinition>
        {
            new PaintDefinition { Id = "rojo", DisplayName = "Rojo rally", Color = new Color(0.78f, 0.2f, 0.17f), Stripe = true },
            new PaintDefinition { Id = "artico", DisplayName = "Camuflaje ártico", Color = new Color(0.8f, 0.84f, 0.78f) },
            new PaintDefinition { Id = "azul", DisplayName = "Azul alpino", Color = new Color(0.15f, 0.39f, 0.92f), Stripe = true },
            new PaintDefinition { Id = "verde", DisplayName = "Verde militar", Color = new Color(0.29f, 0.36f, 0.28f) },
            new PaintDefinition { Id = "crema", DisplayName = "Crema clásico", Color = new Color(0.9f, 0.87f, 0.78f), Stripe = true },
        };

        /// <summary>
        /// Herramientas del panel. Se compran una vez y se equipa una sola a la vez (su ayuda vale mientras esté equipada).
        /// </summary>
        public static readonly List<ToolDefinition> Tools = new List<ToolDefinition>
        {
            new ToolDefinition { Id = "llave", DisplayName = "Llave dinamométrica", Price = 0, Effect = ToolEffect.CheaperUpgrades,
                Bonus = "Mejoras 10% más baratas", Description = "Acero templado, calibrada para motores y culatas. Viene con el garage." },
            new ToolDefinition { Id = "analizador", DisplayName = "Analizador de encendido", Price = 1500, Effect = ToolEffect.MoreRaceCoins,
                Bonus = "+15% de monedas en carreras", Description = "Revisa turbo, mezcla y bujías antes de largar." },
            new ToolDefinition { Id = "crique", DisplayName = "Crique hidráulico", Price = 1200, Effect = ToolEffect.MoreSpares,
                Bonus = "+2 repuestos por carrera", Description = "Levanta el auto rápido para revisar y juntar piezas sueltas." },
            new ToolDefinition { Id = "soldador", DisplayName = "Soldador de taller", Price = 3200, Effect = ToolEffect.CheaperCrafting,
                Bonus = "Fabricar 25% más barato", Description = "Suelda chasis y escapes en la mesa de trabajo." },
        };

        /// <summary>
        /// Piezas que se fabrican en la mesa de trabajo con monedas y repuestos. Se fabrican una vez y
        /// quedan puestas en todos tus autos.
        /// </summary>
        public static readonly List<RecipeDefinition> Recipes = new List<RecipeDefinition>
        {
            new RecipeDefinition { Id = "admision", Category = "Motor", DisplayName = "Admisión de montaña", Coins = 900, Spares = 6,
                Bonus = "+5% velocidad y +5% aceleración", Description = "Toma de aire con filtro de alto caudal.",
                TopSpeed = 0.05f, Accel = 0.05f },
            new RecipeDefinition { Id = "frenos", Category = "Manejo", DisplayName = "Frenos ventilados de rally", Coins = 1400, Spares = 8,
                Bonus = "+10% de giro", Description = "Discos ranurados para doblar más fuerte.", Handling = 0.10f },
            new RecipeDefinition { Id = "inyeccion", Category = "Electrónica", DisplayName = "Módulo de inyección", Coins = 1800, Spares = 10,
                Bonus = "+10% aceleración", Description = "Ajusta el turbo para salir más rápido.", Accel = 0.10f },
            new RecipeDefinition { Id = "cadenas", Category = "Ruedas", DisplayName = "Cubiertas con clavos", Coins = 1100, Spares = 7,
                Bonus = "+10% fuera de la pista", Description = "Agarran en la tierra y en la nieve.", Offroad = 0.10f },
        };

        public static ToolDefinition GetTool(string id) => Tools.Find(t => t.Id == id);
        public static RecipeDefinition GetRecipe(string id) => Recipes.Find(r => r.Id == id);

        /// <summary>Suma lo de las piezas fabricadas en la mesa de trabajo.</summary>
        public static CarStats WithCrafted(CarStats s, IList<string> crafted)
        {
            if (crafted == null) return s;
            float sp = 0, ac = 0, ha = 0, of = 0;
            foreach (var id in crafted)
            {
                var r = GetRecipe(id);
                if (r == null) continue;
                sp += r.TopSpeed; ac += r.Accel; ha += r.Handling; of += r.Offroad;
            }
            s.TopSpeed *= 1f + sp;
            s.Accel *= 1f + ac;
            s.Handling *= 1f + ha;
            s.OffroadGrip = Mathf.Min(0.95f, s.OffroadGrip + of);
            return s;
        }
    }

    public class PaintDefinition
    {
        public string Id;
        public string DisplayName;
        public Color Color;
        public bool Stripe; // Lleva franjas blancas
    }

    public enum ToolEffect { CheaperUpgrades, MoreRaceCoins, MoreSpares, CheaperCrafting }

    public class ToolDefinition
    {
        public string Id;
        public string DisplayName;
        public string Bonus;
        public string Description;
        public long Price;
        public ToolEffect Effect;
    }

    public class RecipeDefinition
    {
        public string Id;
        public string Category;
        public string DisplayName;
        public string Bonus;
        public string Description;
        public long Coins;
        public int Spares;
        public float TopSpeed, Accel, Handling, Offroad; // Cuánto suma (0.05 = +5%)
    }

    /// <summary>Lo que se guarda del garage (va dentro de BuildingSave.interiorJson).</summary>
    [Serializable]
    public class GarageState
    {
        public int version = 1;
        public List<CarState> cars = new List<CarState>();
        public string selectedCarId = GarageCatalog.StarterCarId;
        public List<CircuitRecord> records = new List<CircuitRecord>();
        public int racesRun;
        public int racesWon;

        // Taller (versión 2)
        // PRUEBA: empezás con 28 repuestos para poder fabricar enseguida. Valor pensado para el juego final: 5.
        public int spares = 28;
        public List<string> tools = new List<string>();   // Herramientas compradas
        public string equippedTool = "llave";
        public List<string> crafted = new List<string>(); // Piezas fabricadas en la mesa de trabajo
    }

    [Serializable]
    public class CarState
    {
        public string carId;
        public List<int> partLevels = new List<int>(); // Un nivel por CarPart (empiezan en 1)
        public string paintId = "";                    // Pintura elegida ("" = la de fábrica)
    }

    /// <summary>Récords de contrarreloj de un circuito (en segundos; 0 = sin récord).</summary>
    [Serializable]
    public class CircuitRecord
    {
        public string circuitId;
        public float bestLap;
        public float bestTotal;
    }
}
