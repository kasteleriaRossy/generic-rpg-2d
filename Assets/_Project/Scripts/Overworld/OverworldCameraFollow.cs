using UnityEngine;

namespace RpgProject.Overworld
{
    /// <summary>
    /// Smoothly tracks the Overworld player in LateUpdate, clamped within the map bounds.
    /// </summary>
    public sealed class OverworldCameraFollow : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private float smoothSpeed = 8f;
        [SerializeField] private Vector2 minBounds = new(-6f, -5f);
        [SerializeField] private Vector2 maxBounds = new(6f, 5f);

        public void Configure(Transform followTarget, Vector2 min, Vector2 max)
        {
            target = followTarget;
            minBounds = min;
            maxBounds = max;
        }

        public void SnapToTarget()
        {
            if (target == null)
            {
                return;
            }

            transform.position = GetClampedTargetPosition();
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                return;
            }

            Vector3 desired = GetClampedTargetPosition();
            transform.position = Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-smoothSpeed * Time.deltaTime));
        }

        private Vector3 GetClampedTargetPosition()
        {
            float clampedX = Mathf.Clamp(target.position.x, minBounds.x, maxBounds.x);
            float clampedY = Mathf.Clamp(target.position.y, minBounds.y, maxBounds.y);
            return new Vector3(clampedX, clampedY, transform.position.z);
        }
    }
}
