using UnityEngine;

namespace ParkSeyang
{
    /// <summary>
    /// 물탱크 프리팹에 부착되어, 범위 내 플레이어의 물총(WaterGun)을 충전합니다.
    /// </summary>
    public class WaterTank : MonoBehaviour
    {
        [Header("충전 설정")]
        [SerializeField] private float chargeSpeed = 20f;

        [Header("참조 설정 (플레이어)")]
        [Tooltip("플레이어의 WaterGun 컴포넌트를 연결하세요.")]
        [SerializeField] private WaterGun cachedWaterGun;
        
        [Tooltip("플레이어의 몸체 콜라이더를 연결하세요.")]
        [SerializeField] private Collider playerCollider;

        private bool isPlayerInRange = false;

        private void Start()
        {
            // 명시적 참조 방식을 사용하므로 런타임 검색 로직을 제거합니다.
            if (cachedWaterGun == null) Debug.LogError($"[WaterTank] {gameObject.name}: WaterGun 참조가 누락되었습니다!");
            if (playerCollider == null) Debug.LogError($"[WaterTank] {gameObject.name}: PlayerCollider 참조가 누락되었습니다!");
        }

        private void Update()
        {
            // 플레이어가 범위 내에 있고, 유효한 물총 정보가 있으며, 시스템에서 충전 버튼을 눌렀을 때(IsRefilling)만 충전을 수행합니다.
            if (isPlayerInRange == true && cachedWaterGun != null && InGameSystem.Instance != null && InGameSystem.Instance.IsRefilling == true)
            {
                PerformCharging();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other == playerCollider)
            {
                isPlayerInRange = true;
                if (InGameSystem.Instance != null) InGameSystem.Instance.IsNearWaterTank = true;
                Debug.Log("[WaterTank] 충전 범위에 진입했습니다. 버튼을 눌러 충전을 시작하세요.");
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other == playerCollider)
            {
                isPlayerInRange = false;
                if (InGameSystem.Instance != null) 
                {
                    InGameSystem.Instance.IsNearWaterTank = false;
                    InGameSystem.Instance.IsRefilling = false; // 범위를 벗어나면 충전 상태 강제 해제
                }
                Debug.Log("[WaterTank] 충전 범위를 벗어났습니다.");
            }
        }

        private void PerformCharging() => cachedWaterGun.FillWater(chargeSpeed * Time.deltaTime);
    }
}
