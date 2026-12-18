using UnityEngine;

namespace RecordedRoom.Gameplay
{
    /// <summary>"그것"이 배회할 때 들르는 지점.</summary>
    public class WanderPoint : MonoBehaviour
    {
        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.6f, 0.3f, 1f, 0.6f);
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.1f, 0.25f);
        }
    }
}
