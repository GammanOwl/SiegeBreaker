using UnityEngine;
using UnityEngine.SceneManagement;

namespace SiegeBreaker.Systems
{
    /// <summary>
    /// Bootstrap 씬에서 데이터 초기화 후 다음 씬으로 전이.
    /// DataBootstrap.Awake가 GameData.Manifest 설치 (Awake → Start 순서)
    /// 후 이 컴포넌트의 Start가 SceneManager.LoadScene 호출.
    /// </summary>
    public class BootstrapFlow : MonoBehaviour
    {
        [SerializeField] private string _nextScene = "Game";

        private void Start()
        {
            SceneManager.LoadScene(_nextScene);
        }
    }
}
