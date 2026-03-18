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
            // 1. 시스템 제어 잠금 및 스캔 진행률 초기화
            context.SetControlLock(true);
            context.ScanProgress = 0f;

            // 2. [추가] 게임 데이터 허브 초기화 (점수 0, 시간 설정값, 물 100%)
            // 로비에서 넘어온 직후 또는 재시작 시점에 데이터를 깨끗하게 만듭니다.
            if (GameStatusController.Instance != null)
            {
                // 현재는 고정된 DEFAULT_GAME_DURATION을 사용하지만, 
                // 향후 SelectedDifficulty에 따라 다른 시간을 넘겨줄 수 있는 지점입니다.
                GameStatusController.Instance.ResetStatus(
                    InGameSystem.DEFAULT_GAME_DURATION, 
                    InGameSystem.MAX_WATER_CAPACITY
                );
            }

            // 3. AR 스캔 이벤트 구독 및 활성화
            if (context.ScanProvider != null)
            {
                context.ScanProvider.SetScanActive(true);
                context.ScanProvider.OnScanProgressUpdated += OnScanProgressUpdated;
            }
            
            Debug.Log("[InitializeState] Game Data Reset & AR Scan Started.");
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
        /// ARScanProvider로부터 받은 바닥 스캔 진행률을 전역 데이터에 동기화합니다.
        /// </summary>
        private void OnScanProgressUpdated(float horizontalProgress)
        {
            // [수정] 이제 바닥 스캔만 진행하므로 해당 값을 0~100으로 환산하여 저장합니다.
            context.ScanProgress = horizontalProgress * 100.0f;
        }
    }
}
