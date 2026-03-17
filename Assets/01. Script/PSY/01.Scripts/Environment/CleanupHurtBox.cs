using UnityEngine;

namespace ParkSeyang
{
    /// <summary>
    /// 세척 가능한 오브젝트의 실제 충돌 범위를 담당하는 컴포넌트입니다. (HurtBox 계승)
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class CleanupHurtBox : MonoBehaviour
    {
        public ICleanable Owner { get; private set; }
        
        [SerializeField] private Collider hurtCollider;
        public Collider Collider => hurtCollider;

        private void Awake()
        {
            if (hurtCollider == null)
            {
                hurtCollider = GetComponent<Collider>();
            }
        }

        /// <summary>
        /// 주인을 설정하고 CleanupSystem에 등록합니다.
        /// </summary>
        public void Initialize(ICleanable owner)
        {
            Owner = owner;

            if (hurtCollider == null)
            {
                hurtCollider = GetComponent<Collider>();
            }

            if (CleanupSystem.IsInitialized == true && hurtCollider != null)
            {
                CleanupSystem.Instance.AddCleanable(hurtCollider, Owner);
            }
        }

        private bool applicationIsQuitting = false;

        private void OnApplicationQuit() => applicationIsQuitting = true;

        private void OnDestroy()
        {
            // [개선] 앱 종료 중이 아니며, CleanupSystem이 유효할 때만 제거 로직을 수행합니다.
            if (applicationIsQuitting == false && CleanupSystem.IsInitialized == true && hurtCollider != null)
            {
                // 인스턴스가 살아있는지 한 번 더 체크하여 널 참조 에러를 방지합니다.
                if (CleanupSystem.Instance != null)
                {
                    CleanupSystem.Instance.RemoveCleanable(hurtCollider);
                }
            }
        }
    }
}
