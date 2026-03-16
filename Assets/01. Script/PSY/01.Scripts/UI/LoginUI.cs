using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ParkSeyang
{
    /// <summary>
    /// 사용자 인증을 처리하는 로그인 화면입니다.
    /// 이메일/비밀번호 입력 및 로그인 성공 시 로딩 씬으로 전환합니다.
    /// </summary>
    public class LoginUI : BaseUI
    {
        public override UIType UIType => UIType.Login;

        [Header("Input Components")]
        [SerializeField] private TMP_InputField emailInput;
        [SerializeField] private TMP_InputField passwordInput;
        [SerializeField] private Toggle rememberMeToggle;

        [Header("Buttons")]
        [SerializeField] private Button signInButton;
        [SerializeField] private Button signUpButton;
        [SerializeField] private Button closeButton;

        protected override void Start()
        {
            base.Start();

            // [기획 반영] 버튼 이벤트 바인딩
            if (signInButton != null)
            {
                signInButton.onClick.AddListener(OnSignInButtonClicked);
            }

            if (signUpButton != null)
            {
                signUpButton.onClick.AddListener(OnSignUpButtonClicked);
            }

            if (closeButton != null)
            {
                closeButton.onClick.AddListener(OnCloseButtonClicked);
            }
        }

        /// <summary>
        /// 로그인 버튼 클릭 시 호출됩니다. (Sign In Button)
        /// </summary>
        private void OnSignInButtonClicked()
        {
            string email = (emailInput != null) ? emailInput.text : string.Empty;
            string password = (passwordInput != null) ? passwordInput.text : string.Empty;

            // [임시] 현재는 프로토타입이므로 별도의 인증 없이 바로 로딩 씬으로 이동합니다.
            Debug.Log($"[LoginUI] Attempting Login with Email: {email}");

            if (GameSceneManager.IsInitialized == true)
            {
                // [기획 반영] 로그인 성공 시 01_TestLoadingScene으로 전환
                GameSceneManager.Instance.LoadScene("01_TestLoadingScene");
            }
        }

        /// <summary>
        /// 회원가입 버튼 클릭 시 호출됩니다. (Button)
        /// </summary>
        private void OnSignUpButtonClicked()
        {
            Debug.Log("[LoginUI] SignUp process triggered (Future scope).");
        }

        /// <summary>
        /// X 버튼 클릭 시 로그인 창을 닫고 다시 타이틀 화면을 활성화합니다.
        /// </summary>
        private void OnCloseButtonClicked()
        {
            // 1. 타이틀 UI 다시 활성화
            if (UIManager.IsInitialized == true)
            {
                UIManager.Instance.SetUIActive(UIType.Title, true);
            }

            // 2. 현재 로그인 창 닫기
            Close();

            Debug.Log("[LoginUI] Returning to Title Screen.");
        }
    }
}
