using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace WhisperingWilds.Online
{
    /// <summary>
    /// Represents the currently signed-in user. Only the non-sensitive fields
    /// returned by the server are stored; the password and raw session token are
    /// never persisted as PlayerPrefs.
    /// </summary>
    [Serializable]
    public class AuthUser
    {
        public string id;
        public string email;
        public string displayName;
        public bool emailVerified;
    }

    /// <summary>
    /// Generic server response wrapper: { success, message, data?, token? }
    /// Used for login, register, logout, and me endpoints.
    /// </summary>
    [Serializable]
    public class AuthUserDataWrapper
    {
        public AuthUser user;
    }

    /// <summary>
    /// Generic server response wrapper: { success, message, data: { user }, token? }
    /// Maps nested backend contracts where data contains the authenticated user.
    /// </summary>
    [Serializable]
    public class AuthResponse
    {
        public bool success;
        public string message;
        public AuthUserDataWrapper data;
        public AuthUser user;
        public string token;

        public AuthUser GetUser()
        {
            if (data != null && data.user != null) return data.user;
            if (user != null) return user;
            return null;
        }
    }

    /// <summary>
    /// Unity-side HTTP client for the Whispering Wilds authentication backend.
    ///
    /// Talks to the session-based /api/auth endpoints (login, logout, register, me).
    /// The session token is kept in memory only and is NOT stored as PlayerPrefs.
    /// If the backend is unreachable, single-player gameplay remains fully functional.
    ///
    /// Sends X-WW-CSRF: 1 on all POST requests to satisfy the server's CSRF middleware.
    /// </summary>
    public class AuthService : MonoBehaviour
    {
        public static AuthService Instance { get; private set; }

        [Header("Backend Configuration")]
        [Tooltip("Base URL of the auth backend, e.g. http://localhost:3000. Empty = offline.")]
        [SerializeField] private string baseUrl = "http://localhost:3000";

        [Tooltip("Firebase Web API key (public client key, not a secret). Enables Firebase Email/Password and anonymous sign-in.")]
        [SerializeField] private string firebaseApiKey = "";

        [SerializeField] private int requestTimeoutSeconds = 10;

        private const string FirebaseIdentityBase = "https://identitytoolkit.googleapis.com/v1/accounts";
        private const string FirebaseTokenEndpoint = "https://securetoken.googleapis.com/v1/token";

        private string _firebaseIdToken;
        private string _firebaseRefreshToken;
        private string _firebaseLocalId;

        /// <summary>True when a Firebase Web API key is configured for Email/anonymous auth.</summary>
        public bool IsFirebaseConfigured => !string.IsNullOrWhiteSpace(firebaseApiKey);

        /// <summary>True while a Firebase ID token is held (email/password or anonymous).</summary>
        public bool IsFirebaseSignedIn => !string.IsNullOrEmpty(_firebaseIdToken);
        public string FirebaseUid => _firebaseLocalId;
        public string FirebaseIdToken => _firebaseIdToken;

        /// <summary>True while a network request is in flight.</summary>
        public bool IsRequesting { get; private set; }

        /// <summary>True once a backend session or Firebase ID token is held in memory.</summary>
        public bool IsSignedIn => !string.IsNullOrEmpty(_sessionToken) || !string.IsNullOrEmpty(_firebaseIdToken);

        /// <summary>The currently signed-in user, or null when offline.</summary>
        public AuthUser CurrentUser { get; private set; }

        /// <summary>The configured backend base URL.</summary>
        public string BaseUrl => baseUrl;

        public event Action<bool, string> OnSignInComplete;
        public event Action OnSignOutComplete;
        public event Action<string> OnError;

        private string _sessionToken;

        public const string ProductionDefaultUrl = "https://thewhisperingwilds.netlify.app";

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            ResolveSerializedBaseUrl();
        }

        private void ResolveSerializedBaseUrl()
        {
            string cliUrl = ReadCommandLineArg("-authUrl") ?? ReadCommandLineArg("-serverUrl");
            string envUrl = global::System.Environment.GetEnvironmentVariable("WW_AUTH_BACKEND_URL") 
                         ?? global::System.Environment.GetEnvironmentVariable("WW_SERVER_URL");

            if (!string.IsNullOrWhiteSpace(cliUrl))
            {
                baseUrl = cliUrl.Trim();
                Debug.Log($"[AuthService] Base URL overridden via command line: {baseUrl}");
                return;
            }

            if (!string.IsNullOrWhiteSpace(envUrl))
            {
                baseUrl = envUrl.Trim();
                Debug.Log($"[AuthService] Base URL overridden via environment variable: {baseUrl}");
                return;
            }

            // In production player builds (non-editor, non-debug), ensure localhost is never used
            if (!Application.isEditor && !Debug.isDebugBuild)
            {
                if (string.IsNullOrWhiteSpace(baseUrl) || baseUrl.Contains("localhost") || baseUrl.Contains("127.0.0.1"))
                {
                    baseUrl = ProductionDefaultUrl;
                    Debug.Log($"[AuthService] Production build defaulting to canonical HTTPS endpoint: {baseUrl}");
                }
            }

            // Firebase Web API key: CLI override, then environment, then the
            // serialized value. This is a PUBLIC client identifier, never a
            // service-account secret.
            string fbKey = ReadCommandLineArg("-firebaseApiKey")
                ?? global::System.Environment.GetEnvironmentVariable("WW_FIREBASE_API_KEY")
                ?? global::System.Environment.GetEnvironmentVariable("FIREBASE_API_KEY");
            if (!string.IsNullOrWhiteSpace(fbKey)) firebaseApiKey = fbKey.Trim();
        }

        private static string ReadCommandLineArg(string flag)
        {
            string[] args;
            try
            {
                args = global::System.Environment.GetCommandLineArgs();
            }
            catch
            {
                return null;
            }

            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], flag, StringComparison.OrdinalIgnoreCase))
                {
                    return args[i + 1];
                }
            }
            return null;
        }

        /// <summary>
        /// Explicitly overrides the backend base URL (for testing or runtime reconfiguration).
        /// </summary>
        public void SetBaseUrl(string url)
        {
            baseUrl = url?.Trim();
        }

        /// <summary>
        /// Base URL for the current request: the failover manager's active
        /// endpoint (primary or laptop backup) when available, otherwise the
        /// locally configured URL. Never contains credentials.
        /// </summary>
        private string ResolveBaseUrl()
        {
            var failover = BackendFailoverManager.Instance;
            if (failover != null && !string.IsNullOrEmpty(failover.ActiveBaseUrl))
            {
                return failover.ActiveBaseUrl.TrimEnd('/');
            }
            return baseUrl != null ? baseUrl.TrimEnd('/') : string.Empty;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>
        /// Configures CloudSaveManager with the persistence backend after successful sign-in.
        /// The token provider returns the current session token per-request. The persistence
        /// routes use session-based auth (matching /api/auth/login), so the session token
        /// is the correct credential Ã¢â‚¬â€ no Firebase Auth SDK is required in Unity.
        /// </summary>
        private void ConfigureCloudSaves()
        {
            if (CloudSaveManager.Instance == null)
            {
                Debug.LogWarning("[AuthService] CloudSaveManager not found. Cloud saves will not be configured.");
                return;
            }

            // Build the persistence endpoint URL from the auth base URL
            string persistenceUrl = $"{ResolveBaseUrl()}/api/v1/persistence";

            // Token provider returns the current session token per-request.
            // The persistence routes use session-based auth, so this is the correct token type.
            IdTokenProvider tokenProvider = () => _sessionToken;

            CloudSaveManager.Instance.Configure(persistenceUrl, tokenProvider);
            Debug.Log($"[AuthService] CloudSaveManager configured with endpoint: {persistenceUrl}");
        }

        /// <summary>
        /// Clears CloudSaveManager configuration when signing out.
        /// </summary>
        private void ClearCloudSaves()
        {
            if (CloudSaveManager.Instance != null)
            {
                CloudSaveManager.Instance.Configure("", null);
                Debug.Log("[AuthService] CloudSaveManager cleared on sign-out.");
            }
        }

        /// <summary>
        /// Signs in with email and password. The game remains responsive while the
        /// request is pending. On success the session token is kept in memory only.
        /// </summary>
        public void SignIn(string email, string password, Action<bool, string> callback)
        {
            SignIn(email, password, false, callback);
        }

        public void SignIn(string email, string password, bool remember, Action<bool, string> callback)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                string msg = "Email and password are required.";
                callback?.Invoke(false, msg);
                OnError?.Invoke(msg);
                return;
            }

            if (string.IsNullOrWhiteSpace(ResolveBaseUrl()))
            {
                string msg = "Backend is not configured. Sign in is unavailable.";
                callback?.Invoke(false, msg);
                OnError?.Invoke(msg);
                return;
            }

            if (IsRequesting)
            {
                string msg = "A request is already in progress.";
                callback?.Invoke(false, msg);
                return;
            }

            StartCoroutine(SignInCoroutine(email, password, remember, callback));
        }

        /// <summary>
        /// Signs in with Firebase Email/Password via the Identity Toolkit REST
        /// API, then exchanges the verified ID token for a backend session that
        /// cloud saves use. No Firebase SDK and no SMS provider are required.
        /// </summary>
        public void SignInWithFirebaseEmail(string email, string password, Action<bool, string> callback)
        {
            if (!ValidateFirebaseInput(email, password, callback)) return;
            StartCoroutine(FirebaseEmailCoroutine("signInWithPassword", email.Trim(), password, null, callback));
        }

        /// <summary>Creates a Firebase Email/Password account, then exchanges its token.</summary>
        public void RegisterWithFirebaseEmail(string email, string password, string displayName, Action<bool, string> callback)
        {
            if (!ValidateFirebaseInput(email, password, callback)) return;
            if (password.Length < 8)
            {
                callback?.Invoke(false, "Password must be at least 8 characters long.");
                return;
            }
            StartCoroutine(FirebaseEmailCoroutine("signUp", email.Trim(), password, displayName, callback));
        }

        /// <summary>Anonymous guest sign-in (Firebase anonymous provider).</summary>
        public void SignInAnonymously(Action<bool, string> callback)
        {
            if (!HasFirebaseKey(callback)) return;
            StartCoroutine(FirebaseAnonymousCoroutine(callback));
        }

        /// <summary>Refreshes the Firebase ID token using the stored refresh token.</summary>
        public void RefreshFirebaseToken(Action<bool, string> callback)
        {
            if (!HasFirebaseKey(callback) || string.IsNullOrEmpty(_firebaseRefreshToken))
            {
                callback?.Invoke(false, "No Firebase session to refresh.");
                return;
            }
            StartCoroutine(RefreshFirebaseTokenCoroutine(callback));
        }

        private bool ValidateFirebaseInput(string email, string password, Action<bool, string> callback)
        {
            if (!HasFirebaseKey(callback)) return false;
            if (IsRequesting)
            {
                callback?.Invoke(false, "A request is already in progress.");
                return false;
            }
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                callback?.Invoke(false, "Email and password are required.");
                return false;
            }
            return true;
        }

        private bool HasFirebaseKey(Action<bool, string> callback)
        {
            if (!string.IsNullOrWhiteSpace(firebaseApiKey)) return true;
            callback?.Invoke(false, "Firebase sign-in is not configured (missing Web API key).");
            return false;
        }

        private IEnumerator FirebaseEmailCoroutine(string action, string email, string password, string displayName, Action<bool, string> callback)
        {
            IsRequesting = true;
            string url = $"{FirebaseIdentityBase}:{action}?key={UnityWebRequest.EscapeURL(firebaseApiKey)}";

            string json = displayName != null
                ? $"{{\"email\":\"{EscapeJson(email)}\",\"password\":\"{EscapeJson(password)}\",\"displayName\":\"{EscapeJson(displayName)}\",\"returnSecureToken\":true}}"
                : $"{{\"email\":\"{EscapeJson(email)}\",\"password\":\"{EscapeJson(password)}\",\"returnSecureToken\":true}}";

            using (var uwr = new UnityWebRequest(url, "POST"))
            {
                uwr.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
                uwr.downloadHandler = new DownloadHandlerBuffer();
                uwr.SetRequestHeader("Content-Type", "application/json");
                uwr.timeout = requestTimeoutSeconds;

                yield return uwr.SendWebRequest();
                IsRequesting = false;

                if (uwr.isNetworkError || uwr.isHttpError)
                {
                    string msg = uwr.isNetworkError
                        ? "Cannot reach Firebase. Check your internet connection."
                        : FriendlyFirebaseError(uwr.downloadHandler?.text);
                    callback?.Invoke(false, msg);
                    OnError?.Invoke(msg);
                    yield break;
                }

                string response = uwr.downloadHandler?.text;
                _firebaseIdToken = ExtractJsonString(response, "idToken");
                _firebaseRefreshToken = ExtractJsonString(response, "refreshToken");
                _firebaseLocalId = ExtractJsonString(response, "localId");

                if (string.IsNullOrEmpty(_firebaseIdToken))
                {
                    string msg = FriendlyFirebaseError(response);
                    callback?.Invoke(false, msg);
                    OnError?.Invoke(msg);
                    yield break;
                }

                CurrentUser = new AuthUser
                {
                    id = _firebaseLocalId,
                    email = email,
                    displayName = string.IsNullOrEmpty(displayName) ? email : displayName,
                    emailVerified = false
                };

                yield return ExchangeFirebaseTokenCoroutine(callback);
            }
        }

        private IEnumerator FirebaseAnonymousCoroutine(Action<bool, string> callback)
        {
            IsRequesting = true;
            string url = $"{FirebaseIdentityBase}:signUp?key={UnityWebRequest.EscapeURL(firebaseApiKey)}";

            using (var uwr = new UnityWebRequest(url, "POST"))
            {
                uwr.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes("{\"returnSecureToken\":true}"));
                uwr.downloadHandler = new DownloadHandlerBuffer();
                uwr.SetRequestHeader("Content-Type", "application/json");
                uwr.timeout = requestTimeoutSeconds;

                yield return uwr.SendWebRequest();
                IsRequesting = false;

                if (uwr.isNetworkError || uwr.isHttpError)
                {
                    string msg = uwr.isNetworkError
                        ? "Cannot reach Firebase. Check your internet connection."
                        : FriendlyFirebaseError(uwr.downloadHandler?.text);
                    callback?.Invoke(false, msg);
                    OnError?.Invoke(msg);
                    yield break;
                }

                string response = uwr.downloadHandler?.text;
                _firebaseIdToken = ExtractJsonString(response, "idToken");
                _firebaseRefreshToken = ExtractJsonString(response, "refreshToken");
                _firebaseLocalId = ExtractJsonString(response, "localId");
                CurrentUser = new AuthUser { id = _firebaseLocalId, email = string.Empty, displayName = "Guest", emailVerified = false };

                if (string.IsNullOrEmpty(_firebaseIdToken))
                {
                    callback?.Invoke(false, FriendlyFirebaseError(response));
                    yield break;
                }
                yield return ExchangeFirebaseTokenCoroutine(callback);
            }
        }

        private IEnumerator RefreshFirebaseTokenCoroutine(Action<bool, string> callback)
        {
            string url = $"{FirebaseTokenEndpoint}?key={UnityWebRequest.EscapeURL(firebaseApiKey)}";
            string form = $"grant_type=refresh_token&refresh_token={UnityWebRequest.EscapeURL(_firebaseRefreshToken)}";

            using (var uwr = new UnityWebRequest(url, "POST"))
            {
                uwr.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(form));
                uwr.downloadHandler = new DownloadHandlerBuffer();
                uwr.SetRequestHeader("Content-Type", "application/x-www-form-urlencoded");
                uwr.timeout = requestTimeoutSeconds;
                yield return uwr.SendWebRequest();

                if (uwr.isNetworkError || uwr.isHttpError)
                {
                    callback?.Invoke(false, "Could not refresh the Firebase session.");
                    yield break;
                }

                string response = uwr.downloadHandler?.text;
                string refreshed = ExtractJsonString(response, "id_token");
                if (string.IsNullOrEmpty(refreshed))
                {
                    callback?.Invoke(false, "Firebase session refresh returned no token.");
                    yield break;
                }
                _firebaseIdToken = refreshed;
                string newRefresh = ExtractJsonString(response, "refresh_token");
                if (!string.IsNullOrEmpty(newRefresh)) _firebaseRefreshToken = newRefresh;
                callback?.Invoke(true, "Firebase session refreshed.");
            }
        }

        /// <summary>
        /// Server-side verification: the backend checks the Firebase ID token
        /// with firebase-admin and returns the normal game session token.
        /// </summary>
        private IEnumerator ExchangeFirebaseTokenCoroutine(Action<bool, string> callback)
        {
            if (string.IsNullOrWhiteSpace(ResolveBaseUrl()))
            {
                callback?.Invoke(true, "Signed in with Firebase. Backend not configured; progress stays local.");
                yield break;
            }

            string url = $"{ResolveBaseUrl()}/api/auth/firebase";
            using (var uwr = new UnityWebRequest(url, "POST"))
            {
                uwr.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes("{}"));
                uwr.downloadHandler = new DownloadHandlerBuffer();
                uwr.SetRequestHeader("Content-Type", "application/json");
                uwr.SetRequestHeader("X-WW-CSRF", "1");
                uwr.SetRequestHeader("Authorization", $"Bearer {_firebaseIdToken}");
                uwr.timeout = requestTimeoutSeconds;

                yield return uwr.SendWebRequest();

                if (uwr.isNetworkError || uwr.isHttpError)
                {
                    string msg = uwr.isNetworkError
                        ? "Signed in with Firebase. Backend unreachable; progress stays local."
                        : (ParseErrorMessage(uwr.downloadHandler?.text) ?? "Signed in with Firebase. Backend session unavailable.");
                    callback?.Invoke(true, msg);
                    yield break;
                }

                string response = uwr.downloadHandler?.text;
                var result = ParseSignInResponse(response);
                if (result.success && !string.IsNullOrEmpty(result.token))
                {
                    _sessionToken = result.token;
                    AuthUser serverUser = result.GetUser();
                    if (serverUser != null) CurrentUser = serverUser;
                    ConfigureCloudSaves();
                    callback?.Invoke(true, "Signed in successfully.");
                    OnSignInComplete?.Invoke(true, "Signed in successfully.");
                }
                else
                {
                    string msg = result.message ?? "Signed in with Firebase. Backend session unavailable.";
                    callback?.Invoke(true, msg);
                }
            }
        }

        private static string FriendlyFirebaseError(string response)
        {
            string code = ExtractJsonString(response, "message");
            if (string.IsNullOrEmpty(code)) return "Firebase authentication failed.";
            switch (code)
            {
                case "EMAIL_NOT_FOUND":
                case "INVALID_PASSWORD":
                case "INVALID_LOGIN_CREDENTIALS":
                    return "Email or password is incorrect.";
                case "EMAIL_EXISTS":
                    return "An account with this email already exists.";
                case "WEAK_PASSWORD : Password should be at least 6 characters":
                case "WEAK_PASSWORD":
                    return "Password is too weak (minimum 6 characters).";
                case "TOO_MANY_ATTEMPTS_TRY_LATER":
                    return "Too many attempts. Please try again later.";
                case "OPERATION_NOT_ALLOWED":
                    return "Email/password sign-in is disabled for this Firebase project.";
                default:
                    return "Firebase authentication failed: " + code.Replace('_', ' ').ToLowerInvariant();
            }
        }

        private IEnumerator SignInCoroutine(string email, string password, bool remember, Action<bool, string> callback)
        {
            IsRequesting = true;

            string json = $"{{\"email\":\"{EscapeJson(email)}\",\"password\":\"{EscapeJson(password)}\",\"remember\":{(remember ? "true" : "false")}}}";

            // One retry only, and only for a TRANSPORT failure (timeout/unreachable)
            // that actually moved the active endpoint to the laptop backup. A 401
            // or validation error never retries: sessions are server-side and a
            // wrong password is not a failover symptom.
            for (int attempt = 0; attempt < 2; attempt++)
            {
                string requestBase = ResolveBaseUrl();
                string url = $"{requestBase}/api/auth/login";
                bool retry = false;

                using (var uwr = new UnityWebRequest(url, "POST"))
                {
                    byte[] bodyRaw = Encoding.UTF8.GetBytes(json);
                    uwr.uploadHandler = new UploadHandlerRaw(bodyRaw);
                    uwr.downloadHandler = new DownloadHandlerBuffer();
                    uwr.SetRequestHeader("Content-Type", "application/json");
                    uwr.SetRequestHeader("X-WW-CSRF", "1");
                    uwr.timeout = requestTimeoutSeconds;

                    yield return uwr.SendWebRequest();

                    IsRequesting = false;

                    if (uwr.isNetworkError || uwr.isHttpError)
                    {
                        string msg = uwr.isNetworkError
                            ? "Cannot reach the server. Check your internet connection."
                            : ParseErrorMessage(uwr.downloadHandler?.text) ?? "Sign in failed.";

                        var failover = BackendFailoverManager.Instance;
                        if (uwr.isNetworkError && attempt == 0 && failover != null)
                        {
                            string before = failover.ActiveBaseUrl;
                            failover.ReportRequestFailure();
                            string after = failover.ActiveBaseUrl;
                            if (after != before && !string.IsNullOrEmpty(after))
                            {
                                Debug.LogWarning($"[AuthService] Sign-in retrying against failover endpoint {after}.");
                                IsRequesting = true;
                                retry = true;
                            }
                        }

                        if (!retry)
                        {
                            callback?.Invoke(false, msg);
                            OnError?.Invoke(msg);
                            OnSignInComplete?.Invoke(false, msg);
                        }
                    }
                    else
                    {
                        string response = uwr.downloadHandler?.text;
                        var result = ParseSignInResponse(response);
                        if (result.success && !string.IsNullOrEmpty(result.token))
                        {
                            _sessionToken = result.token;
                            CurrentUser = result.GetUser() ?? ExtractUserFromResponse(response);
                            // Configure cloud saves with the persistence backend
                            ConfigureCloudSaves();
                            callback?.Invoke(true, "Signed in successfully.");
                            OnSignInComplete?.Invoke(true, "Signed in successfully.");
                        }
                        else
                        {
                            string msg = result.message ?? "Sign in failed: no session received.";
                            callback?.Invoke(false, msg);
                            OnError?.Invoke(msg);
                            OnSignInComplete?.Invoke(false, msg);
                        }
                    }
                }

                if (!retry) yield break;
            }
        }

        /// <summary>
        /// Registers a new account. Returns success only if the server creates the account.
        /// </summary>
        public void Register(string email, string password, string confirmPassword, string displayName, Action<bool, string> callback)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password)
                || string.IsNullOrWhiteSpace(confirmPassword) || string.IsNullOrWhiteSpace(displayName))
            {
                string msg = "All fields are required.";
                callback?.Invoke(false, msg);
                OnError?.Invoke(msg);
                return;
            }

            if (password != confirmPassword)
            {
                string msg = "Passwords do not match.";
                callback?.Invoke(false, msg);
                OnError?.Invoke(msg);
                return;
            }

            if (string.IsNullOrWhiteSpace(ResolveBaseUrl()))
            {
                string msg = "Backend is not configured. Registration is unavailable.";
                callback?.Invoke(false, msg);
                OnError?.Invoke(msg);
                return;
            }

            if (IsRequesting)
            {
                callback?.Invoke(false, "A request is already in progress.");
                return;
            }

            StartCoroutine(RegisterCoroutine(email, password, confirmPassword, displayName, callback));
        }

        private IEnumerator RegisterCoroutine(string email, string password, string confirmPassword, string displayName, Action<bool, string> callback)
        {
            IsRequesting = true;
            string url = $"{ResolveBaseUrl()}/api/auth/register";

            string json = $"{{\"email\":\"{EscapeJson(email)}\",\"password\":\"{EscapeJson(password)}\",\"confirmPassword\":\"{EscapeJson(confirmPassword)}\",\"displayName\":\"{EscapeJson(displayName)}\"}}";

            using (var uwr = new UnityWebRequest(url, "POST"))
            {
                byte[] bodyRaw = Encoding.UTF8.GetBytes(json);
                uwr.uploadHandler = new UploadHandlerRaw(bodyRaw);
                uwr.downloadHandler = new DownloadHandlerBuffer();
                uwr.SetRequestHeader("Content-Type", "application/json");
                uwr.SetRequestHeader("X-WW-CSRF", "1");
                uwr.timeout = requestTimeoutSeconds;

                yield return uwr.SendWebRequest();

                IsRequesting = false;

                if (uwr.isNetworkError || uwr.isHttpError)
                {
                    string msg = uwr.isNetworkError
                        ? "Cannot reach the server. Check your internet connection."
                        : ParseErrorMessage(uwr.downloadHandler?.text) ?? "Registration failed.";
                    callback?.Invoke(false, msg);
                    OnError?.Invoke(msg);
                }
                else
                {
                    string response = uwr.downloadHandler?.text;
                    var result = ParseGenericResponse(response);
                    callback?.Invoke(result.success, result.message);
                    if (!result.success) OnError?.Invoke(result.message);
                }
            }
        }

        /// <summary>
        /// Requests a password recovery link/token to be sent to the registered email address.
        /// </summary>
        public void ForgotPassword(string email, Action<bool, string> callback)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                string msg = "Email is required.";
                callback?.Invoke(false, msg);
                OnError?.Invoke(msg);
                return;
            }

            if (string.IsNullOrWhiteSpace(ResolveBaseUrl()))
            {
                string msg = "Backend is not configured. Password recovery is unavailable.";
                callback?.Invoke(false, msg);
                OnError?.Invoke(msg);
                return;
            }

            if (IsRequesting)
            {
                callback?.Invoke(false, "A request is already in progress.");
                return;
            }

            StartCoroutine(ForgotPasswordCoroutine(email.Trim(), callback));
        }

        private IEnumerator ForgotPasswordCoroutine(string email, Action<bool, string> callback)
        {
            IsRequesting = true;
            string url = $"{ResolveBaseUrl()}/api/auth/forgot-password";
            string json = $"{{\"email\":\"{EscapeJson(email)}\"}}";

            using (var uwr = new UnityWebRequest(url, "POST"))
            {
                byte[] bodyRaw = Encoding.UTF8.GetBytes(json);
                uwr.uploadHandler = new UploadHandlerRaw(bodyRaw);
                uwr.downloadHandler = new DownloadHandlerBuffer();
                uwr.SetRequestHeader("Content-Type", "application/json");
                uwr.SetRequestHeader("X-WW-CSRF", "1");
                uwr.timeout = requestTimeoutSeconds;

                yield return uwr.SendWebRequest();
                IsRequesting = false;

                if (uwr.isNetworkError || uwr.isHttpError)
                {
                    string msg = uwr.isNetworkError
                        ? "Cannot reach the server. Check your internet connection."
                        : ParseErrorMessage(uwr.downloadHandler?.text) ?? "Password reset request failed.";
                    callback?.Invoke(false, msg);
                    OnError?.Invoke(msg);
                }
                else
                {
                    string response = uwr.downloadHandler?.text;
                    var result = ParseGenericResponse(response);
                    callback?.Invoke(result.success, result.message);
                    if (!result.success) OnError?.Invoke(result.message);
                }
            }
        }

        /// <summary>
        /// Submits a password reset request using a valid token and new password.
        /// </summary>
        public void ResetPassword(string token, string newPassword, string confirmPassword, Action<bool, string> callback)
        {
            if (string.IsNullOrWhiteSpace(token))
            {
                string msg = "Recovery token is required.";
                callback?.Invoke(false, msg);
                OnError?.Invoke(msg);
                return;
            }

            if (string.IsNullOrWhiteSpace(newPassword) || string.IsNullOrWhiteSpace(confirmPassword))
            {
                string msg = "New password and confirmation are required.";
                callback?.Invoke(false, msg);
                OnError?.Invoke(msg);
                return;
            }

            if (newPassword != confirmPassword)
            {
                string msg = "Passwords do not match.";
                callback?.Invoke(false, msg);
                OnError?.Invoke(msg);
                return;
            }

            if (newPassword.Length < 8)
            {
                string msg = "Password must be at least 8 characters long.";
                callback?.Invoke(false, msg);
                OnError?.Invoke(msg);
                return;
            }

            if (string.IsNullOrWhiteSpace(ResolveBaseUrl()))
            {
                string msg = "Backend is not configured. Password reset is unavailable.";
                callback?.Invoke(false, msg);
                OnError?.Invoke(msg);
                return;
            }

            if (IsRequesting)
            {
                callback?.Invoke(false, "A request is already in progress.");
                return;
            }

            StartCoroutine(ResetPasswordCoroutine(token.Trim(), newPassword, confirmPassword, callback));
        }

        private IEnumerator ResetPasswordCoroutine(string token, string newPassword, string confirmPassword, Action<bool, string> callback)
        {
            IsRequesting = true;
            string url = $"{ResolveBaseUrl()}/api/auth/reset-password";
            string json = $"{{\"token\":\"{EscapeJson(token)}\",\"newPassword\":\"{EscapeJson(newPassword)}\",\"confirmPassword\":\"{EscapeJson(confirmPassword)}\"}}";

            using (var uwr = new UnityWebRequest(url, "POST"))
            {
                byte[] bodyRaw = Encoding.UTF8.GetBytes(json);
                uwr.uploadHandler = new UploadHandlerRaw(bodyRaw);
                uwr.downloadHandler = new DownloadHandlerBuffer();
                uwr.SetRequestHeader("Content-Type", "application/json");
                uwr.SetRequestHeader("X-WW-CSRF", "1");
                uwr.timeout = requestTimeoutSeconds;

                yield return uwr.SendWebRequest();
                IsRequesting = false;

                if (uwr.isNetworkError || uwr.isHttpError)
                {
                    string msg = uwr.isNetworkError
                        ? "Cannot reach the server. Check your internet connection."
                        : ParseErrorMessage(uwr.downloadHandler?.text) ?? "Password reset failed.";
                    callback?.Invoke(false, msg);
                    OnError?.Invoke(msg);
                }
                else
                {
                    string response = uwr.downloadHandler?.text;
                    var result = ParseGenericResponse(response);
                    callback?.Invoke(result.success, result.message);
                    if (!result.success) OnError?.Invoke(result.message);
                }
            }
        }

        /// <summary>
        /// Signs out by clearing the in-memory session token. The server is notified
        /// if reachable, but local sign-out always succeeds.
        /// </summary>
        public void SignOut()
        {
            if (!IsSignedIn)
            {
                ClearCloudSaves();
                ClearFirebaseSession();
                _sessionToken = null;
                CurrentUser = null;
                OnSignOutComplete?.Invoke();
                return;
            }

            StartCoroutine(SignOutCoroutine());
        }

        private IEnumerator SignOutCoroutine()
        {
            string url = $"{ResolveBaseUrl()}/api/auth/logout";

            using (var uwr = new UnityWebRequest(url, "POST"))
            {
                uwr.uploadHandler = new UploadHandlerRaw(new byte[0]);
                uwr.downloadHandler = new DownloadHandlerBuffer();
                uwr.SetRequestHeader("Content-Type", "application/json");
                uwr.SetRequestHeader("X-WW-CSRF", "1");
                if (!string.IsNullOrEmpty(_sessionToken))
                {
                    uwr.SetRequestHeader("Authorization", $"Bearer {_sessionToken}");
                }
                uwr.timeout = requestTimeoutSeconds;

                yield return uwr.SendWebRequest();

                // Always clear locally, even if the server call fails
                ClearCloudSaves();
                ClearFirebaseSession();
                _sessionToken = null;
                CurrentUser = null;
                OnSignOutComplete?.Invoke();
            }
        }

        private void ClearFirebaseSession()
        {
            _firebaseIdToken = null;
            _firebaseRefreshToken = null;
            _firebaseLocalId = null;
        }

        /// <summary>
        /// Fetches the current profile. Only used after sign-in to verify the session.
        /// </summary>
        public void GetProfile(Action<bool, AuthUser> callback)
        {
            if (!IsSignedIn || string.IsNullOrWhiteSpace(ResolveBaseUrl()))
            {
                callback?.Invoke(false, null);
                return;
            }

            StartCoroutine(GetProfileCoroutine(callback));
        }

        private IEnumerator GetProfileCoroutine(Action<bool, AuthUser> callback)
        {
            string url = $"{ResolveBaseUrl()}/api/auth/me";

            using (var uwr = new UnityWebRequest(url, "GET"))
            {
                uwr.downloadHandler = new DownloadHandlerBuffer();
                if (!string.IsNullOrEmpty(_sessionToken))
                {
                    uwr.SetRequestHeader("Authorization", $"Bearer {_sessionToken}");
                }
                uwr.timeout = requestTimeoutSeconds;

                yield return uwr.SendWebRequest();

                if (uwr.isNetworkError || uwr.isHttpError)
                {
                    callback?.Invoke(false, null);
                }
                else
                {
                    string response = uwr.downloadHandler?.text;
                    var user = ParseMeResponse(response);
                    callback?.Invoke(user != null, user);
                }
            }
        }

        /// <summary>
        /// Returns the session token for use by other online services (e.g. CloudSaveManager).
        /// </summary>
        public string GetSessionToken() => _sessionToken;

        // --- Parsing helpers using JsonUtility ---

        public AuthResponse ParseSignInResponse(string response)
        {
            if (string.IsNullOrEmpty(response))
                return new AuthResponse { success = false, message = "Invalid server response." };

            try
            {
                var authResponse = JsonUtility.FromJson<AuthResponse>(response);
                if (authResponse != null)
                {
                    if (authResponse.GetUser() == null)
                    {
                        var extracted = ExtractUserFromResponse(response);
                        if (extracted != null)
                        {
                            authResponse.data = new AuthUserDataWrapper { user = extracted };
                        }
                    }
                    return authResponse;
                }
            }
            catch
            {
                // Fall through to manual parsing if JsonUtility fails
            }

            // Fallback: manual extraction for responses JsonUtility cannot parse
            var fallbackUser = ExtractUserFromResponse(response);
            return new AuthResponse
            {
                success = response.Contains("\"success\":true") || response.Contains("\"success\": true"),
                message = ExtractJsonString(response, "message") ?? "Sign in failed.",
                token = ExtractJsonString(response, "token"),
                data = fallbackUser != null ? new AuthUserDataWrapper { user = fallbackUser } : null,
                user = fallbackUser
            };
        }

        private AuthResponse ParseGenericResponse(string response)
        {
            if (string.IsNullOrEmpty(response))
                return new AuthResponse { success = false, message = "Unknown error." };

            try
            {
                var authResponse = JsonUtility.FromJson<AuthResponse>(response);
                if (authResponse != null)
                    return authResponse;
            }
            catch
            {
                // Fall through
            }

            return new AuthResponse
            {
                success = response.Contains("\"success\":true") || response.Contains("\"success\": true"),
                message = ExtractJsonString(response, "message") ?? "Unknown error."
            };
        }

        public AuthUser ParseMeResponse(string response)
        {
            if (string.IsNullOrEmpty(response)) return null;

            try
            {
                var authResponse = JsonUtility.FromJson<AuthResponse>(response);
                if (authResponse != null && authResponse.success)
                {
                    var u = authResponse.GetUser();
                    if (u != null) return u;
                }
            }
            catch
            {
                // Fall through
            }

            return ExtractUserFromResponse(response);
        }

        public AuthUser ExtractUserFromResponse(string response)
        {
            if (string.IsNullOrEmpty(response)) return null;

            // The server returns { success, message, data: { user: { id, email, displayName, emailVerified } } }
            // Prefer the nested 'user' block; fall back to 'data' block
            int userStart = response.IndexOf("\"user\"");
            int searchStart = userStart >= 0 ? userStart : response.IndexOf("\"data\"");
            if (searchStart < 0) return null;

            int objStart = response.IndexOf("{", searchStart);
            int objEnd = FindMatchingBrace(response, objStart);
            if (objStart < 0 || objEnd <= objStart) return null;

            string obj = response.Substring(objStart, objEnd - objStart + 1);
            return new AuthUser
            {
                id = ExtractJsonString(obj, "id"),
                email = ExtractJsonString(obj, "email"),
                displayName = ExtractJsonString(obj, "displayName"),
                emailVerified = obj.Contains("\"emailVerified\":true") || obj.Contains("\"emailVerified\": true")
            };
        }

        private string ParseErrorMessage(string response)
        {
            if (string.IsNullOrEmpty(response)) return "Sign in failed.";
            string message = ExtractJsonString(response, "message");
            return message ?? "Sign in failed.";
        }

        private static string ExtractJsonString(string json, string key)
        {
            string search = $"\"{key}\"";
            int idx = json.IndexOf(search);
            if (idx < 0) return null;

            int colon = json.IndexOf(':', idx + search.Length);
            if (colon < 0) return null;

            int start = json.IndexOf('"', colon + 1);
            if (start < 0) return null;

            int end = start + 1;
            while (end < json.Length)
            {
                if (json[end] == '\\') { end += 2; continue; }
                if (json[end] == '"') break;
                end++;
            }

            if (end >= json.Length) return null;
            return json.Substring(start + 1, end - start - 1);
        }

        private static int FindMatchingBrace(string s, int open)
        {
            int depth = 0;
            for (int i = open; i < s.Length; i++)
            {
                if (s[i] == '{') depth++;
                else if (s[i] == '}') { depth--; if (depth == 0) return i; }
            }
            return -1;
        }

        private static string EscapeJson(string value)
        {
            if (string.IsNullOrEmpty(value)) return value;
            return value.Replace("\\", "\\\\")
                        .Replace("\"", "\\\"")
                        .Replace("\n", "\\n")
                        .Replace("\r", "\\r")
                        .Replace("\t", "\\t");
        }

    }
}
