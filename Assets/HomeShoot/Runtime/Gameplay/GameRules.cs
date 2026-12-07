// HomeShoot — règles du jeu en logique pure (aucun objet Unity) : difficulté, vagues, arme, vie, score.
// Tout ce fichier est testé hors Unity (Tests/EditMode/GameRulesTests.cs). Les valeurs sont des choix de
// conception à ajuster après les essais sur casque (confort, lisibilité des projectiles).
using System;
using HomeShoot.Core;
using UnityEngine;

namespace HomeShoot.Gameplay
{
    /// <summary>Paramètres qui dépendent de la difficulté choisie.</summary>
    public struct DifficultyProfile
    {
        public Difficulty Level;
        public int PlayerHealth;
        public float EnemyHealthMul;
        /// <summary>Vitesse des projectiles ennemis (m/s). Volontairement lente : on doit pouvoir esquiver.</summary>
        public float ProjectileSpeed;
        /// <summary>Durée de l'avertissement (œil qui s'allume, son de charge) avant un tir ennemi.</summary>
        public float TelegraphSeconds;
        public float FireCooldownMul;
        /// <summary>Part du nombre maximal d'ennemis simultanés autorisé par la pièce.</summary>
        public float ConcurrencyMul;
        public float ScoreMul;

        public static DifficultyProfile For(Difficulty d)
        {
            switch (d)
            {
                case Difficulty.Easy:
                    return new DifficultyProfile { Level = d, PlayerHealth = 6, EnemyHealthMul = 0.8f, ProjectileSpeed = 2.2f, TelegraphSeconds = 1.0f, FireCooldownMul = 1.4f, ConcurrencyMul = 0.6f, ScoreMul = 0.75f };
                case Difficulty.Hard:
                    return new DifficultyProfile { Level = d, PlayerHealth = 4, EnemyHealthMul = 1.25f, ProjectileSpeed = 3.8f, TelegraphSeconds = 0.55f, FireCooldownMul = 0.75f, ConcurrencyMul = 1.0f, ScoreMul = 1.5f };
                default:
                    return new DifficultyProfile { Level = Difficulty.Normal, PlayerHealth = 5, EnemyHealthMul = 1.0f, ProjectileSpeed = 3.0f, TelegraphSeconds = 0.75f, FireCooldownMul = 1.0f, ConcurrencyMul = 0.8f, ScoreMul = 1.0f };
            }
        }

        public static string DisplayName(Difficulty d) => d == Difficulty.Easy ? "Facile" : d == Difficulty.Hard ? "Difficile" : "Normal";
    }

    public enum EnemyKind
    {
        Robot = 0,
        Drone = 1,
        /// <summary>Robot qui sort d'un portail ouvert sur un mur réel.</summary>
        PortalRobot = 2,
    }

    /// <summary>Contenu d'une vague.</summary>
    public struct WaveSpec
    {
        public int Number;
        public int Robots;
        public int Drones;
        public int PortalRobots;
        public int MaxConcurrent;
        public float SpawnInterval;
        public int RobotHealth;
        public int DroneHealth;
        /// <summary>Délai minimal entre deux tirs d'un même ennemi.</summary>
        public float FireCooldown;
        public int Total => Robots + Drones + PortalRobots;
    }

    public static class WavePlan
    {
        public const int TotalWaves = 8;

        /// <summary>
        /// Construit la vague <paramref name="number"/> (1..8). <paramref name="roomMaxEnemies"/> vient du
        /// SpawnPlanner (surface réellement utilisable) ; <paramref name="portalSpots"/> = 0 désactive les portails ;
        /// sans sol libre (<paramref name="groundSpawns"/> = false), tous les ennemis sont des drones.
        /// </summary>
        public static WaveSpec Build(int number, DifficultyProfile diff, int roomMaxEnemies, int portalSpots, bool groundSpawns = true)
        {
            number = Mathf.Clamp(number, 1, TotalWaves);
            int ground = 2 + number;                       // 3 .. 10
            int drones = number >= 3 ? (number - 1) / 2 : 0; // 0,0,1,1,2,2,3,3
            int portal = 0;
            if (number >= 4 && portalSpots > 0)
            {
                portal = ground / 3;
                ground -= portal;
            }
            if (!groundSpawns)
            {
                drones += ground + portal;
                ground = 0;
                portal = 0;
            }
            int cap = Mathf.Max(1, Mathf.RoundToInt(Mathf.Min(roomMaxEnemies, 2 + number / 2) * diff.ConcurrencyMul));
            cap = Mathf.Clamp(cap, 1, Mathf.Max(1, roomMaxEnemies));
            return new WaveSpec
            {
                Number = number,
                Robots = ground,
                Drones = drones,
                PortalRobots = portal,
                MaxConcurrent = cap,
                SpawnInterval = Mathf.Max(1.0f, 2.6f - 0.18f * number),
                RobotHealth = Mathf.Max(1, Mathf.RoundToInt((3 + (number >= 6 ? 1 : 0)) * diff.EnemyHealthMul)),
                DroneHealth = Mathf.Max(1, Mathf.RoundToInt(2 * diff.EnemyHealthMul)),
                FireCooldown = Mathf.Max(1.4f, (3.6f - 0.18f * number) * diff.FireCooldownMul),
            };
        }

        /// <summary>Ordre d'apparition déterministe d'une vague (mélange des types, drones jamais en premier).</summary>
        public static EnemyKind[] SpawnOrder(WaveSpec w, int seed)
        {
            var list = new EnemyKind[w.Total];
            int i = 0;
            for (int k = 0; k < w.Robots; k++) list[i++] = EnemyKind.Robot;
            for (int k = 0; k < w.PortalRobots; k++) list[i++] = EnemyKind.PortalRobot;
            for (int k = 0; k < w.Drones; k++) list[i++] = EnemyKind.Drone;
            var rng = new System.Random(seed);
            for (int k = list.Length - 1; k > 1; k--) // l'indice 0 reste un robot au sol : début de vague lisible
            {
                int j = 1 + rng.Next(k);
                (list[k], list[j]) = (list[j], list[k]);
            }
            return list;
        }
    }

    /// <summary>Arme du joueur : tir automatique tant que la gâchette est tenue, avec surchauffe.</summary>
    public sealed class BlasterHeat
    {
        public const float ShotInterval = 0.16f;
        public const float HeatPerShot = 0.085f;
        public const float CoolDelay = 0.25f;
        public const float CoolRate = 0.5f;
        public const float OverheatCoolRate = 0.6f;
        /// <summary>Après une surchauffe, l'arme se débloque sous ce niveau.</summary>
        public const float RecoverLevel = 0.3f;

        public float Heat { get; private set; }
        public bool Overheated { get; private set; }
        float _sinceShot = 99f;
        float _cooldown;

        public event Action OnOverheat;
        public event Action OnRecovered;

        /// <summary>Avance le temps ; renvoie true si un tir part à cette image.</summary>
        public bool Tick(float dt, bool triggerHeld)
        {
            _cooldown -= dt;
            _sinceShot += dt;
            if (Overheated)
            {
                Heat = Mathf.Max(0f, Heat - OverheatCoolRate * dt);
                if (Heat <= RecoverLevel) { Overheated = false; OnRecovered?.Invoke(); }
                return false;
            }
            if (triggerHeld && _cooldown <= 0f)
            {
                _cooldown = ShotInterval;
                _sinceShot = 0f;
                Heat += HeatPerShot;
                if (Heat >= 1f)
                {
                    Heat = 1f;
                    Overheated = true;
                    OnOverheat?.Invoke();
                }
                return true;
            }
            if (_sinceShot > CoolDelay) Heat = Mathf.Max(0f, Heat - CoolRate * dt);
            return false;
        }

        public void Reset() { Heat = 0f; Overheated = false; _cooldown = 0f; _sinceShot = 99f; }
    }

    /// <summary>Vie du joueur, avec un court temps d'invulnérabilité après chaque coup (pas de rafale injuste).</summary>
    public sealed class PlayerHealth
    {
        public const float InvulnerableSeconds = 1.0f;
        public int Max { get; private set; }
        public int Current { get; private set; }
        public bool IsDead => Current <= 0;
        /// <summary>En tutoriel : les coups sont signalés mais n'enlèvent pas de vie.</summary>
        public bool Invincible;
        public int HitsTaken { get; private set; }
        float _lastHit = -99f;

        public PlayerHealth(int max) { Reset(max); }

        public void Reset(int max) { Max = Mathf.Max(1, max); Current = Max; HitsTaken = 0; _lastHit = -99f; }

        /// <summary>Applique un coup au temps <paramref name="now"/>. Renvoie true si le coup compte.</summary>
        public bool Hit(int damage, float now)
        {
            if (IsDead || now - _lastHit < InvulnerableSeconds) return false;
            _lastHit = now;
            HitsTaken++;
            if (!Invincible) Current = Mathf.Max(0, Current - Mathf.Max(1, damage));
            return true;
        }

        public void Heal(int amount) { if (!IsDead) Current = Mathf.Min(Max, Current + amount); }
    }

    /// <summary>Score : points par ennemi, multiplicateur d'enchaînement, bonus de vague et de victoire.</summary>
    public sealed class ScoreKeeper
    {
        public const float ComboWindow = 3f;
        public const int MaxCombo = 4;

        public int Score { get; private set; }
        public int Combo { get; private set; } = 1;
        public int Kills { get; private set; }
        public int ShotsFired { get; private set; }
        public int ShotsHit { get; private set; }
        public float Accuracy => ShotsFired == 0 ? 0f : (float)ShotsHit / ShotsFired;
        readonly float _mul;
        float _lastKill = -99f;

        public ScoreKeeper(float difficultyMul) { _mul = difficultyMul; }

        public static int BasePoints(EnemyKind k) => k == EnemyKind.Drone ? 150 : 100;

        public void RegisterShot(bool hit) { ShotsFired++; if (hit) ShotsHit++; }

        public int RegisterKill(EnemyKind k, float now)
        {
            Combo = now - _lastKill <= ComboWindow ? Mathf.Min(MaxCombo, Combo + 1) : 1;
            _lastKill = now;
            Kills++;
            return Add(BasePoints(k) * Combo);
        }

        public int RegisterProjectileDestroyed() => Add(25);

        public int RegisterWaveCleared(int wave, bool noDamage) => Add(250 * wave + (noDamage ? 500 : 0));

        public int RegisterVictory(int healthLeft) => Add(500 * Mathf.Max(0, healthLeft));

        /// <summary>Le multiplicateur retombe à 1 quand la fenêtre est passée (affichage).</summary>
        public void Tick(float now) { if (Combo > 1 && now - _lastKill > ComboWindow) Combo = 1; }

        int Add(int basePts)
        {
            int pts = Mathf.RoundToInt(basePts * _mul);
            Score += pts;
            return pts;
        }
    }

    public enum TutorialStep
    {
        ShootTargets = 0,
        Overheat = 1,
        DefeatTrainingRobot = 2,
        PauseAndResume = 3,
        Done = 4,
    }

    /// <summary>Déroulé du tutoriel, piloté par des événements de jeu.</summary>
    public sealed class TutorialScript
    {
        public const int TargetCount = 3;
        public TutorialStep Step { get; private set; } = TutorialStep.ShootTargets;
        public int TargetsLeft { get; private set; } = TargetCount;
        bool _paused;

        public event Action<TutorialStep> StepChanged;

        public void TargetDestroyed() { if (Step == TutorialStep.ShootTargets && --TargetsLeft <= 0) Advance(); }
        public void Overheated() { if (Step == TutorialStep.Overheat) Advance(); }
        public void TrainingRobotDestroyed() { if (Step == TutorialStep.DefeatTrainingRobot) Advance(); }
        public void PauseOpened() { if (Step == TutorialStep.PauseAndResume) _paused = true; }
        public void Resumed() { if (Step == TutorialStep.PauseAndResume && _paused) Advance(); }

        void Advance()
        {
            Step = (TutorialStep)Math.Min((int)Step + 1, (int)TutorialStep.Done);
            StepChanged?.Invoke(Step);
        }

        public static string Instruction(TutorialStep s, string fire, string menu)
        {
            switch (s)
            {
                case TutorialStep.ShootTargets:
                    return $"Visez avec la manette et tirez avec {fire} sur les 3 cibles vertes.";
                case TutorialStep.Overheat:
                    return $"Maintenez {fire} jusqu'à la surchauffe (barre rouge sur l'arme). Relâchez : l'arme refroidit, puis repart.";
                case TutorialStep.DefeatTrainingRobot:
                    return "Un robot d'entraînement arrive. Son œil s'allume avant chaque tir : esquivez en vous décalant, " +
                           "abritez-vous derrière un meuble, ou détruisez le projectile. Puis détruisez le robot.\n(Vous ne perdez pas de vie ici.)";
                case TutorialStep.PauseAndResume:
                    return $"Appuyez sur {menu} pour mettre le jeu en pause, puis choisissez « Reprendre ».";
                default:
                    return "Tutoriel terminé !";
            }
        }
    }

    public static class CombatMath
    {
        /// <summary>Distance d'un point à un segment 3D.</summary>
        public static float DistancePointSegment(Vector3 p, Vector3 a, Vector3 b)
        {
            var ab = b - a;
            float len2 = Vector3.Dot(ab, ab);
            float t = len2 < 1e-8f ? 0f : Mathf.Clamp01(Vector3.Dot(p - a, ab) / len2);
            return (p - (a + ab * t)).magnitude;
        }

        /// <summary>Distance minimale entre deux segments 3D (approximation par échantillonnage, suffisante ici).</summary>
        public static float SegmentSegmentDistance(Vector3 a0, Vector3 a1, Vector3 b0, Vector3 b1, int samples = 8)
        {
            float best = float.MaxValue;
            for (int i = 0; i <= samples; i++)
            {
                var p = Vector3.Lerp(a0, a1, i / (float)samples);
                best = Mathf.Min(best, DistancePointSegment(p, b0, b1));
            }
            return best;
        }

        /// <summary>
        /// Corps du joueur modélisé par une capsule verticale sous la tête : de la tête à 55 cm plus bas
        /// (tronc), rayon 20 cm. Les jambes ne sont pas visées : les projectiles arrivent à hauteur de buste.
        /// </summary>
        public static bool HitsPlayer(Vector3 from, Vector3 to, Vector3 head, float projectileRadius)
        {
            var top = head;
            var bottom = head - new Vector3(0f, 0.55f, 0f);
            return SegmentSegmentDistance(from, to, top, bottom) <= 0.2f + projectileRadius;
        }
    }
}
