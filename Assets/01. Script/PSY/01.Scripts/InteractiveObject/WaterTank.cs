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

        private WaterGun cachedWaterGun;
        private Collider playerCollider;
        private bool isPlayerInRange = false;

        private void Start()
        {
            // 메인 카메라 및 그 자식들에서 WaterGun 컴포넌트를 미리 캐싱합니다.
            if (Camera.main != null)
            {
                cachedWaterGun = Camera.main.GetComponentInChildren<WaterGun>();
                playerCollider = Camera.main.GetComponent<Collider>();
            }

            if (cachedWaterGun == null)
            {
                Debug.LogWarning("[WaterTank] 플레이어의 WaterGun 컴포넌트를 찾을 수 없습니다.");
            }
        }

        private void Update()
        {
            // 플레이어가 범위 내에 있고, 유효한 물총 정보가 있을 때만 충전을 수행합니다.
            if (isPlayerInRange == true && cachedWaterGun != null)
            {
                PerformCharging();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other == playerCollider)
            {
                isPlayerInRange = true;
                Debug.Log("[WaterTank] 물총 충전을 시작합니다.");
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other == playerCollider)
            {
                isPlayerInRange = false;
                Debug.Log("[WaterTank] 충전 범위를 벗어났습니다.");
            }
        }

        private void PerformCharging() => 
            cachedWaterGun.FillWater(chargeSpeed * Time.deltaTime);
    }
}
