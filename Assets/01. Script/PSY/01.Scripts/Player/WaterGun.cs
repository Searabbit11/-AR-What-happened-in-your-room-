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
        [SerializeField] private float maxDistance = 25.0f;        
        [SerializeField] private float defaultVisualDistance = 15.0f; 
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
            
            // [수정] 화면 전체 터치 감지 로직을 제거했습니다. 
            // 이제 오직 HUDUI의 버튼 클릭을 통해서만 제어됩니다.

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
            owner = GetComponentInParent<ICleanAgent>();
            if (owner == null) owner = GetComponent<ICleanAgent>();

            if (owner == null)
            {
                Debug.LogError($"[WaterGun Error] {gameObject.name} 또는 부모에게 ICleanAgent가 없습니다.");
            }

            if (muzzlePoint == null)
            {
                muzzlePoint = transform.Find("Muzzle");
                if (muzzlePoint == null) muzzlePoint = transform.GetComponentInChildren<Transform>().Find("Muzzle");
            }

            GameObject dummy = new GameObject("WaterBeam_TargetPoint");
            targetPoint = dummy.transform;
            targetPoint.SetParent(transform);

            isInitialized = true;
        }

        private void UpdateTargetPosition()
        {
            if (targetPoint == null || muzzlePoint == null) return;

            Ray ray = new Ray(muzzlePoint.position, muzzlePoint.forward);
            
            if (Physics.Raycast(ray, out RaycastHit hit, maxDistance, hitLayers))
            {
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
                targetPoint.position = muzzlePoint.position + (muzzlePoint.forward * defaultVisualDistance);
            }
        }

        /// <summary>
        /// UI 버튼 클릭 시 호출되어 발사 상태를 토글하거나 충전을 시작합니다.
        /// </summary>
        public void ToggleSpray()
        {
            if (InGameSystem.Instance == null) return;

            // 1. 이미 충전 중이라면, 버튼을 눌렀을 때 충전을 중단합니다.
            if (InGameSystem.Instance.IsRefilling == true)
            {
                InGameSystem.Instance.IsRefilling = false;
                Debug.Log("[WaterGun] 충전 수동 중단");
                return;
            }

            // 2. [기획 요건] 물게이지가 0%이고 물탱크 범위 내에 있을 때 버튼 터치 시 -> 충전 시작
            if (currentWaterAmount <= 0.1f && InGameSystem.Instance.IsNearWaterTank == true)
            {
                InGameSystem.Instance.IsRefilling = true;
                Debug.Log("[WaterGun] 충전 시작");
                return;
            }

            // 3. 일반 발사 토글 (한 번 누르면 시작, 다시 누르면 중지)
            if (isSpraying == true)
            {
                StopSpraying();
            }
            else
            {
                // 물이 있을 때만 발사 시작
                if (currentWaterAmount > 0)
                {
                    StartSpraying();
                }
            }
        }

        public void StartSpraying()
        {
            if (CleanupSystem.IsInitialized == false) return;
            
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

            if (currentWaterAmount >= maxWaterAmount && InGameSystem.Instance != null)
            {
                InGameSystem.Instance.IsRefilling = false;
            }
        }
    }
}
