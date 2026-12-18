using UnityEngine;

namespace Neokteo.Game.UI
{
    /// <summary>전투 무대에 선 인물(달래·넋)의 자세</summary>
    public enum FigurePose
    {
        Idle,     // 기본
        Attack,   // 공격 (달래: 한을 깎는 카드, 넋: 호소)
        Cast,     // 기운 모으기 (달래: 그 밖의 카드, 넋: 매달림·감정 변화 등 공격 아닌 행동)
        Hit,      // 맞음
    }

    /// <summary>자세별 그림. Idle만 있어도 되고, 빈 자세는 Idle 그림을 쓴다. Idle이 없으면 임시 그림.</summary>
    public struct PoseArt
    {
        public Sprite Idle, Attack, Cast, Hit;

        public bool HasArt => Idle != null;

        public Sprite For(FigurePose p)
        {
            switch (p)
            {
                case FigurePose.Attack: return Attack != null ? Attack : Idle;
                case FigurePose.Cast: return Cast != null ? Cast : Idle;
                case FigurePose.Hit: return Hit != null ? Hit : Idle;
                default: return Idle;
            }
        }
    }
}
