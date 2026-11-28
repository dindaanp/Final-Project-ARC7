
using System.Collections.Generic;
using UnityEngine;

namespace RobotArena
{
    public static class ArenaValidator
    {
        public const int MinActiveCovers = 4;
        public const float MinPlayerDistance = 3f;

        // Menentukan sektor berdasarkan posisi cover
        public static int GetSector(Vector3 position)
        {
            if (position.x < 0 && position.z < 0)
                return 1;

            if (position.x >= 0 && position.z < 0)
                return 2;

            if (position.x < 0 && position.z >= 0)
                return 3;

            return 4;
        }

        public static bool ValidateCovers(
            List<GameObject> activeCovers,
            Vector3 playerSpawn,
            out string reason)
        {
            // Constraint 1: minimal 4 cover
            if (activeCovers.Count < MinActiveCovers)
            {
                reason = "Jumlah cover kurang dari 4.";
                return false;
            }

            HashSet<int> occupiedSectors = new HashSet<int>();

            foreach (GameObject cover in activeCovers)
            {
                // Constraint 2: distribusi sektor
                int sector = GetSector(cover.transform.position);
                occupiedSectors.Add(sector);

                // Constraint 3: jarak dari spawn player
                Collider collider = cover.GetComponent<Collider>();

                if (collider == null)
                {
                    reason = cover.name + " tidak memiliki Collider.";
                    return false;
                }

                // Hitung jarak horizontal ke batas collider
                Bounds bounds = collider.bounds;

                float closestX = Mathf.Clamp(
                    playerSpawn.x, bounds.min.x, bounds.max.x
                );

                float closestZ = Mathf.Clamp(
                    playerSpawn.z, bounds.min.z, bounds.max.z
                );

                float distance = Vector2.Distance(
                    new Vector2(playerSpawn.x, playerSpawn.z),
                    new Vector2(closestX, closestZ)
                );

                if (distance < MinPlayerDistance)
                {
                    reason = cover.name + " terlalu dekat dengan player.";
                    return false;
                }
            }

            // Pastikan semua sektor memiliki cover
            if (occupiedSectors.Count < 4)
            {
                reason = "Tidak semua sektor memiliki cover.";
                return false;
            }

            reason = "Layout cover valid.";
            return true;
        }
    }
}