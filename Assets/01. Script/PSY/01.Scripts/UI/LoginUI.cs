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
        [SerializeField] private TMP_InputField idInput;        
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
            if (statusText != null) 
            {
                statusText.text = "ID와 비밀번호를 입력하세요.";
                statusText.color = Color.gray;
            }

            if (loadingOverlay != null) loadingOverlay.SetActive(false);
            SetButtonsInteractable(true);
        }

        private async UniTaskVoid OnLoginButtonClicked()
        {
            SetLoading(true);
            if (statusText != null) 
            {
                statusText.text = "로그인 시도 중...";
                statusText.color = Color.white;
            }

            Debug.Log("[LoginUI] Starting login attempt...");
            var (success, message) = await authController.LoginAsync(idInput.text, passwordInput.text, this.GetCancellationTokenOnDestroy());
            Debug.Log($"[LoginUI] Login attempt finished. Success: {success}, Message: {message}");

            if (statusText != null)
            {
                statusText.text = message;
                statusText.color = success ? Color.green : Color.red;
            }

            if (success == true)
            {
                // [수정] 로그인 성공 시 입력한 ID를 보관하여 로딩 씬에서 사용할 수 있게 합니다.
                if (UserDataManager.Instance != null)
                {
                    UserDataManager.Instance.LastLoginId = idInput.text;
                }

                Debug.Log("[LoginUI] Login successful! Waiting 1s for transition (Realtime)...");
                // [수정] Time.timeScale 영향 없이 무조건 1초를 기다리도록 Realtime 설정
                await UniTask.Delay(System.TimeSpan.FromSeconds(1), delayType: DelayType.Realtime); 
                Debug.Log("[LoginUI] Delay finished. Starting UI/Scene transition.");
                
                if (UIManager.Instance != null)
                {
                    Debug.Log("[LoginUI] Hiding Login UI.");
                    UIManager.Instance.SetUIActive(UIType.Login, false);
                }

                if (GameSceneManager.Instance != null)
                {
                    Debug.Log("[LoginUI] Calling GameSceneManager.ToLoading().");
                    GameSceneManager.Instance.ToLoading();
                }
                else
                {
                    Debug.LogError("[LoginUI] GameSceneManager.Instance is NULL! Trying direct scene load.");
                    UnityEngine.SceneManagement.SceneManager.LoadScene("01_TestLoadingScene");
                }
            }
            else
            {
                Debug.LogWarning("[LoginUI] Login failed. Resetting UI state.");
                SetLoading(false);
            }
        }

        private async UniTaskVoid OnRegisterButtonClicked()
        {
            SetLoading(true);
            if (statusText != null) 
            {
                statusText.text = "회원가입 시도 중...";
                statusText.color = Color.white;
            }

            // 1. 회원가입 실행 (AuthUIController 중계)
            var (success, message) = await authController.SignUpAsync(idInput.text, passwordInput.text, this.GetCancellationTokenOnDestroy());

            if (success == true)
            {
                // [가이드 반영] 회원가입 성공 시 자동 로그인되므로, 강제로 로그아웃하여 수동 로그인을 유도합니다.
                //if (JSH.FirebaseAuthManager.Instance != null)
                //{
                //    JSH.FirebaseAuthManager.Instance.SignOut();
                //}

                // UI 피드백: 성공 메시지 출력 및 비밀번호 필드 정리
                if (statusText != null)
                {
                    statusText.text = "회원가입 성공! 가입한 ID로 로그인해 주세요.";
                    statusText.color = Color.green;
                }

                if (passwordInput != null) passwordInput.text = ""; // 보안 및 재입력 유도 위해 비밀번호만 초기화
                
                Debug.Log("[LoginUI] 회원가입 성공 후 수동 로그인 대기 상태로 전환.");
            }
            else
            {
                // 실패 시 에러 메시지 출력
                if (statusText != null)
                {
                    statusText.text = message;
                    statusText.color = Color.red;
                }
            }

            // 성공/실패 여부와 상관없이 다시 입력 가능하도록 로딩 해제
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
