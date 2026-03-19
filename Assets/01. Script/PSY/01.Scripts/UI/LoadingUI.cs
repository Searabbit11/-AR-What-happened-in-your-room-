using System;
using UnityEngine;
using UnityEngine.UI;
using Cysharp.Threading.Tasks;
using System.Threading;

namespace ParkSeyang
{
    /// <summary>
    /// 로딩 씬에서 유저 정보를 불러오는 시각적 연출을 담당하며, 완료 후 로비로 이동하는 UI 클래스입니다.
    /// Open() 시점에 연출 및 데이터 로딩을 시작합니다.
    /// </summary>
    public class LoadingUI : BaseUI
    {
        public override UIType UIType => UIType.Loading;

        [Header("UI References")]
        [SerializeField] private Image loadingIcon;          
        [SerializeField] private Animator loadingAnimator;   
        [SerializeField] private Animator loadingTextAnimator;

        [Header("Settings")]
        [SerializeField] private float minLoadingDuration = 1.0f; // 최소 연출 시간 (너무 빨리 끝나면 어색하므로)

        private CancellationTokenSource _cts;

        protected override void Start()
        {
            base.Start();
        }

        /// <summary>
        /// 데이터 로딩 및 연출 프로세스를 통합하여 처리합니다.
        /// </summary>
        private async UniTask LoadingProcessAsync(CancellationToken token)
        {
            // [방어 코드] 현재 씬이 실제로 'Loading' 씬일 때만 전체 프로세스를 수행합니다.
            // 씬 전환 시 UIManager에 의해 임시로 열리는 경우에는 로직을 건너뜁니다.
            string currentSceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (currentSceneName.Contains("Loading") == false)
            {
                Debug.Log($"[LoadingUI] Skip loading process in scene: {currentSceneName}");
                return;
            }

            Debug.Log("[LoadingUI] Loading sequence started.");

            // 1. 최소 연출 시간 보장을 위해 Realtime 타입으로 대기
            var minWaitTask = UniTask.Delay(TimeSpan.FromSeconds(minLoadingDuration), delayType: DelayType.Realtime, cancellationToken: token);

            // 2. 실제 유저 데이터 로딩 시작 (이미 로드된 경우 UserDataManager 내부에서 처리됨)
            var dataLoadingTask = UserDataManager.Instance.LoadUserDataAsync(UserDataManager.Instance.LastLoginId);

            // 3. 두 작업이 모두 완료될 때까지 대기
            await UniTask.WhenAll(minWaitTask, dataLoadingTask);

            Debug.Log("[LoadingUI] Loading sequence completed. Transitioning to Lobby...");

            // 로비 씬으로 이동
            if (GameSceneManager.Instance != null)
            {
                GameSceneManager.Instance.ToLobby();
            }
            else
            {
                // Fallback (매니저가 없을 경우)
                UnityEngine.SceneManagement.SceneManager.LoadScene("02_TestLobbyScene");
            }

            // [핵심] 모든 연출과 이동이 끝난 후 UI 비활성화
            if (UIManager.Instance != null)
            {
                UIManager.Instance.SetUIActive(UIType.Loading, false);
            }
        }

        // --- BaseUI 추상 메서드 구현 ---

        public override void Open()
        {
            gameObject.SetActive(true);
            
            // 기존 작업 취소 후 새로 시작
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = CancellationTokenSource.CreateLinkedTokenSource(this.GetCancellationTokenOnDestroy());

            LoadingProcessAsync(_cts.Token).Forget();
        }

        public override void Close()
        {
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;
            gameObject.SetActive(false);
        }

        public override void Refresh() { }

        protected virtual void OnDestroy()
        {
            _cts?.Cancel();
            _cts?.Dispose();
        }
    }
}
