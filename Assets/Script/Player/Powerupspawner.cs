
using UnityEngine;

namespace RobotArena
{
    public class PowerUpSpawner : MonoBehaviour
    {
        [SerializeField] private PowerUpPickup pickupPrefab;

        [SerializeField]
        private PowerUpType[] possibleTypes =
        {
            PowerUpType.Heal,
            PowerUpType.Speed
        };

        [SerializeField] private float respawnDelay = 20f;
        [SerializeField] private float heightOffset = 0.6f;

        private PowerUpPickup currentPickup;

        // Dipanggil setiap kali spawner diaktifkan
        private void OnEnable()
        {
            Spawn();
        }

        // Dipanggil setiap kali spawner dinonaktifkan
        private void OnDisable()
        {
            CancelInvoke(nameof(Spawn));

            if (currentPickup != null)
            {
                currentPickup.gameObject.SetActive(false);
                Destroy(currentPickup.gameObject);
                currentPickup = null;
            }
        }

        private void Spawn()
        {
            if (!isActiveAndEnabled)
                return;

            if (currentPickup != null)
                return;

            if (pickupPrefab == null ||
                possibleTypes == null ||
                possibleTypes.Length == 0)
            {
                Debug.LogWarning(
                    "[POWER UP] Pickup Prefab atau daftar jenis belum diisi.",
                    this
                );

                return;
            }

            PowerUpType chosen = possibleTypes[
                Random.Range(0, possibleTypes.Length)
            ];

            Vector3 pos =
                transform.position + Vector3.up * heightOffset;

            currentPickup = Instantiate(
                pickupPrefab,
                pos,
                Quaternion.identity
            );

            currentPickup.Initialize(chosen, this);
        }

        public void NotifyTaken()
        {
            currentPickup = null;

            CancelInvoke(nameof(Spawn));

            if (isActiveAndEnabled)
            {
                Invoke(nameof(Spawn), respawnDelay);
            }
        }

        // Dipanggil ArenaGenerator
        public void SetRespawnDelay(float delay)
        {
            respawnDelay = Mathf.Max(1f, delay);

            // Perbarui timer jika sedang menunggu respawn
            if (IsInvoking(nameof(Spawn)))
            {
                CancelInvoke(nameof(Spawn));

                if (isActiveAndEnabled)
                    Invoke(nameof(Spawn), respawnDelay);
            }
        }

        public float RespawnDelay
        {
            get { return respawnDelay; }
        }
    }
}