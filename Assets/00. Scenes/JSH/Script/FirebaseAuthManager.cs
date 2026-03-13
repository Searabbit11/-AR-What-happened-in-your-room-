using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Firebase;
using Firebase.Auth;
using UnityEngine;

public sealed class FirebaseAuthManager : MonoBehaviour
{
    private static FirebaseAuthManager _instance;
    public static FirebaseAuthManager Instance => _instance;

    private FirebaseAuth _auth;
    private FirebaseUser _user;
    
    private UniTaskCompletionSource _initCompletionSource = new();
    private UniTask WaitUntilInitialized => _initCompletionSource.Task;

    public FirebaseUser CurrentUser => _user;
    public bool IsSignedIn => _user != null;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        DontDestroyOnLoad(gameObject);

        InitializeFirebase().Forget();
    }

    private async UniTaskVoid InitializeFirebase()
    {
        try
        {
            var dependencyStatus = await FirebaseApp.CheckAndFixDependenciesAsync().AsUniTask();

            if (dependencyStatus == DependencyStatus.Available)
            {
                _auth = FirebaseAuth.DefaultInstance;
                _auth.StateChanged += OnAuthStateChanged;
                UpdateUserReference();
                _initCompletionSource.TrySetResult(); // 초기화 성공 알림
            }
            else
            {
                Debug.LogError($"Firebase dependencies not met: {dependencyStatus}");
                _initCompletionSource.TrySetException(new Exception("Firebase Init Failed"));
            }
        }
        catch (Exception e)
        {
            _initCompletionSource.TrySetException(e);
        }
    }

    private void OnAuthStateChanged(object sender, EventArgs eventArgs) => UpdateUserReference();

    private void UpdateUserReference()
    {
        if (_auth == null) return;
        if (_auth.CurrentUser != _user)
        {
            _user = _auth.CurrentUser;
        }
    }
    
    // 안전한 인증 요청을 위해 초기화를 대기한 후 실행
    public async UniTask<(bool success, string message)> SignUpWithEmailAsync(string email, string password,
        CancellationToken ct = default)
    {
        await WaitUntilInitialized; // 초기화 대기 추가

        // 연계된 CancellationToken 사용 (전달받은 ct + 오브젝트 파괴 시 ct)
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(ct, this.GetCancellationTokenOnDestroy());

        try
        {
            var result = await _auth.CreateUserWithEmailAndPasswordAsync(email, password)
                .AsUniTask()
                .AttachExternalCancellation(linkedCts.Token);

            return (true, "Success");
        }
        catch (FirebaseException e)
        {
            AuthError error = (AuthError)e.ErrorCode;
            return (false, GetErrorMessage(error));
        }
    }

    public async UniTask<(bool success, string message)> SignInWithEmailAsync(string email, string password,
        CancellationToken ct = default)
    {
        await WaitUntilInitialized;

        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(ct, this.GetCancellationTokenOnDestroy());

        try
        {
            await _auth.SignInWithEmailAndPasswordAsync(email, password)
                .AsUniTask()
                .AttachExternalCancellation(linkedCts.Token);

            return (true, "Success");
        }
        catch (FirebaseException e)
        {
            AuthError error = (AuthError)e.ErrorCode;
            return (false, GetErrorMessage(error));
        }
    }
    public async UniTask<(bool success, string message)> SignInAsync(string email, string password, CancellationToken ct = default)
    {
        try
        {
            await WaitUntilInitialized.AttachExternalCancellation(ct);
            var result = await _auth.SignInWithEmailAndPasswordAsync(email, password).AsUniTask().AttachExternalCancellation(ct);
            return (true, "로그인 성공");
        }
        catch (FirebaseException e)
        {
            return (false, $"로그인 실패: {(AuthError)e.ErrorCode}");
        }
        catch (Exception e)
        {
            return (false, $"오류: {e.Message}");
        }
    }

    public async UniTask<(bool success, string message)> SignUpAsync(string email, string password, CancellationToken ct = default)
    {
        try
        {
            await WaitUntilInitialized.AttachExternalCancellation(ct);
            await _auth.CreateUserWithEmailAndPasswordAsync(email, password).AsUniTask().AttachExternalCancellation(ct);
            return (true, "회원가입 성공");
        }
        catch (FirebaseException e)
        {
            return (false, $"회원가입 실패: {(AuthError)e.ErrorCode}");
        }
    }

    private string GetErrorMessage(AuthError error)
    {
        return error switch
        {
            AuthError.InvalidEmail => "유효하지 않은 이메일 형식입니다.",
            AuthError.WrongPassword => "비밀번호가 틀렸습니다.",
            AuthError.UserNotFound => "존재하지 않는 계정입니다.",
            AuthError.EmailAlreadyInUse => "이미 사용 중인 이메일입니다.",
            AuthError.WeakPassword => "비밀번호가 너무 취약합니다.",
            _ => "인증 오류가 발생했습니다: " + error.ToString()
        };
    }

    public void SignOut()
    {
        _auth?.SignOut();
        _user = null;
    }

    private void OnDestroy()
    {
        if (_auth != null)
        {
            _auth.StateChanged -= OnAuthStateChanged;
            _auth = null;
        }
    }
}