using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Cysharp.Threading.Tasks;

namespace ParkSeyang
{
    /// <summary>
    /// ZeroDarkMos 님의 설계에 따른 ID/PW 기반 로그인 UI입니다.
    /// 회원가입 시 초기 정보를 생성하고, 조건에 따른 명확한 피드백을 제공합니다.
    /// </summary>
    public sealed class LoginUI : BaseUI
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

        protected override void Start()
        {
            base.Start();

            // 버튼 이벤트 연결 (async void 사용)
            if (loginButton != null) loginButton.onClick.AddListener(OnLoginButtonClicked);
            if (registerButton != null) registerButton.onClick.AddListener(OnRegisterButtonClicked);
            if (closeButton != null) closeButton.onClick.AddListener(OnCloseButtonClicked);

            ResetUI();
        }

        private void ResetUI()
        {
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
            if (string.IsNullOrWhiteSpace(idInput.text) || string.IsNullOrWhiteSpace(passwordInput.text))
            {
                if (statusText != null) 
                {
                    statusText.text = "아이디와 비밀번호를 모두 입력해주세요.";
                    statusText.color = Color.yellow;
                }
                return;
            }

            Debug.Log($"[LoginUI] Login process started for ID: {idInput.text}");

            // 1. FirebaseAuthManager를 통해 직접 로그인 시도
            var (success, message, uid) = await FirebaseAuthManager.Instance.SignInAsync(idInput.text, passwordInput.text);

            if (statusText != null)
            {
                statusText.text = message;
                statusText.color = success ? Color.green : Color.red;
            }

            if (success == true)
            {
                Debug.Log($"[LoginUI] Login successful. UID: {uid}. Starting data sync...");

                // 2. 데이터 로드 시도 (최대 5초 타임아웃)
                try
                {
                    Debug.Log("[LoginUI] Calling LoadUserDataAsync...");
                    await FirebaseFirestoreManager.Instance.LoadUserDataAsync(uid).Timeout(System.TimeSpan.FromSeconds(5));
                    Debug.Log("[LoginUI] LoadUserDataAsync completed.");
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning($"[LoginUI] 데이터 동기화 지연 또는 실패 (무시하고 진행): {e.Message}");
                }

                // 3. 로딩 씬으로 이동 준비
                Debug.Log("[LoginUI] Waiting 0.5s before scene transition...");
                await UniTask.Delay(500);
                
                if (GameSceneManager.Instance != null)
                {
                    Debug.Log("[LoginUI] Calling GameSceneManager.ToLoading()...");
                    GameSceneManager.Instance.ToLoading();
                }
                else
                {
                    Debug.LogError("[LoginUI] GameSceneManager instance is NULL! Checking direct load...");
                    UnityEngine.SceneManagement.SceneManager.LoadScene("01_TestLoadingScene");
                }
            }
            else
            {
                Debug.LogWarning($"[LoginUI] Login failed: {message}");
            }
        }

        private async void OnRegisterButtonClicked()
        {
            if (string.IsNullOrWhiteSpace(idInput.text) || string.IsNullOrWhiteSpace(passwordInput.text))
            {
                if (statusText != null) 
                {
                    statusText.text = "아이디와 비밀번호를 모두 입력해주세요.";
                    statusText.color = Color.yellow;
                }
                return;
            }

            // 회원가입 시도
            var (success, message, uid) = await FirebaseAuthManager.Instance.SignUpAsync(idInput.text, passwordInput.text);

            if (success == true)
            {
                // Firestore에 유저 초기 정보 생성 및 로컬 저장
                await FirebaseFirestoreManager.Instance.CreateInitialProfile(uid, idInput.text);

                if (statusText != null)
                {
                    statusText.text = "회원가입 성공! 비밀번호를 다시 입력해 주세요.";
                    statusText.color = Color.green;
                }
                
                // 비밀번호 입력창 비우고 다시 입력 유도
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
        }

        private void OnCloseButtonClicked()
        {
            // LoginUI 비활성화 및 TitleUI 활성화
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
