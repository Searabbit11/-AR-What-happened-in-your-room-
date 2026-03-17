using System;
using System.Collections.Generic;
using UnityEngine;
using PixPlays.ElementalVFX;

namespace ParkSeyang
{
    /// <summary>
    /// 세척 시스템의 시각적, 청각적 연출 데이터를 담는 클래스입니다.
    /// </summary>
    [Serializable]
    public class CleanupEffectData
    {
        [Header("Beam Settings")]
        public BeamVfx waterBeamPrefab;         // 물줄기 프리팹 (PixPlays)

        [Header("Removal Effects (Pending)")]
        public GameObject dustRemoveEffect;     // 일반 먼지 제거 이펙트
        public GameObject stubbornRemoveEffect; // 묵은 먼지 제거 이펙트
        public GameObject stainRemoveEffect;    // 때 제거 이펙트

        [Header("Audio Clips (Pending)")]
        public AudioClip washSound;             // 세척 중 소리 (Loop 추천)
        public AudioClip cleanFinishSound;      // 완전히 제거되었을 때 소리
    }

    /// <summary>
    /// CleanupSystem의 이벤트를 구독하여 실제 연출(이펙트, 사운드)을 수행합니다.
    /// 현재는 물줄기(Beam) 발사 기능만 활성화되어 있으며, 사운드와 제거 이펙트는 주석 처리되었습니다.
    /// </summary>
    public class CleanupEventBinder
    {
        private CleanupEffectData effectData;
        
        // 에이전트별 빔 인스턴스 관리
        private Dictionary<ICleanAgent, BeamVfx> beamInstances = new Dictionary<ICleanAgent, BeamVfx>();
        
        // [임시 주석] 사운드 관리를 위한 오디오 소스
        // private AudioSource loopAudioSource;

        public void Initialize(CleanupEffectData data)
        {
            effectData = data;

            /* [임시 주석] 사운드 시스템 비활성화
            if (CleanupSystem.Instance != null && loopAudioSource == null)
            {
                loopAudioSource = CleanupSystem.Instance.gameObject.AddComponent<AudioSource>();
                loopAudioSource.loop = true;
                loopAudioSource.playOnAwake = false;
                if (effectData != null) loopAudioSource.clip = effectData.washSound;
            }
            */
        }

        public void Enable()
        {
            if (CleanupSystem.Instance != null)
            {
                var events = CleanupSystem.Instance.Subscribe;
                events.OnSomeoneCleaned += OnSomeoneCleaned;
                events.OnSomeoneRemoved += OnSomeoneRemoved;
                events.OnStartSpraying += OnStartSpraying;
                events.OnStopSpraying += OnStopSpraying;
            }
        }

        public void Disable()
        {
            if (CleanupSystem.IsInitialized == false) return;

            var system = CleanupSystem.Instance;
            if (system != null && system.Subscribe != null)
            {
                var events = system.Subscribe;
                events.OnSomeoneCleaned -= OnSomeoneCleaned;
                events.OnSomeoneRemoved -= OnSomeoneRemoved;
                events.OnStartSpraying -= OnStartSpraying;
                events.OnStopSpraying -= OnStopSpraying;
            }
        }

        private void OnStartSpraying(ICleanAgent agent, Transform muzzle, Transform target)
        {
            if (agent == null || muzzle == null || target == null) return;
            if (effectData == null || effectData.waterBeamPrefab == null) return;

            if (beamInstances.ContainsKey(agent))
            {
                OnStopSpraying(agent);
            }

            // 빔 생성 및 초기화
            BeamVfx beam = UnityEngine.Object.Instantiate(effectData.waterBeamPrefab, muzzle);
            beam.transform.localPosition = Vector3.zero;
            beam.transform.localRotation = Quaternion.identity;
            
            VfxData data = new VfxData(beam.transform, target, 9999f, 0.5f);
            beam.Play(data);
            
            beamInstances.Add(agent, beam);

            /* [임시 주석] 사운드 재생 비활성화
            if (loopAudioSource != null && loopAudioSource.isPlaying == false)
            {
                loopAudioSource.Play();
            }
            */
        }

        private void OnStopSpraying(ICleanAgent agent)
        {
            if (beamInstances.TryGetValue(agent, out BeamVfx beam))
            {
                beam.Stop();
                UnityEngine.Object.Destroy(beam.gameObject, 0.5f);
                beamInstances.Remove(agent);
            }

            /* [임시 주석] 사운드 중단 비활성화
            if (beamInstances.Count == 0 && loopAudioSource != null)
            {
                loopAudioSource.Stop();
            }
            */
        }

        private void OnSomeoneCleaned(CleanupEvent cleanupEvent)
        {
            // BeamVfx 내부에서 자체 히트 이펙트를 처리함
        }

        private void OnSomeoneRemoved(CleanupEvent cleanupEvent)
        {
            if (effectData == null) return;

            /* [임시 주석] 제거 이펙트 및 사운드 연출 비활성화
            GameObject prefab = GetRemoveEffect(cleanupEvent.Receiver.Type);
            
            if (prefab != null)
            {
                GameObject removeFx = UnityEngine.Object.Instantiate(prefab, cleanupEvent.HitPosition, Quaternion.identity);
                UnityEngine.Object.Destroy(removeFx, 2.0f);
            }

            if (effectData.cleanFinishSound != null)
            {
                AudioSource.PlayClipAtPoint(effectData.cleanFinishSound, cleanupEvent.HitPosition);
            }
            */
        }

        private GameObject GetRemoveEffect(ContaminationType type)
        {
            return type switch
            {
                ContaminationType.Dust => effectData.dustRemoveEffect,
                ContaminationType.StubbornDust => effectData.stubbornRemoveEffect,
                ContaminationType.Stain => effectData.stainRemoveEffect,
                _ => effectData.dustRemoveEffect
            };
        }
    }
}
