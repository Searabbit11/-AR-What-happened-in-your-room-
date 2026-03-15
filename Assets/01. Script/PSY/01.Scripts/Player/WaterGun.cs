using UnityEngine;
using UnityEngine.InputSystem;

namespace ParkSeyang
{
    /// <summary>
    /// 플레이어의 물총 기능을 담당하는 클래스입니다.
    /// 물의 수량(WaterAmount) 관리와 Raycast 로직을 수행합니다.
    /// </summary>
    public class WaterGun : MonoBehaviour
    {
        [Header("Beam Settings")]
        [SerializeField] private Transform muzzlePoint;    
        [SerializeField] private float maxDistance = 20.0f;
        [SerializeField] private LayerMask hitLayers;

        [Header("Cleaning Settings")]
        [SerializeField] private float cleaningPower = 1.0f; // 프레임당 세척력

        [Header("Water Settings")]
        [SerializeField] private float currentWaterAmount = 100f; // 현재 물의 양
        [SerializeField] private float maxWaterAmount = 100f;    // 최대 물 수용량
        [SerializeField] private float consumptionRate = 10f;    // 초당 물 소모량

        private ICleanAgent owner;         
        private Transform targetPoint;     
        private bool isSpraying = false;
        private Transform mainCameraTransform;

        public float CurrentWater => currentWaterAmount;
        public float MaxWater => maxWaterAmount;

        private void Start() => InitializeWaterGun();

        private void Update()
        {
            // 입력 처리
            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                ToggleSpray();
            }

            // 발사 중 로직
            if (isSpraying == true)
            {
                // 물이 다 떨어지면 자동 중단
                if (currentWaterAmount <= 0)
                {
                    StopSpraying();
                    return;
                }

                // 물 소모 및 타겟 갱신
                currentWaterAmount -= consumptionRate * Time.deltaTime;
                UpdateTargetPosition();
            }
        }

        private void InitializeWaterGun()
        {
            mainCameraTransform = Camera.main.transform;
            owner = GetComponentInParent<ICleanAgent>();

            GameObject dummy = new GameObject("WaterBeam_TargetPoint");
            targetPoint = dummy.transform;
            targetPoint.SetParent(mainCameraTransform);
        }

        /// <summary>
        /// 물을 충전합니다. (WaterTank에서 호출)
        /// </summary>
        public void FillWater(float amount) =>
            currentWaterAmount = Mathf.Min(currentWaterAmount + amount, maxWaterAmount);

        private void UpdateTargetPosition()
        {
            if (targetPoint == null) return;

            Ray ray = new Ray(mainCameraTransform.position, mainCameraTransform.forward);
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
                targetPoint.position = mainCameraTransform.position + (mainCameraTransform.forward * maxDistance);
            }
        }

        public void ToggleSpray()
        {
            // 물이 없으면 발사 불가
            if (isSpraying == false && currentWaterAmount <= 0) return;

            if (isSpraying == false) StartSpraying();
            else StopSpraying();
        }

        private void StartSpraying()
        {
            if (CleanupSystem.IsInitialized == false) return;
            isSpraying = true;
            CleanupSystem.Instance.StartSpraying(owner, muzzlePoint, targetPoint);
        }

        private void StopSpraying()
        {
            isSpraying = false;
            if (CleanupSystem.IsInitialized == true)
            {
                CleanupSystem.Instance.StopSpraying(owner);
            }
        }

        public bool IsSpraying => isSpraying;
    }
}
