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
    /// Firestore에서 타인의 데이터까지 확실하게 읽어올 수 있도록 수동 매핑 및 방어 로직이 포함되었습니다.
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
                Debug.LogError($"[RankingManager] 초기화 오류: {e.Message}");
            }
        }

        public async UniTask EnsureInitialized()
        {
            try
            {
                await UniTask.WaitUntil(() => IsInitialized == true).Timeout(TimeSpan.FromSeconds(3));
            }
            catch (TimeoutException)
            {
                Debug.LogWarning("[RankingManager] 초기화 대기 시간 초과.");
            }
        }

        /// <summary>
        /// Firestore에서 bestScore 기준 상위 유저 데이터를 가져옵니다.
        /// [핵심 수정] ConvertTo<UserData>()를 사용하여 타인의 데이터까지 완벽하게 로드합니다.
        /// </summary>
        public async UniTask<List<UserData>> GetTopRankings(int limit = 15)
        {
            await EnsureInitialized();

            if (db == null) return new List<UserData>();

            List<UserData> rankings = new List<UserData>();

            try
            {
                // bestScore 내림차순 쿼리
                Query query = db.Collection(COLLECTION_NAME).OrderByDescending("bestScore").Limit(limit);
                QuerySnapshot snapshot = await query.GetSnapshotAsync().AsUniTask();

                Debug.Log($"[RankingManager] Firestore에서 {snapshot.Documents.Count()}개의 랭킹 데이터를 발견했습니다.");

                foreach (DocumentSnapshot document in snapshot.Documents)
                {
                    if (document.Exists == false) continue;

                    try
                    {
                        // [해결책] 수동 매핑 대신 객체 변환 기능을 사용하여 모든 필드를 안전하게 가져옵니다.
                        UserData profile = document.ConvertTo<UserData>();
                        
                        if (profile != null)
                        {
                            // 문서 ID를 UID로 보완 (데이터 누락 방지)
                            if (string.IsNullOrEmpty(profile.userUID) == true) profile.userUID = document.Id;
                            
                            rankings.Add(profile);
                            Debug.Log($"[RankingManager] 유저 로드 성공: {profile.userName} - {profile.bestScore}점");
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.LogWarning($"[RankingManager] 유저 문서({document.Id}) 해석 중 오류: {ex.Message}");
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[RankingManager] 리더보드 로드 치명적 오류: {e.Message}");
            }

            // 점수순 최종 정렬 보장 및 반환
            return rankings.OrderByDescending(u => u.bestScore).ToList();
        }
    }
}
