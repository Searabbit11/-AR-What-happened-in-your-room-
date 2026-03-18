using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

namespace ParkSeyang
{
    /// <summary>
    /// 인게임 HUD(조준점, 시간, 점수, 물 게이지 및 발사 버튼)를 관리하는 UI입니다.
    /// </summary>
    public class HUDUI : BaseUI, IPointerDownHandler, IPointerUpHandler
    {
        public override UIType UIType => UIType.HUD;
        public override bool IsPopup => false;

        [Header("Aim Settings")]
        [SerializeField] private Image aimImage;

        [Header("Time Bar Settings")]
        [SerializeField] private Image timeBarFill;
        [SerializeField] private TMP_Text timeText;

        [Header("Score Settings")]
        [SerializeField] private TMP_Text scoreText;

        [Header("Water System Settings")]
        [SerializeField] private Button waterButton;
        [SerializeField] private TMP_Text waterButtonText;
        [SerializeField] private Image waterGaugeFill;
        [SerializeField] private TMP_Text waterGaugeText;

        [Header("Countdown Settings")]
        [SerializeField] private CanvasGroup countdownGroup;
        [SerializeField] private Image Background;
        [SerializeField] private TMP_Text countdownText;
        [SerializeField] private float countdownDuration = 5f;
        
        private WaterGun cachedWaterGun;
        private bool isGamePlaying = false;

        protected override void Awake()
        {
            base.Awake();
            InitializeHUD();

            if (countdownGroup != null)
            {
                countdownGroup.alpha = 0f;
                countdownGroup.gameObject.SetActive(false);
            }
        }

        private void InitializeHUD()
        {
            // [보강] 물총 참조 캐싱
            cachedWaterGun = Object.FindAnyObjectByType<WaterGun>();

            // [참고] 모바일 조작을 위해 기존 onClick 대신 Pointer 이벤트를 사용합니다.
            if (waterButton != null)
            {
                waterButton.onClick.RemoveAllListeners();
                // waterButton.onClick.AddListener(OnWaterButtonClicked); // 제거됨
            }
        }

        #region Pointer Events (Mobile Control)

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.pointerEnter != waterButton.gameObject) return;

            if (cachedWaterGun == null) cachedWaterGun = Object.FindAnyObjectByType<WaterGun>();
            if (cachedWaterGun == null) return;

            // 1. 물이 부족하면 충전 모드 토글 (기존 ToggleSpray 활용)
            if (cachedWaterGun.CurrentWater <= 0.1f)
            {
                cachedWaterGun.ToggleSpray();
            }
            // 2. 물이 있으면 발사 시작
            else
            {
                cachedWaterGun.StartSpraying();
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerEnter != waterButton.gameObject) return;

            // 발사 중지
            if (cachedWaterGun != null)
            {
                cachedWaterGun.StopSpraying();
            }
        }

        #endregion

        private void OnEnable()
        {
            // GameStatusController 이벤트 구독
            if (GameStatusController.Instance != null)
            {
                var status = GameStatusController.Instance;
                status.OnWaterChanged += UpdateWaterUI;
                status.OnScoreChanged += UpdateScoreUI;
                status.OnTimerChanged += UpdateTimerUI;

                // 초기 데이터 반영
                UpdateWaterUI(status.WaterGauge);
                UpdateScoreUI(status.CurrentScore);
                UpdateTimerUI(status.GameTimer);
            }
        }

        private void OnDisable()
        {
            // 이벤트 구독 해제 (안정성 확보)
            if (GameStatusController.Instance != null)
            {
                var status = GameStatusController.Instance;
                status.OnWaterChanged -= UpdateWaterUI;
                status.OnScoreChanged -= UpdateScoreUI;
                status.OnTimerChanged -= UpdateTimerUI;
            }
        }

        #region UI Update Methods (Observer Callbacks)

        /// <summary>
        /// 물 잔량 UI를 업데이트합니다.
        /// </summary>
        private void UpdateWaterUI(float currentWater)
        {
            // 1. 게이지 바 업데이트 (0~100 기준)
            if (waterGaugeFill != null)
            {
                waterGaugeFill.fillAmount = currentWater / 100f;
            }

            // 2. 게이지 텍스트 업데이트
            if (waterGaugeText != null)
            {
                waterGaugeText.text = $"{Mathf.CeilToInt(currentWater)}%";
            }

            // 3. 버튼 텍스트 업데이트 (물이 없으면 Charge 표시)
            if (waterButtonText != null)
            {
                waterButtonText.text = (currentWater <= 0.1f) ? "Charge" : "Wash";
                
                // [시각화] 물이 없으면 텍스트 색상을 빨간색으로 변경하여 경고
                waterButtonText.color = (currentWater <= 0.1f) ? Color.red : Color.white;
            }
        }

        /// <summary>
        /// 점수 UI를 업데이트합니다.
        /// </summary>
        private void UpdateScoreUI(int score)
        {
            if (scoreText != null)
            {
                scoreText.text = $"Score : {score}";
            }
        }

        /// <summary>
        /// 시간 UI를 업데이트합니다. (150초 기준)
        /// </summary>
        private void UpdateTimerUI(float remainingTime)
        {
            // 1. 타임 바 업데이트 (최대 시간 150f 기준)
            if (timeBarFill != null)
            {
                timeBarFill.fillAmount = remainingTime / 150f;
            }

            // 2. 타임 텍스트 업데이트 ("00 : 00" 형식)
            if (timeText != null)
            {
                int minutes = Mathf.FloorToInt(remainingTime / 60f);
                int seconds = Mathf.FloorToInt(remainingTime % 60f);
                timeText.text = string.Format("{0:D2} : {1:D2}", minutes, seconds);
            }
        }

        #endregion

        public override void Open()
        {
            base.Open();
            StartCoroutine(CountdownRoutine());
        }

        private System.Collections.IEnumerator CountdownRoutine()
        {
            if (countdownGroup == null)
            {
                StartGame();
                yield break;
            }

            // 1. 패널과 그룹 활성화 (패널은 반투명하게 유지)
            countdownGroup.gameObject.SetActive(true);
            countdownGroup.alpha = 1f; // 그룹 자체는 켜두고 텍스트 알파를 조절

            // 2. 카운트다운 매 초마다 페이드 인/아웃 연출
            int currentCount = Mathf.CeilToInt(countdownDuration);
            while (currentCount > 0)
            {
                if (countdownText != null)
                {
                    countdownText.text = currentCount.ToString();
                    
                    // [연출] 1초 동안 페이드 인 -> 페이드 아웃
                    float timer = 0f;
                    while (timer < 1.0f)
                    {
                        timer += Time.deltaTime;
                        // Sin 곡선을 이용해 부드럽게 0 -> 1 -> 0 효과
                        float alpha = Mathf.Sin(timer * Mathf.PI); 
                        countdownText.alpha = alpha;
                        yield return null;
                    }
                }
                currentCount--;
            }

            // 3. 마지막 START! 연출
            if (countdownText != null)
            {
                countdownText.text = "START!";
                float timer = 0f;
                while (timer < 1.0f)
                {
                    timer += Time.deltaTime;
                    countdownText.alpha = 1f - timer; // 서서히 사라짐
                    yield return null;
                }
            }

            // 4. 카운트다운 종료 및 UI 숨기기
            countdownGroup.gameObject.SetActive(false);
            
            // [변경] HUDUI가 직접 StartGame을 호출하지 않고, InGameSystem의 상태 전환을 기다립니다.
        }

        private void StartGame()
        {
            isGamePlaying = true;
            Debug.Log("Game Started!");
            
            // [참고] 여기서 타이머 감소 로직을 시작할 수 있습니다.
            // GameStatusController.Instance.ResetStatus(...) 호출 권장
        }

        public override void Refresh()
        {
            if (GameStatusController.Instance != null)
            {
                var status = GameStatusController.Instance;
                UpdateWaterUI(status.WaterGauge);
                UpdateScoreUI(status.CurrentScore);
                UpdateTimerUI(status.GameTimer);
            }
        }
    }
}
