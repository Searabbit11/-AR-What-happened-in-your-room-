using UnityEngine;
using UnityEngine.UI;
using TMPro; // TMP 사용 시 필요
using Cysharp.Threading.Tasks;

public sealed class AuthUIController : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private InputField emailInput;
    [SerializeField] private InputField passwordInput;
    [SerializeField] private Button loginButton;
    [SerializeField] private Button signUpButton;
    [SerializeField] private Text statusText;
    [SerializeField] private GameObject loadingOverlay;

    private void Awake()
    {
        // 1. 버튼 리스너 등록 전 Null 체크
        if (loginButton != null) loginButton.onClick.AddListener(() => OnLoginClicked().Forget());
        if (signUpButton != null) signUpButton.onClick.AddListener(() => OnSignUpClicked().Forget());

        // 2. 초기 UI 상태 설정 (안전하게 호출)
        ResetUI();
    }

    private void ResetUI()
    {
        // 변수가 할당되어 있을 때만 접근 (NullReferenceException 방지)
        if (statusText != null)
        {
            statusText.text = "정보를 입력하세요.";
            statusText.color = Color.gray;
        }

        if (loadingOverlay != null)
        {
            loadingOverlay.SetActive(false);
        }
    }

    private async UniTaskVoid OnLoginClicked()
    {
        if (emailInput == null || passwordInput == null) return;

        SetLoading(true);
        if (statusText != null) statusText.text = "로그인 중...";

        var result = await FirebaseAuthManager.Instance.SignInAsync(emailInput.text, passwordInput.text);

        if (statusText != null)
        {
            statusText.text = result.message;
            statusText.color = result.success ? Color.green : Color.red;
        }

        SetLoading(false);
    }

    private async UniTaskVoid OnSignUpClicked()
    {
        if (emailInput == null || passwordInput == null) return;

        SetLoading(true);
        if (statusText != null) statusText.text = "회원가입 중...";

        var result = await FirebaseAuthManager.Instance.SignUpAsync(emailInput.text, passwordInput.text);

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