using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Cysharp.Threading.Tasks;

namespace ParkSeyang
{
    /// <summary>
    /// ZeroDarkMos 님의 설계에 따른 ID/PW 기반 로그인 UI입니다.
    /// [수정] 어떤 Time.timeScale 환경에서도 중단되지 않도록 시간 독립적으로 작동합니다.
    /// </summary>
    public sealed class LoginUI : BaseUI
    {
        public override UIType UIType => UIType.Login;
        
        // 팝업 속성을 유지하여 UIManager의 통제를 받습니다.
        public override bool IsPopup => true;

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

        // [추가] 중복 처리 방지 플래그
        private bool isProcessing = false;

        protected override void Start()
        {
            base.Start();

            if (loginButton != null) loginButton.onClick.AddListener(OnLoginButtonClicked);
            if (registerButton != null) registerButton.onClick.AddListener(OnRegisterButtonClicked);
            if (closeButton != null) closeButton.onClick.AddListener(OnCloseButtonClicked);

            ResetUI();
        }

        private void ResetUI()
        {
            isProcessing = false;
            if (statusText != null) 
            {
                statusText.text = "아이디와 비밀번호를 입력해주세요.";
                statusText.color = Color.white;
            }
            
            if (idInput != null) idInput.text = "";
            if (passwordInput != null) passwordInput.text = "";
        }

        private async void OnLoginButtonClicked()
        {
            if (isProcessing == true) return;
            
            if (string.IsNullOrWhiteSpace(idInput.text) || string.IsNullOrWhiteSpace(passwordInput.text))
            {
                if (statusText != null) 
                {
                    statusText.text = "아이디와 비밀번호를 모두 입력해주세요.";
                    statusText.color = Color.yellow;
                }
                return;
            }

            isProcessing = true;
            Debug.Log($"[LoginUI] Attempting login for ID: {idInput.text}");

            // [추가] 마지막 시도 ID 기록
            if (FirebaseAuthManager.Instance != null)
            {
                FirebaseAuthManager.Instance.UpdateLastAttemptedId(idInput.text);
            }

            try
            {
                // 1. FirebaseAuthManager를 통해 직접 로그인 시도
                var (success, message, uid) = await FirebaseAuthManager.Instance.SignInAsync(idInput.text, passwordInput.text);

                if (statusText != null)
                {
                    statusText.text = message;
                    statusText.color = success ? Color.green : Color.red;
                }

                if (success == true)
                {
                    Debug.Log($"[LoginUI] Login SUCCESS. UID: {uid}. Starting real-time data sync...");

                    // 2. 데이터 동기화 시도 (최대 5초 타임아웃, 시간 규모 무관하게 작동)
                    try
                    {
                        await FirebaseFirestoreManager.Instance.LoadUserDataAsync(uid).Timeout(System.TimeSpan.FromSeconds(5));
                    }
                    catch (System.Exception e)
                    {
                        Debug.LogWarning($"[LoginUI] Data sync exception (proceeding): {e.Message}");
                    }

                // 3. 씬 전환 시퀀스 (시스템 안정성을 위해 리얼타임 딜레이 사용)
                await UniTask.Delay(System.TimeSpan.FromMilliseconds(300), delayType: DelayType.Realtime);
                
                Debug.Log($"[LoginUI] Instance Check - GameSceneManager: {GameSceneManager.Instance != null}");

                if (GameSceneManager.Instance != null)
                {
                    Debug.Log("[LoginUI] Transitioning to Loading Scene via Manager.");
                    GameSceneManager.Instance.ToLoading();
                }
                else
                {
                    Debug.LogError("[LoginUI] GameSceneManager is MISSING! Loading scene directly.");
                    UnityEngine.SceneManagement.SceneManager.LoadScene("01_TestLoadingScene");
                }
                }
                else
                {
                    isProcessing = false;
                    Debug.LogWarning($"[LoginUI] Login FAILED: {message}");
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[LoginUI] Unexpected Error: {ex.Message}");
                isProcessing = false;
            }
        }

        private async void OnRegisterButtonClicked()
        {
            if (isProcessing == true) return;

            if (string.IsNullOrWhiteSpace(idInput.text) || string.IsNullOrWhiteSpace(passwordInput.text))
            {
                if (statusText != null) 
                {
                    statusText.text = "아이디와 비밀번호를 모두 입력해주세요.";
                    statusText.color = Color.yellow;
                }
                return;
            }

            isProcessing = true;
            var (success, message, uid) = await FirebaseAuthManager.Instance.SignUpAsync(idInput.text, passwordInput.text);

            if (success == true)
            {
                Debug.Log($"[LoginUI] SignUp SUCCESS. Creating profile for {uid}...");
                await FirebaseFirestoreManager.Instance.CreateInitialProfile(uid, idInput.text);

                if (statusText != null)
                {
                    statusText.text = "회원가입 성공! 비밀번호를 다시 입력해 주세요.";
                    statusText.color = Color.green;
                }
                
                if (passwordInput != null) passwordInput.text = "";
                passwordInput.ActivateInputField();
            }
            else
            {
                if (statusText != null)
                {
                    statusText.text = message;
                    statusText.color = Color.red;
                }
            }
            
            isProcessing = false;
        }

        private void OnCloseButtonClicked()
        {
            if (isProcessing == true) return;
            UIManager.Instance.SetUIActive(UIType.Login, false);
            UIManager.Instance.SetUIActive(UIType.Title, true);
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
