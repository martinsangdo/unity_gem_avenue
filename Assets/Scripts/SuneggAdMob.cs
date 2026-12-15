using System;
#if UNITY_ANDROID && !UNITY_EDITOR
using GoogleMobileAds.Api;
using UnityEngine;
#endif

// Call from Unity's main thread. SDK callbacks may arrive on Android threads.
sealed class SuneggAdMob : IDisposable
{
    internal const int Interstitial=0, DailyGift=1, Treasure=2;
    const int PlacementCount=3;

    internal static bool LiveUnits
    {
        get
        {
#if UNITY_ANDROID && SUNEGG_LIVE_ADS && !UNITY_EDITOR && !DEBUG
            return !Debug.isDebugBuild;
#else
            return false;
#endif
        }
    }

    internal static string UnitId(int placement)
    {
#if UNITY_ANDROID && SUNEGG_LIVE_ADS && !UNITY_EDITOR && !DEBUG
        if(LiveUnits) return placement switch
        {
            Interstitial => "ca-app-pub-8762959223087619/6729470851",
            DailyGift => "ca-app-pub-8762959223087619/2203902483",
            Treasure => "ca-app-pub-8762959223087619/3041186484",
            _ => throw new ArgumentOutOfRangeException(nameof(placement))
        };
#endif
        return placement switch
        {
            Interstitial => "ca-app-pub-3940256099942544/1033173712",
            DailyGift or Treasure => "ca-app-pub-3940256099942544/5224354917",
            _ => throw new ArgumentOutOfRangeException(nameof(placement))
        };
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    System.Threading.SynchronizationContext unity;
    const double RetrySeconds=60;
    double nextInit, nextTick;
    int initVersion, active=-1;
    bool initializing;
    readonly int[] requests=new int[PlacementCount], loads=new int[PlacementCount],
        impressions=new int[PlacementCount], earnedCount=new int[PlacementCount], versions=new int[PlacementCount];
    static double Now => Time.realtimeSinceStartupAsDouble;
    static bool Offline => Application.internetReachability==NetworkReachability.NotReachable;
    static string Retry(double delay) => $"Retry {Math.Ceiling(delay)}s";

    void Report(string operation, string reason)
    {
        string detail=operation+" "+reason;
        string summary=detail.Split('\n')[0].Trim();
        LastError=summary.Length>150 ? summary.Substring(0,147)+"..." : summary;
        Debug.LogWarning("[AdMob] "+detail);
    }

    static string Error(AdError error) => error==null ? "no response" : $"{error.GetCode()} {error.GetMessage()}";
    readonly RewardedAd[] rewards = new RewardedAd[PlacementCount];
    InterstitialAd interstitial;
    bool started, initialized, disposed, showing;
    readonly double[] nextLoad = new double[PlacementCount];
    readonly double[] expires = new double[PlacementCount];
    readonly bool[] loading = new bool[PlacementCount];

    void Release(int i)
    {
        expires[i]=0;
        if (i != Interstitial)
        {
            rewards[i]?.Destroy();
            rewards[i] = null;
        }
        else
        {
            interstitial?.Destroy();
            interstitial = null;
        }
    }

    void Load(int i)
    {
        if (loading[i] || Time.realtimeSinceStartupAsDouble < nextLoad[i]) return;
        loading[i] = true;
        int version=++versions[i];
        requests[i]++;
        nextLoad[i]=Now+RetrySeconds;
        bool loadThrew=false;
        void Loaded(RewardedAd video, InterstitialAd travel, LoadAdError error)
        {
            if(disposed || version!=versions[i] || !loading[i])
            {
                video?.Destroy();
                travel?.Destroy();
                return;
            }
            loading[i] = false;
            double now = Time.realtimeSinceStartupAsDouble;
            if (error != null || (video == null && travel == null))
            {
                video?.Destroy();
                travel?.Destroy();
                nextLoad[i] = now + RetrySeconds;
                if(error!=null || !loadThrew) Report($"Load {i}",Error(error));
                return;
            }
            if (i != Interstitial) rewards[i] = video;
            else interstitial = travel;
            loads[i]++;
            nextLoad[i]=0;
            expires[i] = now + 55 * 60;
        }

        try
        {
            if (i != Interstitial)
                RewardedAd.Load(UnitId(i), new AdRequest(), (ad, error) =>
                    unity.Post(_ => Loaded(ad, null, error), null));
            else
                InterstitialAd.Load(UnitId(i), new AdRequest(), (ad, error) =>
                    unity.Post(_ => Loaded(null, ad, error), null));
        }
        catch (Exception e)
        {
            loadThrew=true;
            Report($"Load {i}",e.Message);
            Loaded(null, null, null);
        }
    }
#endif

    public void Init()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (started || disposed) return;
        unity = System.Threading.SynchronizationContext.Current;
        started = true;
        Tick();
#endif
    }

    public string LastError { get; private set; } = "";

    public string SdkStatus
    {
        get
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if(disposed) return "Stopped";
            if(!started) return "Off";
            if(Offline) return "Offline";
            if(initialized) return "Ready";
            if(initializing) return "Starting";
            return nextInit>Now ? Retry(nextInit-Now) : "Waiting";
#else
            return "Simulation";
#endif
        }
    }

    public string Status(int i)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if(active==i) return "Showing";
        if(!initialized || Offline || disposed) return SdkStatus;
        if(loading[i]) return "Loading";
        if(expires[i]>Now) return "Ready";
        return nextLoad[i]>Now ? Retry(nextLoad[i]-Now) : "Waiting";
#else
        return SdkStatus;
#endif
    }

    public string Stats(int i)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        return $"{requests[i]} / {loads[i]} / {impressions[i]} / {earnedCount[i]}";
#else
        return "0 / 0 / 0 / 0";
#endif
    }

    public void Tick()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if(!started || disposed || showing || Now<nextTick) return;
        nextTick=Now+1;
        if(Offline) return;
        if(initialized)
        {
            for(int i=0;i<PlacementCount;i++)
            {
                if(Now<nextLoad[i]) continue;
                if(loading[i])
                {
                    Report($"Load {i}", "timeout");
                    loading[i]=false;
                }
                if(!Ready(i))
                {
                    Release(i);
                    Load(i);
                }
            }
            return;
        }
        if(Now<nextInit) return;
        if(initializing) Report("Init","timeout");
        initializing=true;
        int version=++initVersion;
        nextInit=Now+RetrySeconds;
        // The Android bridge immediately calls the native ID setter even for
        // false. Leave it unset until the SDK is initialized. No loads before then.
        var config=new RequestConfiguration
        {
            AgeRestrictedTreatment = AgeRestrictedTreatment.Child,
            MaxAdContentRating = MaxAdContentRating.G
        };
        string stage="Pre-init config";
        try
        {
            MobileAds.SetRequestConfiguration(config);
            stage="Init";
            MobileAds.Initialize(status => unity.Post(_ =>
            {
                if(disposed || version!=initVersion || !initializing) return;
                initializing=false;
                if(status==null) { Report("Init","no response"); return; }
                try
                {
                    config.PublisherFirstPartyIdEnabled=false;
                    MobileAds.SetRequestConfiguration(config);
                }
                catch(Exception e)
                {
                    nextInit=Now+RetrySeconds;
                    Report("Post-init config",e.Message);
                    return;
                }
                LastError="";
                initialized=true;
                nextTick=0;
                Debug.Log("[AdMob] Initialized and configured. Ready to load ads.");
            }, null));
        }
        catch (Exception e) { initializing=false; Report(stage,e.Message); }
#endif
    }

    public bool Ready(int i)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!initialized || disposed || showing || Offline) return false;
        if (Time.realtimeSinceStartupAsDouble < expires[i] &&
            (i != Interstitial ? rewards[i]?.CanShowAd() : interstitial?.CanShowAd()) == true)
            return true;

#endif
        return false;
    }

    public void Show(int i, Action<bool> finished, Action failed)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (Ready(i))
        {
            showing = true;
            active=i;
            bool ended = false, earned = false;
            void Finish(bool closed)
            {
                if (ended || disposed) return;
                ended = true;
                showing = false;
                active=-1;
                Release(i);
                if(closed || earned) finished(i == Interstitial || earned);
                else failed();
                nextTick=0;
            }
            void Closed() => unity.Post(_ => Finish(true), null);
            void Failed(AdError error) => unity.Post(_ =>
            {
                if(ended || disposed) return;
                Report($"Show {i}", Error(error));
                Finish(false);
            }, null);
            bool recorded=false;
            void Impression() => unity.Post(_ =>
            {
                if(disposed || recorded) return;
                recorded=true;
                impressions[i]++;
            }, null);
            try
            {
                if (i != Interstitial)
                {
                    rewards[i].OnAdImpressionRecorded += Impression;
                    rewards[i].OnAdFullScreenContentClosed += Closed;
                    rewards[i].OnAdFullScreenContentFailed += Failed;
                    rewards[i].Show(item => unity.Post(_ =>
                    {
                        if(disposed || ended || earned) return;
                        earned=true;
                        earnedCount[i]++;
                    }, null));
                }
                else
                {
                    interstitial.OnAdImpressionRecorded += Impression;
                    interstitial.OnAdFullScreenContentClosed += Closed;
                    interstitial.OnAdFullScreenContentFailed += Failed;
                    interstitial.Show();
                }
            }
            catch (Exception e)
            {
                Report($"Show {i}",e.Message);
                Finish(false);
            }
            return;
        }
#endif
        failed();
    }

    public void Dispose()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        disposed = true;
        for (int i = 0; i < PlacementCount; i++) Release(i);
#endif
    }
}
