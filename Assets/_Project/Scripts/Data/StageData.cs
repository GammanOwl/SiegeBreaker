using System.Text.RegularExpressions;
using UnityEngine;

namespace SiegeBreaker.Data
{
    [CreateAssetMenu(menuName = "SiegeBreaker/Data/Stage", fileName = "Stage_New")]
    public class StageData : ScriptableObject
    {
        public string id;
        public string displayName;
        public int boardWidth = 3;
        public int boardHeight = 3;
        public int wallHp = 100;
        public WaveDef[] waves;

        private static readonly Regex IdPattern = new(@"^stage_[a-z][a-z0-9_]*$");

        private void OnValidate()
        {
            if (string.IsNullOrEmpty(id) || !IdPattern.IsMatch(id))
                Debug.LogWarning($"[{name}] id 형식 오류: '{id}'", this);
            if (boardWidth < 1 || boardHeight < 1)
                Debug.LogWarning($"[{name}] boardWidth/boardHeight는 1 이상이어야 함", this);
            if (wallHp < 1)
                Debug.LogWarning($"[{name}] wallHp는 1 이상이어야 함", this);
        }
    }
}
