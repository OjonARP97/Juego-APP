using System;
using System.Collections.Generic;
using UnityEngine;

namespace JuegoApp
{
    /// <summary>Rareza de un premio. Cuanto más rara, menos chance de que salga.</summary>
    public enum Rarity
    {
        Comun = 0,
        Raro = 1,
        Epico = 2,
        Legendario = 3,
    }

    /// <summary>Qué cambia una skin. Son SOLO cosas de estilo: nunca cambian ingresos, velocidad ni fuerza.</summary>
    public enum SkinKind
    {
        BuildingPaint, // Pintura de un edificio
        CarPaint,      // Pintura de los autos
        Decoration,    // Adorno arriba de un edificio
    }

    public enum DecorShape
    {
        None,
        Flag,
        Plants,
        Antenna,
        Lights,
        NeonSign,
        Statue,
    }

    public class SkinDefinition
    {
        public string Id;
        public string DisplayName;
        public SkinKind Kind;
        public Rarity Rarity;
        public Color Color;
        public DecorShape Decor = DecorShape.None;
    }

    public class ChestDefinition
    {
        public string Id;
        public string DisplayName;
        public int GemPrice;      // Precio en gemas en la tienda
        public int Items;         // Cuántos premios trae
        public float[] Odds;      // Chance de cada rareza en %, en el orden Común, Raro, Épico, Legendario (suma 100)
        public Color Color;
    }

    /// <summary>Paquete de gemas que se compra con dinero real (todavía no se cobra: es una prueba).</summary>
    public class GemPackDefinition
    {
        public string Id;
        public int Gems;
        public string PriceText;
    }

    public class MissionDefinition
    {
        public string Id;
        public string Text;       // "{0}" se reemplaza por el objetivo
        public string Key;        // Qué cuenta (ver MissionKeys)
        public long Target;       // Objetivo de prueba (el final está anotado al lado)
        public string ChestId;    // Cofre de premio
    }

    /// <summary>Nombres de lo que cuentan las misiones. Las partes del juego avisan con GameEvents.RaiseMission.</summary>
    public static class MissionKeys
    {
        public const string Build = "construir";
        public const string Upgrade = "mejorar";
        public const string CollectCoins = "recolectar";
        public const string ServeDish = "servir";
        public const string Race = "carrera";
        public const string WinRace = "ganar_carrera";
        public const string Train = "entrenar";
        public const string WinBattle = "ganar_batalla";
        public const string DefendBank = "defender";
        public const string Travel = "viajar"; // Etapa 6
    }

    /// <summary>
    /// Todos los datos de la Etapa 5: skins, cofres con sus probabilidades, paquetes de gemas y misiones.
    /// Acá se balancea. Valores de PRUEBA (baratos y rápidos); los finales están anotados al lado.
    /// </summary>
    public static class CosmeticsCatalog
    {
        /// <summary>Nivel para usar misiones y cofres. Prueba: 1. Final: 4.</summary>
        public const int UnlockLevel = 1;

        /// <summary>Cuántas misiones hay a la vez.</summary>
        public const int MissionsAtOnce = 3;

        /// <summary>Cada cuánto se renuevan las misiones. Prueba: 10 minutos. Final: 24 horas (una vez por día).</summary>
        public const double MissionRefreshSeconds = 10 * 60; // final: 24 * 3600

        /// <summary>Gemas al empezar la partida para probar los cofres. Prueba: 300. Final: 0.</summary>
        public const int TestStartGems = 300;

        /// <summary>Gemas que te devuelven si te sale una skin que ya tenías (según rareza). Igual en prueba y final.</summary>
        public static readonly int[] DuplicateGems = { 5, 15, 40, 100 };

        public static readonly string[] RarityNames = { "Común", "Raro", "Épico", "Legendario" };
        public static readonly string[] RarityColors = { "#D8D8D8", "#5FA8FF", "#C07CFF", "#FFC857" };

        public static string RarityLabel(Rarity r) => $"<color={RarityColors[(int)r]}>{RarityNames[(int)r]}</color>";

        public static string KindName(SkinKind k) =>
            k == SkinKind.BuildingPaint ? "Pintura de edificio" : k == SkinKind.CarPaint ? "Pintura de auto" : "Adorno de edificio";

        public static readonly List<SkinDefinition> Skins = new List<SkinDefinition>
        {
            // Pinturas de edificio
            new SkinDefinition { Id = "pint_arena",    DisplayName = "Pintura Arena",    Kind = SkinKind.BuildingPaint, Rarity = Rarity.Comun,      Color = new Color(0.9f, 0.82f, 0.62f) },
            new SkinDefinition { Id = "pint_menta",    DisplayName = "Pintura Menta",    Kind = SkinKind.BuildingPaint, Rarity = Rarity.Comun,      Color = new Color(0.6f, 0.9f, 0.75f) },
            new SkinDefinition { Id = "pint_celeste",  DisplayName = "Pintura Celeste",  Kind = SkinKind.BuildingPaint, Rarity = Rarity.Comun,      Color = new Color(0.55f, 0.8f, 0.95f) },
            new SkinDefinition { Id = "pint_ladrillo", DisplayName = "Pintura Ladrillo", Kind = SkinKind.BuildingPaint, Rarity = Rarity.Comun,      Color = new Color(0.7f, 0.35f, 0.25f) },
            new SkinDefinition { Id = "pint_lavanda",  DisplayName = "Pintura Lavanda",  Kind = SkinKind.BuildingPaint, Rarity = Rarity.Raro,       Color = new Color(0.72f, 0.6f, 0.92f) },
            new SkinDefinition { Id = "pint_noche",    DisplayName = "Pintura Noche",    Kind = SkinKind.BuildingPaint, Rarity = Rarity.Raro,       Color = new Color(0.15f, 0.18f, 0.35f) },
            new SkinDefinition { Id = "pint_dorada",   DisplayName = "Pintura Dorada",   Kind = SkinKind.BuildingPaint, Rarity = Rarity.Epico,      Color = new Color(1f, 0.8f, 0.25f) },
            new SkinDefinition { Id = "pint_neon",     DisplayName = "Pintura Neón",     Kind = SkinKind.BuildingPaint, Rarity = Rarity.Legendario, Color = new Color(1f, 0.2f, 0.85f) },

            // Pinturas de auto
            new SkinDefinition { Id = "auto_blanco",   DisplayName = "Auto Blanco Perla", Kind = SkinKind.CarPaint, Rarity = Rarity.Comun,      Color = new Color(0.95f, 0.95f, 0.95f) },
            new SkinDefinition { Id = "auto_plata",    DisplayName = "Auto Gris Plata",   Kind = SkinKind.CarPaint, Rarity = Rarity.Comun,      Color = new Color(0.7f, 0.72f, 0.75f) },
            new SkinDefinition { Id = "auto_lima",     DisplayName = "Auto Verde Lima",   Kind = SkinKind.CarPaint, Rarity = Rarity.Raro,       Color = new Color(0.6f, 0.95f, 0.2f) },
            new SkinDefinition { Id = "auto_negro",    DisplayName = "Auto Negro Mate",   Kind = SkinKind.CarPaint, Rarity = Rarity.Raro,       Color = new Color(0.1f, 0.1f, 0.12f) },
            new SkinDefinition { Id = "auto_violeta",  DisplayName = "Auto Violeta",      Kind = SkinKind.CarPaint, Rarity = Rarity.Epico,      Color = new Color(0.55f, 0.2f, 0.85f) },
            new SkinDefinition { Id = "auto_dorado",   DisplayName = "Auto Dorado",       Kind = SkinKind.CarPaint, Rarity = Rarity.Legendario, Color = new Color(1f, 0.78f, 0.15f) },

            // Adornos de edificio
            new SkinDefinition { Id = "deco_bandera",  DisplayName = "Bandera",           Kind = SkinKind.Decoration, Rarity = Rarity.Comun,      Color = new Color(0.45f, 0.75f, 1f),  Decor = DecorShape.Flag },
            new SkinDefinition { Id = "deco_plantas",  DisplayName = "Macetas con plantas", Kind = SkinKind.Decoration, Rarity = Rarity.Comun,    Color = new Color(0.25f, 0.65f, 0.25f), Decor = DecorShape.Plants },
            new SkinDefinition { Id = "deco_antena",   DisplayName = "Antena",            Kind = SkinKind.Decoration, Rarity = Rarity.Raro,       Color = new Color(0.8f, 0.8f, 0.85f), Decor = DecorShape.Antenna },
            new SkinDefinition { Id = "deco_luces",    DisplayName = "Luces de colores",  Kind = SkinKind.Decoration, Rarity = Rarity.Raro,       Color = new Color(1f, 0.9f, 0.3f),   Decor = DecorShape.Lights },
            new SkinDefinition { Id = "deco_neon",     DisplayName = "Cartel de neón",    Kind = SkinKind.Decoration, Rarity = Rarity.Epico,      Color = new Color(0.2f, 1f, 0.95f),  Decor = DecorShape.NeonSign },
            new SkinDefinition { Id = "deco_estatua",  DisplayName = "Estatua dorada",    Kind = SkinKind.Decoration, Rarity = Rarity.Legendario, Color = new Color(1f, 0.82f, 0.2f),  Decor = DecorShape.Statue },
        };

        // Probabilidades por rareza (Común, Raro, Épico, Legendario). Prueba = final; los precios son los que cambian.
        public static readonly List<ChestDefinition> Chests = new List<ChestDefinition>
        {
            new ChestDefinition { Id = "cofre_madera", DisplayName = "Cofre de madera", GemPrice = 20,  // final: 60
                Items = 1, Odds = new[] { 75f, 20f, 4.5f, 0.5f }, Color = new Color(0.6f, 0.4f, 0.2f) },
            new ChestDefinition { Id = "cofre_plata",  DisplayName = "Cofre de plata",  GemPrice = 50,  // final: 150
                Items = 2, Odds = new[] { 45f, 40f, 12f, 3f }, Color = new Color(0.75f, 0.78f, 0.82f) },
            new ChestDefinition { Id = "cofre_oro",    DisplayName = "Cofre de oro",    GemPrice = 100, // final: 400
                Items = 3, Odds = new[] { 0f, 55f, 35f, 10f }, Color = new Color(1f, 0.8f, 0.2f) },
        };

        // Precios finales de referencia; la tienda real (Google Play / App Store) los pone en pesos.
        public static readonly List<GemPackDefinition> GemPacks = new List<GemPackDefinition>
        {
            new GemPackDefinition { Id = "gemas_chico",   Gems = 80,   PriceText = "US$ 0,99" },
            new GemPackDefinition { Id = "gemas_mediano", Gems = 500,  PriceText = "US$ 4,99" },
            new GemPackDefinition { Id = "gemas_grande",  Gems = 1200, PriceText = "US$ 9,99" },
        };

        // Objetivos de prueba (bajos); el final va comentado al lado.
        public static readonly List<MissionDefinition> Missions = new List<MissionDefinition>
        {
            new MissionDefinition { Id = "m_construir",  Text = "Construí {0} edificios",            Key = MissionKeys.Build,        Target = 1,   ChestId = "cofre_madera" }, // final: 3
            new MissionDefinition { Id = "m_mejorar",    Text = "Mejorá edificios {0} veces",        Key = MissionKeys.Upgrade,      Target = 2,   ChestId = "cofre_madera" }, // final: 5
            new MissionDefinition { Id = "m_recolectar", Text = "Recolectá {0} monedas",             Key = MissionKeys.CollectCoins, Target = 200, ChestId = "cofre_madera" }, // final: 5000
            new MissionDefinition { Id = "m_servir",     Text = "Serví {0} platos en el restaurante", Key = MissionKeys.ServeDish,   Target = 2,   ChestId = "cofre_madera" }, // final: 10
            new MissionDefinition { Id = "m_carrera",    Text = "Terminá {0} carreras",              Key = MissionKeys.Race,         Target = 1,   ChestId = "cofre_madera" }, // final: 3
            new MissionDefinition { Id = "m_ganar",      Text = "Ganá {0} carrera contra los bots",  Key = MissionKeys.WinRace,      Target = 1,   ChestId = "cofre_plata" },  // final: 2
            new MissionDefinition { Id = "m_entrenar",   Text = "Entrená {0} tropas",                Key = MissionKeys.Train,        Target = 3,   ChestId = "cofre_madera" }, // final: 15
            new MissionDefinition { Id = "m_batalla",    Text = "Ganá {0} batalla contra una base",  Key = MissionKeys.WinBattle,    Target = 1,   ChestId = "cofre_plata" },  // final: 2
            new MissionDefinition { Id = "m_defender",   Text = "Defendé el banco {0} vez",          Key = MissionKeys.DefendBank,   Target = 1,   ChestId = "cofre_plata" },  // final: 1
            new MissionDefinition { Id = "m_viajar",     Text = "Viajá {0} vez a otra provincia o país", Key = MissionKeys.Travel, Target = 1, ChestId = "cofre_plata" },  // final: 2
        };

        /// <summary>Premio extra por completar todas las misiones de la tanda.</summary>
        public const string AllMissionsChestId = "cofre_oro";

        public static SkinDefinition GetSkin(string id) => Skins.Find(s => s.Id == id);
        public static ChestDefinition GetChest(string id) => Chests.Find(c => c.Id == id);
        public static MissionDefinition GetMission(string id) => Missions.Find(m => m.Id == id);

        public static int CountOf(Rarity r)
        {
            int n = 0;
            foreach (var s in Skins) if (s.Rarity == r) n++;
            return n;
        }

        /// <summary>Chance (en %) de que un premio del cofre sea esa skin exacta. Todas las de una rareza tienen la misma chance.</summary>
        public static float ItemOdds(ChestDefinition c, SkinDefinition s)
        {
            int n = CountOf(s.Rarity);
            return n > 0 ? c.Odds[(int)s.Rarity] / n : 0;
        }

        public static string Percent(float p) => p.ToString(p >= 10 ? "0.#" : p >= 1 ? "0.##" : "0.###",
            System.Globalization.CultureInfo.InvariantCulture).Replace(".", ",") + "%";
    }

    // ================= Lo que se guarda =================

    [Serializable]
    public class MissionSave
    {
        public string missionId;
        public long progress;
        public bool claimed;
    }

    [Serializable]
    public class ChestCount
    {
        public string chestId;
        public int count;
    }

    [Serializable]
    public class CosmeticsSave
    {
        public List<MissionSave> missions = new List<MissionSave>();
        public long missionsStartUtcTicks = 0;
        public int missionBatch = 0;          // Cuántas tandas de misiones hubo (para variar cuáles salen)
        public bool allClaimed = false;       // Ya cobró el cofre de oro por completar la tanda
        public List<ChestCount> chests = new List<ChestCount>();
        public string carSkinId = "";         // Pintura de los autos (vacío = la de fábrica)
        public int chestsOpened = 0;
        public bool startGemsGiven = false;
    }
}
