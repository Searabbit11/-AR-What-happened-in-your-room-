namespace JSH
{
    using UnityEngine;
    using UnityEngine.UI;
    using UnityEngine.Serialization;
    using Cysharp.Threading.Tasks;

    public sealed class AuthUIController : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] [FormerlySerializedAs("emailInput")] private InputField idInput;
        [SerializeField] private InputField passwordInput;
        [SerializeField] private Button loginButton;
        [SerializeField] private Button signUpButton;
        [SerializeField] private Text statusText;
        [SerializeField] private GameObject loadingOverlay;

        private void Awake()
        {
            if (loginButton != null) loginButton.onClick.AddListener(() => OnLoginClicked().Forget());
            if (signUpButton != null) signUpButton.onClick.AddListener(() => OnSignUpClicked().Forget());

            ResetUI();
        }

        private void ResetUI()
        {
            if (statusText != null)
            {
                statusText.text = "ID와 비밀번호를 입력하세요.";
                statusText.color = Color.gray;
            }

            if (loadingOverlay != null)
            {
                loadingOverlay.SetActive(false);
            }
        }

        private async UniTaskVoid OnLoginClicked()
        {
            Debug.Log($"[AuthUIController] OnLoginClicked called. ID: {idInput.text}");
            if (idInput == null || passwordInput == null) return;

            SetLoading(true);
            if (statusText != null) statusText.text = "로그인 중...";

            var result = await FirebaseAuthManager.Instance.SignInWithIdAsync(idInput.text, passwordInput.text, this.GetCancellationTokenOnDestroy());
            Debug.Log($"[AuthUIController] Login result: {result.success}, {result.message}");

            if (statusText != null)
            {
                statusText.text = result.message;
                statusText.color = result.success ? Color.green : Color.red;
            }

            SetLoading(false);
        }

        private async UniTaskVoid OnSignUpClicked()
        {
            Debug.Log($"[AuthUIController] OnSignUpClicked called. ID: {idInput.text}");
            if (idInput == null || passwordInput == null) return;

            SetLoading(true);
            if (statusText != null) statusText.text = "회원가입 중...";

            var result = await FirebaseAuthManager.Instance.SignUpWithIdAsync(idInput.text, passwordInput.text, this.GetCancellationTokenOnDestroy());
            Debug.Log($"[AuthUIController] SignUp result: {result.success}, {result.message}");

            if (statusText != null)
            {
                statusText.text = result.message;
                statusText.color = result.success ? Color.green : Color.red;
            }

            SetLoading(false);
        }

        private void SetLoading(bool isLoading)
        {
            if (loginButton != null) loginButton.interactable = !isLoading;
            if (signUpButton != null) signUpButton.interactable = !isLoading;
            if (loadingOverlay != null) loadingOverlay.SetActive(isLoading);
        }
    }
}