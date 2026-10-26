using System;
using System.Linq;
using IllusionGame.Core;
using TMPro;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

namespace IllusionGame.UI
{
    public sealed class SettingsPanelController : MonoBehaviour
    {
        private static readonly Vector2Int[] ResolutionOptions =
        {
            new(1280, 720),
            new(1920, 1080),
            new(2560, 1440)
        };

        [SerializeField] private Toggle fullscreenToggle;
        [SerializeField] private TMP_Dropdown resolutionDropdown;
        [SerializeField] private Slider bgmSlider;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private TMP_Text bgmValueLabel;
        [SerializeField] private TMP_Text sfxValueLabel;
        [SerializeField] private AudioMixer audioMixer;

        private SettingsData data;
        private bool initializing;

        private void Awake()
        {
            data = LocalSaveService.LoadSettings();
            if (!System.IO.File.Exists(LocalSaveService.SettingsPath))
                data.resolutionIndex = FindClosestResolutionIndex(Screen.currentResolution.width, Screen.currentResolution.height);

            InitializeControls();
            fullscreenToggle.onValueChanged.AddListener(_ => ApplyAndSave());
            resolutionDropdown.onValueChanged.AddListener(_ => ApplyAndSave());
            bgmSlider.onValueChanged.AddListener(_ => ApplyAndSave());
            sfxSlider.onValueChanged.AddListener(_ => ApplyAndSave());
            ApplyAndSave();
        }

        public void ApplyAndSave()
        {
            if (initializing || data == null)
                return;

            data.fullscreen = fullscreenToggle.isOn;
            data.resolutionIndex = Mathf.Clamp(resolutionDropdown.value, 0, ResolutionOptions.Length - 1);
            data.bgmVolume = bgmSlider.value;
            data.sfxVolume = sfxSlider.value;

            var resolution = ResolutionOptions[data.resolutionIndex];
            Screen.SetResolution(resolution.x, resolution.y,
                data.fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);

            SetMixerVolume("BGMVolume", data.bgmVolume);
            SetMixerVolume("SFXVolume", data.sfxVolume);
            UpdateLabels();
            LocalSaveService.SaveSettings(data);
        }

        private void InitializeControls()
        {
            initializing = true;
            resolutionDropdown.ClearOptions();
            resolutionDropdown.AddOptions(ResolutionOptions.Select(value => $"{value.x} x {value.y}").ToList());
            fullscreenToggle.isOn = data.fullscreen;
            resolutionDropdown.value = Mathf.Clamp(data.resolutionIndex, 0, ResolutionOptions.Length - 1);
            bgmSlider.value = Mathf.Clamp01(data.bgmVolume);
            sfxSlider.value = Mathf.Clamp01(data.sfxVolume);
            UpdateLabels();
            initializing = false;
        }

        private void UpdateLabels()
        {
            if (bgmValueLabel != null)
                bgmValueLabel.text = $"{Mathf.RoundToInt(bgmSlider.value * 100f)}%";
            if (sfxValueLabel != null)
                sfxValueLabel.text = $"{Mathf.RoundToInt(sfxSlider.value * 100f)}%";
        }

        private void SetMixerVolume(string parameterName, float linearValue)
        {
            if (audioMixer == null)
                return;

            audioMixer.SetFloat(parameterName, linearValue <= 0.0001f ? -80f : Mathf.Log10(linearValue) * 20f);
        }

        private static int FindClosestResolutionIndex(int width, int height)
        {
            var bestIndex = 0;
            var bestDistance = long.MaxValue;
            for (var i = 0; i < ResolutionOptions.Length; i++)
            {
                var dx = ResolutionOptions[i].x - width;
                var dy = ResolutionOptions[i].y - height;
                var distance = (long)dx * dx + (long)dy * dy;
                if (distance >= bestDistance)
                    continue;
                bestDistance = distance;
                bestIndex = i;
            }
            return bestIndex;
        }
    }
}
