using System.Collections.Generic;
using UnityEngine;
using BulletHeaven.Skills;

namespace BulletHeaven.Core
{
    [CreateAssetMenu(fileName = "RunData", menuName = "BulletHeaven/RunData")]
    public class RunData : ScriptableObject
    {
        public int   CurrentWave            { get; private set; }
        public int   CurrentTier            { get; private set; }
        public int   CurrentLevel           { get; private set; }
        public float CurrentXP              { get; private set; }
        public int   ResourcesEarnedThisRun { get; private set; }
        public int   CurrentScrap           { get; private set; }
        public int   ScrapEarnedThisRun     { get; private set; }
        public int   EnemiesKilled          { get; private set; }
        public int   LivesRemaining         { get; private set; }
        public float RunStartTime           { get; private set; }

        private readonly List<SkillBase> _ownedSkills = new();
        public IReadOnlyList<SkillBase> OwnedSkills => _ownedSkills;

        public void StartRun()
        {
            CurrentWave            = 0;
            CurrentTier            = 1;
            CurrentLevel           = 1;
            CurrentXP              = 0f;
            ResourcesEarnedThisRun = 0;
            CurrentScrap           = 0;
            ScrapEarnedThisRun     = 0;
            EnemiesKilled          = 0;
            LivesRemaining         = SaveManager.Instance != null ? SaveManager.Instance.Data.livesPurchased : 0;
            RunStartTime           = Time.time;
            _ownedSkills.Clear();
            SynergyEffects.Reset();
        }

        public void IncrementWave()   => CurrentWave++;
        public void IncrementTier()   => CurrentTier++;
        public void IncrementLevel()  => CurrentLevel++;
        public void AddXP(float xp)   => CurrentXP += xp;
        public void AddResource(int n) => ResourcesEarnedThisRun += n;

        // Scrap: in-run build currency. Earned from drops and resource zones; vanishes at run end.
        public void AddScrap(int n)
        {
            CurrentScrap       += n;
            ScrapEarnedThisRun += n;
        }

        public bool UseLife()
        {
            if (LivesRemaining <= 0) return false;
            LivesRemaining--;
            return true;
        }

        // Respawn Beacon structures grant an extra life for the current run.
        public void AddBonusLife() => LivesRemaining++;

        // Dev-mode lever: keep the HUD in sync with a wave jump.
        public void DevSetWave(int wave) => CurrentWave = wave;

        public bool SpendScrap(int n)
        {
            if (n < 0 || CurrentScrap < n) return false;
            CurrentScrap -= n;
            return true;
        }
        public void AddKill()          => EnemiesKilled++;
        public void AddSkill(SkillBase skill) => _ownedSkills.Add(skill);

        public float ElapsedTime => Time.time - RunStartTime;
    }
}
