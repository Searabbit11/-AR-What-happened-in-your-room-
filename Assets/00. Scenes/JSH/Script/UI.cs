using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Firebase;
using Firebase.Auth;
using UnityEngine;


public class UI : MonoBehaviour
{
    private static UI _instance;
    public static UI Instance =>  _instance;
    
    private FirebaseAuth _auth;
    private FirebaseUser _user;
    private bool _isInitialized;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(this.gameObject);
            return;
        }

        _instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public async UniTask<bool> EnsureInitializedAsync(CancellationToken ct = default)
    {
        if (_isInitialized) return true;
        
        var dependencyStatus = await FirebaseApp.CheckAndFixDependenciesAsync().AsUniTask().Attac
        hExternalCancellation(ct);
        if (dependencyStatus == DependencyStatus.Available)
        {
            _auth = FirebaseAuth.DefaultInstance;
            _auth.StateChanged += OnAuthStateChanged;
            _isInitialized = true;
            return true;
        }

        Debug.LogError($"Firebase dependencies not met:{dependencyStatus}");
        return false;

    }
        
}
