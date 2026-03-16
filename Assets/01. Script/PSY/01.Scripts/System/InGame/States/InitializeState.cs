using UnityEngine;

namespace ParkSeyang
{
    /// <summary>
    /// 1단계: 초기화 및 환경 스캔 단계
    /// AR 스캔 진행률을 실시간으로 확인하며 스캔 완료 시 다음 단계로 전이합니다.
    /// </summary>
    public class InitializeState : InGameStateBase
    {
        public override void EnterState()
        {
            context.SetControlLock(true);
            context.ScanProgress = 0f;

            // [추가] AR 스캔 이벤트 구독
            if (context.ScanProvider != null)
            {
                context.ScanProvider.SetScanActive(true);
                context.ScanProvider.OnScanProgressUpdated += OnScanProgressUpdated;
            }
        }

        public override void UpdateState()
        {
            // [기획 반영] 스캔 조건이 모두 충족되면 카운트다운으로 전환
            if (context.ScanProvider != null && context.ScanProvider.IsScanRequirementMet() == true)
            {
                context.ChangeState<CountdownState>();
            }
        }

        public override void ExitState()
        {
            // 스캔이 완료되었으므로 이벤트 구독 해제 및 스캔 기능 비활성화
            if (context.ScanProvider != null)
            {
                context.ScanProvider.OnScanProgressUpdated -= OnScanProgressUpdated;
                context.ScanProvider.SetScanActive(false);
            }
        }

        /// <summary>
        /// ARScanProvider로부터 받은 진행률을 전역 데이터에 동기화합니다.
        /// </summary>
        private void OnScanProgressUpdated(float horizontal, float vertical)
        {
            // 수평과 수직 스캔의 평균값을 진행률로 사용하거나, 각자 표시할 수 있도록 InGameSystem에 반영
            // 여기서는 단순화를 위해 평균값 0~100으로 환산하여 저장합니다.
            context.ScanProgress = (horizontal + vertical) * 50.0f;
        }
    }
}
