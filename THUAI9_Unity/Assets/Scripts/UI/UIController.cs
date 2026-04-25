using THUAI9.Unity.Core;
using UnityEngine;
using UnityEngine.UI;

namespace THUAI9.Unity.UI
{
    public class UIController : MonoBehaviour
    {
        [Header("对局时间")]
        public Text gameTimeText;

        [Header("队伍得分")]
        public Text[] teamScoreTexts = new Text[4];

        [Header("回放控制")]
        public Button playButton;
        public Button pauseButton;
        public Button stopButton;
        public Dropdown speedDropdown;

        [Header("可选调试控件")]
        public Slider progressSlider;
        public Button previousFrameButton;
        public Button nextFrameButton;

        [Header("可选调试文本")]
        public Text pauseButtonText;
        public Text frameInfoText;
        public Text statusText;

        [Header("自动按名称补全引用")]
        public bool autoBindSceneReferences = true;

        private Playback.PlaybackController playbackController;
        private bool suppressProgressCallback;

        private void Awake()
        {
            playbackController = FindObjectOfType<Playback.PlaybackController>();
            if (autoBindSceneReferences)
            {
                AutoBindIfNeeded();
            }
        }

        private void Start()
        {
            if (playButton != null)
            {
                playButton.onClick.AddListener(OnPlayClicked);
            }

            if (pauseButton != null)
            {
                pauseButton.onClick.AddListener(OnPauseClicked);
            }

            if (stopButton != null)
            {
                stopButton.onClick.AddListener(OnStopClicked);
            }

            if (speedDropdown != null)
            {
                speedDropdown.onValueChanged.AddListener(OnSpeedChanged);
                speedDropdown.value = 1;
            }

            if (progressSlider != null)
            {
                progressSlider.wholeNumbers = true;
                progressSlider.onValueChanged.AddListener(OnProgressChanged);
            }

            if (previousFrameButton != null)
            {
                previousFrameButton.onClick.AddListener(OnPreviousFrameClicked);
            }

            if (nextFrameButton != null)
            {
                nextFrameButton.onClick.AddListener(OnNextFrameClicked);
            }

            UpdatePauseButtonText("暂停");
            UpdateStaticTextFallbacks();
        }

        private void Update()
        {
            UpdateScoreAndTimeUI();
            UpdateDebugUI();
        }

        private void AutoBindIfNeeded()
        {
            gameTimeText ??= FindTextByName("GameTimeText");

            if (teamScoreTexts == null || teamScoreTexts.Length != 4)
            {
                teamScoreTexts = new Text[4];
            }
            for (int i = 0; i < teamScoreTexts.Length; i++)
            {
                teamScoreTexts[i] ??= FindTextByName($"TeamScoreText{i + 1}");
            }

            playButton ??= FindButtonByName("PlayButton");
            pauseButton ??= FindButtonByName("PauseButton");
            stopButton ??= FindButtonByName("StopButton");
            speedDropdown ??= FindDropdownByName("SpeedDropdown");
            progressSlider ??= FindSliderByName("ReplayProgressSlider") ?? FindSliderByName("ProgressSlider");
            previousFrameButton ??= FindButtonByName("PreviousFrameButton");
            nextFrameButton ??= FindButtonByName("NextFrameButton");
            frameInfoText ??= FindTextByName("FrameInfoText");
            statusText ??= FindTextByName("StatusText");
            pauseButtonText ??= FindTextByName("PauseButtonText") ?? pauseButton?.GetComponentInChildren<Text>(true);
        }

        private void UpdateStaticTextFallbacks()
        {
            if (frameInfoText != null && string.IsNullOrEmpty(frameInfoText.text))
            {
                frameInfoText.text = "帧：0/0";
            }

            if (statusText != null && string.IsNullOrEmpty(statusText.text))
            {
                statusText.text = playbackController != null ? playbackController.StatusText : "状态：未找到 PlaybackController";
            }
        }

        private void UpdateScoreAndTimeUI()
        {
            if (gameTimeText != null && CoreParam.allMessage != null)
            {
                int totalMilliseconds = Mathf.Max(CoreParam.allMessage.GameTime, 0);
                int totalSeconds = totalMilliseconds / 1000;
                gameTimeText.text = $"时间：{totalSeconds / 60:D2}:{totalSeconds % 60:D2}";
            }

            if (CoreParam.allMessage == null)
            {
                return;
            }

            for (int i = 0; i < teamScoreTexts.Length; i++)
            {
                if (teamScoreTexts[i] == null)
                {
                    continue;
                }

                if (i < CoreParam.allMessage.Teams.Count)
                {
                    var team = CoreParam.allMessage.Teams[i];
                    teamScoreTexts[i].text = $"队伍{i + 1}：得分 {team.Score}｜原料 {team.Material}｜算力 {team.ComputePower}";
                }
                else
                {
                    teamScoreTexts[i].text = $"队伍{i + 1}：暂无数据";
                }
            }
        }

        private void UpdateDebugUI()
        {
            if (playbackController == null)
            {
                return;
            }

            if (frameInfoText != null)
            {
                int total = playbackController.TotalFrameCount;
                int current = playbackController.CurrentFrameIndex >= 0 ? playbackController.CurrentFrameIndex + 1 : 0;
                frameInfoText.text = $"帧：{current}/{total}";
            }

            if (statusText != null)
            {
                statusText.text = playbackController.StatusText;
            }

            if (progressSlider != null)
            {
                suppressProgressCallback = true;
                progressSlider.maxValue = Mathf.Max(playbackController.TotalFrameCount - 1, 0);
                progressSlider.SetValueWithoutNotify(Mathf.Max(playbackController.CurrentFrameIndex, 0));
                suppressProgressCallback = false;
            }
        }

        private void OnPlayClicked()
        {
            playbackController?.Play();
            UpdatePauseButtonText("暂停");
        }

        private void OnPauseClicked()
        {
            if (playbackController == null || !playbackController.isPlaying)
            {
                return;
            }

            if (playbackController.isPaused)
            {
                playbackController.Play();
                UpdatePauseButtonText("暂停");
            }
            else
            {
                playbackController.Pause();
                UpdatePauseButtonText("继续");
            }
        }

        private void OnStopClicked()
        {
            playbackController?.Stop();
            UpdatePauseButtonText("暂停");
        }

        private void OnSpeedChanged(int index)
        {
            float speed = index switch
            {
                0 => 0.5f,
                1 => 1.0f,
                2 => 2.0f,
                3 => 4.0f,
                _ => 1.0f
            };

            playbackController?.SetSpeed(speed);
        }

        private void OnPreviousFrameClicked()
        {
            if (playbackController == null)
            {
                return;
            }

            playbackController.StepBackward();
            UpdatePauseButtonText("暂停");
        }

        private void OnNextFrameClicked()
        {
            if (playbackController == null)
            {
                return;
            }

            playbackController.StepForward();
            UpdatePauseButtonText("暂停");
        }

        private void OnProgressChanged(float value)
        {
            if (suppressProgressCallback || playbackController == null)
            {
                return;
            }

            playbackController.SeekToFrame(Mathf.RoundToInt(value));
            UpdatePauseButtonText("暂停");
        }

        private void UpdatePauseButtonText(string newText)
        {
            if (pauseButtonText != null)
            {
                pauseButtonText.text = newText;
                return;
            }

            if (pauseButton != null)
            {
                Text text = pauseButton.GetComponentInChildren<Text>(true);
                if (text != null)
                {
                    text.text = newText;
                }
            }
        }

        private static Text FindTextByName(string objectName)
        {
            GameObject go = GameObject.Find(objectName);
            return go != null ? go.GetComponent<Text>() : null;
        }

        private static Button FindButtonByName(string objectName)
        {
            GameObject go = GameObject.Find(objectName);
            return go != null ? go.GetComponent<Button>() : null;
        }

        private static Dropdown FindDropdownByName(string objectName)
        {
            GameObject go = GameObject.Find(objectName);
            return go != null ? go.GetComponent<Dropdown>() : null;
        }

        private static Slider FindSliderByName(string objectName)
        {
            GameObject go = GameObject.Find(objectName);
            return go != null ? go.GetComponent<Slider>() : null;
        }

        private void OnDestroy()
        {
            if (playButton != null)
            {
                playButton.onClick.RemoveListener(OnPlayClicked);
            }

            if (pauseButton != null)
            {
                pauseButton.onClick.RemoveListener(OnPauseClicked);
            }

            if (stopButton != null)
            {
                stopButton.onClick.RemoveListener(OnStopClicked);
            }

            if (speedDropdown != null)
            {
                speedDropdown.onValueChanged.RemoveListener(OnSpeedChanged);
            }

            if (progressSlider != null)
            {
                progressSlider.onValueChanged.RemoveListener(OnProgressChanged);
            }

            if (previousFrameButton != null)
            {
                previousFrameButton.onClick.RemoveListener(OnPreviousFrameClicked);
            }

            if (nextFrameButton != null)
            {
                nextFrameButton.onClick.RemoveListener(OnNextFrameClicked);
            }
        }
    }
}
