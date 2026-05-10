using System;
using UnityEngine;

namespace SiegeBreaker.Data
{
    [CreateAssetMenu(menuName = "SiegeBreaker/Data/Unit Sprite Set", fileName = "UnitSpriteSet_New")]
    public class UnitSpriteSet : ScriptableObject
    {
        /// <summary>모든 모션 프레임을 글로벌 순서로 일렬. 길이는 MotionConfig 기준 프레임 합계 이상.</summary>
        public Sprite[] frames = Array.Empty<Sprite>();
    }
}
