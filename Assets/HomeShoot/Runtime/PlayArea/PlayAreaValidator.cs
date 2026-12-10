// HomeShoot — validation de la zone jouable avant de lancer une partie. Logique pure, testée.
using System.Collections.Generic;
using HomeShoot.Room;
using UnityEngine;

namespace HomeShoot.PlayArea
{
    public sealed class PlayAreaReport
    {
        public bool CanPlay;
        public PlayStyle RecommendedStyle;
        public float WalkableArea;
        public float SpawnArea;
        public int PortalSpots;
        public int MaxEnemies;
        public bool PlayerInsideArea;
        public readonly List<string> Errors = new List<string>();
        public readonly List<string> Warnings = new List<string>();

        public string ToText()
        {
            var lines = new List<string>
            {
                $"Surface praticable : {WalkableArea:0.0} m²   Zone d'apparition : {SpawnArea:0.0} m²",
                $"Portails muraux possibles : {PortalSpots}   Ennemis simultanés max : {MaxEnemies}",
                $"Mode conseillé : {(RecommendedStyle == PlayStyle.Stationary ? "sur place" : "déplacements dans la pièce")}",
            };
            foreach (var e in Errors) lines.Add("<color=#FF6060>x " + e + "</color>");
            foreach (var w in Warnings) lines.Add("<color=#FFD060>! " + w + "</color>");
            return string.Join("\n", lines);
        }
    }

    public static class PlayAreaValidator
    {
        public const float MinRoomScaleArea = 4.0f;

        public static PlayAreaReport Validate(RoomModel room, PlayAreaGrid grid, SpawnPlanner planner, Vector2 playerPos)
        {
            var r = new PlayAreaReport
            {
                WalkableArea = grid.WalkableArea,
                SpawnArea = planner.SpawnCellCount * grid.CellArea,
                PortalSpots = planner.PortalSpots.Count,
                MaxEnemies = planner.MaxConcurrentEnemies(),
            };
            r.RecommendedStyle = r.WalkableArea >= MinRoomScaleArea ? PlayStyle.RoomScale : PlayStyle.Stationary;

            var cell = grid.WorldToCell(playerPos);
            r.PlayerInsideArea = grid.IsWalkable(cell);
            if (!r.PlayerInsideArea)
                r.Errors.Add("Vous n'êtes pas dans la zone praticable : placez-vous sur un sol dégagé.");
            if (planner.ReachableCellCount == 0)
                r.Errors.Add("Aucune zone praticable autour de vous.");
            if (!planner.GroundSpawnAvailable)
            {
                if (planner.AirSpawnArea >= SpawnPlanner.MinAirSpawnArea)
                    r.Warnings.Add("Peu de sol dégagé : les robots sont remplacés par des drones volants, qui peuvent apparaître plus près (1 m minimum).");
                else
                    r.Errors.Add("Pas assez de place pour faire apparaître des ennemis. Retirez des zones interdites ou agrandissez l'arène.");
            }

            if (planner.Style == PlayStyle.RoomScale && r.WalkableArea < MinRoomScaleArea)
                r.Warnings.Add("Espace réduit : le mode « sur place » est conseillé.");
            if (room.CountObstacles(ObstacleCategory.Unknown) > 0)
                r.Warnings.Add("Des objets non identifiés sont traités comme obstacles.");
            if (r.PortalSpots == 0 && room.HasRealWalls)
                r.Warnings.Add("Aucun mur assez dégagé pour un portail : les robots arriveront par le sol.");
            r.Warnings.Add("Les personnes, animaux et objets déplacés ne sont pas détectés : gardez la zone dégagée.");

            r.CanPlay = r.Errors.Count == 0;
            return r;
        }
    }
}
