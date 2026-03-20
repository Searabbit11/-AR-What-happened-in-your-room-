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
        /// [핵심 수정] 타인의 닉네임과 점수가 보이지 않는 문제를 해결하기 위해 수동 매핑 로직을 적용했습니다.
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
                        // 1. 수동으로 딕셔너리에서 데이터를 추출 (가장 안전한 방식)
                        var dataDict = document.ToDictionary();
                        
                        UserData profile = new UserData();
                        
                        // UID 복구
                        profile.userUID = dataDict.ContainsKey("userUID") ? dataDict["userUID"].ToString() : document.Id;
                        
                        // [중요] 닉네임 복구 (userName 또는 nickname 필드 모두 대응)
                        if (dataDict.ContainsKey("userName")) profile.userName = dataDict["userName"].ToString();
                        else if (dataDict.ContainsKey("userNameText")) profile.userName = dataDict["userNameText"].ToString();
                        else profile.userName = "Unknown User";

                        // [중요] 점수 복구 (Firestore는 숫자를 long으로 저장하므로 명시적 형변환 필요)
                        if (dataDict.ContainsKey("bestScore")) 
                        {
                            profile.bestScore = Convert.ToInt32(dataDict["bestScore"]);
                        }
                        else 
                        {
                            profile.bestScore = 0;
                        }

                        rankings.Add(profile);
                        Debug.Log($"[RankingManager] 유저 로드 성공: {profile.userName} - {profile.bestScore}점");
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

            // 점수순 최종 정렬 보장
            return rankings.OrderByDescending(u => u.bestScore).ToList();
        }
    }
}
