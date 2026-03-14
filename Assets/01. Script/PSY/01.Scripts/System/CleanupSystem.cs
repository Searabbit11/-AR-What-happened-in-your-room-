using System;
using System.Collections.Generic;
using UnityEngine;

namespace ParkSeyang
{
    /// <summary>
    /// 오염물 세척 로직을 중재하는 중앙 시스템입니다. (CombatSystem 계승)
    /// 옵저버 패턴을 활용하여 세척 시 발생하는 이벤트를 외부에서 구독할 수 있도록 합니다.
    /// </summary>
    public class CleanupSystem : SingletonBase<CleanupSystem>
    {
        [SerializeField] private CleanupEffectData effectData;
        private CleanupEventBinder eventBinder;

        public class Events
        {
            // 오염물이 세척(데미지)을 받았을 때
            public Action<CleanupEvent> OnSomeoneCleaned;
            
            // 오염물이 완전히 제거되었을 때
            public Action<CleanupEvent> OnSomeoneRemoved;

            // 세척 발사 시작 (발신자, 총구, 조준점)
            public Action<ICleanAgent, Transform, Transform> OnStartSpraying;

            // 세척 발사 종료 (발신자)
            public Action<ICleanAgent> OnStopSpraying;
        }

        public Events Subscribe { get; private set; } = new Events();

        private Dictionary<Collider, ICleanable> CleanableDic { get; set; }

        protected override void OnInitialize()
        {
            if (CleanableDic == null)
            {
                CleanableDic = new Dictionary<Collider, ICleanable>();
            }

            // [추가] 바인더 초기화 및 이벤트 연결
            if (eventBinder == null)
            {
                eventBinder = new CleanupEventBinder();
            }

            eventBinder.Initialize(effectData);
            eventBinder.Enable();
        }

        protected override void OnDispose()
        {
            // [추가] 바인더 연결 해제
            eventBinder?.Disable();
        }

        /// <summary>
        /// 세척 발사를 시작합니다.
        /// </summary>
        public void StartSpraying(ICleanAgent agent, Transform muzzle, Transform target)
        {
            Subscribe.OnStartSpraying?.Invoke(agent, muzzle, target);
        }

        /// <summary>
        /// 세척 발사를 종료합니다.
        /// </summary>
        public void StopSpraying(ICleanAgent agent)
        {
            Subscribe.OnStopSpraying?.Invoke(agent);
        }

        /// <summary>
        /// 세척 이벤트를 발생시킵니다.
        /// </summary>
        public void InvokeCleanEvent(CleanupEvent cleanupEvent)
        {
            if (cleanupEvent.Receiver != null)
            {
                cleanupEvent.Receiver.OnClean(cleanupEvent.Power, cleanupEvent.HitPosition);
                Subscribe.OnSomeoneCleaned?.Invoke(cleanupEvent);

                // [추가] 발신자(플레이어 등)에게 세척 성과를 알림 (점수 계산용)
                cleanupEvent.Sender?.OnCleanupDetected(cleanupEvent);
            }
        }

        /// <summary>
        /// 오염물 제거 이벤트를 발생시킵니다.
        /// </summary>
        public void InvokeRemoveEvent(CleanupEvent cleanupEvent)
        {
            Subscribe.OnSomeoneRemoved?.Invoke(cleanupEvent);

            // [추가] 발신자에게 완전 제거 성과를 알림 (보너스 점수용)
            cleanupEvent.Sender?.OnCleanupRemoved(cleanupEvent);
        }

        #region ICleanable Management

        public void AddCleanable(Collider col, ICleanable cleanable)
        {
            if (col == null || cleanable == null) return;
            CleanableDic.TryAdd(col, cleanable);
        }

        public void RemoveCleanable(Collider col)
        {
            if (col == null || CleanableDic.ContainsKey(col) == false) return;
            CleanableDic.Remove(col);
        }

        public bool HasCleanable(Collider col)
        {
            if (col == null) return false;
            return CleanableDic.ContainsKey(col);
        }

        public ICleanable GetCleanable(Collider col)
        {
            if (col == null || CleanableDic.ContainsKey(col) == false) return null;
            return CleanableDic[col];
        }

        #endregion
    }
}
