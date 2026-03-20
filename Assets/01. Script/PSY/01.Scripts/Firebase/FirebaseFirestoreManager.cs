using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using Firebase.Firestore;
using Newtonsoft.Json;
using UnityEngine;

namespace ParkSeyang
{
    /// <summary>
    /// Cloud Firestore 및 로컬 저장을 관리하는 매니저입니다.
    /// Rankings 컬렉션에 UID를 문서 ID로 사용하여 데이터를 관리합니다.
    /// </summary>
    public sealed class FirebaseFirestoreManager : SingletonBase<FirebaseFirestoreManager>
    {
        private FirebaseFirestore db;
        private const string COLLECTION_NAME = "Rankings";
        
        public UserData currentData { get; private set; }
        public bool IsInitialized { get; private set; }

        /// <summary>
        /// 유저 데이터가 로드되거나 변경되었을 때 발생하는 이벤트입니다.
        /// </summary>
        public Action OnDataUpdated;

        protected override void OnInitialize()
        {
            InitializeFirestore().Forget();
        }

        public async UniTask EnsureInitialized()
        {
            // [고도화] 최대 3초만 기다리고, 안 되면 로그를 남기고 진행합니다.
            try
            {
                await UniTask.WaitUntil(() => IsInitialized == true).Timeout(TimeSpan.FromSeconds(3));
            }
            catch (TimeoutException)
            {
                Debug.LogWarning("[FirebaseFirestoreManager] 초기화 대기 시간 초과. 제한된 기능으로 진행합니다.");
            }
        }

        private async UniTask InitializeFirestore()
        {
            if (IsInitialized == true) return;

            try
            {
                // 1. FirebaseAuthManager가 완전히 초기화될 때까지 대기
                await FirebaseAuthManager.Instance.EnsureInitialized();

                // 2. Firestore 인스턴스 생성
                if (FirebaseAuthManager.Instance.App != null)
                {
                    db = FirebaseFirestore.GetInstance(FirebaseAuthManager.Instance.App);
                    IsInitialized = true;
                    Debug.Log("[FirebaseFirestoreManager] Firestore 초기화 완료.");
                }
                else
                {
                    Debug.LogError("[FirebaseFirestoreManager] FirebaseApp이 Null입니다.");
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[FirebaseFirestoreManager] 초기화 중 예외 발생: {e.Message}");
            }
        }

        /// <summary>
        /// 회원가입 성공 시 호출되어 Firestore에 초기 유저 문서를 생성합니다.
        /// </summary>
        public async UniTask CreateInitialProfile(string uid, string id)
        {
            await EnsureInitialized();

            // [수정] 생성자 내부에서 "게스트1호", 0점, 시간 기록이 자동으로 처리됩니다.
            string emailAddress = $"{id}@2parkshinjo.com";
            currentData = new UserData(uid, emailAddress);
            
            try
            {
                await db.Collection(COLLECTION_NAME).Document(uid).SetAsync(currentData).AsUniTask();
                UserDataSystem.Instance.SaveUserData(currentData);
                Debug.Log($"[FirebaseFirestoreManager] 초기 프로필 생성 완료: {currentData.userName}");
            }
            catch (Exception e)
            {
                Debug.LogError($"[FirebaseFirestoreManager] 초기 프로필 생성 실패: {e.Message}");
            }
        }

        /// <summary>
        /// 로그인 성공 시 로컬과 서버 데이터를 비교하여 동기화하고 최적의 데이터를 로드합니다.
        /// </summary>
        public async UniTask<UserData> LoadUserDataAsync(string uid)
        {
            await EnsureInitialized();

            try
            {
                // 1. 서버와 로컬 데이터 병렬 로드 시도
                var serverTask = db.Collection(COLLECTION_NAME).Document(uid).GetSnapshotAsync().AsUniTask();
                UserData localData = UserDataSystem.Instance.LoadUserData();
                DocumentSnapshot serverSnapshot = await serverTask;

                UserData serverData = null;
                if (serverSnapshot.Exists == true)
                {
                    serverData = serverSnapshot.ConvertTo<UserData>();
                }

                // 2. 데이터 비교 및 동기화 결정
                currentData = ResolveDataConflict(localData, serverData, uid);

                // 3. 최종 결정된 데이터를 양쪽에 전파
                await SynchronizeData(currentData, localData, serverData);

                OnDataUpdated?.Invoke();
                Debug.Log($"[FirebaseFirestoreManager] 데이터 동기화 완료: {currentData.userName} (Score: {currentData.bestScore})");
                return currentData;
            }
            catch (Exception e)
            {
                Debug.LogError($"[FirebaseFirestoreManager] 데이터 로드 및 동기화 실패: {e.Message}");
                currentData = UserDataSystem.Instance.LoadUserData();
                return currentData;
            }
        }

        /// <summary>
        /// 로컬과 서버 데이터 중 승자를 결정합니다. (High-Score Winner)
        /// </summary>
        private UserData ResolveDataConflict(UserData local, UserData server, string uid)
        {
            // 둘 다 없는 경우 (완전 신규 유저)
            if (local == null && server == null) return null;

            // 한쪽만 있는 경우
            if (local == null) return server;
            if (server == null) return local;

            // 1순위: 최고 점수 비교
            if (local.bestScore > server.bestScore) return local;
            if (server.bestScore > local.bestScore) return server;

            // 2순위: 점수가 같다면 Timestamp 기반 최신 업데이트 시간 비교
            // Firestore.Timestamp는 자체적으로 비교 연산자를 지원하거나 CompareTo를 사용할 수 있습니다.
            return local.lastUpdated >= server.lastUpdated ? local : server;
        }

        /// <summary>
        /// 결정된 데이터를 로컬과 서버에 각각 최신화합니다.
        /// </summary>
        private async UniTask SynchronizeData(UserData winner, UserData local, UserData server)
        {
            if (winner == null) return;

            // 서버 데이터가 구버전이거나 없는 경우 업로드
            // (점수가 높거나, 점수는 같아도 시간이 더 최신인 경우)
            bool isServerOutdated = server == null || 
                                    winner.bestScore > server.bestScore || 
                                    winner.lastUpdated > server.lastUpdated;

            if (isServerOutdated == true)
            {
                await db.Collection(COLLECTION_NAME).Document(winner.userUID).SetAsync(winner).AsUniTask();
                Debug.Log("[FirebaseFirestoreManager] 서버 데이터를 승자 데이터(Timestamp 기준)로 갱신함");
            }

            // 로컬 데이터가 구버전이거나 없는 경우 저장
            bool isLocalOutdated = local == null || 
                                   winner.bestScore > local.bestScore || 
                                   winner.lastUpdated > local.lastUpdated;

            if (isLocalOutdated == true)
            {
                UserDataSystem.Instance.SaveUserData(winner);
                Debug.Log("[FirebaseFirestoreManager] 로컬 데이터를 승자 데이터(Timestamp 기준)로 갱신함");
            }
        }

        /// <summary>
        /// 가이드라인 준수: 현재 점수 > 기존 최고 점수인 경우에만 저장 및 업로드합니다.
        /// Write-Through 방식: 로컬 우선 저장 후 서버 업로드.
        /// </summary>
        public async UniTask UpdateBestScore(int currentScore)
        {
            if (currentData == null) currentData = UserDataSystem.Instance.LoadUserData();
            if (currentData == null) return;

            // 조건부 업로드 (가이드라인)
            if (currentScore <= currentData.bestScore)
            {
                Debug.Log($"[FirebaseFirestoreManager] 점수가 낮아 업로드 스킵 (현재: {currentScore}, 최고: {currentData.bestScore})");
                return;
            }

            currentData.bestScore = currentScore;
            
            // [수정] 메서드 하나로 Timestamp와 가독성용 문자열 시간을 동시에 갱신합니다.
            currentData.UpdateTimestamp();

            try
            {
                // 1. 로컬 저장 우선 (안정성 확보)
                UserDataSystem.Instance.SaveUserData(currentData);

                // 2. 서버 업로드 시도 (userUID 참조)
                await db.Collection(COLLECTION_NAME).Document(currentData.userUID).SetAsync(currentData).AsUniTask();
                
                Debug.Log($"[FirebaseFirestoreManager] 최고 점수 갱신 완료: {currentScore}");
            }
            catch (Exception e)
            {
                Debug.LogError($"[FirebaseFirestoreManager] 서버 점수 업데이트 실패 (로컬은 보존됨): {e.Message}");
            }
        }

        public UserData LoadLocal()
        {
            // 이제 로컬 로드는 UserDataSystem이 전담합니다.
            return UserDataSystem.Instance.LoadUserData();
        }
    }
}
