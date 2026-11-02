using System;

namespace HighLevelWar
{
    /// <summary>A battle-entry snapshot, shared by every presentation of this player.</summary>
    [Serializable]
    public sealed class CrownPlayerIdentity
    {
        public int Player,Team,ColorRgb;
        public string Name,PortraitKey;
    }
}
