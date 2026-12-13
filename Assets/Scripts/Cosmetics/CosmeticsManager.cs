using System;
using System.Collections.Generic;
using UnityEngine;

namespace JuegoApp
{
    /// <summary>
    /// Etapa 5: misiones, cofres y skins. Lleva la cuenta de las misiones, guarda los cofres sin abrir,
    /// abre cofres (con las probabilidades de CosmeticsCatalog) y pone las skins en edificios y autos.
    /// Nada de esto da ventajas: las skins solo cambian cómo se ven las cosas.
    /// </summary>
    public class CosmeticsManager
    {
        readonly CosmeticsSave state;
        readonly List<string> owned;
        readonly Wallet wallet;
        readonly PlayerProgress progress;
        readonly System.Random rng = new System.Random();

        /// <summary>Se dispara cuando cambia algo (misiones, cofres, skins).</summary>
        public event Action Changed;

        public CosmeticsManager(CosmeticsSave state, List<string> ownedSkins, Wallet wallet, PlayerProgress progress)
        {
            this.state = state ?? new CosmeticsSave();
            owned = ownedSkins ?? new List<string>();
            this.wallet = wallet;
            this.progress = progress;
            GameEvents.MissionProgress += OnMissionProgress;

            if (!this.state.startGemsGiven)
            {
                this.state.startGemsGiven = true;
                wallet.Add(CurrencyType.Gems, CosmeticsCatalog.TestStartGems);
            }
            RefreshMissionsIfDue();
        }

        public CosmeticsSave State => state;
        public List<string> OwnedSkins => owned;
        public bool Unlocked => progress.Level >= CosmeticsCatalog.UnlockLevel;

        // ================= Misiones =================

        public IReadOnlyList<MissionSave> Missions => state.missions;

        public double SecondsToNewMissions
        {
            get
            {
                var start = new DateTime(state.missionsStartUtcTicks, DateTimeKind.Utc);
                return Math.Max(0, (start.AddSeconds(CosmeticsCatalog.MissionRefreshSeconds) - DateTime.UtcNow).TotalSeconds);
            }
        }

        /// <summary>Si ya pasó el tiempo, arma una tanda nueva de misiones.</summary>
        public void RefreshMissionsIfDue()
        {
            if (state.missions.Count == 0 || state.missionsStartUtcTicks == 0 || SecondsToNewMissions <= 0) NewMissions();
        }

        /// <summary>Arma 3 misiones nuevas distintas (cambian en cada tanda).</summary>
        public void NewMissions()
        {
            state.missionBatch++;
            var pool = new List<MissionDefinition>(CosmeticsCatalog.Missions);
            var r = new System.Random(state.missionBatch * 7919);
            state.missions.Clear();
            for (int i = 0; i < CosmeticsCatalog.MissionsAtOnce && pool.Count > 0; i++)
            {
                int k = r.Next(pool.Count);
                state.missions.Add(new MissionSave { missionId = pool[k].Id });
                pool.RemoveAt(k);
            }
            state.missionsStartUtcTicks = DateTime.UtcNow.Ticks;
            state.allClaimed = false;
            Changed?.Invoke();
        }

        void OnMissionProgress(string key, long amount)
        {
            if (amount <= 0) return;
            bool changed = false;
            foreach (var m in state.missions)
            {
                var def = CosmeticsCatalog.GetMission(m.missionId);
                if (def == null || def.Key != key || m.progress >= def.Target) continue;
                m.progress = Math.Min(def.Target, m.progress + amount);
                changed = true;
                if (m.progress >= def.Target)
                    GameEvents.RaiseToast($"¡Misión cumplida: {MissionText(def)}! Buscá tu cofre en Misiones");
            }
            if (changed) Changed?.Invoke();
        }

        public static string MissionText(MissionDefinition d) => string.Format(d.Text, d.Target);

        public bool IsDone(MissionSave m)
        {
            var def = CosmeticsCatalog.GetMission(m.missionId);
            return def != null && m.progress >= def.Target;
        }

        public bool ReadyToClaim(MissionSave m) => IsDone(m) && !m.claimed;

        public bool AllDone
        {
            get
            {
                if (state.missions.Count == 0) return false;
                foreach (var m in state.missions) if (!m.claimed) return false;
                return true;
            }
        }

        /// <summary>¿Hay algún premio para cobrar? (para avisar en el botón de la ciudad)</summary>
        public bool AnyReward
        {
            get
            {
                foreach (var m in state.missions) if (ReadyToClaim(m)) return true;
                return AllDone && !state.allClaimed;
            }
        }

        public bool Claim(MissionSave m)
        {
            if (!ReadyToClaim(m)) return false;
            var def = CosmeticsCatalog.GetMission(m.missionId);
            m.claimed = true;
            AddChest(def.ChestId, 1);
            GameEvents.RaiseToast($"¡Ganaste un {CosmeticsCatalog.GetChest(def.ChestId).DisplayName}!");
            Changed?.Invoke();
            return true;
        }

        public bool ClaimAllBonus()
        {
            if (!AllDone || state.allClaimed) return false;
            state.allClaimed = true;
            AddChest(CosmeticsCatalog.AllMissionsChestId, 1);
            GameEvents.RaiseToast($"¡Completaste todas! Ganaste un {CosmeticsCatalog.GetChest(CosmeticsCatalog.AllMissionsChestId).DisplayName}");
            Changed?.Invoke();
            return true;
        }

        // ================= Cofres =================

        public int ChestCount(ChestDefinition c)
        {
            var e = state.chests.Find(x => x.chestId == c.Id);
            return e != null ? e.count : 0;
        }

        void AddChest(string id, int n)
        {
            var e = state.chests.Find(x => x.chestId == id);
            if (e == null) { e = new ChestCount { chestId = id }; state.chests.Add(e); }
            e.count += n;
        }

        public bool BuyChest(ChestDefinition c)
        {
            if (!Unlocked) { GameEvents.RaiseToast($"Se desbloquea en nivel {CosmeticsCatalog.UnlockLevel}"); return false; }
            if (!wallet.TrySpend(CurrencyType.Gems, c.GemPrice)) { GameEvents.RaiseToast("No te alcanzan las gemas"); return false; }
            AddChest(c.Id, 1);
            GameEvents.RaiseToast($"Compraste un {c.DisplayName}");
            Changed?.Invoke();
            return true;
        }

        /// <summary>Abre un cofre que tengas guardado. Devuelve el texto de lo que salió (o null si no tenías).</summary>
        public string OpenChest(ChestDefinition c)
        {
            var e = state.chests.Find(x => x.chestId == c.Id);
            if (e == null || e.count <= 0) { GameEvents.RaiseToast("No tenés ese cofre"); return null; }
            e.count--;
            state.chestsOpened++;

            var lines = new List<string>();
            for (int i = 0; i < c.Items; i++)
            {
                var skin = Roll(c);
                if (owned.Contains(skin.Id))
                {
                    int gems = CosmeticsCatalog.DuplicateGems[(int)skin.Rarity];
                    wallet.Add(CurrencyType.Gems, gems);
                    lines.Add($"{CosmeticsCatalog.RarityLabel(skin.Rarity)} {skin.DisplayName} (repetida: +{gems} gemas)");
                }
                else
                {
                    owned.Add(skin.Id);
                    lines.Add($"{CosmeticsCatalog.RarityLabel(skin.Rarity)} {skin.DisplayName} <color=#7CFC7C>¡NUEVA!</color>");
                }
            }
            string text = $"{c.DisplayName}: " + string.Join("\n", lines);
            Debug.Log("[Juego] Cofre abierto: " + text);
            Changed?.Invoke();
            GameManager.Instance?.Save();
            return text;
        }

        /// <summary>Sortea un premio: primero la rareza según las probabilidades del cofre, después una skin de esa rareza.</summary>
        SkinDefinition Roll(ChestDefinition c)
        {
            double x = rng.NextDouble() * 100.0;
            int rarity = 0;
            double acc = 0;
            for (int i = 0; i < c.Odds.Length; i++)
            {
                if (c.Odds[i] <= 0) continue;
                rarity = i;
                acc += c.Odds[i];
                if (x < acc) break;
            }
            var pool = CosmeticsCatalog.Skins.FindAll(s => (int)s.Rarity == rarity);
            return pool[rng.Next(pool.Count)];
        }

        /// <summary>
        /// Compra de gemas con dinero real. TODAVÍA NO COBRA: en el boceto las gemas se dan gratis para probar.
        /// Para cobrar de verdad hay que conectar Google Play Billing / App Store (Unity IAP) acá.
        /// </summary>
        public void BuyGemPackTest(GemPackDefinition p)
        {
            wallet.Add(CurrencyType.Gems, p.Gems);
            GameEvents.RaiseToast($"+{p.Gems} gemas (prueba: no se cobró nada)");
            Changed?.Invoke();
        }

        // ================= Skins =================

        public bool Owns(string skinId) => owned.Contains(skinId);

        public List<SkinDefinition> OwnedOfKind(SkinKind k)
        {
            var list = new List<SkinDefinition>();
            foreach (var s in CosmeticsCatalog.Skins) if (s.Kind == k && owned.Contains(s.Id)) list.Add(s);
            return list;
        }

        /// <summary>Pone (o saca, con "") una pintura o un adorno en un edificio.</summary>
        public bool ApplyToBuilding(Building b, SkinKind kind, string skinId)
        {
            if (b == null) return false;
            if (!string.IsNullOrEmpty(skinId) && (!Owns(skinId) || CosmeticsCatalog.GetSkin(skinId)?.Kind != kind)) return false;
            if (kind == SkinKind.BuildingPaint) b.SkinId = skinId;
            else if (kind == SkinKind.Decoration) b.DecorId = skinId;
            else return false;
            b.RefreshLook();
            Changed?.Invoke();
            return true;
        }

        public bool SetCarSkin(string skinId)
        {
            if (!string.IsNullOrEmpty(skinId) && (!Owns(skinId) || CosmeticsCatalog.GetSkin(skinId)?.Kind != SkinKind.CarPaint)) return false;
            state.carSkinId = skinId ?? "";
            Changed?.Invoke();
            return true;
        }

        /// <summary>Color con el que se ve tu auto en la carrera (la pintura elegida o la de fábrica).</summary>
        public Color CarColor(Color factory)
        {
            var s = CosmeticsCatalog.GetSkin(state.carSkinId);
            return s != null ? s.Color : factory;
        }

        // ================= Para la prueba automática =================

        public void DebugGiveChest(string id, int n) { AddChest(id, n); Changed?.Invoke(); }
        public void DebugGiveSkin(string id) { if (!owned.Contains(id)) owned.Add(id); Changed?.Invoke(); }
    }
}
