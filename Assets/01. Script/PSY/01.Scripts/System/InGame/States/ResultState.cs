using UnityEngine;
using Cysharp.Threading.Tasks;

namespace ParkSeyang
{
    /// <summary>
    /// 4단계: 종료 및 결과 단계
    /// 제한 시간 종료 후 점수 집계, 데이터 저장 및 결과 UI 출력을 담당합니다.
    /// </summary>
    public class ResultState : InGameStateBase
    {
        public override void EnterState()
        {
            context.SetControlLock(true);
            
            // 1. [수정] 즉시 저장 대신 결과 UI만 표시합니다.
            if (UIManager.IsInitialized == true)
            {
                UIManager.Instance.SetUIActive(UIType.HUD, false);
                UIManager.Instance.SetUIActive(UIType.Result, true);
            }

            // 2. 로그 출력
            if (GameStatusController.IsInitialized == true)
            {
                Debug.Log($"<color=cyan>[Result]</color> Game Over. Final Score: {GameStatusController.Instance.CurrentScore}");
            }
        }

        /// <summary>
        /// 이번 판의 결과를 유저 데이터(최고 기록)에 저장하고 랭킹을 갱신합니다.
        /// 로비 버튼 클릭 시 ResultUI를 통해 호출될 예정입니다.
        /// </summary>
        public async UniTask SaveResultAsync()
        {
            if (GameStatusController.IsInitialized == false) return;
            int finalScore = GameStatusController.Instance.CurrentScore;

            try
            {
                // 1. [최고 점수 갱신 및 데이터 저장] 고도화된 매니저 사용
                await FirebaseFirestoreManager.Instance.UpdateBestScore(finalScore);

                // 2. [랭킹 시스템 동기화] (JSH 팀원 브릿지 유지)
                if (JSH.ScoreUIController.Instance != null)
                {
                    await JSH.ScoreUIController.Instance.UpdateScoreAndBoardAsync(finalScore);
                    Debug.Log($"[ResultState] Ranking sync request sent: {finalScore}");
                }

                Debug.Log("[ResultState] Data sync process finished.");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[ResultState] 데이터 저장 중 오류 발생: {e.Message}");
            }
        }

        public override void UpdateState() { }

        public override void ExitState() { }
    }
}
