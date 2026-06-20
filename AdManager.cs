using System;
using UnityEngine;
using GoogleMobileAds.Api;

/// Quản lý quảng cáo Interstitial của AdMob.
/// Yêu cầu đã import "Google Mobile Ads Unity Plugin" và config App ID trong Project Settings.
public class AdManager : MonoBehaviour
{
    public static AdManager Instance { get; private set; }

    [Header("Settings")]
    [Tooltip("Tắt ô này khi test trên mobile có lỗi với AdMob. Khi tắt: skip toàn bộ ads, không init SDK.")]
    public bool allowAds = true;

    [Header("Ad Unit IDs")]
    [Tooltip("AdMob Interstitial Ad Unit ID (Android)")]
    public string androidInterstitialId = "ca-app-pub-3940256099942544/1033173712"; // Google test ID
    [Tooltip("AdMob Interstitial Ad Unit ID (iOS)")]
    public string iosInterstitialId     = "ca-app-pub-3940256099942544/4411468910"; // Google test ID

    private InterstitialAd _interstitial;
    private bool _hasShownThisSession;  // chỉ true sau khi user đã xem ít nhất 1 lần
    private bool _isInitialized;

    public bool HasShownThisSession => _hasShownThisSession;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        if (!allowAds)
        {
            Debug.Log("[AdManager] Ads disabled via allowAds=false");
            return;
        }

        // Khởi tạo Mobile Ads SDK
        MobileAds.Initialize(initStatus =>
        {
            _isInitialized = true;
            Debug.Log("[AdManager] AdMob SDK initialized");
            LoadInterstitial();
        });
    }

    private string GetAdUnitId()
    {
#if UNITY_ANDROID
        return androidInterstitialId;
#elif UNITY_IPHONE
        return iosInterstitialId;
#else
        return androidInterstitialId; // fallback cho Editor
#endif
    }

    private void LoadInterstitial()
    {
        // Hủy quảng cáo cũ nếu có
        if (_interstitial != null)
        {
            _interstitial.Destroy();
            _interstitial = null;
        }

        AdRequest request = new AdRequest();
        InterstitialAd.Load(GetAdUnitId(), request, (InterstitialAd ad, LoadAdError error) =>
        {
            if (error != null || ad == null)
            {
                Debug.LogWarning($"[AdManager] Interstitial load failed: {error}");
                return;
            }
            _interstitial = ad;
            Debug.Log("[AdManager] Interstitial loaded");

            // Lắng nghe event để reload sau khi user đóng quảng cáo
            ad.OnAdFullScreenContentClosed += () =>
            {
                Debug.Log("[AdManager] Interstitial closed");
                // Không reload vì chỉ show 1 lần/session
            };
            ad.OnAdFullScreenContentFailed += (AdError err) =>
            {
                Debug.LogWarning($"[AdManager] Interstitial failed to show: {err}");
            };
        });
    }

    /// Gọi khi user nhấn nút GAME (hoặc tương tự).
    /// Lần đầu trong session: hiện quảng cáo + gọi onAdClosed callback.
    /// Lần sau: gọi onAdClosed trực tiếp (skip ad).
    public void ShowInterstitialOnce(Action onAdClosed)
    {
        // Tắt ads → chạy callback ngay, bỏ qua mọi logic ad
        if (!allowAds)
        {
            Debug.Log("[AdManager] Ads disabled, skipping");
            onAdClosed?.Invoke();
            return;
        }

        Debug.Log($"[AdManager] ShowInterstitialOnce called. shown={_hasShownThisSession} init={_isInitialized} ad={(_interstitial == null ? "null" : "OK")} canShow={(_interstitial != null && _interstitial.CanShowAd())}");

        if (_hasShownThisSession)
        {
            Debug.Log("[AdManager] Already shown this session, skipping");
            onAdClosed?.Invoke();
            return;
        }

        if (!_isInitialized || _interstitial == null || !_interstitial.CanShowAd())
        {
            Debug.LogWarning("[AdManager] Interstitial not ready, skipping ad");
            onAdClosed?.Invoke();
            return;
        }

        _hasShownThisSession = true;

        _interstitial.OnAdFullScreenContentClosed += () =>
        {
            Debug.Log("[AdManager] Ad closed by user");
            onAdClosed?.Invoke();
        };
        _interstitial.OnAdFullScreenContentFailed += (AdError err) =>
        {
            Debug.LogWarning($"[AdManager] Ad failed to show: {err}");
            onAdClosed?.Invoke();
        };

        Debug.Log("[AdManager] Calling Show() on interstitial");
        _interstitial.Show();
    }

    private void OnDestroy()
    {
        if (_interstitial != null) _interstitial.Destroy();
    }
}
