using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace _01._Script.PSY._01.Scripts.AR
{
    public class ARPlaneScanUI : MonoBehaviour
    {
        [Header("스캔정보 제공")] 
        [SerializeField] private ARScanProvider scanProvider;
        
        [Header("UI 진행도")]
        // 현재 진행율을 표시해주는 텍스트
        [SerializeField] private TMP_Text progressValueText; 
        // 어디를 덜 탐색했는지 알려주는 텍스트
        [SerializeField] private TMP_Text guideInstructionText;
        
        private const float PercentageMultiplier = 100.0f;
        private const float CompletionThreshold = 1.0f;

        private void OnEnable() => scanProvider.OnScanProgressUpdated += UpdateScanDisplay;
       

        private void OnDisable() => scanProvider.OnScanProgressUpdated -= UpdateScanDisplay;
   

        
        /// <summary>
        /// 수평/수직 진행률을 바탕으로 UI 텍스트를 갱신
        /// </summary>
        private void UpdateScanDisplay(float horizonProgress, float verticalProgress)
        {
            // 1. 전체 진행률 계산 (수평/수직 평균치 또는 최소치 기준 - 여기서는 평균으로 예시)
            float totalProgress = (horizonProgress + verticalProgress) * 0.5f;
            int percentage = Mathf.RoundToInt(totalProgress * PercentageMultiplier);

            if (progressValueText != null)
            {
                progressValueText.text = $"스캔 진행률 : {percentage}";
            }
            // 2. 상황에 맞는 안내 메시지 출력
            UpdateGuideMessage(horizonProgress, verticalProgress);
        }

        /// <summary>
        /// 부족한 스캔 영역에 따라 안내 텍스트 변경
        /// </summary>
        private void UpdateGuideMessage(float horizonProgress, float verticalProgress)
        {
            if (guideInstructionText == null)
            {
                Debug.LogError("안내텍스트가 비어있습니다!");
                return;
            }

            if (horizonProgress >= CompletionThreshold && verticalProgress >= CompletionThreshold)
            {
                guideInstructionText.text = "공간 분식이 완료되었습니다!";
            }
            else if (horizonProgress < CompletionThreshold && verticalProgress < CompletionThreshold)
            {
                guideInstructionText.text = "주변의 바닥과 벽을 골고루 비춰주세요.";
            }
            else if (horizonProgress < CompletionThreshold)
            {
                guideInstructionText.text = "바닥 면적을 조금 더 스캔해주세요";
            }
            else if (verticalProgress < CompletionThreshold)
            {
                guideInstructionText.text = "벽면 면적을 조금 더 스캔해주세요.";
            }
        }

        public void SetVisibility(bool isVisible) => gameObject.SetActive(isVisible);
    }
}