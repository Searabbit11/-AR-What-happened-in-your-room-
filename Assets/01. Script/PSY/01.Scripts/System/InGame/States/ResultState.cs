using UnityEngine;

namespace ParkSeyang
{
    /// <summary>
    /// 4단계: 종료 및 결과 단계
    /// 제한 시간 종료 후 점수 집계 및 결과 UI 출력을 담당합니다.
    /// </summary>
    public class ResultState : InGameStateBase
    {
        public override void EnterState()
        {
            context.SetControlLock(true);
            
            // [추가] 게임 종료 시 HUD 비활성화 및 결과 UI 표시
            if (UIManager.IsInitialized == true)
            {
                UIManager.Instance.SetUIActive(UIType.HUD, false);
                UIManager.Instance.SetUIActive(UIType.Result, true);
            }

            // [정보 허브 연동] 최종 점수 출력
            if (GameStatusController.IsInitialized == true)
            {
                Debug.Log($"<color=cyan>[Result]</color> Game Over. Final Score: {GameStatusController.Instance.CurrentScore}");
            }
        }

        public override void UpdateState() { }

        public override void ExitState() { }
    }
}
