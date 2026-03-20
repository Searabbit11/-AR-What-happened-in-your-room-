using System;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using Firebase.Firestore;
using UnityEngine;

namespace ParkSeyang
{
    /// <summary>
    /// 글로벌 랭킹(리더보드) 시스템을 전담하는 매니저입니다.
    /// [수정] Time.timeScale에 영향을 받지 않는 리얼타임 초기화 로직이 적용되었습니다.
    /// </summary>
    public sealed class RankingManager : SingletonBase<RankingManager>
    {
        private FirebaseFirestore db;
        private const string COLLECTION_NAME = "Rankings";

        public static bool IsInitialized { get; private set; }

        protected override void OnInitialize()
        {
            IsInitialized = false;
            InitializeRankingSystem().Forget();
        }

        private async UniTask InitializeRankingSystem()
        {
            if (IsInitialized == true) return;

            // 1. FirebaseAuthManager의 App 초기화를 기다립니다. (리얼타임 대기)
            await FirebaseAuthManager.Instance.EnsureInitialized();

            try
            {
                if (FirebaseAuthManager.Instance.App != null)
                {
                    db = FirebaseFirestore.GetInstance(FirebaseAuthManager.Instance.App);
                    IsInitialized = true;
                    Debug.Log("[RankingManager] 랭킹 시스템 초기화 완료.");
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[RankingManager] 초기화 중 예외 발생: {e.Message}");
            }
        }

        public async UniTask EnsureInitialized()
        {
            try
            {
                // 최대 3초 대기 (리얼타임)
                await UniTask.WaitUntil(() => IsInitialized == true).Timeout(TimeSpan.FromSeconds(3));
            }
            catch (TimeoutException)
            {
                Debug.LogWarning("[RankingManager] 초기화 대기 시간 초과.");
            }
        }

        /// <summary>
        /// Firestore에서 상위 랭킹 데이터를 가져옵니다. (시간 독립적 실행)
        /// </summary>
        public async UniTask<List<UserData>> GetTopRankings(int limit = 10)
        {
            await EnsureInitialized();

            if (db == null) return new List<UserData>();

            List<UserData> rankings = new List<UserData>();

            try
            {
                Query query = db.Collection(COLLECTION_NAME).OrderByDescending("bestScore").Limit(limit);
                QuerySnapshot snapshot = await query.GetSnapshotAsync().AsUniTask();

                foreach (DocumentSnapshot document in snapshot.Documents)
                {
                    if (document.Exists == false) continue;
                    rankings.Add(document.ConvertTo<UserData>());
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[RankingManager] 랭킹 로드 오류: {e.Message}");
            }

            return rankings;
        }
    }
}
