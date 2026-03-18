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
        /// 이번 판의 결과를 유저 데이터(재화) 및 랭킹 시스템(점수)에 각각 저장합니다.
        /// </summary>
        private async UniTaskVoid SaveResultAsync()
        {
            if (GameStatusController.IsInitialized == false) return;
            int finalScore = GameStatusController.Instance.CurrentScore;

            // 병렬 저장을 위한 태스크 리스트
            var tasks = new System.Collections.Generic.List<UniTask>();

            // 1. [개인 재화 저장] (UserDataManager - /users/{uid})
            if (UserDataManager.IsInitialized == true && UserDataManager.Instance.IsDataLoaded == true)
            {
                var data = UserDataManager.Instance.CurrentUserData;
                data.gold += finalScore; // 1점당 1골드
                data.UpdateTimestamp();
                tasks.Add(UserDataManager.Instance.SaveUserDataAsync());
                Debug.Log($"[ResultState] Syncing resource: +{finalScore} Gold.");
            }

            // 2. [랭킹 점수 업로드] (JSH.ScoreUIController - /rankings/{uid} 등)
            if (JSH.ScoreUIController.Instance != null)
            {
                tasks.Add(JSH.ScoreUIController.Instance.UpdateScoreAndBoardAsync(finalScore));
                Debug.Log($"[ResultState] Uploading ranking score: {finalScore}");
            }

            // 모든 저장이 완료될 때까지 대기
            if (tasks.Count > 0)
            {
                await UniTask.WhenAll(tasks);
                Debug.Log("[ResultState] All data sync (Resource & Ranking) completed.");
            }
        }

        public override void UpdateState() { }

        public override void ExitState() { }
    }
}
