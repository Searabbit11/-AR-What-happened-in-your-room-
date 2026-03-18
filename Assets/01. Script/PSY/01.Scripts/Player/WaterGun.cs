using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ParkSeyang
{
    /// <summary>
    /// 플레이어의 물총 기능을 담당하는 클래스입니다.
    /// 물의 수량 관리(GameStatusController 위임)와 Raycast 로직을 수행합니다.
    /// </summary>
    public class WaterGun : MonoBehaviour
    {
        [Header("Beam Settings")]
        [SerializeField] private Transform muzzlePoint;    
        [SerializeField] private float maxDistance = 25.0f;        // 최대 사거리 (10 -> 25로 확장)
        [SerializeField] private float defaultVisualDistance = 15.0f; // 충돌 없을 때 물줄기 길이 (5 -> 15로 확장)
        [SerializeField] private LayerMask hitLayers;

        [Header("Cleaning Settings")]
        [SerializeField] private float cleaningPower = 1.0f; 

        [Header("Water Settings")]
        [SerializeField] private float currentWaterAmount = 100f; 
        [SerializeField] private float maxWaterAmount = 100f;    
        [SerializeField] private float consumptionRate = 10f;    

        private ICleanAgent owner;         
        private Transform targetPoint;     
        private bool isSpraying = false;
        private bool isInitialized = false;

        public float CurrentWater => currentWaterAmount;
        public float MaxWater => maxWaterAmount;

        private void Start()
        {
            // [최적화] AR 시스템이 완전히 자리를 잡을 수 있도록 한 프레임 대기 후 초기화합니다.
            StartCoroutine(RoutineInitialize());
        }

        private IEnumerator RoutineInitialize()
        {
            yield return null;
            InitializeWaterGun();
        }

        private void Update()
        {
            if (isInitialized == false) return;
            
            // [모바일 최적화] 키보드 입력 체크를 제거하고 UI 버튼 이벤트를 통해 제어합니다.

            if (isSpraying == true)
            {
                if (currentWaterAmount <= 0)
                {
                    currentWaterAmount = 0;
                    
                    StopSpraying();
                    return;
                }

                currentWaterAmount -= consumptionRate * Time.deltaTime;
               
                SyncWaterToHub(); 
                // 매 프레임 조준점 갱신
                UpdateTargetPosition();
            }
        }

        /// <summary>
        /// 현재 물 잔량을 게임 시스템 허브(GameStatusController)에 동기화합니다.
        /// </summary>
        private void SyncWaterToHub()
        {
            if (GameStatusController.IsInitialized == true)
            {
                GameStatusController.Instance.UpdateWater(currentWaterAmount);
            }
        }

        private void InitializeWaterGun()
        {
            // [보강] 에이전트 찾기
            owner = GetComponentInParent<ICleanAgent>();
            if (owner == null) owner = GetComponent<ICleanAgent>();

            if (owner == null)
            {
                Debug.LogError($"[WaterGun Error] {gameObject.name} 또는 부모에게 ICleanAgent가 없습니다.");
            }

            // [보강] MuzzlePoint가 인스펙터에서 누락되었다면 자식에서 찾음 (Blaster1 내부 등)
            if (muzzlePoint == null)
            {
                muzzlePoint = transform.Find("Muzzle");
                if (muzzlePoint == null) muzzlePoint = transform.GetComponentInChildren<Transform>().Find("Muzzle");
            }

            // [핵심] 조준점 더미 생성 및 초기 위치 설정
            GameObject dummy = new GameObject("WaterBeam_TargetPoint");
            targetPoint = dummy.transform;
            
            // [최적화] 부모를 물총 본체로 설정하여 씬 전환 및 파괴 시 함께 관리되도록 함
            targetPoint.SetParent(transform);

            isInitialized = true;
        }

        private void UpdateTargetPosition()
        {
            if (targetPoint == null || muzzlePoint == null) return;

            // [변경] 카메라가 아닌 물총의 총구(Muzzle)에서 레이 발사
            Ray ray = new Ray(muzzlePoint.position, muzzlePoint.forward);
            
            if (Physics.Raycast(ray, out RaycastHit hit, maxDistance, hitLayers))
            {
                // 충돌 지점으로 조준점 이동
                targetPoint.position = hit.point;

                if (CleanupSystem.IsInitialized == true && CleanupSystem.Instance.HasCleanable(hit.collider) == true)
                {
                    ICleanable target = CleanupSystem.Instance.GetCleanable(hit.collider);
                    CleanupEvent cleanEvent = new CleanupEvent
                    {
                        Sender = owner,
                        Receiver = target,
                        Power = cleaningPower * Time.deltaTime,
                        HitPosition = hit.point
                    };
                    CleanupSystem.Instance.InvokeCleanEvent(cleanEvent);
                }
            }
            else
            {
                // [변경] 충돌이 없을 경우, 총구 정면의 기본 거리(defaultVisualDistance)에 조준점 배치
                targetPoint.position = muzzlePoint.position + (muzzlePoint.forward * defaultVisualDistance);
            }
        }

        public void ToggleSpray()
        {
            // [개선] 물이 0.1% 이하이고 충전 범위 내에 있을 때 -> 충전 모드 토글
            if (currentWaterAmount <= 0.1f && InGameSystem.Instance != null && InGameSystem.Instance.IsNearWaterTank == true)
            {
                InGameSystem.Instance.IsRefilling = !InGameSystem.Instance.IsRefilling;
                Debug.Log($"[WaterGun] Refilling Mode: {InGameSystem.Instance.IsRefilling}");
                return;
            }

            // 일반 발사 제어 (충전 중에는 발사 불가)
            if (InGameSystem.Instance != null && InGameSystem.Instance.IsRefilling == true) return;

            if (isSpraying == false && currentWaterAmount <= 0) return;

            if (isSpraying == false) StartSpraying();
            else StopSpraying();
        }

        public void StartSpraying()
        {
            if (CleanupSystem.IsInitialized == false) return;
            
            // 물이 없거나 충전 중이면 발사 불가
            if (currentWaterAmount <= 0 || (InGameSystem.Instance != null && InGameSystem.Instance.IsRefilling == true)) return;

            isSpraying = true;
            CleanupSystem.Instance.StartSpraying(owner, muzzlePoint, targetPoint);
        }

        public void StopSpraying()
        {
            isSpraying = false;
            if (CleanupSystem.IsInitialized == true)
            {
                CleanupSystem.Instance.StopSpraying(owner);
            }
        }

        /// <summary>
        /// 물을 충전합니다. (WaterTank 등에서 호출)
        /// </summary>
        public void FillWater(float amount)
        {
            currentWaterAmount = Mathf.Min(currentWaterAmount + amount, maxWaterAmount);
            SyncWaterToHub();

            // [개선] 물이 가득 차면 충전 모드 자동 해제
            if (currentWaterAmount >= maxWaterAmount && InGameSystem.Instance != null)
            {
                InGameSystem.Instance.IsRefilling = false;
            }
        }
    }
}
