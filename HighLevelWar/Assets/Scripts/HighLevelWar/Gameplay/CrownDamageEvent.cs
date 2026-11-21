using BbxCommon;
namespace HighLevelWar
{
    /// <summary>Borrowed synchronously between post-mitigation preparation and committed hit callbacks.</summary>
    public sealed class CrownDamageEvent : PooledObject
    {
        public CrownUnitState Actor,Target;
        public string AttackId;
        // Borrowed only during synchronous callbacks; secondary hits join this original round.
        internal TaskContextCrownAttack AttackRound;
        public decimal Amount;
        // This strike's roll and outgoing modifiers, before the primary target's mitigation.
        // Secondary/environmental effects leave this at zero and cannot recursively splash.
        public decimal PreMitigationAmount;
        public bool Empowered;
        public bool PlayHitReaction=true;
        public CrownBattleEvent Loss;
        protected override void OnCollect(){Actor=Target=null;AttackId=null;AttackRound=null;Amount=PreMitigationAmount=0;Empowered=false;PlayHitReaction=true;Loss=default;}
    }
}
