using UnityEngine;
using System.Collections;
using TMPro;

namespace ParkSeyang
{
    /// <summary>
    /// 인게임 HUD(시간, 점수, 물 게이지 등)를 관리하는 UI입니다.
    /// </summary>
    public class HUDUI : BaseUI
    {
        public override UIType UIType => UIType.HUD;
        public override bool IsPopup => false;

        [Header("인게임 정보")]
        [SerializeField] private TMP_Text timerText;
        [SerializeField] private TMP_Text scoreText;

        [Header("카운트다운 설정")]
        [SerializeField] private CanvasGroup countdownGroup;
        [SerializeField] private TMP_Text countdownText;
        [SerializeField] private float countdownDuration = 5f;

        [Header("게임 설정")]
        [SerializeField] private float gameTimeLimit = 150f; // 2분 30초

        private float currentRemainingTime;
        private bool isGamePlaying = false;

        protected override void Awake()
        {
            base.Awake();
            if (countdownGroup != null)
            {
                countdownGroup.alpha = 0f;
                countdownGroup.gameObject.SetActive(false);
            }
        }

        private void OnEnable()
        {
            // [추가] 점수 변경 이벤트 구독
            if (GameStatusController.Instance != null)
            {
                GameStatusController.Instance.OnScoreChanged += UpdateScoreText;
                
                // 초기 점수 설정
                UpdateScoreText(GameStatusController.Instance.CurrentScore);
            }
        }

        private void OnDisable()
        {
            // [추가] 이벤트 구독 해제 (메모리 누수 방지)
            if (GameStatusController.IsInitialized == true && GameStatusController.Instance != null)
            {
                GameStatusController.Instance.OnScoreChanged -= UpdateScoreText;
            }
        }

        public override void Open()
        {
            base.Open();
            StartCoroutine(CountdownRoutine());
        }

        private IEnumerator CountdownRoutine()
        {
            if (countdownGroup == null)
            {
                StartGame();
                yield break;
            }

            countdownGroup.gameObject.SetActive(true);
            
            // Fade-in 효과
            float fadeDuration = 0.5f;
            float fadeTimer = 0f;
            while (fadeTimer < fadeDuration)
            {
                fadeTimer += Time.deltaTime;
                countdownGroup.alpha = Mathf.Lerp(0f, 1f, fadeTimer / fadeDuration);
                yield return null;
            }
            countdownGroup.alpha = 1f;

            // 카운트다운 진행
            float currentCount = countdownDuration;
            while (currentCount > 0)
            {
                if (countdownText != null)
                {
                    countdownText.text = Mathf.CeilToInt(currentCount).ToString();
                }
                currentCount -= Time.deltaTime;
                yield return null;
            }

            if (countdownText != null)
            {
                countdownText.text = "START!";
            }
            
            yield return new WaitForSeconds(1.0f);

            // 카운트다운 UI 숨기기
            countdownGroup.gameObject.SetActive(false);

            StartGame();
        }

        private void StartGame()
        {
            // [추가] 지형 스캔 완료 후 게임 월드 구성 오브젝트 생성
            var spawner = Object.FindAnyObjectByType<ARObjectSpawner>();
            var tankSystem = Object.FindAnyObjectByType<WaterTankSystem>();

            if (spawner != null) spawner.SpawnContaminations();
            if (tankSystem != null) tankSystem.SpawnWaterTank();

            currentRemainingTime = gameTimeLimit;
            isGamePlaying = true;
            
            Debug.Log("In-Game HUD Initialized & Game Started!");
        }

        private void Update()
        {
            if (isGamePlaying == false) return;

            UpdateTimer();
        }

        private void UpdateTimer()
        {
            currentRemainingTime -= Time.deltaTime;

            if (currentRemainingTime <= 0)
            {
                currentRemainingTime = 0;
                EndGame();
            }

            if (timerText != null)
            {
                // [변경] 분:초 형식 대신 초 단위 정수(150, 149...)로 표시
                timerText.text = Mathf.CeilToInt(currentRemainingTime).ToString();
            }
        }

        private void EndGame()
        {
            if (isGamePlaying == false) return;
            isGamePlaying = false;

            Debug.Log("Game Time Up!");
            
            // [추가] 오염물 스폰 중단 및 정리
            var spawner = Object.FindAnyObjectByType<ARObjectSpawner>();
            if (spawner != null)
            {
                spawner.StopSpawningAndClear();
            }

            // 결과 UI(ResultUI) 활성화
            if (UIManager.Instance != null)
            {
                UIManager.Instance.SetUIActive(UIType.Result, true);
            }
        }

        private void UpdateScoreText(int newScore)
        {
            if (scoreText != null)
            {
                // [표준 준수] 점수를 6자리 숫자로 표시 (예: 000,100)
                scoreText.text = $"Score: {newScore:D6}";
            }
        }

        public override void Refresh()
        {
            // 데이터 갱신 로직 (필요 시 점수 및 시간 동기화)
            if (GameStatusController.Instance != null)
            {
                UpdateScoreText(GameStatusController.Instance.CurrentScore);
            }
        }
    }
}
