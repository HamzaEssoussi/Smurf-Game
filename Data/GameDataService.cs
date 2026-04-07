using Microsoft.EntityFrameworkCore;
using SmurfGameUI.Entities;

namespace SmurfGameUI.Data
{
    /// <summary>
    /// Service de données : encapsule toutes les opérations
    /// de lecture / écriture vers MagicForestDB.
    /// Utilisé par GameForm pour persister l'état du jeu.
    /// </summary>
    public class GameDataService
    {
        // ── Smurf ─────────────────────────────────────────────────────────────

        /// <summary>Sauvegarde un nouveau schtroumpf en base (début de partie).</summary>
        public static int SaveSmurf(Smurf smurf)
        {
            try
            {
                using var db = new MagicForestDbContext();
                db.Smurfs.Add(smurf);
                db.SaveChanges();
                return smurf.Id;
            }
            catch (Exception ex)
            {
                LogError("SaveSmurf", ex);
                return -1;
            }
        }

        /// <summary>Met à jour la vie et la position du schtroumpf en base.</summary>
        public static void UpdateSmurf(Smurf smurf)
        {
            try
            {
                using var db = new MagicForestDbContext();
                var existing = db.Smurfs.Find(smurf.Id);
                if (existing == null) return;
                existing.Health = smurf.Health;
                existing.X = smurf.X;
                existing.Y = smurf.Y;
                existing.IsAlive = smurf.IsAlive;
                existing.SarsaparillaCollected = smurf.SarsaparillaCollected;
                db.SaveChanges();
            }
            catch (Exception ex) { LogError("UpdateSmurf", ex); }
        }

        /// <summary>Récupère les meilleurs scores (smurfs avec le plus de Sarsaparilla).</summary>
        public static List<Smurf> GetTopScores(int top = 10)
        {
            try
            {
                using var db = new MagicForestDbContext();
                return db.Smurfs
                    .OrderByDescending(s => s.SarsaparillaCollected)
                    .Take(top)
                    .ToList();
            }
            catch (Exception ex) { LogError("GetTopScores", ex); return new(); }
        }

        // ── Items ─────────────────────────────────────────────────────────────

        /// <summary>Sauvegarde tous les items d'une session de jeu.</summary>
        public static void SaveItems(IEnumerable<Item> items)
        {
            try
            {
                using var db = new MagicForestDbContext();
                foreach (var item in items)
                {
                    if (item.Id == 0)
                        db.Add(item);         // db.Add() respecte le type concret (Berry / Potion…)
                    else
                        db.Update(item);
                }
                db.SaveChanges();
            }
            catch (Exception ex) { LogError("SaveItems", ex); }
        }

        /// <summary>Marque un item comme collecté en base.</summary>
        public static void CollectItem(Item item)
        {
            try
            {
                using var db = new MagicForestDbContext();
                var existing = db.Set<Item>().Find(item.Id);
                if (existing == null) return;
                existing.IsCollected = true;
                existing.CollectedAt = DateTime.Now;
                db.SaveChanges();
            }
            catch (Exception ex) { LogError("CollectItem", ex); }
        }

        // ── Bugs ──────────────────────────────────────────────────────────────

        /// <summary>Sauvegarde tous les bugs d'une session de jeu.</summary>
        public static void SaveBugs(IEnumerable<Bug> bugs)
        {
            try
            {
                using var db = new MagicForestDbContext();
                foreach (var bug in bugs)
                {
                    if (bug.Id == 0)
                        db.Add(bug);          // db.Add() respecte le type concret (Spider / BzzFly)
                    else
                        db.Update(bug);
                }
                db.SaveChanges();
            }
            catch (Exception ex) { LogError("SaveBugs", ex); }
        }

        // ── Session complète ──────────────────────────────────────────────────

        /// <summary>
        /// Initialise une nouvelle session de jeu en base :
        /// sauvegarde le smurf, les items et les bugs.
        /// Retourne l'Id du smurf créé.
        /// </summary>
        public static int StartGameSession(Smurf smurf, IEnumerable<Item> items, IEnumerable<Bug> bugs)
        {
            int id = SaveSmurf(smurf);
            SaveItems(items);
            SaveBugs(bugs);
            return id;
        }

        /// <summary>
        /// Termine la session : met à jour le smurf (IsAlive, Health, score).
        /// Si le smurf n'a pas encore été inséré (Id == 0), l'insère d'abord.
        /// </summary>
        public static void EndGameSession(Smurf smurf)
        {
            smurf.IsAlive = smurf.Health > 0;
            if (smurf.Id == 0)
                SaveSmurf(smurf);   // session démarrée trop tôt ou BD hors-ligne à l'init
            else
                UpdateSmurf(smurf);
        }

        // ── Utilitaire ────────────────────────────────────────────────────────

        /// <summary>Vérifie que la connexion à la base fonctionne.</summary>
        public static bool TestConnection()
        {
            try
            {
                using var db = new MagicForestDbContext();
                return db.Database.CanConnect();
            }
            catch { return false; }
        }

        private static void LogError(string method, Exception ex)
        {
            // En production, utiliser un vrai logger
            System.Diagnostics.Debug.WriteLine($"[GameDataService.{method}] {ex.Message}");
        }
    }
}
