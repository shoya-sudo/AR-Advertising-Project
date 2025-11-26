using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using NRKernal;

/// <summary>
/// ・Inspector で SwitchButton（UI Button）と NRInput のコンポーネント参照をアタッチしてください。
/// ・SwitchButton の OnClick は Hands に切替えます。
/// ・Victory（Vサイン）検出で Controller に自動切替えします。
/// </summary>
public class InputSourceSwitcher_Old : MonoBehaviour
{
    [Header("参照")]
    [Tooltip("UI の SwitchButton をアタッチ")]
    [SerializeField] private Button switchButton;

    [Tooltip("シーン内 NRInput (MonoBehaviour) のコンポーネント参照をアタッチ。NRInput スクリプトを直接ここへドラッグしてください。")]
    [SerializeField] private Component nrInputComponent;

    [Header("Victory 検出設定")]
    [Tooltip("左手の Victory を検出するか")]
    [SerializeField] private bool checkLeftHand = true;

    [Tooltip("右手の Victory を検出するか")]
    [SerializeField] private bool checkRightHand = true;

    [Tooltip("連続切替え防止クールダウン(秒)")]
    [SerializeField] private float switchCooldown = 0.8f;

    [Tooltip("NRSDKのHandGesture名が環境で異なる場合に備えた別名（大文字小文字無視）")]
    [SerializeField]
    private string[] victoryAliases =
        { "Victory", "VSign", "V_Sign", "Scissor", "Scissors", "Two", "Peace" };

    private float _lastSwitchTime = -999f;

    private void Awake()
    {
        if (switchButton != null)
        {
            // ボタン押下時は Hands に切替え
            switchButton.onClick.AddListener(SwitchToHands);
        }
    }

    public void SwitchToHands() => TrySwitch(InputSourceEnum.Hands);
    public void SwitchToController() => TrySwitch(InputSourceEnum.Controller);

    private void Update()
    {
        if (Time.unscaledTime - _lastSwitchTime < switchCooldown) return;
        if (NRInput.Hands == null || !NRInput.Hands.IsRunning) return;

        bool hit =
            (checkLeftHand && IsVictory(HandEnum.LeftHand)) ||
            (checkRightHand && IsVictory(HandEnum.RightHand));

        if (hit)
        {
            if (TrySwitch(InputSourceEnum.Controller))
            {
                _lastSwitchTime = Time.unscaledTime;
#if UNITY_EDITOR
                Debug.Log("[InputSourceSwitcher] Victory detected -> Switch to Controller");
#endif
            }
        }
    }

    private bool TrySwitch(InputSourceEnum target)
    {
        bool ok = false;

        // Inspector で受け取った NRInput コンポーネントに対して直接 InputSourceType を設定
        ok = TrySetInputSourceOnComponent(target);

        // フォールバック：静的 API
        if (!ok)
        {
            try { ok = NRInput.SetInputSource(target); }
            catch (Exception e)
            {
#if UNITY_EDITOR
                Debug.LogWarning($"[InputSourceSwitcher] Static NRInput.SetInputSource failed: {e.Message}");
#endif
            }
        }

#if UNITY_EDITOR
        if (!ok) Debug.LogWarning($"[InputSourceSwitcher] Failed to switch to {target}");
#endif
        if (ok) _lastSwitchTime = Time.unscaledTime;
        return ok;
    }

    private bool TrySetInputSourceOnComponent(InputSourceEnum target)
    {
        if (nrInputComponent == null) return false;

        var t = nrInputComponent.GetType();

        var p = t.GetProperty("InputSourceType", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (p != null && p.CanWrite)
        {
            p.SetValue(nrInputComponent, target);
            return true;
        }

        var f = t.GetField("InputSourceType", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (f != null)
        {
            f.SetValue(nrInputComponent, target);
            return true;
        }

        return false;
    }

    private bool IsVictory(HandEnum hand)
    {
        HandState state = NRInput.Hands.GetHandState(hand);
        if (state == null || !state.isTracked) return false;

        string g = state.currentGesture.ToString();

        if (string.Equals(g, "Victory", StringComparison.OrdinalIgnoreCase)) return true;

        foreach (var alias in victoryAliases)
        {
            if (string.Equals(g, alias, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }
}