using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ParkSeyang
{
    public class ARPlaneScanUI : BaseUI
    {
        public override UIType UIType => UIType.ARPlaneScan;
        public override bool IsPopup => false; 

        [Header("스캔 정보 제공")]
        [SerializeField] private ARScanProvider scanProvider;
        
        [Header("UI 요소")]
        [SerializeField] private TMP_Text progressValueText;
        [SerializeField] private TMP_Text guideInstructionText;
        [SerializeField] private Button scanCompleteButton;
        
        [Header("카운트다운 설정")]
        [SerializeField] private CanvasGroup countdownGroup;
        [SerializeField] private TMP_Text countdownText;
        [SerializeField] private float countdownDuration = 5f;

        private bool isScanFinished = false;
        private const float PercentageMultiplier = 100.0f;
        private const float CompletionThreshold = 1.0f;

        protected override void Awake()
        {
            base.Awake();
            if (scanCompleteButton != null)
            {
                scanCompleteButton.gameObject.SetActive(false);
                scanCompleteButton.onClick.AddListener(OnScanCompleteButtonClicked);
            }

            if (countdownGroup != null)
            {
                countdownGroup.alpha = 0f;
                countdownGroup.gameObject.SetActive(false);
            }
        }

        private void OnEnable()
        {
            if (scanProvider != null)
            {
                scanProvider.OnScanProgressUpdated += UpdateScanDisplay;
                scanProvider.SetScanActive(true);
            }
        }

        private void OnDisable()
        {
            if (scanProvider != null)
            {
                scanProvider.OnScanProgressUpdated -= UpdateScanDisplay;
            }
        }

        private void UpdateScanDisplay(float horizonProgress, float verticalProgress)
        {
            if (isScanFinished == true)
            {
                return;
            }

            float totalProgress = (horizonProgress + verticalProgress) * 0.5f;
            int percentage = Mathf.RoundToInt(totalProgress * PercentageMultiplier);

            if (progressValueText != null)
            {
                progressValueText.text = $"지형 스캔 진행률: {percentage}%";
            }

            UpdateGuideMessage(horizonProgress, verticalProgress);

            // 모든 조건 충족 시 스캔 완료 버튼 활성화
            if (scanProvider.IsScanRequirementMet() == true)
            {
                if (scanCompleteButton != null && scanCompleteButton.gameObject.activeSelf == false)
                {
                    scanCompleteButton.gameObject.SetActive(true);
                    guideInstructionText.text = "지형 스캔이 완료되었습니다!";
                }
            }
        }

        private void UpdateGuideMessage(float horizonProgress, float verticalProgress)
        {
            if (guideInstructionText == null || scanProvider.IsScanRequirementMet() == true)
            {
                return;
            }

            if (horizonProgress < CompletionThreshold && verticalProgress < CompletionThreshold)
            {
                guideInstructionText.text = "주변의 바닥과 벽을 골고루 비춰주세요.";
            }
            else if (horizonProgress < CompletionThreshold)
            {
                guideInstructionText.text = "바닥 면적을 조금 더 스캔해주세요.";
            }
            else if (verticalProgress < CompletionThreshold)
            {
                guideInstructionText.text = "벽면 면적을 조금 더 스캔해주세요.";
            }
        }

        private void OnScanCompleteButtonClicked()
        {
            isScanFinished = true;

            // 스캔 완료 버튼 및 정보 텍스트 숨기기
            if (scanCompleteButton != null)
            {
                scanCompleteButton.gameObject.SetActive(false);
            }

            if (progressValueText != null)
            {
                progressValueText.gameObject.SetActive(false);
            }

            if (guideInstructionText != null)
            {
                guideInstructionText.gameObject.SetActive(false);
            }

            // 평면 감지 중단
            if (scanProvider != null)
            {
                scanProvider.SetScanActive(false);
            }

            StartCoroutine(CountdownRoutine());
        }

        private IEnumerator CountdownRoutine()
        {
            if (countdownGroup == null)
            {
                yield break;
            }

            countdownGroup.gameObject.SetActive(true);
            
            // Fade-in 효과
            float fadeDuration = 0.5f;
            float timer = 0f;
            while (timer < fadeDuration)
            {
                timer += Time.deltaTime;
                countdownGroup.alpha = Mathf.Lerp(0f, 1f, timer / fadeDuration);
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
            
            // [추가] 지형 스캔 완료 후 게임 월드 구성 오브젝트 생성
            // 씬에 배치된 매니저들을 찾아서 스폰 명령을 내립니다.
            var spawner = Object.FindAnyObjectByType<ARObjectSpawner>();
            var tankSystem = Object.FindAnyObjectByType<WaterTankSystem>();

            if (spawner != null)
            {
                spawner.SpawnContaminations();
            }
            else
            {
                Debug.LogWarning("[ARPlaneScanUI] ARObjectSpawner를 찾을 수 없습니다.");
            }

            if (tankSystem != null)
            {
                tankSystem.SpawnWaterTank();
            }
            else
            {
                Debug.LogWarning("[ARPlaneScanUI] WaterTankSystem을 찾을 수 없습니다.");
            }

            yield return new WaitForSeconds(1.0f);
            
            // 게임 시작 로직 실행 (예: 게임 매니저 알림)
            Debug.Log("AR Game Start!");
            
            // UI 정리
            Close();
        }
    }
}
