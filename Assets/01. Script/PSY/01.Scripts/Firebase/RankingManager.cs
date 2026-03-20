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
    /// Firestore의 Rankings 컬렉션에서 상위 유저 데이터를 조회합니다.
    /// </summary>
    public sealed class RankingManager : SingletonBase<RankingManager>
    {
        private FirebaseFirestore db;
        private const string COLLECTION_NAME = "Rankings";

        protected override void OnInitialize()
        {
            InitializeRankingSystem().Forget();
        }

        private async UniTask InitializeRankingSystem()
        {
            // FirebaseAuthManager의 App 초기화를 기다립니다.
            while (FirebaseAuthManager.Instance.App == null)
            {
                await UniTask.Delay(500);
            }

            db = FirebaseFirestore.GetInstance(FirebaseAuthManager.Instance.App);
            Debug.Log("[RankingManager] 랭킹 시스템 초기화 완료.");
        }

        /// <summary>
        /// Firestore에서 bestScore 기준 내림차순으로 상위 10명의 랭킹 데이터를 가져옵니다.
        /// </summary>
        public async UniTask<List<UserData>> GetTopRankings(int limit = 10)
        {
            if (db == null)
            {
                Debug.LogWarning("[RankingManager] Firestore가 아직 초기화되지 않았습니다.");
                return new List<UserData>();
            }

            List<UserData> rankings = new List<UserData>();

            try
            {
                // 가이드라인에 따른 쿼리 구성: bestScore 내림차순 정렬 및 개수 제한
                Query query = db.Collection(COLLECTION_NAME).OrderByDescending("bestScore").Limit(limit);
                QuerySnapshot snapshot = await query.GetSnapshotAsync().AsUniTask();

                foreach (DocumentSnapshot document in snapshot.Documents)
                {
                    if (document.Exists == false) continue;
                    
                    UserData profile = document.ConvertTo<UserData>();
                    rankings.Add(profile);
                }
                
                Debug.Log($"[RankingManager] {rankings.Count}명의 랭킹 데이터를 성공적으로 로드했습니다.");
            }
            catch (Exception e)
            {
                Debug.LogError($"[RankingManager] 랭킹 로드 중 오류 발생: {e.Message}");
            }

            return rankings;
        }
    }
}
