using BbxCommon;
namespace HighLevelWar
{
    /// <summary>Borrowed synchronously between post-mitigation preparation and committed hit callbacks.</summary>
    public sealed class CrownDamageEvent : PooledObject
    {
        public CrownUnitState Actor,Target;
        public string AttackId;
        public ECrownAttackTag DamageTags;
        // Borrowed only during synchronous callbacks; secondary hits join this original round.
        internal TaskContextCrownAttack AttackRound;
        internal CrownUnitFootprint DirectionalArea;
        public decimal Amount;
        internal int FlatAttackBonus,StunTurns;
        // This strike's roll and outgoing modifiers, before the primary target's mitigation.
        // Secondary/environmental effects leave this at zero and cannot recursively splash.
        public decimal PreMitigationAmount;
        public bool Empowered;
        internal bool TargetFacingLeft;
        public bool PlayHitReaction=true;
        public CrownHitType HitType;
        public CrownBattleEvent Loss;
        internal int HpBefore,PendingHpLoss;
        internal System.Collections.Generic.List<CrownUnitSkillState> ForecastSkills;
        protected override void OnCollect(){HpBefore=PendingHpLoss=0;ForecastSkills=null;DamageTags=default;Actor=Target=null;AttackId=null;AttackRound=null;DirectionalArea=default;Amount=PreMitigationAmount=0;FlatAttackBonus=StunTurns=0;TargetFacingLeft=Empowered=false;PlayHitReaction=true;HitType=default;Loss=default;}
    }
}
