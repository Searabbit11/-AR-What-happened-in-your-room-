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
                int minutes = Mathf.FloorToInt(currentRemainingTime / 60f);
                int seconds = Mathf.FloorToInt(currentRemainingTime % 60f);
                timerText.text = $"{minutes:00}:{seconds:00}";
            }
        }

        private void EndGame()
        {
            if (isGamePlaying == false) return;
            isGamePlaying = false;

            Debug.Log("Game Time Up!");
            
            // TODO: 결과 UI(ResultUI) 활성화 로직 추가
            if (UIManager.Instance != null)
            {
                UIManager.Instance.SetUIActive(UIType.Result, true);
            }
        }

        public override void Refresh()
        {
            // 데이터 갱신 로직
        }
    }
}
