using UnityEngine;
using System;
using System.Collections.Generic;

namespace ParkSeyang
{
    /// <summary>
    /// 게임의 전반적인 흐름(스캔, 카운트다운, 플레이, 종료)을 관리하는 메인 컨트롤러입니다.
    /// 데이터 관리 기능은 GameStatusController로 위임되었습니다.
    /// </summary>
    public class InGameSystem : SingletonBase<InGameSystem>
    {
        #region 상수 및 설정 데이터 (Constants & Settings)
        public const float MAX_SCAN_GAUGE = 100.0f;
        public const float DEFAULT_COUNTDOWN_DURATION = 5.0f;
        public const float DEFAULT_GAME_DURATION = 150.0f; // 2분 30초
        public const float MAX_WATER_CAPACITY = 100.0f;
        #endregion

        #region 외부 시스템 참조 (External System References)
        [Header("External Systems")]
        [SerializeField] private ARScanProvider arScanProvider;
        [SerializeField] private WaterTankSystem waterTankSystem;
        [SerializeField] private ARObjectSpawner arObjectSpawner;

        public ARScanProvider ScanProvider => arScanProvider;
        public WaterTankSystem TankSystem => waterTankSystem;
        public ARObjectSpawner ObjectSpawner => arObjectSpawner;
        #endregion

        #region 공유 상태 데이터 (Shared State Data)
        // [수정] 점수, 시간, 물 게이지는 GameStatusController가 관리합니다.
        // 스캔 진행률은 UI와 직접 연동될 예정이므로 시스템에서 참조만 유지합니다.
        [field: SerializeField] public float ScanProgress { get; set; } = 0f;
        
        public bool IsControlLocked { get; private set; } = true;
        public bool IsRefilling { get; set; } = false;
        public bool IsNearWaterTank { get; set; } = false; // [추가] 충전 범위 내 위치 여부
        #endregion

        #region 상태 머신 필드 (State Machine Fields)
        private Dictionary<Type, InGameStateBase> stateDictionary;
        private InGameStateBase currentState;
        #endregion

        #region 유니티 생명주기 (Unity Lifecycle)
        protected override void OnInitialize()
        {
            InitializeStateDictionary();
            ChangeState<InitializeState>();
        }

        private void Update() => currentState?.UpdateState();
        #endregion

        #region 상태 제어 로직 (State Control)
        private void InitializeStateDictionary()
        {
            stateDictionary = new Dictionary<Type, InGameStateBase>
            {
                { typeof(InitializeState), new InitializeState() },
                { typeof(CountdownState), new CountdownState() },
                { typeof(PlayState), new PlayState() },
                { typeof(ResultState), new ResultState() }
            };

            var parameter = new InGameStateBase.InGameParameter
            {
                system = this
            };

            foreach (var state in stateDictionary.Values)
            {
                state.Initialize(parameter);
            }
        }

        public void ChangeState<T>() where T : InGameStateBase
        {
            Type nextType = typeof(T);

            if (stateDictionary.ContainsKey(nextType) == false)
            {
                Debug.LogWarning($"[InGameSystem] {nextType.Name} 상태가 등록되지 않았습니다.");
                return;
            }

            currentState?.ExitState();
            currentState = stateDictionary[nextType];
            currentState.EnterState();

            Debug.Log($"[InGameSystem] State Transition: {nextType.Name}");
        }
        #endregion

        #region 공개 유틸리티 메서드 (Public Utilities)
        public void SetControlLock(bool isLocked) => IsControlLocked = isLocked;
        #endregion
    }
}
