using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ParkSeyang
{
    public class GameSceneManager : SingletonBase<GameSceneManager>
    {
        public bool IsLevelLoading { get; private set; }

        public void LoadScene(string sceneName)
        {
            if (IsLevelLoading == true)
            {
                return;
            }

            StartCoroutine(LoadSceneRoutine(sceneName));
        }

        private IEnumerator LoadSceneRoutine(string sceneName)
        {
            IsLevelLoading = true;

            // 로드 시작 시 로딩 UI 활성화 및 다른 UI 비활성화 유도
            if (UIManager.Instance != null)
            {
                UIManager.Instance.SetAllInGameUIActive(false);
            }

            AsyncOperation asyncOperation = SceneManager.LoadSceneAsync(sceneName);
            
            while (asyncOperation.isDone == false)
            {
                yield return null;
            }

            IsLevelLoading = false;

            // 로드 완료 후 UI 상태 복구
            if (UIManager.Instance != null)
            {
                UIManager.Instance.SetAllInGameUIActive(true);
            }
        }

        public string GetCurrentSceneName() => SceneManager.GetActiveScene().name;
    }
}
