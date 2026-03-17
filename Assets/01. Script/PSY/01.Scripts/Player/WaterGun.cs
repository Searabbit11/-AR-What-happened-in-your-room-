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
        [SerializeField] private float maxDistance = 20.0f;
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
        private Transform mainCameraTransform;

        public float CurrentWater => currentWaterAmount;
        public float MaxWater => maxWaterAmount;

        private void Start() => InitializeWaterGun();

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                ToggleSpray();
            }

            if (isSpraying == true)
            {
                if (currentWaterAmount <= 0)
                {
                    currentWaterAmount = 0;
                    SyncWaterToHub();
                    StopSpraying();
                    return;
                }

                currentWaterAmount -= consumptionRate * Time.deltaTime;
                
                // [정보 허브 연동] 실시간 동기화
                SyncWaterToHub();
                
                UpdateTargetPosition();
            }
        }

        private void InitializeWaterGun()
        {
            mainCameraTransform = Camera.main.transform;
            
            // [보강] 부모뿐만 아니라 자신에게서도 ICleanAgent를 찾습니다.
            owner = GetComponentInParent<ICleanAgent>();
            if (owner == null)
            {
                owner = GetComponent<ICleanAgent>();
            }

            if (owner == null)
            {
                Debug.LogError($"[WaterGun Error] {gameObject.name} 또는 그 부모에서 ICleanAgent를 찾을 수 없습니다. XR Origin의 Player 오브젝트에 ICleanAgent를 상속받은 컴포넌트를 추가해주세요.");
            }

            GameObject dummy = new GameObject("WaterBeam_TargetPoint");
            targetPoint = dummy.transform;
            targetPoint.SetParent(mainCameraTransform);

            SyncWaterToHub();
        }

        public void FillWater(float amount)
        {
            currentWaterAmount = Mathf.Min(currentWaterAmount + amount, maxWaterAmount);
            SyncWaterToHub();
        }

        /// <summary>
        /// [정보 허브 연동] 현재 물의 양을 GameStatusController에 보고합니다.
        /// </summary>
        private void SyncWaterToHub()
        {
            if (GameStatusController.IsInitialized == true)
            {
                GameStatusController.Instance.UpdateWater(currentWaterAmount);
            }
        }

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
    }
}
