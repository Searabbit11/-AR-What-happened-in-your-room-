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
            
            // 1. 데이터 저장 및 정산 시작
            SaveResultAsync().Forget();

            // 2. 게임 종료 시 HUD 비활성화 및 결과 UI 표시
            if (UIManager.IsInitialized == true)
            {
                UIManager.Instance.SetUIActive(UIType.HUD, false);
                UIManager.Instance.SetUIActive(UIType.Result, true);
            }

            // 3. 로그 출력
            if (GameStatusController.IsInitialized == true)
            {
                Debug.Log($"<color=cyan>[Result]</color> Game Over. Final Score: {GameStatusController.Instance.CurrentScore}");
            }
        }

        /// <summary>
        /// 이번 판의 결과를 유저 데이터(최고 기록)에 저장하고 랭킹을 갱신합니다.
        /// </summary>
        private async UniTaskVoid SaveResultAsync()
        {
            if (GameStatusController.IsInitialized == false) return;
            int finalScore = GameStatusController.Instance.CurrentScore;

            // 1. [최고 점수 갱신 및 개인 데이터 저장]
            if (UserDataManager.IsInitialized == true && UserDataManager.Instance.IsDataLoaded == true)
            {
                // TryUpdateBestScore 내부에서 기존 기록과 비교 후, 갱신 시 자동 저장(SaveUserDataAsync)을 수행합니다.
                await UserDataManager.Instance.TryUpdateBestScore(finalScore);
            }

            // 2. [랭킹 시스템 동기화] (팀원 시스템 브릿지 - 추후 통합 예정)
            if (JSH.ScoreUIController.Instance != null)
            {
                await JSH.ScoreUIController.Instance.UpdateScoreAndBoardAsync(finalScore);
                Debug.Log($"[ResultState] Ranking sync request sent: {finalScore}");
            }

            Debug.Log("[ResultState] Data sync process finished.");
        }

        public override void UpdateState() { }

        public override void ExitState() { }
    }
}
