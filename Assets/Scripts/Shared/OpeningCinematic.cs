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
    private float lastProgress;
    private long lastFrame = -1;
    private bool finished;

    // Runs once at application startup. Reloading Level 1 does not replay the film.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void StartOpening()
    {
        if (SceneManager.GetActiveScene().name != "Level1_PollutedCity") return;
        var overlay = new GameObject("TRASHFORM Opening", typeof(RectTransform), typeof(Canvas));
        overlay.AddComponent<OpeningCinematic>();
    }

    private void Awake()
    {
        previousTimeScale = Time.timeScale;
        lastProgress = Time.realtimeSinceStartup;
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

            screen = Create<RawImage>("Opening film");
            screen.enabled = false;
            var fit = screen.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = 16f / 9f;
            var hint = Create<Text>("Skip hint");
            hint.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            hint.text = "SPACE   /   SKIP";
            hint.fontSize = 16;
            hint.alignment = TextAnchor.MiddleRight;
            hint.rectTransform.anchorMin = hint.rectTransform.anchorMax = Vector2.right;
            hint.rectTransform.pivot = Vector2.right;
            hint.rectTransform.anchoredPosition = new Vector2(-24, 16);
            hint.rectTransform.sizeDelta = new Vector2(170, 32);
            hint.gameObject.AddComponent<Shadow>();

            target = new RenderTexture(1280, 720, 0, RenderTextureFormat.ARGB32);
            screen.texture = target;
            video = gameObject.AddComponent<VideoPlayer>();
            video.playOnAwake = false;
            video.source = VideoSource.Url;
            video.url = Path.Combine(Application.streamingAssetsPath, "TRASHFORM_Opening.mp4");
            video.renderMode = VideoRenderMode.RenderTexture;
            video.targetTexture = target;
            video.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
            video.audioOutputMode = VideoAudioOutputMode.Direct;
            video.isLooping = false;
            video.waitForFirstFrame = true;
            video.loopPointReached += OnEnd;
            video.errorReceived += OnError;
            Time.timeScale = 0f;
            video.Play();
        }
        catch (System.Exception error)
        {
            Debug.LogWarning("Opening skipped: " + error.Message);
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
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Escape))
        {
            Finish();
            return;
        }
        if (video.frame >= 0 && video.frame != lastFrame)
        {
            screen.enabled = true;
            lastFrame = video.frame;
            lastProgress = Time.realtimeSinceStartup;
        }
        else if (Time.realtimeSinceStartup - lastProgress > 10f)
        {
            OnError(video, "Playback stalled");
        }
    }

    private void OnApplicationPause(bool paused)
    {
        if (!paused) lastProgress = Time.realtimeSinceStartup;
    }

    private void OnEnd(VideoPlayer source) => Finish();

    private void OnError(VideoPlayer source, string message)
    {
        Debug.LogWarning("Opening skipped: " + message);
        Finish();
    }

    private void Finish()
    {
        if (finished) return;
        finished = true;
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
    }

    private void OnDisable()
    {
        if (!finished) Finish();
    }
}
