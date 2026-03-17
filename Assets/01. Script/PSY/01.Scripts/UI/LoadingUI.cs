using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ParkSeyang
{
    /// <summary>
    /// 로딩 씬에서 유저 정보를 불러오는 시각적 연출을 담당하며, 완료 후 로비로 이동하는 UI 클래스입니다.
    /// Open() 시점에 연출을 시작하여 씬 전환 타이밍과 동기화합니다.
    /// </summary>
    public class LoadingUI : BaseUI
    {
        public override UIType UIType => UIType.Loading;

        [Header("UI References")]
        [SerializeField] private TMP_Text stateText;          
        [SerializeField] private TMP_Text tipContentText;    
        [SerializeField] private Image loadingIcon;          
        [SerializeField] private Animator loadingAnimator;   

        [Header("Settings")]
        [SerializeField] private float loadingDuration = 2.0f; 

        private readonly string[] tips = 
        {
            "Go near the water tank to refill water.",
            "Decontamination speed varies by pollution type.",
            "Fill the scan gauge to 100% to start the game.",
            "Dust disappears in one hit, but stains take more."
        };

        // [변경] Start에서는 초기화만 수행하고 연출을 시작하지 않습니다.
        protected override void Start()
        {
            base.Start();
            InitLoadingUI();
        }

        private void InitLoadingUI()
        {
            if (tipContentText != null)
            {
                int randomIndex = Random.Range(0, tips.Length);
                tipContentText.text = tips[randomIndex];
            }

            UpdateStateText(0);
        }

        /// <summary>
        /// 데이터 로딩 연출 및 실제 데이터 로딩을 수행하는 코루틴입니다.
        /// </summary>
        private IEnumerator RoutineLoadingProcess()
        {
            float elapsedTime = 0f;
            UpdateStateText(0); // 시작 시 0%로 초기화

            LoadUserData();

            while (elapsedTime < loadingDuration)
            {
                elapsedTime += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(elapsedTime / loadingDuration) * 100f;
                
                UpdateStateText(Mathf.FloorToInt(progress));
                yield return null;
            }

            UpdateStateText(100);
            yield return new WaitForSecondsRealtime(0.5f);

            // 로비로 이동
            if (GameSceneManager.Instance != null)
            {
                GameSceneManager.Instance.ToLobby();
            }
            else
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene("02_TestLobbyScene");
            }

            // [핵심] 모든 연출과 이동이 끝난 후에야 UI를 닫습니다.
            if (UIManager.Instance != null)
            {
                UIManager.Instance.SetUIActive(UIType.Loading, false);
            }
        }

        private void LoadUserData() => 
            Debug.Log("User data loading sequence initialized...");

        private void UpdateStateText(int progress)
        {
            if (stateText != null)
            {
                stateText.text = $"Loading user information... {progress}%";
            }
        }

        // --- BaseUI 추상 메서드 구현 ---

        /// <summary>
        /// UI가 활성화될 때(로딩 시작 시) 연출 코루틴을 실행합니다.
        /// </summary>
        public override void Open()
        {
            gameObject.SetActive(true);
            
            // 기존에 돌고 있던 루틴이 있다면 중지하고 새로 시작 (중복 실행 방지)
            StopAllCoroutines();
            StartCoroutine(RoutineLoadingProcess());
        }

        public override void Close()
        {
            StopAllCoroutines();
            gameObject.SetActive(false);
        }

        public override void Refresh() => InitLoadingUI();
    }
}
