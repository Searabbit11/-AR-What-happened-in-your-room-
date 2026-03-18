using UnityEngine;

namespace ParkSeyang
{
    /// <summary>
    /// 물탱크 프리팹에 부착되어, 범위 내 플레이어의 물총(WaterGun)을 충전합니다.
    /// InGameSystem에 등록된 플레이어 정보를 참조합니다.
    /// </summary>
    public class WaterTank : MonoBehaviour
    {
        [Header("충전 설정")]
        [SerializeField] private float chargeSpeed = 20f;

        private bool isPlayerInRange = false;

        private void Update()
        {
            // 플레이어가 범위 내에 있고, 유효한 물총 정보가 있으며, 시스템에서 충전 버튼을 눌렀을 때(IsRefilling)만 충전을 수행합니다.
            if (isPlayerInRange == true && InGameSystem.Instance != null && InGameSystem.Instance.IsRefilling == true)
            {
                PerformCharging();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (InGameSystem.Instance == null || InGameSystem.Instance.PlayerCollider == null) return;

            if (other == InGameSystem.Instance.PlayerCollider)
            {
                isPlayerInRange = true;
                InGameSystem.Instance.IsNearWaterTank = true;
                Debug.Log("[WaterTank] 충전 범위에 진입했습니다. 버튼을 눌러 충전을 시작하세요.");
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (InGameSystem.Instance == null || InGameSystem.Instance.PlayerCollider == null) return;

            if (other == InGameSystem.Instance.PlayerCollider)
            {
                isPlayerInRange = false;
                InGameSystem.Instance.IsNearWaterTank = false;
                InGameSystem.Instance.IsRefilling = false; // 범위를 벗어나면 충전 상태 강제 해제
                Debug.Log("[WaterTank] 충전 범위를 벗어났습니다.");
            }
        }

        private void PerformCharging()
        {
            if (InGameSystem.Instance != null && InGameSystem.Instance.PlayerWaterGun != null)
            {
                InGameSystem.Instance.PlayerWaterGun.FillWater(chargeSpeed * Time.deltaTime);
            }
        }
    }
}
