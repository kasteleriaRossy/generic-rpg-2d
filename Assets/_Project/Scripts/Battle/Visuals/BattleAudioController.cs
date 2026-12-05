using RpgProject.Battle.Data;
using RpgProject.Battle.Logic;
using RpgProject.Core;
using UnityEngine;

namespace RpgProject.Battle.Visuals
{
    /// <summary>
    /// Event-driven battle audio manager handling looping battle BGM and combat SFX.
    /// </summary>
    public sealed class BattleAudioController : MonoBehaviour
    {
        [Header("Links")]
        [SerializeField] private BattleController battleController;
        [SerializeField] private AudioSource bgmSource;
        [SerializeField] private AudioSource sfxSource;

        [Header("Music Clips")]
        [Tooltip("Música padrão para combates normais.")]
        [SerializeField] private AudioClip normalBattleBgm;

        [Tooltip("Música épica para encontros de Chefe (quando CanFlee = false).")]
        [SerializeField] private AudioClip bossBattleBgm;

        [Range(0f, 1f)]
        [SerializeField] private float bgmVolume = 0.30f;

        [Range(0f, 1f)]
        [SerializeField] private float sfxVolume = 0.65f;

        [Header("Combat SFX")]
        [SerializeField] private AudioClip attackSfx;
        [SerializeField] private AudioClip magicCastSfx;
        [SerializeField] private AudioClip hitSfx;
        [SerializeField] private AudioClip weakHitSfx;
        [SerializeField] private AudioClip healSfx;
        [SerializeField] private AudioClip guardSfx;
        [SerializeField] private AudioClip unitDefeatedSfx;
        [SerializeField] private AudioClip victorySfx;

        public void ConfigureReferences(
            BattleController controller,
            AudioSource musicSource,
            AudioSource effectsSource,
            AudioClip normalBgm,
            AudioClip bossBgm,
            AudioClip attack,
            AudioClip magic,
            AudioClip hit,
            AudioClip weakHit,
            AudioClip heal,
            AudioClip guard,
            AudioClip defeated,
            AudioClip victory)
        {
            battleController = controller;
            bgmSource = musicSource;
            sfxSource = effectsSource;
            normalBattleBgm = normalBgm;
            bossBattleBgm = bossBgm;
            attackSfx = attack;
            magicCastSfx = magic;
            hitSfx = hit;
            weakHitSfx = weakHit;
            healSfx = heal;
            guardSfx = guard;
            unitDefeatedSfx = defeated;
            victorySfx = victory;
        }

        private void OnEnable()
        {
            if (battleController == null)
            {
                return;
            }

            battleController.OnBattleStarted += HandleBattleStarted;
            battleController.OnActionStarted += HandleActionStarted;
            battleController.OnUnitDamaged += HandleUnitDamaged;
            battleController.OnUnitHealed += HandleUnitHealed;
            battleController.OnUnitDefeated += HandleUnitDefeated;
            battleController.OnBattleEnded += HandleBattleEnded;
        }

        private void OnDisable()
        {
            if (battleController == null)
            {
                return;
            }

            battleController.OnBattleStarted -= HandleBattleStarted;
            battleController.OnActionStarted -= HandleActionStarted;
            battleController.OnUnitDamaged -= HandleUnitDamaged;
            battleController.OnUnitHealed -= HandleUnitHealed;
            battleController.OnUnitDefeated -= HandleUnitDefeated;
            battleController.OnBattleEnded -= HandleBattleEnded;
        }

        private void HandleBattleStarted(BattleEncounterSO encounter)
        {
            if (bgmSource == null)
            {
                return;
            }

            bool isBoss = encounter != null && !encounter.CanFlee;
            AudioClip targetBgm = isBoss && bossBattleBgm != null ? bossBattleBgm : normalBattleBgm;

            if (targetBgm != null && (bgmSource.clip != targetBgm || !bgmSource.isPlaying))
            {
                bgmSource.clip = targetBgm;
                bgmSource.loop = true;
                bgmSource.volume = bgmVolume;
                bgmSource.Play();
            }
        }

        private void HandleActionStarted(BattleCommand command)
        {
            if (command == null)
            {
                return;
            }

            switch (command.ActionType)
            {
                case BattleActionType.Defend:
                    PlaySfx(guardSfx);
                    break;
                case BattleActionType.Skill when command.Skill != null:
                    bool isMagic = command.Skill.Category == SkillCategory.Magical || command.Skill.Category == SkillCategory.Heal;
                    PlaySfx(isMagic ? magicCastSfx : attackSfx);
                    break;
                case BattleActionType.Item:
                    PlaySfx(healSfx);
                    break;
            }
        }

        private void HandleUnitDamaged(BattleUnit _, CombatResult result)
        {
            PlaySfx(result.Affinity == ElementAffinity.Weak ? weakHitSfx : hitSfx);
        }

        private void HandleUnitHealed(BattleUnit _, int amount)
        {
            if (amount > 0)
            {
                PlaySfx(healSfx);
            }
        }

        private void HandleUnitDefeated(BattleUnit _)
        {
            PlaySfx(unitDefeatedSfx);
        }

        private void HandleBattleEnded(BattleState endState)
        {
            if (bgmSource != null && bgmSource.isPlaying)
            {
                bgmSource.volume = bgmVolume * 0.45f;
            }

            if (endState == BattleState.Victory)
            {
                PlaySfx(victorySfx);
            }
        }

        private void PlaySfx(AudioClip clip)
        {
            if (sfxSource != null && clip != null)
            {
                sfxSource.PlayOneShot(clip, sfxVolume);
            }
        }
    }
}
