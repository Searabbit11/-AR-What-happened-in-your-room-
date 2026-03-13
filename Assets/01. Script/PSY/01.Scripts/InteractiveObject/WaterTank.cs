using UnityEngine;

namespace ParkSeyang
{
    /// <summary>
    /// 물탱크 프리팹에 부착되어, 범위 내 플레이어를 감지하고 충전 로직을 수행합니다.
    /// </summary>
    public class WaterTank : MonoBehaviour
    {
        [Header("충전 설정")]
        [SerializeField] private float chargeSpeed = 10f;

        private ARPlayerStatus cachedPlayerStatus;
        private Collider playerCollider;
        private bool isPlayerInRange = false;

        private void Start()
        {
            // 메인 카메라를 플레이어로 간주하고 필요한 정보를 미리 캐싱합니다.
            if (Camera.main != null)
            {
                cachedPlayerStatus = Camera.main.GetComponent<ARPlayerStatus>();
                playerCollider = Camera.main.GetComponent<Collider>();
            }

            if (cachedPlayerStatus == null)
            {
                Debug.LogWarning("[WaterTank] 플레이어의 ARPlayerStatus 컴포넌트를 찾을 수 없습니다.");
            }
        }

        private void Update()
        {
            // 플레이어가 범위 내에 있고, 유효한 상태 정보가 있을 때만 충전을 수행합니다.
            if (isPlayerInRange == true && cachedPlayerStatus != null)
            {
                PerformCharging();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            // 캐싱된 플레이어 콜라이더와 직접 비교하여 충전 시작 여부를 결정합니다.
            if (other == playerCollider)
            {
                isPlayerInRange = true;
                Debug.Log("[WaterTank] 플레이어가 충전 범위에 진입했습니다.");
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other == playerCollider)
            {
                isPlayerInRange = false;
                Debug.Log("[WaterTank] 플레이어가 충전 범위를 벗어났습니다.");
            }
        }

        private void PerformCharging() => 
            cachedPlayerStatus.FillWater(chargeSpeed * Time.deltaTime);
    }
}
