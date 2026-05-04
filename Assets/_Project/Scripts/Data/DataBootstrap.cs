using UnityEngine;

namespace SiegeBreaker.Data
{
    public class DataBootstrap : MonoBehaviour
    {
        [SerializeField] private DataManifest _manifest;

        private void Awake()
        {
            if (_manifest == null)
            {
                Debug.LogError("[DataBootstrap] DataManifest 미할당. 게임 시작 불가.");
                return;
            }
            GameData.SetManifest(_manifest);
            // 다음 씬 전이는 F(부트스트랩 흐름) 단계에서 추가.
        }
    }
}
