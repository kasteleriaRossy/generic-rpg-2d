namespace RpgProject.Core
{
    public enum ElementType
    {
        Physical = 0,
        Fire = 1,
        Ice = 2,
        Lightning = 3,
        Holy = 4,
        Dark = 5
    }

    public enum SkillCategory
    {
        Physical = 0,
        Magical = 1,
        Heal = 2,
        Support = 3
    }

    public enum TargetScope
    {
        SingleEnemy = 0,
        AllEnemies = 1,
        SingleAlly = 2,
        AllAllies = 3,
        Self = 4
    }

    public enum ElementAffinity
    {
        Neutral = 0,
        Weak = 1,
        Resistant = 2
    }

    public enum BattleState
    {
        Setup = 0,
        WaitingForTurn = 1,
        PlayerCommand = 2,
        TargetSelection = 3,
        ExecutingAction = 4,
        Victory = 5,
        Defeat = 6,
        Fled = 7
    }

    public enum BattleActionType
    {
        Skill = 0,
        Defend = 1,
        Item = 2,
        Flee = 3
    }
}
