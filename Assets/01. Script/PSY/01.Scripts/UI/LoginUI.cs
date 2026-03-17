using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ParkSeyang
{
    /// <summary>
    /// 사용자 인증을 처리하는 로그인 화면입니다.
    /// 배경과 핵심 콘텐츠를 명시적으로 제어하여 활성화 버그를 원천 차단합니다.
    /// </summary>
    public class LoginUI : BaseUI
    {
        public override UIType UIType => UIType.Login;

        [Header("UI Root Elements")]
        [Tooltip("배경 이미지 오브젝트를 연결하세요.")]
        [SerializeField] private GameObject backgroundImage; 
        
        [Tooltip("로그인 로직 패널(Login_v1)을 연결하세요.")]
        [SerializeField] private GameObject loginContent;

        [Header("Input Components (Legacy)")]
        [SerializeField] private InputField emailInput;      // 레거시 InputField 지원
        [SerializeField] private InputField passwordInput;   // 레거시 InputField 지원
        [SerializeField] private Toggle rememberMeToggle;

        [Header("Buttons")]
        [SerializeField] private Button loginButton;
        [SerializeField] private Button registerButton;
        [SerializeField] private Button closeButton;

        protected override void Start()
        {
            base.Start();

            // 버튼 이벤트 바인딩
            if (loginButton != null)
            {
                loginButton.onClick.AddListener(OnLoginButtonClicked);
            }

            if (registerButton != null)
            {
                registerButton.onClick.AddListener(OnRegisterButtonClicked);
            }

            if (closeButton != null)
            {
                closeButton.onClick.AddListener(OnCloseButtonClicked);
            }
        }

        private void OnLoginButtonClicked()
        {
            if (GameSceneManager.IsInitialized == true)
            {
                if (UIManager.Instance != null)
                {
                    UIManager.Instance.SetUIActive(UIType.Login, false);
                }

                // Enum 기반 전용 메서드를 사용하여 로딩 씬으로 전환
                GameSceneManager.Instance.ToLoading();
            }
        }

        private void OnRegisterButtonClicked() => 
            Debug.Log("[LoginUI] Register process triggered.");

        private void OnCloseButtonClicked()
        {
            if (UIManager.Instance != null)
            {
                UIManager.Instance.SetUIActive(UIType.Login, false);
                UIManager.Instance.SetUIActive(UIType.Title, true);
            }

            Debug.Log("[LoginUI] Returning to Title Screen via UIManager.");
        }

        // --- BaseUI 추상 메서드 구현 및 버그 수정 ---

        /// <summary>
        /// UI를 활성화할 때 배경과 핵심 콘텐츠를 명시적으로 함께 활성화합니다.
        /// </summary>
        public override void Open()
        {
            // 1. 최상위 부모 활성화
            gameObject.SetActive(true);

            // 2. [안정성] 배경과 콘텐츠를 확실하게 활성화
            if (backgroundImage != null)
            {
                backgroundImage.SetActive(true);
            }

            if (loginContent != null)
            {
                loginContent.SetActive(true);
            }
            else
            {
                // 핵심 패널 누락 시 경고 (Loud Fail)
                Debug.LogWarning($"[{name}] LoginContent(Login_v1)가 할당되지 않았습니다!");
            }
        }

        /// <summary>
        /// UI를 비활성화할 때 하위 요소들도 함께 정리합니다.
        /// </summary>
        public override void Close()
        {
            if (backgroundImage != null) backgroundImage.SetActive(false);
            if (loginContent != null) loginContent.SetActive(false);

            gameObject.SetActive(false);
        }

        public override void Refresh() { }
    }
}
