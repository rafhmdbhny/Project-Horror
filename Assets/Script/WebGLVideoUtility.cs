using System;
using UnityEngine;
using UnityEngine.Video;

public static class WebGLVideoUtility
{
    public static void Play(VideoPlayer player, VideoClip clip, UnityEngine.Object context, Action onComplete = null)
    {
        if (player == null || clip == null)
        {
            Debug.LogError("VideoPlayer dan VideoClip harus tersedia sebelum video diputar.", context);
            onComplete?.Invoke();
            return;
        }

        player.Stop();

        void HandlePrepared(VideoPlayer source)
        {
            source.prepareCompleted -= HandlePrepared;
            source.Play();
        }

        void HandleEnd(VideoPlayer source)
        {
            source.prepareCompleted -= HandlePrepared;
            source.loopPointReached -= HandleEnd;
            source.errorReceived -= HandleError;
            source.Stop();
            onComplete?.Invoke();
        }

        void HandleError(VideoPlayer source, string message)
        {
            source.prepareCompleted -= HandlePrepared;
            source.loopPointReached -= HandleEnd;
            source.errorReceived -= HandleError;
            Debug.LogError($"Video gagal disiapkan dari URL '{source.url}': {message}", source);
            onComplete?.Invoke();
        }

        player.prepareCompleted += HandlePrepared;
        player.loopPointReached += HandleEnd;
        player.errorReceived += HandleError;

        if (Application.platform != RuntimePlatform.WebGLPlayer)
        {
            player.source = VideoSource.VideoClip;
            player.url = string.Empty;
            player.clip = clip;
            player.Play();
            return;
        }

        string fileName = clip.name.EndsWith(".mp4", StringComparison.OrdinalIgnoreCase)
            ? clip.name
            : clip.name + ".mp4";

        player.source = VideoSource.Url;
        player.clip = null;
        player.url = System.IO.Path.Combine(Application.streamingAssetsPath, fileName);
        player.Prepare();
    }
}