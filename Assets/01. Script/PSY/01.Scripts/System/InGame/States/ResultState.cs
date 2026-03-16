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
            
            // [정보 허브 연동] 최종 점수 출력
            if (GameStatusController.IsInitialized == true)
            {
                Debug.Log($"<color=cyan>[Result]</color> Game Over. Final Score: {GameStatusController.Instance.CurrentScore}");
            }

            // TODO: UIManager.Open(UIType.Result) 등을 통해 결과 팝업 표시
        }

        public override void UpdateState() { }

        public override void ExitState() { }
    }
}
