using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Cysharp.Threading.Tasks;

namespace ParkSeyang
{
    /// <summary>
    /// 사용자 인증을 처리하는 로그인 화면입니다.
    /// BaseUI를 상속받으며 AuthUIController를 통해 비즈니스 로직을 수행합니다.
    /// </summary>
    public class LoginUI : BaseUI
    {
        public override UIType UIType => UIType.Login;

        [Header("UI Root Elements")]
        [SerializeField] private GameObject backgroundImage; 
        [SerializeField] private GameObject loginContent;

        [Header("Input Components")]
        [SerializeField] private TMP_InputField idInput;        // email -> id로 변경 (가이드 반영)
        [SerializeField] private TMP_InputField passwordInput;   

        [Header("Buttons")]
        [SerializeField] private Button loginButton;
        [SerializeField] private Button registerButton;
        [SerializeField] private Button closeButton;

        [Header("Feedback UI")]
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private GameObject loadingOverlay;

        [Header("Logic Controller")]
        [SerializeField] private AuthUIController authController = new AuthUIController();

        protected override void Start()
        {
            base.Start();

            // 버튼 이벤트 바인딩 (Async/Forget 방식 적용)
            if (loginButton != null) loginButton.onClick.AddListener(() => OnLoginButtonClicked().Forget());
            if (registerButton != null) registerButton.onClick.AddListener(() => OnRegisterButtonClicked().Forget());
            if (closeButton != null) closeButton.onClick.AddListener(OnCloseButtonClicked);

            ResetUI();
        }

        private void ResetUI()
        {
            if (statusText != null) statusText.text = "";
            if (loadingOverlay != null) loadingOverlay.SetActive(false);
            SetButtonsInteractable(true);
        }

        private async UniTaskVoid OnLoginButtonClicked()
        {
            SetLoading(true);
            if (statusText != null) statusText.text = "로그인 시도 중...";

            var (success, message) = await authController.LoginAsync(idInput.text, passwordInput.text, this.GetCancellationTokenOnDestroy());

            if (statusText != null)
            {
                statusText.text = message;
                statusText.color = success ? Color.green : Color.red;
            }

            if (success == true)
            {
                await UniTask.Delay(1000); // 성공 메시지 표시 후 이동
                if (GameSceneManager.IsInitialized == true)
                {
                    UIManager.Instance.SetUIActive(UIType.Login, false);
                    GameSceneManager.Instance.ToLoading();
                }
            }
            else
            {
                SetLoading(false);
            }
        }

        private async UniTaskVoid OnRegisterButtonClicked()
        {
            SetLoading(true);
            if (statusText != null) statusText.text = "회원가입 시도 중...";

            var (success, message) = await authController.SignUpAsync(idInput.text, passwordInput.text, this.GetCancellationTokenOnDestroy());

            if (statusText != null)
            {
                statusText.text = message;
                statusText.color = success ? Color.green : Color.red;
            }

            SetLoading(false);
        }

        private void OnCloseButtonClicked()
        {
            UIManager.Instance.SetUIActive(UIType.Login, false);
            UIManager.Instance.SetUIActive(UIType.Title, true);
        }

        private void SetLoading(bool isLoading)
        {
            if (loadingOverlay != null) loadingOverlay.SetActive(isLoading);
            SetButtonsInteractable(isLoading == false);
        }

        private void SetButtonsInteractable(bool interactable)
        {
            if (loginButton != null) loginButton.interactable = interactable;
            if (registerButton != null) registerButton.interactable = interactable;
            if (closeButton != null) closeButton.interactable = interactable;
        }

        public override void Open()
        {
            base.Open();
            ResetUI();
            if (backgroundImage != null) backgroundImage.SetActive(true);
            if (loginContent != null) loginContent.SetActive(true);
        }

        public override void Close()
        {
            if (backgroundImage != null) backgroundImage.SetActive(false);
            if (loginContent != null) loginContent.SetActive(false);
            base.Close();
        }
    }
}
