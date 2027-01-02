using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

public sealed class OpeningCinematic : MonoBehaviour
{
    private VideoPlayer video;
    private RawImage screen;
    private RenderTexture target;
    private float previousTimeScale;
    private float stalledSeconds;
    private long lastFrame = -1;
    private bool finished;
    private bool playing;
    private bool paused;
    private bool hasFocus;
    private float skipHeld;

    public static bool Playing {get;private set;}
    public static void StartOpening()
    {
        if (SceneManager.GetActiveScene().name != "Level1_PollutedCity") return;
        var overlay = new GameObject("TRASHFORM Opening", typeof(RectTransform), typeof(Canvas));
        overlay.AddComponent<OpeningCinematic>();
    }

    private System.Action onEnding;
    private bool previousPause;
    private string Film => onEnding==null ? "Opening" : "Ending";
    public static void StartEnding(System.Action completed)
    {
        var overlay = new GameObject("TRASHFORM Ending", typeof(RectTransform), typeof(Canvas));
        overlay.SetActive(false);
        overlay.AddComponent<OpeningCinematic>().onEnding=completed;
        overlay.SetActive(true);
    }

    private void Awake()
    {
        Playing=true;
        previousPause=AudioListener.pause;
        if(onEnding!=null)AudioListener.pause=true;
        previousTimeScale = Time.timeScale;
        stalledSeconds = 0f;
        try
        {
            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue;
            gameObject.AddComponent<GraphicRaycaster>();
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = .5f;
            var background = Create<Image>("Letterbox");
            background.color = Color.black;
            background.rectTransform.anchorMin = Vector2.zero;
            background.rectTransform.anchorMax = Vector2.one;
            background.rectTransform.sizeDelta = Vector2.zero;

            screen = Create<RawImage>(Film+" film");
            screen.enabled = false;
            var fit = screen.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = 16f / 9f;
            var hint = Create<Text>("Skip hint");
            hint.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            hint.text = "HOLD SPACE TO SKIP";
            hint.fontSize = 16;
            hint.alignment = TextAnchor.MiddleRight;
            hint.rectTransform.anchorMin = hint.rectTransform.anchorMax = Vector2.right;
            hint.rectTransform.pivot = Vector2.right;
            hint.rectTransform.anchoredPosition = new Vector2(-24, 16);
            hint.rectTransform.sizeDelta = new Vector2(220, 32);
            hint.gameObject.AddComponent<Shadow>();

            target = new RenderTexture(1280, 720, 0, RenderTextureFormat.ARGB32);
            screen.texture = target;
            video = gameObject.AddComponent<VideoPlayer>();
            video.playOnAwake = false;
            video.source = VideoSource.Url;
            video.url = Path.Combine(Application.streamingAssetsPath, "TRASHFORM_"+Film+".mp4");
            video.renderMode = VideoRenderMode.RenderTexture;
            video.targetTexture = target;
            video.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
            if(onEnding==null)video.audioOutputMode = VideoAudioOutputMode.Direct;
            else
            {
                var voice=gameObject.AddComponent<AudioSource>();
                voice.playOnAwake=false;
                voice.ignoreListenerPause=true;
                video.audioOutputMode=VideoAudioOutputMode.AudioSource;
                video.controlledAudioTrackCount=1;
                video.EnableAudioTrack(0,true);
                video.SetTargetAudioSource(0,voice);
            }
            video.isLooping = false;
            video.waitForFirstFrame = true;
            video.loopPointReached += OnEnd;
            video.errorReceived += OnError;
            Time.timeScale = 0f;
            hasFocus = Application.isFocused;
            if (video.canSetSkipOnDrop) video.skipOnDrop = false;
            video.Prepare();
        }
        catch (System.Exception error)
        {
            Debug.LogWarning(Film+" skipped: " + error.Message);
            Finish();
        }
    }

    private T Create<T>(string label) where T : Graphic
    {
        var child = new GameObject(label, typeof(RectTransform));
        child.transform.SetParent(transform, false);
        return child.AddComponent<T>();
    }

    private void Update()
    {
        if (finished) return;
        if (!hasFocus || paused || !Application.isFocused)
        {
            PauseFilm();
            return;
        }
        // Start only from the game loop, after the decoder and view are ready.
        if (!playing && video.isPrepared)
        {
            if (lastFrame < 0 && video.canSetTime) video.time = 0;
            video.Play();
            playing = true;
            stalledSeconds = 0f;
            return;
        }
        bool holding = Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.Escape);
        if(CheckSkip(holding,Time.unscaledDeltaTime))return;
        if (video.frame >= 0 && video.frame != lastFrame)
        {
            if (lastFrame < 0) Debug.Log($"{Film} first displayed frame {video.frame}");
            screen.enabled = true;
            lastFrame = video.frame;
            stalledSeconds = 0f;
        }
        else if (Application.isFocused)
        {
            // A suspended editor can report the entire background interval in one update.
            stalledSeconds += Mathf.Min(Time.unscaledDeltaTime, .1f);
            if (stalledSeconds > 10f) OnError(video, "Playback stalled");
        }
    }

    private bool CheckSkip(bool holding,float delta)
    {
        skipHeld=holding && Application.isFocused && screen.enabled
            ? skipHeld+Mathf.Min(delta,.1f) : 0f;
        if(skipHeld<.75f)return false;
        Debug.Log($"{Film} skipped by player at frame {video.frame}");
        Finish();
        return true;
    }

    private void OnApplicationFocus(bool focused)
    {
        hasFocus = focused;
        if (!focused) PauseFilm();
    }

    private void OnApplicationPause(bool value)
    {
        paused = value;
        if (paused) PauseFilm();
    }

    private void PauseFilm()
    {
        stalledSeconds = skipHeld = 0f;
        if (!playing || finished || !video) return;
        playing = false;
        video.Pause();
    }
    private void OnEnd(VideoPlayer source)
    {
        Debug.Log($"{Film} ended at frame {source.frame} of {source.frameCount}");
        Finish();
    }

    private void OnError(VideoPlayer source, string message)
    {
        Debug.LogWarning(Film+" skipped: " + message);
        Finish();
    }

    private void Finish(bool reveal=true)
    {
        if (finished) return;
        finished = true;
        Playing=false;
        Time.timeScale = previousTimeScale;
        if (video)
        {
            video.loopPointReached -= OnEnd;
            video.errorReceived -= OnError;
            video.Stop();
            video.targetTexture = null;
        }
        if (target) Destroy(target);
        Destroy(gameObject);
        if(onEnding!=null){
            AudioListener.pause=previousPause;
            if(reveal)onEnding();
        }
        else if(reveal) LevelLoading.RevealCity();
    }

    private void OnDisable()
    {
        if (!finished) Finish(false);
    }
}
