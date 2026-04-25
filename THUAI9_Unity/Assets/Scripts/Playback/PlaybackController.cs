using System;
using System.Collections;
using System.IO;
using THUAI9.Unity.Core;
using UnityEngine;

namespace THUAI9.Unity.Playback
{
    public class PlaybackController : MonoBehaviour
    {
        [Header("回放文件")]
        public string playbackFilePath;

        [Header("播放状态")]
        public bool isPlaying;
        public bool isPaused;
        public bool autoPlayOnLoad = true;

        [Header("播放速度")]
        public float playSpeed = PlayBackConstant.DEFAULT_PLAY_SPEED;

        private MessageReader messageReader;
        private Coroutine playCoroutine;
        private bool playbackLoaded;
        private string statusText = "状态：未加载回放文件";
        private int currentFrameIndex = -1;

        public bool PlaybackLoaded => playbackLoaded;
        public int TotalFrameCount => messageReader?.GetMessageCount() ?? 0;
        public int CurrentFrameIndex => currentFrameIndex;
        public string StatusText => statusText;

        private void Start()
        {
            messageReader = new MessageReader();

            if (!string.IsNullOrWhiteSpace(playbackFilePath))
            {
                LoadPlaybackFile(playbackFilePath);
            }
        }

        public void LoadPlaybackFile(string filePath)
        {
            if (playCoroutine != null || isPlaying || isPaused)
            {
                Stop();
            }

            playbackFilePath = NormalizePlaybackPath(filePath);
            playbackLoaded = false;
            currentFrameIndex = -1;
            statusText = "状态：正在加载回放文件";

            if (!File.Exists(playbackFilePath))
            {
                statusText = "状态：未找到回放文件";
                Debug.LogError($"Playback file does not exist: {playbackFilePath}");
                return;
            }

            try
            {
                byte[] data = File.ReadAllBytes(playbackFilePath);
                messageReader?.LoadData(data);
                playbackLoaded = messageReader != null && messageReader.GetMessageCount() > 0;

                if (!playbackLoaded)
                {
                    statusText = "状态：回放文件中没有可读取帧";
                    Debug.LogError($"Playback file contains no readable frames: {playbackFilePath}");
                    return;
                }

                statusText = $"状态：已加载 {messageReader.GetMessageCount()} 帧";
                if (autoPlayOnLoad)
                {
                    Play();
                }
            }
            catch (Exception ex)
            {
                playbackLoaded = false;
                statusText = "状态：加载回放失败";
                Debug.LogError($"Failed to load playback file: {ex.Message}");
            }
        }

        public void Play()
        {
            if (!playbackLoaded || messageReader == null)
            {
                statusText = "状态：尚未加载回放文件";
                Debug.LogWarning("No playback file is loaded.");
                return;
            }

            if (isPlaying && isPaused)
            {
                isPaused = false;
                statusText = "状态：播放中";
                return;
            }

            if (isPlaying)
            {
                return;
            }

            if (currentFrameIndex < 0)
            {
                CoreParam.Reset();
                messageReader.StartPlay();
                currentFrameIndex = -1;
            }

            isPlaying = true;
            isPaused = false;
            statusText = "状态：播放中";
            playCoroutine = StartCoroutine(PlaybackLoop(currentFrameIndex >= 0));
        }

        public void Pause()
        {
            if (!isPlaying)
            {
                return;
            }

            isPaused = true;
            statusText = "状态：已暂停";
        }

        public void Stop()
        {
            isPlaying = false;
            isPaused = false;

            if (playCoroutine != null)
            {
                StopCoroutine(playCoroutine);
                playCoroutine = null;
            }

            CoreParam.Reset();
            messageReader?.Reset();
            currentFrameIndex = -1;
            statusText = playbackLoaded ? "状态：已停止" : "状态：未加载回放文件";
        }

        public void SetSpeed(float speed)
        {
            playSpeed = Mathf.Clamp(speed, PlayBackConstant.MIN_PLAY_SPEED, PlayBackConstant.MAX_PLAY_SPEED);
            statusText = $"状态：播放速度 {playSpeed:0.##} 倍";
        }

        public bool SeekToFrame(int index)
        {
            if (!playbackLoaded || messageReader == null)
            {
                statusText = "状态：无法跳转，未加载回放文件";
                return false;
            }

            int clampedIndex = Mathf.Clamp(index, 0, Mathf.Max(TotalFrameCount - 1, 0));
            bool wasPlaying = isPlaying && !isPaused;

            if (playCoroutine != null)
            {
                StopCoroutine(playCoroutine);
                playCoroutine = null;
            }

            isPlaying = false;
            isPaused = false;

            CoreParam.Reset();
            messageReader.Seek(clampedIndex);

            var frame = messageReader.ReadNextMessage();
            if (frame == null)
            {
                currentFrameIndex = -1;
                statusText = "状态：跳转失败";
                return false;
            }

            currentFrameIndex = messageReader.GetCurrentIndex();
            CoreParam.firstFrame = frame;
            statusText = $"状态：已定位到第 {currentFrameIndex + 1}/{TotalFrameCount} 帧";

            if (wasPlaying)
            {
                isPlaying = true;
                statusText = "状态：播放中";
                playCoroutine = StartCoroutine(PlaybackLoop(true));
            }

            return true;
        }

        public bool StepForward()
        {
            if (!playbackLoaded)
            {
                statusText = "状态：无法前进，未加载回放文件";
                return false;
            }

            int target = currentFrameIndex < 0 ? 0 : currentFrameIndex + 1;
            if (target >= TotalFrameCount)
            {
                statusText = "状态：已经是最后一帧";
                return false;
            }

            bool result = SeekToFrame(target);
            if (result)
            {
                statusText = $"状态：已前进到第 {currentFrameIndex + 1}/{TotalFrameCount} 帧";
            }

            return result;
        }

        public bool StepBackward()
        {
            if (!playbackLoaded)
            {
                statusText = "状态：无法后退，未加载回放文件";
                return false;
            }

            int target = currentFrameIndex <= 0 ? 0 : currentFrameIndex - 1;
            bool result = SeekToFrame(target);
            if (result)
            {
                statusText = $"状态：已后退到第 {currentFrameIndex + 1}/{TotalFrameCount} 帧";
            }

            return result;
        }

        private IEnumerator PlaybackLoop(bool currentFrameAlreadyPrepared)
        {
            bool framePrepared = currentFrameAlreadyPrepared;

            while (isPlaying)
            {
                if (isPaused)
                {
                    yield return null;
                    continue;
                }

                var message = messageReader.ReadNextMessage();
                if (message == null)
                {
                    isPlaying = false;
                    isPaused = false;
                    playCoroutine = null;
                    statusText = "状态：回放结束";
                    yield break;
                }

                currentFrameIndex = messageReader.GetCurrentIndex();

                if (!framePrepared)
                {
                    CoreParam.firstFrame = message;
                    framePrepared = true;
                }
                else
                {
                    CoreParam.frameQueue.Add(message);
                }

                float delaySeconds = PlayBackConstant.MILLISECONDS_PER_FRAME / 1000f / Mathf.Max(playSpeed, PlayBackConstant.MIN_PLAY_SPEED);
                yield return new WaitForSecondsRealtime(delaySeconds);
            }

            playCoroutine = null;
        }

        private static string NormalizePlaybackPath(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                return filePath;
            }

            string normalized = filePath.Replace('\\', '/');
            if (!normalized.EndsWith(PlayBackConstant.PLAYBACK_EXTENSION, StringComparison.OrdinalIgnoreCase))
            {
                normalized += PlayBackConstant.PLAYBACK_EXTENSION;
            }

            if (Path.IsPathRooted(normalized))
            {
                return normalized;
            }

            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string projectRelativePath = Path.GetFullPath(Path.Combine(projectRoot, normalized));
            return File.Exists(projectRelativePath) ? projectRelativePath : normalized;
        }

        private void OnDestroy()
        {
            Stop();
            messageReader?.Dispose();
        }
    }
}
