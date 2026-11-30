using UnityEngine;

namespace NextSpeed.Garage
{
    /// <summary>
    /// Gently spins showroom turntable or showcase vehicle preview like Asphalt 9 menus.
    /// </summary>
    public sealed class ShowroomTurntableSpinner : MonoBehaviour
    {
        [SerializeField] private float degreesPerSecond = 16f;

        private void Update()
        {
            transform.Rotate(0f, degreesPerSecond * Time.deltaTime, 0f, Space.World);
        }
    }
}
