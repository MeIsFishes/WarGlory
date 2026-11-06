using BbxCommon;
namespace HighLevelWar
{
    /// <summary>Borrowed synchronously between post-mitigation preparation and committed hit callbacks.</summary>
    public sealed class CrownDamageEvent : PooledObject
    {
        public CrownUnitState Actor,Target;
        public string AttackId;
        public decimal Amount;
        public bool Empowered;
        public bool PlayHitReaction=true;
        public CrownBattleEvent Loss;
        protected override void OnCollect(){Actor=Target=null;AttackId=null;Amount=0;Empowered=false;PlayHitReaction=true;Loss=default;}
    }
}
