using System;
using System.Collections.Generic;
using UnityEngine;

namespace JuegoApp
{
    /// <summary>
    /// Reglas de la ciudad: construir, mejorar, recolectar. No dibuja UI,
    /// solo cambia datos y avisa con GameEvents.
    /// </summary>
    public class CityManager : MonoBehaviour
    {
        public CityGrid Grid { get; private set; }
        public Wallet Wallet { get; private set; }
        public PlayerProgress Progress { get; private set; }

        readonly List<Building> buildings = new List<Building>();
        public IReadOnlyList<Building> Buildings => buildings;

        Transform buildingsRoot;

        public void Init(CityGrid grid, Wallet wallet, PlayerProgress progress)
        {
            Grid = grid;
            Wallet = wallet;
            Progress = progress;
            buildingsRoot = new GameObject("Edificios").transform;
            buildingsRoot.SetParent(transform, false);
            grid.SetPlayerLevel(progress.Level);
            progress.LeveledUp += level =>
            {
                grid.SetPlayerLevel(level);
                int opened = System.Array.IndexOf(CityMap.RingLevels, level);
                if (opened > 0) GameEvents.RaiseToast($"¡Se abrió más terreno para construir! (nivel {level})");
            };
        }

        // ---------------- Dónde se puede construir ----------------

        /// <summary>
        /// ¿Se puede poner este edificio con esquina en (x,y)? Revisa que esté libre, que el terreno ya esté abierto
        /// para tu nivel y que el Banco Central vaya en su zona aparte (y nada más vaya ahí).
        /// </summary>
        public bool CanPlace(BuildingDefinition def, int x, int y, out string reason)
        {
            int w = def.SizeX, d = def.SizeZ;
            bool bank = def.Category == BuildingCategory.CentralBank;
            bool fort = bank || def.IsDefense; // va dentro de la fortaleza
            for (int i = 0; i < w; i++)
                for (int j = 0; j < d; j++)
                {
                    int cx = x + i, cy = y + j;
                    if (!Grid.InBounds(cx, cy)) { reason = "Fuera del mapa"; return false; }
                    bool inBankZone = CityMap.IsBankZone(cx, cy);
                    if (bank && !inBankZone) { reason = "El Banco Central va dentro de la fortaleza"; return false; }
                    if (def.IsDefense && !inBankZone) { reason = "Las defensas van dentro de la fortaleza, alrededor del banco"; return false; }
                    if (!fort && inBankZone) { reason = "La fortaleza es solo para el Banco Central y sus defensas"; return false; }
                    if (!fort)
                    {
                        int lvl = CityMap.UnlockLevelAt(cx, cy);
                        if (lvl < 0) { reason = "Ahí no se construye: es paisaje"; return false; }
                        if (lvl > Progress.Level) { reason = $"Ese terreno se abre en nivel {lvl}"; return false; }
                    }
                }
            if (!Grid.IsAreaFree(x, y, w, d)) { reason = "Ese lugar está ocupado"; return false; }
            reason = null;
            return true;
        }

        public bool CanPlace(BuildingDefinition def, int x, int y) => CanPlace(def, x, y, out _);

        /// <summary>Busca el lugar libre más cercano a (x,y) donde entre el edificio (en espiral). false si no hay.</summary>
        public bool FindFreeSpot(BuildingDefinition def, int x, int y, out Vector2Int spot)
        {
            for (int r = 0; r < CityMap.Size; r++)
                for (int dx = -r; dx <= r; dx++)
                    for (int dy = -r; dy <= r; dy++)
                    {
                        if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) != r) continue;
                        if (CanPlace(def, x + dx, y + dy)) { spot = new Vector2Int(x + dx, y + dy); return true; }
                    }
            spot = default;
            return false;
        }

        // ---------------- Calles y cercos ----------------

        /// <summary>Pone o saca una calle o un cerco (gratis). Solo en terreno abierto y sin edificios.</summary>
        public bool SetStreet(int x, int y, StreetKind kind)
        {
            if (!Grid.InBounds(x, y)) return false;
            if (kind != StreetKind.None && !CityMap.IsOpen(x, y, Progress.Level)) return false;
            if (kind != StreetKind.None && Grid.BuildingAtCell(x, y) != null) return false;
            return Grid.SetStreet(x, y, kind);
        }

        // ---------------- Felicidad del barrio ----------------

        /// <summary>
        /// Cada decoración suma felicidad a los edificios que quedan dentro de su radio (en casillas).
        /// Eso da más monedas, con un tope (BuildingCatalog.MaxHappiness).
        /// </summary>
        public void RecomputeHappiness()
        {
            foreach (var b in buildings)
            {
                if (b == null || b.Definition.IsDecoration) continue;
                int total = 0;
                foreach (var deco in buildings)
                {
                    if (deco == null || !deco.Definition.IsDecoration) continue;
                    if (Distance(b, deco) <= deco.Definition.HappinessRadius) total += deco.Definition.HappinessFor(deco.Model);
                }
                b.HappinessPercent = Mathf.Min(total, BuildingCatalog.MaxHappiness);
            }
        }

        /// <summary>Distancia en casillas entre los bordes de dos terrenos (0 si se tocan).</summary>
        static int Distance(Building a, Building b)
        {
            int ax1 = a.GridX + a.Definition.SizeX - 1, ay1 = a.GridY + a.Definition.SizeZ - 1;
            int bx1 = b.GridX + b.Definition.SizeX - 1, by1 = b.GridY + b.Definition.SizeZ - 1;
            int gx = Mathf.Max(0, Mathf.Max(b.GridX - ax1, a.GridX - bx1) - 1);
            int gy = Mathf.Max(0, Mathf.Max(b.GridY - ay1, a.GridY - by1) - 1);
            return Mathf.Max(gx, gy);
        }

        /// <summary>Cuántos edificios alcanza una decoración puesta en (x,y) (para mostrar al elegir dónde ponerla).</summary>
        public int BuildingsInRadius(BuildingDefinition deco, int x, int y)
        {
            int n = 0;
            foreach (var b in buildings)
            {
                if (b == null || b.Definition.IsDecoration) continue;
                int bx1 = b.GridX + b.Definition.SizeX - 1, by1 = b.GridY + b.Definition.SizeZ - 1;
                int gx = Mathf.Max(0, Mathf.Max(x - bx1, b.GridX - (x + deco.SizeX - 1)) - 1);
                int gy = Mathf.Max(0, Mathf.Max(y - by1, b.GridY - (y + deco.SizeZ - 1)) - 1);
                if (Mathf.Max(gx, gy) <= deco.HappinessRadius) n++;
            }
            return n;
        }

        public int CountOf(BuildingDefinition def)
        {
            int n = 0;
            foreach (var b in buildings) if (b.Definition == def) n++;
            return n;
        }

        /// <summary>¿Se puede empezar a construir este edificio? Si no, reason dice por qué.</summary>
        public bool CanStartBuilding(BuildingDefinition def, out string reason) => CanStartBuilding(def, def.DefaultModel, out reason);

        public bool CanStartBuilding(BuildingDefinition def, string model, out string reason)
        {
            if (def.ComingSoon) { reason = $"Llega en la {def.ComingSoonText}"; return false; }
            if (Progress.Level < def.UnlockLevel) { reason = $"Se desbloquea en nivel {def.UnlockLevel}"; return false; }
            var m = def.GetModel(model);
            if (m != null && Progress.Level < m.UnlockLevel) { reason = $"Ese modelo se desbloquea en nivel {m.UnlockLevel}"; return false; }
            if (CountOf(def) >= def.MaxCount) { reason = $"Máximo {def.MaxCount}"; return false; }
            if (!Wallet.CanAfford(CurrencyType.Coins, def.CostFor(model))) { reason = "No te alcanzan las monedas"; return false; }
            reason = null;
            return true;
        }

        public bool TryBuild(BuildingDefinition def, int x, int y, string model = null)
        {
            if (string.IsNullOrEmpty(model)) model = def.DefaultModel;
            if (!CanStartBuilding(def, model, out var reason)) { GameEvents.RaiseToast(reason); return false; }
            if (!CanPlace(def, x, y, out reason)) { GameEvents.RaiseToast(reason); return false; }
            if (!Wallet.TrySpend(CurrencyType.Coins, def.CostFor(model))) { GameEvents.RaiseToast("No te alcanzan las monedas"); return false; }

            Spawn(def, x, y, 1, 0, model);
            RecomputeHappiness();
            Progress.AddXp(def.BuildXp);
            GameEvents.RaiseMission(MissionKeys.Build);
            GameEvents.RaiseToast($"¡{def.DisplayName} construido! +{def.BuildXp} XP");
            GameEvents.RaiseCityChanged();
            return true;
        }

        /// <summary>Crea el edificio en la escena (sin cobrar). Se usa al construir y al cargar la partida.</summary>
        public Building Spawn(BuildingDefinition def, int x, int y, int level, double stored, string model = null)
        {
            var go = new GameObject(def.DisplayName);
            go.transform.SetParent(buildingsRoot, false);
            go.transform.position = Grid.AreaCenter(x, y, def.SizeX, def.SizeZ);
            var b = go.AddComponent<Building>();
            b.Init(def, x, y, Grid.CellSize, level, stored, model);
            if (def.Category == BuildingCategory.Restaurant) go.AddComponent<RestaurantInterior>();
            if (def.Category == BuildingCategory.Garage) go.AddComponent<GarageInterior>();
            if (def.Category == BuildingCategory.CentralBank) go.AddComponent<CentralBankInterior>();
            if (def.Category == BuildingCategory.Armory) go.AddComponent<ArmoryInterior>();
            Grid.Occupy(b, x, y, def.SizeX, def.SizeZ);
            buildings.Add(b);
            return b;
        }

        /// <summary>Arma los edificios guardados (al cargar la partida o al llegar a otra provincia o país).</summary>
        public void LoadBuildings(List<BuildingSave> saves)
        {
            if (saves == null) return;
            foreach (var bs in saves)
            {
                var def = BuildingCatalog.Get(bs.defId);
                if (def == null) continue;
                int x = bs.x, y = bs.y;
                // Si el lugar guardado ya no sirve (por ejemplo cambió el tamaño), se busca el más cercano libre
                if (!CanPlace(def, x, y))
                {
                    var target = def.Category == BuildingCategory.CentralBank ? CityMap.BankZone.position : new Vector2Int(x, y);
                    if (!FindFreeSpot(def, target.x, target.y, out var spot)) continue;
                    x = spot.x; y = spot.y;
                }
                var b = Spawn(def, x, y, bs.level, bs.stored, bs.model);
                b.SkinId = bs.skinId ?? "";
                b.DecorId = bs.decorId ?? "";
                b.Flipped = bs.flipped;
                b.RefreshLook();
                if (b.Interior != null && !string.IsNullOrEmpty(bs.interiorJson)) b.Interior.LoadState(bs.interiorJson);
            }
            RecomputeHappiness();
        }

        /// <summary>
        /// Pasa una ciudad guardada con el mapa chico de antes (20 x 20) al mapa grande de Valdoria:
        /// la corre al centro, saca el kiosco (se elimina y se devuelve lo que costó) y el banco va a su zona.
        /// Devuelve las monedas a devolver.
        /// </summary>
        public static long MigrateOldCity(List<BuildingSave> saves)
        {
            if (saves == null) return 0;
            long refund = 0;
            int shift = CityMap.Center - 10;
            for (int i = saves.Count - 1; i >= 0; i--)
            {
                var bs = saves[i];
                if (bs.defId == "kiosco") { refund += 120; saves.RemoveAt(i); continue; }
                bs.x += shift;
                bs.y += shift;
                if (bs.defId == "banco_central") { bs.x = CityMap.BankZone.x + 3; bs.y = CityMap.BankZone.y + 3; }
            }
            return refund;
        }

        /// <summary>
        /// Partida nueva: el pueblo no arranca vacío. Hay una calle principal con cruce, unas casitas,
        /// una plaza con fuente, árboles y faroles alrededor del centro, para que se vea vivo desde el primer momento.
        /// </summary>
        public void BuildStarterVillage()
        {
            int c = CityMap.Center;
            // Calles: dos avenidas a lo largo de x y tres a lo largo de y, con cruces y semáforos
            for (int k = c - 16; k < c + 16; k++)
            {
                SetStreet(k, c - 1, StreetKind.Road);
                SetStreet(k, c + 6, StreetKind.Road);
            }
            for (int k = c - 9; k <= c + 10; k++)
            {
                SetStreet(c - 9, k, StreetKind.Road);
                SetStreet(c - 1, k, StreetKind.Road);
                SetStreet(c + 8, k, StreetKind.Road);
            }

            var rnd = new System.Random(3);
            void Put(string id, int x, int y, int level = 1, string model = null)
            {
                var def = BuildingCatalog.Get(id);
                if (def != null && CanPlace(def, x, y)) Spawn(def, x, y, level, 0, model).Flipped = rnd.Next(2) == 0;
            }
            int[] lv = { 1, 2, 4, 5, 7 };
            void House(int x, int y) => Put(rnd.Next(5) == 0 ? "departamentos" : "casa", x, y, lv[rnd.Next(lv.Length)]);

            // Casas entre las calles
            foreach (var p in new[] {
                (c - 15, c), (c - 12, c), (c - 15, c + 3), (c - 12, c + 3),
                (c - 8, c), (c - 5, c), (c - 8, c + 3),
                (c + 9, c), (c + 12, c), (c + 9, c + 3), (c + 12, c + 3),
                (c - 15, c + 8), (c - 12, c + 8), (c - 7, c + 8), (c - 4, c + 8), (c + 1, c + 8), (c + 4, c + 8), (c + 10, c + 8), (c + 13, c + 8),
                (c - 15, c - 4), (c - 12, c - 4), (c - 8, c - 4), (c - 5, c - 4), (c - 8, c - 8), (c + 9, c - 8), (c + 13, c - 4),
            }) House(p.Item1, p.Item2);
            // Comercios
            Put("restaurante", c, c - 5); Put("supermercado", c + 4, c - 5); Put("taller", c + 9, c - 5);
            // Plaza con estanque helado, fuente y canteros
            Put("estanque", c + 2, c + 1, 1, "n10"); Put("plaza", c, c + 3, 1, "n6"); Put("fuente", c + 5, c + 2, 1, "n4");
            Put("parque", c + 5, c + 4, 1, "n5"); Put("cantero", c + 4, c + 1, 1, "n3"); Put("cantero", c, c + 1, 1, "n3");
            Put("estatua", c - 5, c + 4, 1, "n5"); Put("parada", c - 3, c + 1, 1, "n3");
            // Faroles en las esquinas y árboles entre las casas
            foreach (int x in new[] { c - 10, c - 2, c, c + 7, c + 9 })
                foreach (int y in new[] { c - 2, c, c + 5, c + 7 }) Put("farol", x, y, 1, "n3");
            string[] trees = { "pino", "pino", "naranjo", "frondoso" };
            string[] extras = { "cantero", "parrilla", "diarios", "bandera", "sendero", "cantero" };
            for (int k = 0; k < 40; k++)
            {
                string e = extras[rnd.Next(extras.Length)];
                Put(e, c - 15 + rnd.Next(30), c - 9 + rnd.Next(19), 1, e == "sendero" ? "n3" : e == "bandera" ? "n4" : e == "diarios" ? "n2" : "n3");
            }
            for (int k = 0; k < 520; k++)
            {
                int x = c - 17 + rnd.Next(34), y = c - 10 + rnd.Next(21);
                string t = trees[rnd.Next(trees.Length)];
                Put(t, x, y, 1, t == "naranjo" ? "n4" : t == "pino" ? (rnd.Next(2) == 0 ? "n6" : "n10") : "n6");
            }
            RecomputeHappiness();
            GameEvents.RaiseCityChanged();
        }

        /// <summary>
        /// Muda un edificio a (x,y): su terreno viejo ya tiene que estar libre (CityController.StartMove).
        /// Guarda todo lo demás (nivel, monedas juntadas, interior).
        /// </summary>
        public void MoveTo(Building b, int x, int y)
        {
            b.SetGridPosition(x, y);
            b.transform.position = Grid.AreaCenter(x, y, b.Definition.SizeX, b.Definition.SizeZ);
            Grid.Occupy(b, x, y, b.Definition.SizeX, b.Definition.SizeZ);
            RecomputeHappiness();
            GameEvents.RaiseToast($"{b.Definition.DisplayName} mudado");
            GameEvents.RaiseCityChanged();
        }

        /// <summary>
        /// Demuele un edificio: se saca del mapa y se devuelve la mitad de lo que costó construirlo
        /// (y lo que tenía juntado sin recolectar). Lo de adentro (interior) se pierde.
        /// </summary>
        public bool TryDemolish(Building b)
        {
            if (b == null) return false;
            if (b.Definition.IsDecoration) return TryRemoveDecoration(b);
            long refund = b.Definition.BuildCost / 2 + b.CollectableAmount;
            buildings.Remove(b);
            Grid.Free(b.GridX, b.GridY, b.Definition.SizeX, b.Definition.SizeZ);
            b.gameObject.SetActive(false);
            Destroy(b.gameObject);
            if (refund > 0) Wallet.Add(CurrencyType.Coins, refund);
            RecomputeHappiness();
            GameEvents.RaiseToast($"{b.Definition.DisplayName} demolido. +{refund} monedas");
            GameEvents.RaiseCityChanged();
            return true;
        }

        /// <summary>Saca una decoración (se devuelve la mitad de lo que costó).</summary>
        public bool TryRemoveDecoration(Building b)
        {
            if (b == null || !b.Definition.IsDecoration) return false;
            long refund = b.Definition.CostFor(b.Model) / 2;
            buildings.Remove(b);
            Grid.Free(b.GridX, b.GridY, b.Definition.SizeX, b.Definition.SizeZ);
            b.gameObject.SetActive(false);
            Destroy(b.gameObject);
            if (refund > 0) Wallet.Add(CurrencyType.Coins, refund);
            RecomputeHappiness();
            GameEvents.RaiseToast($"{b.Definition.DisplayName} guardada. +{refund} monedas");
            GameEvents.RaiseCityChanged();
            return true;
        }

        /// <summary>Etapa 6: saca todos los edificios de la escena (al viajar). Antes hay que guardarlos.</summary>
        public void ClearAll()
        {
            foreach (var b in buildings)
            {
                if (b == null) continue;
                Grid.Free(b.GridX, b.GridY, b.Definition.SizeX, b.Definition.SizeZ);
                b.gameObject.SetActive(false); // que no se encuentre más (Destroy recién actúa al final del cuadro)
                Destroy(b.gameObject);
            }
            buildings.Clear();
            Grid.ClearStreets();
        }

        public bool TryUpgrade(Building b)
        {
            if (b.IsMaxLevel) { GameEvents.RaiseToast("Ya está en el nivel máximo"); return false; }
            long cost = b.NextUpgradeCost;
            if (!Wallet.TrySpend(CurrencyType.Coins, cost)) { GameEvents.RaiseToast("No te alcanzan las monedas"); return false; }
            long xp = b.Definition.UpgradeXp(b.Level);
            b.LevelUp();
            Progress.AddXp(xp);
            GameEvents.RaiseMission(MissionKeys.Upgrade);
            GameEvents.RaiseToast($"{b.Definition.DisplayName} subió a nivel {b.Level}. +{xp} XP");
            GameEvents.RaiseCityChanged();
            return true;
        }

        public long Collect(Building b)
        {
            long amount = b.Collect();
            if (amount > 0)
            {
                Wallet.Add(CurrencyType.Coins, amount);
                Progress.AddXp(Math.Max(1, amount / 20));
                GameEvents.RaiseMission(MissionKeys.CollectCoins, amount);
            }
            return amount;
        }

        public long CollectAll()
        {
            long total = 0;
            foreach (var b in buildings) total += Collect(b);
            GameEvents.RaiseToast(total > 0 ? $"+{total} monedas" : "Todavía no hay monedas para recolectar");
            return total;
        }

        /// <summary>Avanza el tiempo en todos los edificios (cada frame y también el tiempo offline).</summary>
        public void Tick(double seconds)
        {
            foreach (var b in buildings) b.Tick(seconds);
        }

        public long TotalIncomePerMinute()
        {
            float total = 0;
            foreach (var b in buildings) total += b.IncomePerMinute;
            return (long)total;
        }

        public Building BuildingAt(int x, int y)
        {
            foreach (var b in buildings)
            {
                if (x >= b.GridX && x < b.GridX + b.Definition.SizeX && y >= b.GridY && y < b.GridY + b.Definition.SizeZ) return b;
            }
            return null;
        }
    }
}
