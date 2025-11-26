using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using NRKernal;

/// <summary>
/// 入力切替を「ボタンのみ」で行うスクリプト。
/// ・Inspector で「Handsに切り替えるボタン」と「Controllerに切り替えるボタン」をそれぞれアタッチしてください。
/// ・ボタンが押されると NRInput の InputSource を切り替えます。
/// ・NRInput の参照（コンポーネント）を指定できるので、インスタンス側の InputSourceType プロパティ/フィールドに直接設定を試み、
///   それが失敗した場合は静的 API NRInput.SetInputSource(...) をフォールバックで呼びます。
/// </summary>
public class InputSourceSwitcher : MonoBehaviour
{
    [Header("参照")]
    [Tooltip("Hands 操作へ切り替える UI Button")]
    [SerializeField] private Button handsButton;

    [Tooltip("Controller 操作へ切り替える UI Button")]
    [SerializeField] private Button controllerButton;

    [Tooltip("シーン内 NRInput (MonoBehaviour) のコンポーネント参照をアタッチ。NRInput スクリプトを直接ここへドラッグしてください。")]
    [SerializeField] private Component nrInputComponent;

    private void Awake()
    {
        if (handsButton != null) handsButton.onClick.AddListener(SwitchToHands);
        if (controllerButton != null) controllerButton.onClick.AddListener(SwitchToController);
#if UNITY_EDITOR
        if (handsButton == null) Debug.LogWarning("[InputSourceSwitcher] HandsButton is not assigned.");
        if (controllerButton == null) Debug.LogWarning("[InputSourceSwitcher] ControllerButton is not assigned.");
#endif
    }

    public void SwitchToHands() => TrySwitch(InputSourceEnum.Hands);
    public void SwitchToController() => TrySwitch(InputSourceEnum.Controller);

    private bool TrySwitch(InputSourceEnum target)
    {
        bool ok = TrySetInputSourceOnComponent(target);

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
        else Debug.Log($"[InputSourceSwitcher] Switched to {target}");
#endif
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
}