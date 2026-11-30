using UnityEngine;

namespace NextSpeed.Track
{
    /// <summary>
    /// Collectible Nitro bottle pickup (Blue = +25 Nitro, Gold = +50 Nitro) placed on tracks.
    /// Floats & spins visually and respawns automatically after being collected.
    /// </summary>
    public sealed class NitroPickup : MonoBehaviour
    {
        [SerializeField] private bool isGoldBottle;
        [SerializeField] private float respawnSeconds = 8f;
        [SerializeField] private GameObject visualRoot;

        private Collider _triggerCollider;
        private Vector3 _baseVisualLocalPos;
        private bool _isRespawning;
        private float _respawnTimer;

        public float NitroAmount => isGoldBottle ? 50f : 25f;

        private void Awake()
        {
            _triggerCollider = GetComponent<Collider>();
            if (visualRoot != null)
            {
                _baseVisualLocalPos = visualRoot.transform.localPosition;
            }
        }

        public void Configure(bool gold, GameObject visual)
        {
            isGoldBottle = gold;
            visualRoot = visual;
            if (visualRoot != null)
            {
                _baseVisualLocalPos = visualRoot.transform.localPosition;
            }
        }

        private void Update()
        {
            if (_isRespawning)
            {
                _respawnTimer -= Time.deltaTime;
                if (_respawnTimer <= 0f)
                {
                    _isRespawning = false;
                    if (_triggerCollider != null) _triggerCollider.enabled = true;
                    if (visualRoot != null) visualRoot.SetActive(true);
                }

                return;
            }

            if (visualRoot != null)
            {
                float t = Time.time;
                visualRoot.transform.Rotate(0f, 140f * Time.deltaTime, 0f, Space.Self);
                visualRoot.transform.localPosition = _baseVisualLocalPos + new Vector3(0f, Mathf.Sin(t * 3.2f) * 0.14f, 0f);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_isRespawning || other == null)
            {
                return;
            }

            Core.INitroReceiver receiver = other.GetComponentInParent<Core.INitroReceiver>();
            if (receiver == null)
            {
                return;
            }

            receiver.ReceiveNitroPickup(NitroAmount, isGoldBottle);
            _isRespawning = true;
            _respawnTimer = respawnSeconds;

            if (_triggerCollider != null) _triggerCollider.enabled = false;
            if (visualRoot != null) visualRoot.SetActive(false);
        }
    }
}
