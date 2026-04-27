using Protobuf;
using THUAI9.Unity.Core;
using UnityEngine;
using UnityEngine.EventSystems;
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
        public Text gameStateText;
        public Text aiEventText;
        public Text aiEffectText;
        public Text selectionInfoText;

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

            UpdatePauseButtonText("Pause");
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
            gameStateText ??= FindTextByName("GameStateText");
            aiEventText ??= FindTextByName("AIEventText");
            aiEffectText ??= FindTextByName("AIEffectText");
            selectionInfoText ??= FindTextByName("SelectionInfoText");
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

            if (gameStateText != null && string.IsNullOrEmpty(gameStateText.text))
            {
                gameStateText.text = "对局：等待首帧";
            }

            if (aiEventText != null && string.IsNullOrEmpty(aiEventText.text))
            {
                aiEventText.text = "AI事件：暂无";
            }

            if (aiEffectText != null && string.IsNullOrEmpty(aiEffectText.text))
            {
                aiEffectText.text = "世界修正：暂无";
            }

            if (selectionInfoText != null && string.IsNullOrEmpty(selectionInfoText.text))
            {
                selectionInfoText.text = "选中对象\n点击地图对象查看详情";
            }
        }

        private void UpdateScoreAndTimeUI()
        {
            if (gameTimeText != null)
            {
                gameTimeText.text = $"时间：{FormatPlaybackTime(GetDisplayPlaybackMilliseconds())}";
            }

            if (CoreParam.allMessage == null)
            {
                if (gameStateText != null)
                {
                    gameStateText.text = "对局：等待首帧";
                }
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
                    teamScoreTexts[i].text = $"队伍{i + 1}：得分 {team.Score}｜原料 {team.Material}｜算力 {team.ComputePower}｜工厂HP {team.FactoryHp}";
                }
                else
                {
                    teamScoreTexts[i].text = $"队伍{i + 1}：暂无数据";
                }
            }

            if (gameStateText != null)
            {
                gameStateText.text = $"对局：{TranslateGameState(CoreParam.gameState)}  模式：{TranslateGameMode(CoreParam.gameMode)}  帧：{CoreParam.frameCount}";
            }
        }

        private int GetDisplayPlaybackMilliseconds()
        {
            if (playbackController != null && playbackController.CurrentFrameIndex >= 0)
            {
                return playbackController.CurrentPlaybackTimeMs;
            }

            if (CoreParam.playbackCurrentFrameIndex >= 0)
            {
                return CoreParam.playbackElapsedMilliseconds;
            }

            return CoreParam.allMessage != null ? Mathf.Max(CoreParam.allMessage.GameTime, 0) : 0;
        }

        private static string FormatPlaybackTime(int totalMilliseconds)
        {
            totalMilliseconds = Mathf.Max(totalMilliseconds, 0);
            int minutes = totalMilliseconds / 60000;
            int seconds = totalMilliseconds / 1000 % 60;
            int milliseconds = totalMilliseconds % 1000;
            return $"{minutes:D2}:{seconds:D2}.{milliseconds:D3}";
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

            UpdatePauseButtonVisualState();

            if (progressSlider != null)
            {
                suppressProgressCallback = true;
                progressSlider.maxValue = Mathf.Max(playbackController.TotalFrameCount - 1, 0);
                progressSlider.SetValueWithoutNotify(Mathf.Max(playbackController.CurrentFrameIndex, 0));
                suppressProgressCallback = false;
            }

            UpdateAIEventUI();
        }

        private void UpdateAIEventUI()
        {
            if (aiEventText != null)
            {
                if (CoreParam.latestAIEvent == null)
                {
                    aiEventText.text = "AI事件：暂无";
                }
                else
                {
                    GlobalAIEvent e = CoreParam.latestAIEvent;
                    aiEventText.text = $"AI事件：{TranslateAIEventCategory(e.Category)}\n{e.Title}\n{e.Description}";
                }
            }

            if (aiEffectText != null)
            {
                aiEffectText.text = CoreParam.latestAIEffect == null
                    ? "世界修正：暂无"
                    : $"世界修正：持续 {CoreParam.latestAIEffect.DurationMs / 1000f:0.#}s\n{FormatAIEffect(CoreParam.latestAIEffect)}";
            }
        }

        private void OnPlayClicked()
        {
            ClearCurrentUiSelection();
            playbackController?.Play();
            UpdatePauseButtonText("Pause");
        }

        private void OnPauseClicked()
        {
            ClearCurrentUiSelection();
            if (playbackController == null || !playbackController.isPlaying)
            {
                return;
            }

            if (playbackController.isPaused)
            {
                playbackController.Play();
            }
            else
            {
                playbackController.Pause();
            }

            UpdatePauseButtonVisualState();
        }

        private void OnStopClicked()
        {
            ClearCurrentUiSelection();
            playbackController?.Stop();
            UpdatePauseButtonText("Pause");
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
            ClearCurrentUiSelection();
            playbackController?.StepBackward();
            UpdatePauseButtonText("Pause");
        }

        private void OnNextFrameClicked()
        {
            ClearCurrentUiSelection();
            playbackController?.StepForward();
            UpdatePauseButtonText("Pause");
        }

        private void OnProgressChanged(float value)
        {
            if (suppressProgressCallback || playbackController == null)
            {
                return;
            }

            playbackController.SeekToFrame(Mathf.RoundToInt(value));
            UpdatePauseButtonText("Pause");
        }

        private void UpdatePauseButtonVisualState()
        {
            if (playbackController == null)
            {
                UpdatePauseButtonText("Pause");
                return;
            }

            UpdatePauseButtonText(playbackController.isPlaying && playbackController.isPaused ? "Resume" : "Pause");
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

        private static void ClearCurrentUiSelection()
        {
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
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

        private static string TranslateGameState(GameState state)
        {
            return state switch
            {
                GameState.GameStart => "开始",
                GameState.GameRunning => "进行中",
                GameState.GameEnd => "结束",
                _ => "未开始"
            };
        }

        private static string TranslateGameMode(GameMode mode)
        {
            return mode switch
            {
                GameMode.Pve => "PVE",
                GameMode.Pvp => "PVP",
                _ => "未知"
            };
        }

        private static string TranslateAIEventCategory(AIEventCategory category)
        {
            return category switch
            {
                AIEventCategory.EconomicEvent => "经济波动",
                AIEventCategory.WeatherEvent => "环境影响",
                AIEventCategory.TechnologyEvent => "科技波动",
                AIEventCategory.CombatEvent => "战斗修正",
                _ => "未知"
            };
        }

        private static string FormatAIEffect(AIWorldEffect effect)
        {
            if (effect == null)
            {
                return string.Empty;
            }

            int count = effect.PriceModifiers.Count + effect.CharacterModifiers.Count + effect.TaskModifiers.Count;
            if (count == 0)
            {
                return "无具体修正项";
            }

            return $"价格 {effect.PriceModifiers.Count} 项｜单位 {effect.CharacterModifiers.Count} 项｜任务 {effect.TaskModifiers.Count} 项";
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
