using UnityEngine;
using UnityEngine.Video;

public static class WebGLVideoUtility
{
    public static void Play(VideoPlayer player, VideoClip clip, Object context)
    {
        if (player == null || clip == null)
        {
            Debug.LogError("VideoPlayer dan VideoClip harus tersedia sebelum video diputar.", context);
            return;
        }

        player.Stop();
        if (Application.platform != RuntimePlatform.WebGLPlayer)
        {
            player.source = VideoSource.VideoClip;
            player.url = string.Empty;
            player.clip = clip;
            player.Play();
            return;
        }

        string fileName = clip.name.EndsWith(".mp4", System.StringComparison.OrdinalIgnoreCase)
            ? clip.name
            : clip.name + ".mp4";
        player.source = VideoSource.Url;
        player.clip = null;
        player.url = $"{Application.streamingAssetsPath.TrimEnd('/', '\\')}/{fileName}";
        player.prepareCompleted -= PlayWhenPrepared;
        player.prepareCompleted += PlayWhenPrepared;
        player.errorReceived -= OnVideoError;
        player.errorReceived += OnVideoError;
        player.Prepare();
    }

    private static void PlayWhenPrepared(VideoPlayer player)
    {
        player.prepareCompleted -= PlayWhenPrepared;
        player.errorReceived -= OnVideoError;
        player.Play();
    }

    private static void OnVideoError(VideoPlayer player, string message)
    {
        player.prepareCompleted -= PlayWhenPrepared;
        player.errorReceived -= OnVideoError;
        Debug.LogError($"Video gagal disiapkan dari URL '{player.url}': {message}", player);
    }
}
