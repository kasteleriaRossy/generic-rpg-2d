using RpgProject.Battle.Visuals;
using RpgProject.Core;
using UnityEngine;

namespace RpgProject.Overworld
{
    /// <summary>
    /// Village healing shrine/fountain that restores full HP and MP to the entire party on touch.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class OverworldRestShrine : MonoBehaviour
    {
        [SerializeField] private AudioClip healSfx;
        private float _cooldownUntil;

        public void Configure(AudioClip clip)
        {
            healSfx = clip;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (Time.time < _cooldownUntil)
            {
                return;
            }

            if (other.GetComponent<OverworldPlayerController>() == null)
            {
                return;
            }

            GameSessionManager session = GameSessionManager.Instance;
            if (session == null)
            {
                return;
            }

            _cooldownUntil = Time.time + 2.5f;
            session.RestoreFullParty();

            if (healSfx != null)
            {
                AudioSource.PlayClipAtPoint(healSfx, transform.position, 0.65f);
            }

            DamagePopup.Spawn(transform.position + Vector3.up * 0.9f, "HP/MP CHEIOS!", new Color(0.35f, 1f, 0.62f, 1f), null, 0.55f);
        }
    }
}
