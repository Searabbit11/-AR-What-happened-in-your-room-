namespace JSH
{
    using System;
    using System.Collections.Generic;
    using Cysharp.Threading.Tasks;
    using Firebase;
    using Firebase.Firestore;
    using UnityEngine;

    public sealed class FirebaseFirestoreManager : MonoBehaviour
    {
        private static FirebaseFirestoreManager _instance;
        public static FirebaseFirestoreManager Instance => _instance;

        private FirebaseFirestore _db;
        private const string SCORE_COLLECTION = "Scores";
        
        // 초기화 완료 여부를 추적하기 위한 소스
        private readonly UniTaskCompletionSource _initCompletionSource = new();
        public UniTask WaitUntilInitialized => _initCompletionSource.Task;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);
            
            InitializeFirestore().Forget();
        }

        private async UniTaskVoid InitializeFirestore()
        {
            try
            {
                // Firebase 의존성 체크 및 초기화 대기
                var status = await FirebaseApp.CheckAndFixDependenciesAsync().AsUniTask();
                
                if (status == DependencyStatus.Available)
                {
                    _db = FirebaseFirestore.DefaultInstance;
                    Debug.Log("[FirebaseFirestoreManager] Firestore initialized successfully.");
                    _initCompletionSource.TrySetResult();
                }
                else
                {
                    Debug.LogError($"[FirebaseFirestoreManager] Could not resolve all Firebase dependencies: {status}");
                    _initCompletionSource.TrySetException(new Exception($"Firebase dependencies not met: {status}"));
                }
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                _initCompletionSource.TrySetException(e);
            }
        }

        /// <summary>
        /// 점수를 Firestore에 업로드합니다. 초기화가 완료될 때까지 자동으로 대기합니다.
        /// </summary>
        public async UniTask UploadScoreAsync(string userId, int score)
        {
            await WaitUntilInitialized;

            if (_db == null)
            {
                Debug.LogError("[FirebaseFirestoreManager] Firestore is not initialized.");
                return;
            }

            var scoreData = new Dictionary<string, object>
            {
                { "userId", userId },
                { "score", score },
                { "timestamp", FieldValue.ServerTimestamp }
            };

            try
            {
                await _db.Collection(SCORE_COLLECTION).Document(userId).SetAsync(scoreData).AsUniTask();
                Debug.Log($"[FirebaseFirestoreManager] Score uploaded: {score} for {userId}");
            }
            catch (Exception e)
            {
                Debug.LogError($"[FirebaseFirestoreManager] Failed to upload score: {e.Message}");
            }
        }

        /// <summary>
        /// 상위 점수 랭킹을 가져옵니다. 초기화가 완료될 때까지 자동으로 대기합니다.
        /// </summary>
        public async UniTask<List<Dictionary<string, object>>> GetTopScoresAsync(int limit = 10)
        {
            await WaitUntilInitialized;

            if (_db == null) return null;

            try
            {
                var snapshot = await _db.Collection(SCORE_COLLECTION)
                    .OrderByDescending("score")
                    .Limit(limit)
                    .GetSnapshotAsync()
                    .AsUniTask();

                var results = new List<Dictionary<string, object>>();
                foreach (var doc in snapshot.Documents)
                {
                    results.Add(doc.ToDictionary());
                }

                return results;
            }
            catch (Exception e)
            {
                Debug.LogError($"[FirebaseFirestoreManager] Failed to get scores: {e.Message}");
                return null;
            }
        }
    }
}
