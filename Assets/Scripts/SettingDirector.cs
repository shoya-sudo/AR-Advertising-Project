using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Linq;
using TMPro;
using System.Runtime.CompilerServices;
using System.Globalization;
using System.Text;
// 設定画面を操作するスクリプト
// ログも表示する
public class SettingDirector : MonoBehaviour
{
    [SerializeField] Button settingButton, doneButton, debugButton;
    [SerializeField] GameObject settingsPanel;
    [SerializeField] GameObject debugObject;
    [SerializeField] TMP_InputField birthYearInputField, residenceInputField, moodInputField;
    [SerializeField] ToggleGroup toggleGroup;
    [SerializeField] Toggle femaleToggle;
    User user, tempUser;

    void Start()
    {
        // VSyncCount を Dont Sync に変更
        QualitySettings.vSyncCount = 0;
        // 90fpsを目標に設定
        Application.targetFrameRate = 90;

        user = new User();
        tempUser = user.LoadUserData();
        if (tempUser == null)
        {
            // Debug.LogWarning($"jsonファイルを読み込めませんでした"); //例外が発生したら警告メッセージを表示
            Debug.Log($"jsonファイルを読み込めませんでした"); //例外が発生したらメッセージを表示
            user.isSetupComplete = false;
        }
        else
        {
            user = tempUser;
        }

        settingButton?.onClick.AddListener(OnClickSettingButton);
        doneButton?.onClick.AddListener(OnClickedDoneButton);// doneボタンにAddListener
        debugButton?.onClick.AddListener(OnClickDebugButton);
        OnClickDebugButton();

        if (user.isSetupComplete == true)
        {
            settingsPanel.SetActive(false);
        }
        else
        {
            settingsPanel.SetActive(true);
        }
    }

    private void OnClickSettingButton()
    {
        if (settingsPanel?.activeSelf == true)
        {
            OnClickedDoneButton();
            return;
        }
        settingsPanel?.SetActive(true); // 設定panelをアクティブにする

        user = user.LoadUserData();
        // userデータをUIに表示
        birthYearInputField?.SetTextWithoutNotify(user.birthYear.ToString()); // nullを確認せずに直接操作
        if (user.isMale == false) femaleToggle?.SetIsOnWithoutNotify(true);
        residenceInputField?.SetTextWithoutNotify(user.residence);
        moodInputField?.SetTextWithoutNotify(user.mood);
        user.isSetupComplete = false;
    }

    private void OnClickedDoneButton()
    {
        // ToggleGroup のチェック
        string selectedLabel = toggleGroup?.ActiveToggles()
            .FirstOrDefault()?.GetComponentsInChildren<Text>()
            .FirstOrDefault(t => t.name == "Label")?.text;

        if (!string.IsNullOrEmpty(selectedLabel))
        {
            user.isMale = (selectedLabel == "男性");
        }

        // 誕生年、年齢を設定（全角→半角、不要文字除去に対応）
        string raw = birthYearInputField?.text;
        if (string.IsNullOrWhiteSpace(raw))
        {
            Debug.LogWarning("誕生年の入力が空です");
            return;
        }

        // NFKC 正規化で全角数字を半角に統一し、前後空白を除去
        string normalized = raw.Normalize(NormalizationForm.FormKC).Trim();
        // 数字以外を除去（例: "年" やカンマ、スペースなど）
        string digitsOnly = new string(normalized.Where(char.IsDigit).ToArray());

        if (int.TryParse(digitsOnly, NumberStyles.None, CultureInfo.InvariantCulture, out int birthYear))
        {
            int currentYear = System.DateTime.Now.Year;
            int age = currentYear - birthYear;
            // Debug.Log("入力(生): " + raw);
            // Debug.Log("入力(正規化): " + normalized);
            // Debug.Log("入力(数字のみ): " + digitsOnly);
            // Debug.Log("現在の年: " + currentYear);
            // Debug.Log("計算された年齢: " + age);
            if (age < 0 || age > 120)
            {
                Debug.LogWarning("無効な入力（年齢範囲外）");
                return;
            }
            user.birthYear = birthYear;
            user.age = age;
        }
        else
        {
            Debug.LogWarning($"無効な入力（年齢）。入力値='{raw}', 正規化='{normalized}', 抽出='{digitsOnly}'");
            return;
        }

        // 居住地、気分を設定
        user.residence = residenceInputField?.text ?? user.residence; // nullの場合、以前の値を維持
        user.mood = moodInputField?.text ?? user.mood;

        // 設定を保存
        user.isSetupComplete = true;
        user.SaveUserData(user);

        settingsPanel?.SetActive(false); // 設定panelを非表示にする
    }

    private void OnClickDebugButton()
    {
        debugObject.SetActive(!debugObject.activeSelf);
        if (debugObject.activeSelf)
        {
            user = user.LoadUserData();
            Debug.Log("ログ表示");
            Debug.Log("user.birthYear: " + user.birthYear);
            Debug.Log("user.age: " + user.age);
            Debug.Log("user.isMale: " + user.isMale);
            Debug.Log("user.residence: " + user.residence);
            Debug.Log("user.mood: " + user.mood);
            Debug.Log("user.isSetupComplete: " + user.isSetupComplete);
        }
    }

}
